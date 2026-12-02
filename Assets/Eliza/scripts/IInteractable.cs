using UnityEngine;

/// <summary>
/// Cualquier cosa con la que el jugador pueda interactuar (NPC, cartel, cofre, objeto).
/// </summary>
public interface IInteractable
{
    /// <summary>Texto del aviso en pantalla, p. ej. "Hablar" o "Examinar".</summary>
    string InteractionPrompt { get; }

    /// <summary>Punto de referencia para medir distancia y mostrar el aviso.</summary>
    Transform InteractionPoint { get; }

    bool CanInteract(PlayerInteractor interactor);

    void Interact(PlayerInteractor interactor);
}
