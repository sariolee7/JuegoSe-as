using System.Collections.Generic;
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

/// <summary>
/// Lista de todos los interactuables activos. Cada uno se registra en OnEnable/OnDisable,
/// así el jugador no depende de capas, colliders ni de un buffer de físicas.
/// </summary>
public static class InteractableRegistry
{
    public static readonly List<IInteractable> All = new List<IInteractable>();

    /// <summary>¿Está 'from' dentro de la zona circular (en el plano horizontal) alrededor de 'point'?</summary>
    public static bool InZone(Transform point, Vector3 from, float radius)
    {
        Vector3 d = point.position - from;
        d.y = 0f;
        return d.sqrMagnitude <= radius * radius;
    }
}