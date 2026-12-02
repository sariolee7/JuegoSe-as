using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra "[E] Hablar con ..." cuando hay algo interactuable cerca.
/// Conéctalo a los eventos onPromptShow / onPromptHide de PlayerInteractor.
/// Usa UI Text (legacy); si usas TextMeshPro cambia Text por TMPro.TMP_Text.
/// </summary>
public class InteractionPromptUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Text label;
    [SerializeField] private string keyHint = "[E] ";

    private void Awake() => Hide();

    public void Show(string prompt)
    {
        if (label) label.text = keyHint + prompt;
        if (panel) panel.SetActive(true);
    }

    public void Hide()
    {
        if (panel) panel.SetActive(false);
    }
}
