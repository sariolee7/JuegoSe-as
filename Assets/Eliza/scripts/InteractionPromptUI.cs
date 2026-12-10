using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Muestra "Presiona E · Hablar con ..." cuando estás dentro de la zona de algo interactuable.
/// Si no asignas Panel/Label, se construye solo y se conecta solo al PlayerInteractor.
/// Usa UI Text (legacy); si usas TextMeshPro cambia Text por TMPro.TMP_Text.
/// </summary>
public class InteractionPromptUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Text label;
    [SerializeField] private string promptPrefix = "Presiona E · ";
    [SerializeField] private bool autoConnect = true;

    // Crea el aviso solo, en cada escena, sin que tengas que agregar nada al Hierarchy.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Ensure();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure();

    private static void Ensure()
    {
        if (FindObjectOfType<InteractionPromptUI>() != null) return;
        new GameObject("InteractionPromptUI").AddComponent<InteractionPromptUI>();
    }

    private void Awake()
    {
        if (panel == null) BuildUI();
        Hide();
    }

    private void Start()
    {
        if (!autoConnect) return;
        var interactor = FindObjectOfType<PlayerInteractor>();
        if (interactor == null) return;
        interactor.onPromptShow.AddListener(Show);
        interactor.onPromptHide.AddListener(Hide);
    }

    public void Show(string prompt)
    {
        if (label) label.text = promptPrefix + prompt;
        if (panel) panel.SetActive(true);
    }

    public void Hide()
    {
        if (panel) panel.SetActive(false);
    }

    private void BuildUI()
    {
        var canvasGO = new GameObject("PromptCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        panel = new GameObject("PromptPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasGO.transform, false);
        var prt = (RectTransform)panel.transform;
        prt.anchorMin = new Vector2(0.3f, 0.18f);
        prt.anchorMax = new Vector2(0.7f, 0.26f);
        prt.offsetMin = prt.offsetMax = Vector2.zero;
        var img = panel.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.65f);
        img.raycastTarget = false;

        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(panel.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        label = go.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 36;
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
    }
}