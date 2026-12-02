using UnityEngine;

/// <summary>
/// NPC con el que se puede conversar. Al interactuar, pide a GameStateManager
/// que cambie al modo diálogo 2D. Necesita un Collider (puede ser trigger).
/// </summary>
public class NPCInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string npcName = "NPC";
    [SerializeField] private string prompt = "Hablar";
    [SerializeField] private DialogueData dialogue;
    [Tooltip("Si se activa, el NPC gira para mirar al jugador al hablar.")]
    [SerializeField] private bool facePlayer = true;
    [SerializeField] private Transform interactionPoint;

    public string NpcName => npcName;
    public DialogueData Dialogue => dialogue;
    public string InteractionPrompt => $"{prompt} con {npcName}";
    public Transform InteractionPoint => interactionPoint != null ? interactionPoint : transform;

    public bool CanInteract(PlayerInteractor interactor)
    {
        return dialogue != null && GameStateManager.Instance != null
               && GameStateManager.Instance.State == GameState.Exploration;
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
}
