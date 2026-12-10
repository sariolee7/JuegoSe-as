using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Panel de diálogo 2D con decisiones. Se construye solo por código.
/// Controles: Espacio/Enter avanza; con opciones: W/S o flechas + Espacio/Enter, teclas 1-9, o clic.
/// </summary>
public class DialoguePanelUI : MonoBehaviour
{
    /// <summary>Se lanza al elegir una opción que tenga eventId. Suscríbete desde tu nivel.</summary>
    public static event Action<string> ChoiceSelected;

    [Tooltip("Además del ratón, permite Espacio/Enter, W/S y teclas 1-9. Desactívalo para usar solo el ratón.")]
    [SerializeField] private bool useKeyboard = true;

    static readonly Color NormalColor = new Color(0.12f, 0.16f, 0.28f, 0.95f);
    static readonly Color SelectedColor = new Color(1f, 0.85f, 0.3f, 0.95f);

    GameObject panel, choicesRoot;
    Text nameText, bodyText, hintText;
    readonly List<Button> buttons = new List<Button>();
    readonly List<Text> labels = new List<Text>();
    DialogueData data;
    DialogueData.Choice[] activeChoices;   // null cuando la línea no tiene opciones
    int index, selected;
    bool open;

    void Start()
    {
        EnsureEventSystem();
        BuildUI();
        panel.SetActive(false);
        choicesRoot.SetActive(false);
        GameStateManager.Instance.DialogueStarted += OnDialogueStarted;
    }

