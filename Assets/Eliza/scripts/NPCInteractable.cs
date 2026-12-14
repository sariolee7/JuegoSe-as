using UnityEngine;

/// <summary>
/// NPC con el que se puede conversar. Al interactuar, abre la pantalla de diálogo 2D con el guion
/// del CSV cuyo id_escena coincida con 'sceneId'. La zona de interacción es circular alrededor del NPC.
/// </summary>
public class NPCInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string npcName = "NPC";
    [SerializeField] private string prompt = "Hablar";
    [Tooltip("Debe coincidir con la columna id_escena del CSV (Resources/Dialogos).")]
    [SerializeField] private string sceneId;
    [Tooltip("Si se activa, el NPC gira para mirar al jugador al hablar.")]
    [SerializeField] private bool facePlayer = true;
    [SerializeField] private Transform interactionPoint;
    [Tooltip("Radio de la zona (en metros) donde aparece 'Presiona E'.")]
    [SerializeField] private float zoneRadius = 2.5f;

    public string NpcName => npcName;
    public string SceneId => sceneId;
    public string InteractionPrompt => $"{prompt} con {npcName}";
    public Transform InteractionPoint => interactionPoint != null ? interactionPoint : transform;

    private void OnEnable() => InteractableRegistry.All.Add(this);
    private void OnDisable() => InteractableRegistry.All.Remove(this);

    public bool CanInteract(PlayerInteractor interactor)
    {
        if (string.IsNullOrEmpty(sceneId) || GameStateManager.Instance == null) return false;
        if (SceneLoader.IsBusy) return false;
        if (GameStateManager.Instance.State != GameState.Exploration) return false;
        return InteractableRegistry.InZone(InteractionPoint, interactor.transform.position, zoneRadius);
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (facePlayer)
        {
            Vector3 dir = Vector3.ProjectOnPlane(interactor.transform.position - transform.position, Vector3.up);
            if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        var player = interactor.GetComponent<PlayerController>();
        if (player) player.FaceTowards(transform.position);

        GameStateManager.Instance.StartDialogue(this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(InteractionPoint.position, zoneRadius);
    }
}
