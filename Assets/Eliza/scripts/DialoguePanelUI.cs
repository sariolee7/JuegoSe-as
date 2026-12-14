using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Pantalla de diálogo 2D estilo novela/cita, dibujada encima del mundo 3D (misma escena).
/// Lee el guion de Resources/Dialogos (CSV o TXT) por id_escena (NPCInteractable.sceneId).
/// Se construye sola por código. Controles: clic (o Espacio/Enter) avanza; clic en las opciones (o teclas 1-9).
/// </summary>
public class DialoguePanelUI : MonoBehaviour
{
    [Serializable]
    public class ExpresionVisual
    {
        public string expresion;
        public Sprite imagen;
    }

    [Serializable]
    public class PersonajeVisual
    {
        public string nombre;
        public Sprite imagenPrincipal;
        public List<ExpresionVisual> expresiones = new List<ExpresionVisual>();
    }

    [Serializable]
    public class FondoVisual
    {
        public string idEscena;
        public Sprite imagen;
    }

    [Header("Imagenes desde el Inspector")]
    [SerializeField] private Sprite imagenPlayer;
    [SerializeField] private List<PersonajeVisual> personajes = new List<PersonajeVisual>();
    [SerializeField] private List<FondoVisual> fondos = new List<FondoVisual>();

    // Eventos de respuesta y cierre del dialogo.
    public static event Action<string, string, string, bool> AnswerGiven;      // idEscena, idPregunta, idOpcion, esCorrecta
    public static event Action<string> SceneFinished;                          // idEscena

    [Header("Textos de la interfaz (se editan aquí; el guion va en el CSV)")]
    [SerializeField] private string correctTitle = "¡Correcto!";
    [SerializeField] private string incorrectTitle = "Casi...";
    [SerializeField] private string retryLabel = "Intentar de nuevo";
    [SerializeField] private string continueLabel = "Continuar";
    [SerializeField] private string continueHint = "Clic para continuar";

    [Header("Comportamiento")]
    [Tooltip("Letras por segundo del efecto de escritura. 0 = el texto aparece completo.")]
    [SerializeField] private float charsPerSecond = 45f;
    [Tooltip("Además del ratón, permite Espacio/Enter y las teclas 1-9.")]
    [SerializeField] private bool useKeyboard = true;
    [Tooltip("Alto del sprite del personaje en la referencia 1920x1080.")]
    [SerializeField] private float characterHeight = 950f;

    private enum Mode { Idle, Line, Choosing, Feedback }

    static readonly Color BoxLine = new Color(0.08f, 0.10f, 0.18f, 0.92f);
    static readonly Color ChoiceNormal = new Color(0.08f, 0.10f, 0.18f, 0.88f);
    static readonly Color ChoiceHover = new Color(0.55f, 0.80f, 0.20f, 0.95f);

    // Interfaz
    GameObject overlay, choicesRoot, feedbackPanel;
    CanvasGroup overlayGroup;
    Image bgImage, charImage, boxImage, nameBoxImage;
    Text nameText, bodyText, hintText, placeholderLabel, feedbackTitle, feedbackBody, feedbackButtonLabel;
    readonly List<Button> buttons = new List<Button>();
    readonly List<Text> labels = new List<Text>();

    // Estado
    DialogueScene scene;
    DialogueRow current, question;
    string currentChar;
    readonly HashSet<int> triedWrong = new HashSet<int>();
    Mode mode = Mode.Idle;
    bool open;
    int hovered = -1;
    bool pendingRetry;
    int pendingNext;
    string fullText = "";
    Coroutine typing;

    // ================== Ciclo de vida ==================
    void Start()
    {
        EnsureEventSystem();
        BuildUI();
        overlay.SetActive(false);
        choicesRoot.SetActive(false);
        feedbackPanel.SetActive(false);
        GameStateManager.Instance.DialogueStarted += OnDialogueStarted;
    }