    void OnDestroy()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.DialogueStarted -= OnDialogueStarted;
    }

    void OnDialogueStarted(NPCInteractable npc)
    {
        data = npc.Dialogue;
        if (data == null || data.lines == null || data.lines.Length == 0)
        {
            GameStateManager.Instance.EndDialogue();
            return;
        }
        index = 0;
        open = true;
        panel.SetActive(true);
        ShowLine();
    }

    static bool Confirm()
    {
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    }

    bool AdvanceInput()
    {
        return Input.GetMouseButtonDown(0) || (useKeyboard && Confirm());
    }

    void Update()
    {
        if (!open) return;

        if (activeChoices != null) { UpdateChoices(); return; }
        if (AdvanceInput()) Advance();
    }

    void UpdateChoices()
    {
        // Con opciones, el ratón actúa por los botones (resaltan al pasar el cursor y eligen con clic)
        if (!useKeyboard) return;
        int n = activeChoices.Length;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            selected = (selected + n - 1) % n;
            Refresh();
        }
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            selected = (selected + 1) % n;
            Refresh();
        }

        for (int i = 0; i < n && i < 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { Choose(i); return; }
        }

        if (Confirm()) Choose(selected);
    }

    // ---------- Flujo ----------
    void Advance()
    {
        var line = data.lines[index];
        if (line.endsDialogue) { Close(); return; }
        GoTo(line.useJump ? line.jumpTo : index + 1);
    }

    void Choose(int i)
    {
        var choice = activeChoices[i];
        activeChoices = null;
        choicesRoot.SetActive(false);

        if (!string.IsNullOrEmpty(choice.eventId)) ChoiceSelected?.Invoke(choice.eventId);

        if (choice.endsDialogue) Close();
        else GoTo(choice.nextLine);
    }

    void GoTo(int i)
    {
        if (i < 0 || i >= data.lines.Length) { Close(); return; }
        index = i;
        ShowLine();
    }

    void ShowLine()
    {
        var line = data.lines[index];
        nameText.text = line.speakerName;
        bodyText.text = line.text;

        bool hasChoices = line.choices != null && line.choices.Length > 0;
        activeChoices = hasChoices ? line.choices : null;
        selected = 0;
        choicesRoot.SetActive(hasChoices);

        if (hasChoices)
        {
            while (buttons.Count < line.choices.Length) CreateChoiceButton(buttons.Count);
            for (int i = 0; i < buttons.Count; i++)
            {
                bool used = i < line.choices.Length;
                buttons[i].gameObject.SetActive(used);
                if (used) labels[i].text = (i + 1) + ". " + line.choices[i].text;
            }
            Refresh();
        }

        if (hasChoices) hintText.text = useKeyboard ? "Haz clic en una opción (o W/S + Espacio)" : "Haz clic en una opción";
        else hintText.text = useKeyboard ? "Clic o [Espacio] para continuar" : "Clic para continuar";
    }

    void Refresh()
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            bool sel = i == selected;
            buttons[i].image.color = sel ? SelectedColor : NormalColor;
            labels[i].color = sel ? Color.black : Color.white;
        }
    }

    void Close()
    {
        open = false;
        activeChoices = null;
        panel.SetActive(false);
        choicesRoot.SetActive(false);
        GameStateManager.Instance.EndDialogue();
    }

    // ---------- Construcción de la interfaz ----------
    static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindObjectOfType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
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
        canvasGO.AddComponent<GraphicRaycaster>();   // necesario para hacer clic en las opciones

        panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasGO.transform, false);
        var prt = (RectTransform)panel.transform;
        prt.anchorMin = new Vector2(0.1f, 0.04f);
        prt.anchorMax = new Vector2(0.9f, 0.28f);
        prt.offsetMin = prt.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.18f, 0.92f);

        nameText = CreateText(panel.transform, "Nombre", 42, FontStyle.Bold, new Color(1f, 0.85f, 0.3f),
                              TextAnchor.UpperLeft, new Vector2(0.03f, 0.68f), new Vector2(0.97f, 0.96f));
        bodyText = CreateText(panel.transform, "Texto", 36, FontStyle.Normal, Color.white,
                              TextAnchor.UpperLeft, new Vector2(0.03f, 0.2f), new Vector2(0.97f, 0.68f));
        hintText = CreateText(panel.transform, "Hint", 26, FontStyle.Italic, new Color(1, 1, 1, 0.6f),
                              TextAnchor.LowerRight, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.2f));

        // Contenedor de opciones: justo encima del panel, apiladas hacia arriba
        choicesRoot = new GameObject("Opciones", typeof(RectTransform), typeof(VerticalLayoutGroup));
        choicesRoot.transform.SetParent(canvasGO.transform, false);
        var crt = (RectTransform)choicesRoot.transform;
        crt.anchorMin = new Vector2(0.2f, 0.30f);
        crt.anchorMax = new Vector2(0.8f, 0.62f);
        crt.offsetMin = crt.offsetMax = Vector2.zero;
        var vlg = choicesRoot.GetComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.LowerCenter;
        vlg.spacing = 12;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
    }

    void CreateChoiceButton(int i)
    {
        var go = new GameObject("Opcion" + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(choicesRoot.transform, false);

        var le = go.GetComponent<LayoutElement>();
        le.minHeight = 70;
        le.preferredHeight = 70;

        var img = go.GetComponent<Image>();
        img.color = NormalColor;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;   // el resaltado lo manejamos nosotros
        int captured = i;
        btn.onClick.AddListener(() => { if (activeChoices != null && captured < activeChoices.Length) Choose(captured); });

        var trigger = go.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => { selected = captured; Refresh(); });
        trigger.triggers.Add(enter);

        var label = CreateText(go.transform, "Texto", 34, FontStyle.Normal, Color.white,
                               TextAnchor.MiddleLeft, Vector2.zero, Vector2.one);
        var lrt = (RectTransform)label.transform;
        lrt.offsetMin = new Vector2(24, 0);
        lrt.offsetMax = new Vector2(-24, 0);
        label.raycastTarget = false;

        buttons.Add(btn);
        labels.Add(label);
    }

    Text CreateText(Transform parent, string objName, int size, FontStyle style, Color color,
                    TextAnchor anchor, Vector2 min, Vector2 max)
    {
        var go = new GameObject(objName, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        var t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); // Unity 2022.2+/6: Arial.ttf ya no existe
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }
}