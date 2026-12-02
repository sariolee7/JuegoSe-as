using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class DialoguePanelUI : MonoBehaviour
{
    GameObject panel;
    Text nameText, bodyText, hintText;
    DialogueData data;
    int index;
    bool open;

    void Start()
    {
        BuildUI();
        panel.SetActive(false);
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
        index = 0;
        open = true;
        panel.SetActive(true);
        ShowLine();
    }

    void Update()
    {
        if (!open) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            index++;
            if (index >= data.lines.Length) Close();
            else ShowLine();
        }
    }

    void ShowLine()
    {
        var line = data.lines[index];
        nameText.text = line.speakerName;   // <- ajusta si tu campo se llama distinto
        bodyText.text = line.text;          // <- ajusta si tu campo se llama distinto
    }

    void Close()
    {
        open = false;
        panel.SetActive(false);
        GameStateManager.Instance.EndDialogue();
    }

    // ---------- Construcción de la interfaz ----------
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

        panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasGO.transform, false);
        var prt = (RectTransform)panel.transform;
        prt.anchorMin = new Vector2(0.1f, 0.04f);
        prt.anchorMax = new Vector2(0.9f, 0.28f);
        prt.offsetMin = prt.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.18f, 0.92f);

        nameText = CreateText("Nombre", 42, FontStyle.Bold, new Color(1f, 0.85f, 0.3f),
                              TextAnchor.UpperLeft, new Vector2(0.03f, 0.68f), new Vector2(0.97f, 0.96f));
        bodyText = CreateText("Texto", 36, FontStyle.Normal, Color.white,
                              TextAnchor.UpperLeft, new Vector2(0.03f, 0.2f), new Vector2(0.97f, 0.68f));
        hintText = CreateText("Hint", 26, FontStyle.Italic, new Color(1, 1, 1, 0.6f),
                              TextAnchor.LowerRight, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.2f));
        hintText.text = "[Espacio] Continuar";
    }

    Text CreateText(string objName, int size, FontStyle style, Color color,
                    TextAnchor anchor, Vector2 min, Vector2 max)
    {
        var go = new GameObject(objName, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(panel.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        var t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); // Unity 6: Arial.ttf ya no existe
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }
}