    void OnDestroy()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.DialogueStarted -= OnDialogueStarted;
    }

    void OnDialogueStarted(NPCInteractable npc)
    {
#if UNITY_EDITOR
        DialogueDatabase.Reload();   // en el editor siempre lee el CSV más reciente
#endif
        if (!DialogueDatabase.TryGetScene(npc.SceneId, out scene) || scene.rows.Count == 0)
        {
            Debug.LogWarning("DialoguePanelUI: no hay escena '" + npc.SceneId + "' en Resources/Dialogos (CSV o TXT)");
            GameStateManager.Instance.EndDialogue();
            return;
        }

        open = true;
        mode = Mode.Idle;
        currentChar = null;
        charImage.gameObject.SetActive(false);
        choicesRoot.SetActive(false);
        feedbackPanel.SetActive(false);
        LoadBackground(scene.id);

        overlayGroup.alpha = 0f;
        overlay.SetActive(true);
        StartCoroutine(Fade(1f, 0.2f));
        Go(0);
    }

    static bool Confirm()
    {
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    }

    void Update()
    {
        if (!open) return;

        if (mode == Mode.Line)
        {
            if (Input.GetMouseButtonDown(0) || (useKeyboard && Confirm()))
            {
                if (typing != null) FinishTyping();
                else Go(ResolveNext(current.next, current.index + 1));
            }
        }
        else if (mode == Mode.Choosing && useKeyboard)
        {
            int n = question.options.Count;
            for (int i = 0; i < n && i < 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { Choose(i); return; }
        }
        else if (mode == Mode.Feedback && useKeyboard && Confirm())
        {
            OnFeedbackButton();
        }
    }

    // ================== Flujo del guion ==================
    void Go(int idx)
    {
        // Solo se muestran conversaciones y preguntas.
        var visited = new HashSet<int>();
        while (idx >= 0 && idx < scene.rows.Count && visited.Add(idx))
        {
            var row = scene.rows[idx];
            if (row.type == "linea" || row.type == "pregunta")
            {
                ShowDialogueRow(row);
                return;
            }
            idx = ResolveNext(row.next, row.index + 1);
        }
        Close();
    }

    /// <summary>siguiente_linea vacío = la fila siguiente; "FIN" o "-1" = terminar; otro valor = id_linea.</summary>
    int ResolveNext(string next, int fallback)
    {
        if (string.IsNullOrEmpty(next)) return fallback;
        string slug = DialogueDatabase.Slug(next);
        if (next == "-1" || slug == "fin" || slug == "end") return -1;
        if (scene.byId.TryGetValue(next, out int i)) return i;
        Debug.LogWarning("DialoguePanelUI: siguiente_linea '" + next + "' no existe en '" + scene.id + "'.");
        return fallback;
    }

    void ShowDialogueRow(DialogueRow row)
    {
        current = row;
        bool isQuestion = row.type == "pregunta" && row.options.Count > 0;
        if (!string.IsNullOrEmpty(row.character)) SetCharacter(row.character, row.expression);
        else if (currentChar != null && !string.IsNullOrEmpty(row.expression)) SetCharacter(currentChar, row.expression);
        nameText.text = row.character;
        nameBoxImage.gameObject.SetActive(!string.IsNullOrEmpty(row.character));
        StartTyping(row.text);

        if (isQuestion)
        {
            question = row;
            triedWrong.Clear();
            mode = Mode.Choosing;
            hintText.text = "";
            ShowOptions();
        }
        else
        {
            mode = Mode.Line;
            hintText.text = continueHint;
        }
    }

    void ShowOptions()
    {
        choicesRoot.SetActive(true);
        hovered = -1;
        var opts = question.options;
        while (buttons.Count < opts.Count) CreateChoiceButton(buttons.Count);

        for (int i = 0; i < buttons.Count; i++)
        {
            bool used = i < opts.Count;
            buttons[i].gameObject.SetActive(used);
            if (used) labels[i].text = (i + 1) + "- " + opts[i].text;
        }
        RefreshChoices();
    }

    void Choose(int i)
    {
        var opt = question.options[i];
        hovered = -1;
        choicesRoot.SetActive(false);

        // reaccion = expresión que pone el personaje al ver la respuesta
        if (!string.IsNullOrEmpty(opt.reaction) && currentChar != null) SetCharacter(currentChar, opt.reaction);

        AnswerGiven?.Invoke(scene.id, question.lineId, opt.optionId, opt.correct != 0);
        int next = ResolveNext(opt.next, question.index + 1);

        if (opt.correct == 0)
        {
            triedWrong.Add(i);                       // sin castigo: solo se marca como ya probada
            ShowFeedback(0, opt.feedback, retryLabel, true, next);
        }
        else if (!string.IsNullOrEmpty(opt.feedback))
        {
            ShowFeedback(opt.correct, opt.feedback, continueLabel, false, next);
        }
        else Go(next);
    }

    void ShowFeedback(int kind, string text, string buttonLabel, bool retry, int next)
    {
        mode = Mode.Feedback;
        pendingRetry = retry;
        pendingNext = next;

        feedbackTitle.text = kind == 1 ? correctTitle : kind == 0 ? incorrectTitle : "";
        feedbackTitle.color = kind == 1 ? new Color(0.6f, 0.9f, 0.3f) : new Color(1f, 0.7f, 0.25f);
        feedbackBody.text = text;
        feedbackButtonLabel.text = buttonLabel;
        feedbackPanel.SetActive(true);
    }

    void OnFeedbackButton()
    {
        if (mode != Mode.Feedback) return;
        feedbackPanel.SetActive(false);

        if (pendingRetry)
        {
            if (currentChar != null) SetCharacter(currentChar, question.expression);   // vuelve a la expresión de la pregunta
            mode = Mode.Choosing;
            ShowOptions();
        }
        else Go(pendingNext);
    }

    void Close()
    {
        if (!open) return;
        open = false;
        mode = Mode.Idle;
        StartCoroutine(CloseRoutine(scene.id));
    }

    IEnumerator CloseRoutine(string id)
    {
        if (typing != null) { StopCoroutine(typing); typing = null; }
        yield return StartCoroutine(Fade(0f, 0.2f));
        overlay.SetActive(false);
        GameStateManager.Instance.EndDialogue();
        SceneFinished?.Invoke(id);
    }

    // ================== Texto, personaje y fondo ==================
    void StartTyping(string full)
    {
        if (typing != null) { StopCoroutine(typing); typing = null; }
        fullText = full;
        if (full.Length == 0 || charsPerSecond <= 0f) { bodyText.text = full; return; }
        bodyText.text = "";
        typing = StartCoroutine(TypeRoutine(full));
    }

    IEnumerator TypeRoutine(string full)
    {
        float t = 0f;
        int shown = 0;
        while (shown < full.Length)
        {
            t += Time.unscaledDeltaTime * charsPerSecond;
            int n = Mathf.Min(full.Length, (int)t);
            if (n != shown) { shown = n; bodyText.text = full.Substring(0, shown); }
            yield return null;
        }
        typing = null;
    }

    void FinishTyping()
    {
        if (typing != null) { StopCoroutine(typing); typing = null; }
        bodyText.text = fullText;
    }

    void SetCharacter(string character, string expression)
    {
        currentChar = character;
        Sprite sprite = LoadSprite(character, expression);
        charImage.gameObject.SetActive(true);
        var rt = charImage.rectTransform;

        if (sprite != null)
        {
            charImage.sprite = sprite;
            charImage.color = Color.white;
            charImage.preserveAspect = true;
            float aspect = sprite.rect.width / sprite.rect.height;
            rt.sizeDelta = new Vector2(characterHeight * aspect, characterHeight);
            placeholderLabel.gameObject.SetActive(false);
        }
        else
        {
            // Sin arte todavía: bloque de color con el nombre y la expresión (para probar el guion)
            charImage.sprite = null;
            charImage.color = PlaceholderColor(character);
            rt.sizeDelta = new Vector2(520f, characterHeight * 0.9f);
            placeholderLabel.gameObject.SetActive(true);
            placeholderLabel.text = string.IsNullOrEmpty(expression) ? character : character + "\n(" + expression + ")";
        }
    }

    static bool IsPlayer(string character)
    {
        string c = DialogueDatabase.Slug(character);
        return c == "tu" || c == "player" || c == "jugador" || c == "jugadora";
    }

    Sprite LoadSprite(string character, string expression)
    {
        if (imagenPlayer != null && IsPlayer(character)) return imagenPlayer;
        string c = DialogueDatabase.Slug(character);
        string e = DialogueDatabase.Slug(expression);
        foreach (var personaje in personajes)
        {
            if (personaje == null || DialogueDatabase.Slug(personaje.nombre) != c) continue;
            foreach (var variante in personaje.expresiones)
            {
                if (variante != null && variante.imagen != null &&
                    DialogueDatabase.Slug(variante.expresion) == e)
                    return variante.imagen;
            }
            return personaje.imagenPrincipal;
        }
        return null;
    }

    void LoadBackground(string sceneId)
    {
        Sprite bg = null;
        foreach (var fondo in fondos)
        {
            if (fondo != null && DialogueDatabase.Slug(fondo.idEscena) == DialogueDatabase.Slug(sceneId))
            {
                bg = fondo.imagen;
                break;
            }
        }
        bgImage.sprite = bg;
        bgImage.color = bg != null ? Color.white : new Color(0f, 0f, 0f, 0.55f);
    }

    static Color PlaceholderColor(string name)
    {
        int h = 0;
        foreach (char ch in name) h = h * 31 + ch;
        return Color.HSVToRGB(Mathf.Abs(h % 100) / 100f, 0.45f, 0.8f);
    }

    IEnumerator Fade(float target, float time)
    {
        float start = overlayGroup.alpha;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            overlayGroup.alpha = Mathf.Lerp(start, target, t / time);
            yield return null;
        }
        overlayGroup.alpha = target;
    }

    // ================== Construcción de la interfaz ==================
    static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindObjectOfType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    static RectTransform Stretch(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static Image NewImage(string name, Transform parent, Vector2 min, Vector2 max, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Stretch((RectTransform)go.transform, min, max);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static Text NewText(Transform parent, string name, int size, FontStyle style, Color color,
                        TextAnchor anchor, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Stretch((RectTransform)go.transform, min, max);
        var t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");   // Unity 2022.2+/6
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.raycastTarget = false;
        return t;
    }

    void BuildUI()
    {
        var canvasGO = new GameObject("DialogueCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        // Overlay (todo lo del diálogo, con fundido)
        overlay = new GameObject("Overlay", typeof(RectTransform), typeof(CanvasGroup));
        overlay.transform.SetParent(canvasGO.transform, false);
        Stretch((RectTransform)overlay.transform, Vector2.zero, Vector2.one);
        overlayGroup = overlay.GetComponent<CanvasGroup>();

        // Fondo
        bgImage = NewImage("Fondo", overlay.transform, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.55f));
        bgImage.raycastTarget = true;   // evita clics hacia el juego

        // Personaje (abajo al centro)
        var charGO = new GameObject("Personaje", typeof(RectTransform), typeof(Image));
        charGO.transform.SetParent(overlay.transform, false);
        var crt = (RectTransform)charGO.transform;
        crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0f);
        crt.pivot = new Vector2(0.5f, 0f);
        crt.anchoredPosition = Vector2.zero;
        crt.sizeDelta = new Vector2(520f, 855f);
        charImage = charGO.GetComponent<Image>();
        charImage.raycastTarget = false;
        placeholderLabel = NewText(charGO.transform, "Etiqueta", 52, FontStyle.Bold, Color.white,
                                   TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

        // Caja de diálogo y nombre
        boxImage = NewImage("Caja", overlay.transform, new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.27f), BoxLine);
        bodyText = NewText(boxImage.transform, "Texto", 38, FontStyle.Normal, Color.white,
                           TextAnchor.UpperLeft, new Vector2(0.03f, 0.14f), new Vector2(0.97f, 0.92f));
        hintText = NewText(boxImage.transform, "Pista", 26, FontStyle.Italic, new Color(1, 1, 1, 0.6f),
                           TextAnchor.LowerRight, new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.14f));

        nameBoxImage = NewImage("NombreCaja", overlay.transform, new Vector2(0.07f, 0.265f), new Vector2(0.27f, 0.325f),
                                new Color(1f, 0.85f, 0.3f, 0.97f));
        nameText = NewText(nameBoxImage.transform, "Nombre", 40, FontStyle.Bold, new Color(0.08f, 0.10f, 0.18f),
                           TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

        // Opciones (apiladas encima de la caja)
        choicesRoot = new GameObject("Opciones", typeof(RectTransform), typeof(VerticalLayoutGroup));
        choicesRoot.transform.SetParent(overlay.transform, false);
        Stretch((RectTransform)choicesRoot.transform, new Vector2(0.2f, 0.335f), new Vector2(0.8f, 0.64f));
        var vlg = choicesRoot.GetComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.LowerCenter;
        vlg.spacing = 10;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Panel de retroalimentación
        var fb = NewImage("Retroalimentacion", overlay.transform, new Vector2(0.27f, 0.34f), new Vector2(0.73f, 0.68f),
                          new Color(0.08f, 0.10f, 0.18f, 0.97f));
        fb.raycastTarget = true;
        feedbackPanel = fb.gameObject;
        feedbackTitle = NewText(fb.transform, "Titulo", 46, FontStyle.Bold, Color.white,
                                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.74f), new Vector2(0.95f, 0.96f));
        feedbackBody = NewText(fb.transform, "Cuerpo", 34, FontStyle.Normal, Color.white,
                               TextAnchor.UpperLeft, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.74f));

        var btnGO = new GameObject("Boton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGO.transform.SetParent(fb.transform, false);
        Stretch((RectTransform)btnGO.transform, new Vector2(0.28f, 0.06f), new Vector2(0.72f, 0.26f));
        var btnImg = btnGO.GetComponent<Image>();
        btnImg.color = ChoiceHover;
        var btn = btnGO.GetComponent<Button>();
        btn.targetGraphic = btnImg;
        btn.onClick.AddListener(OnFeedbackButton);
        feedbackButtonLabel = NewText(btnGO.transform, "Etiqueta", 36, FontStyle.Bold, new Color(0.08f, 0.10f, 0.18f),
                                      TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

    }

    void CreateChoiceButton(int i)
    {
        var go = new GameObject("Opcion" + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(choicesRoot.transform, false);

        var le = go.GetComponent<LayoutElement>();
        le.minHeight = 64;
        le.preferredHeight = 64;

        var img = go.GetComponent<Image>();
        img.color = ChoiceNormal;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;   // el resaltado lo manejamos nosotros
        int captured = i;
        btn.onClick.AddListener(() => { if (mode == Mode.Choosing) Choose(captured); });

        var trigger = go.AddComponent<EventTrigger>();
        AddTrigger(trigger, EventTriggerType.PointerEnter, () => { hovered = captured; RefreshChoices(); });
        AddTrigger(trigger, EventTriggerType.PointerExit, () => { if (hovered == captured) { hovered = -1; RefreshChoices(); } });

        var label = NewText(go.transform, "Texto", 34, FontStyle.Normal, Color.white,
                            TextAnchor.MiddleLeft, Vector2.zero, Vector2.one);
        label.rectTransform.offsetMin = new Vector2(24, 0);
        label.rectTransform.offsetMax = new Vector2(-24, 0);

        buttons.Add(btn);
        labels.Add(label);
    }

    static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    void RefreshChoices()
    {
        if (question == null) return;
        for (int i = 0; i < question.options.Count && i < buttons.Count; i++)
        {
            bool sel = i == hovered;
            buttons[i].image.color = sel ? ChoiceHover : ChoiceNormal;
            labels[i].color = sel ? new Color(0.08f, 0.10f, 0.18f)
                                  : triedWrong.Contains(i) ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
        }
    }
}