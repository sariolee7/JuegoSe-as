using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Elige el interactuable más cercano cuyo círculo de zona contiene al jugador y lo activa con E.
/// Colócalo en el Player.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [Tooltip("Tecla alternativa para mando (JoystickButton2 = X en Xbox / Cuadrado en PlayStation).")]
    [SerializeField] private KeyCode gamepadKey = KeyCode.JoystickButton2;

    [Header("Eventos para la UI del aviso")]
    public UnityEvent<string> onPromptShow;
    public UnityEvent onPromptHide;

    private IInteractable current;
    private bool interactionEnabled = true;

    public IInteractable Current => current;

    /// <summary>Lo usa GameStateManager para desactivar interacción durante el diálogo.</summary>
    public bool InteractionEnabled
    {
        get => interactionEnabled;
        set
        {
            interactionEnabled = value;
            if (!value) SetCurrent(null);
        }
    }

    private void Update()
    {
        if (!interactionEnabled) return;

        SetCurrent(FindBest());

        // Evita reabrir el diálogo con la misma tecla que lo cerró
        if (GameStateManager.Instance != null && GameStateManager.Instance.DialogueEndedThisFrame) return;

        if (current != null && (Input.GetKeyDown(interactKey) || Input.GetKeyDown(gamepadKey)))
        {
            current.Interact(this);
            // Refresca el texto (p. ej. "Agarrar" -> "Soltar"); si se abrió un diálogo, current ya es null
            if (current != null) onPromptShow?.Invoke(current.InteractionPrompt);
        }
    }

    private IInteractable FindBest()
    {
        IInteractable best = null;
        float bestSqr = float.MaxValue;
        var all = InteractableRegistry.All;

        for (int i = 0; i < all.Count; i++)
        {
            var it = all[i];
            if (!it.CanInteract(this)) continue;   // aquí se comprueba la zona de cada objeto

            Vector3 d = it.InteractionPoint.position - transform.position;
            d.y = 0f;
            float sqr = d.sqrMagnitude;
            if (sqr < bestSqr) { bestSqr = sqr; best = it; }
        }
        return best;
    }

    private void SetCurrent(IInteractable next)
    {
        if (next == current) return;
        current = next;
        if (current != null) onPromptShow?.Invoke(current.InteractionPrompt);
        else onPromptHide?.Invoke();
    }
}