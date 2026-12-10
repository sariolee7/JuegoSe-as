using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Objeto genérico interactuable (cartel, puerta, cofre...). Al pulsar E dentro de su zona
/// lanza onInteract; cada nivel conecta ese evento a su acción desde el Inspector.
/// </summary>
public class InteractableObject : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Examinar";
    [Tooltip("Radio de la zona (en metros) donde aparece 'Presiona E'.")]
    [SerializeField] private float zoneRadius = 2f;
    [SerializeField] private Transform interactionPoint;
    [Tooltip("Si se activa, solo se puede usar una vez.")]
    [SerializeField] private bool singleUse;
    [Tooltip("Opcional: mensaje que se escribe en la consola al interactuar (para pruebas).")]
    [SerializeField, TextArea] private string debugMessage;

    [Header("Evento al pulsar E (conéctalo a la acción del nivel)")]
    public UnityEvent onInteract;

    private bool used;

    public string InteractionPrompt => prompt;
    public Transform InteractionPoint => interactionPoint != null ? interactionPoint : transform;

    private void OnEnable() => InteractableRegistry.All.Add(this);
    private void OnDisable() => InteractableRegistry.All.Remove(this);

    public bool CanInteract(PlayerInteractor interactor)
    {
        if (singleUse && used) return false;
        if (SceneLoader.IsBusy) return false;
        if (GameStateManager.Instance != null && GameStateManager.Instance.State != GameState.Exploration) return false;
        return InteractableRegistry.InZone(InteractionPoint, interactor.transform.position, zoneRadius);
    }

    public void Interact(PlayerInteractor interactor)
    {
        used = true;
        if (!string.IsNullOrEmpty(debugMessage)) Debug.Log(debugMessage, this);
        onInteract?.Invoke();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(InteractionPoint.position, zoneRadius);
    }
}