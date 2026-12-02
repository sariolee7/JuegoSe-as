using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Detecta el objeto interactuable más cercano frente al jugador y lo activa con una tecla.
/// Colócalo en el Player.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private float interactRadius = 2f;
    [Tooltip("Ángulo máximo (grados) frente al jugador para considerar un objeto.")]
    [SerializeField] private float maxAngle = 75f;
    [SerializeField] private LayerMask interactableLayers = ~0;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [Tooltip("Tecla alternativa para mando (JoystickButton2 = X en Xbox / Cuadrado en PlayStation).")]
    [SerializeField] private KeyCode gamepadKey = KeyCode.JoystickButton2;

    [Header("Eventos para la UI del aviso")]
    public UnityEvent<string> onPromptShow;
    public UnityEvent onPromptHide;

    private readonly Collider[] hits = new Collider[16];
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
            current.Interact(this);
    }

    private IInteractable FindBest()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, interactRadius, hits,
                                                  interactableLayers, QueryTriggerInteraction.Collide);
        IInteractable best = null;
        float bestScore = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            var interactable = hits[i].GetComponentInParent<IInteractable>();
            if (interactable == null || !interactable.CanInteract(this)) continue;

            Vector3 toTarget = interactable.InteractionPoint.position - transform.position;
            toTarget.y = 0f;
            float angle = Vector3.Angle(transform.forward, toTarget);
            if (angle > maxAngle) continue;

            // Prioriza lo más cercano y lo que está más de frente
            float score = toTarget.magnitude + angle * 0.01f;
            if (score < bestScore)
            {
                bestScore = score;
                best = interactable;
            }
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

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
