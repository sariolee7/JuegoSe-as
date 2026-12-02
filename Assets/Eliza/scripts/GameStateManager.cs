using System;
using UnityEngine;

public enum GameState
{
    Exploration,
    Dialogue
}

/// <summary>
/// Controla el cambio entre la exploración 3D y el diálogo 2D.
/// Congela al jugador y la cámara mientras se conversa y avisa a la UI de diálogo.
/// Pon uno solo en la escena (p. ej. en un objeto vacío "GameManager").
/// </summary>
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerInteractor interactor;
    [SerializeField] private ThirdPersonCamera thirdPersonCamera;

    public GameState State { get; private set; } = GameState.Exploration;

    private int dialogueEndFrame = -1;

    /// <summary>True durante el frame en que se cerró el diálogo (para no saltar/interactuar con esa misma tecla).</summary>
    public bool DialogueEndedThisFrame => Time.frameCount == dialogueEndFrame;

    /// <summary>La interfaz 2D de diálogo se suscribe aquí para abrirse.</summary>
    public event Action<NPCInteractable> DialogueStarted;
    /// <summary>Se lanza al volver a la exploración.</summary>
    public event Action DialogueEnded;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (player == null) player = FindObjectOfType<PlayerController>();
        if (interactor == null) interactor = FindObjectOfType<PlayerInteractor>();
        if (thirdPersonCamera == null) thirdPersonCamera = FindObjectOfType<ThirdPersonCamera>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void StartDialogue(NPCInteractable npc)
    {
        if (State == GameState.Dialogue) return;
        State = GameState.Dialogue;
        SetExplorationActive(false);
        DialogueStarted?.Invoke(npc);
    }

    /// <summary>Llamar desde la UI de diálogo cuando termine la conversación.</summary>
    public void EndDialogue()
    {
        if (State != GameState.Dialogue) return;
        State = GameState.Exploration;
        dialogueEndFrame = Time.frameCount;
        SetExplorationActive(true);
        DialogueEnded?.Invoke();
    }

    private void SetExplorationActive(bool active)
    {
        if (player) player.CanMove = active;
        if (interactor) interactor.InteractionEnabled = active;
        if (thirdPersonCamera) thirdPersonCamera.InputEnabled = active; // también libera el cursor
    }
}
