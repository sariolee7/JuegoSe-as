using UnityEngine;

/// <summary>
/// Puente para el Inspector: UnityEvent no permite métodos con 2 parámetros,
/// así que conecta onInteract de un InteractableObject a SceneExit.Cargar.
/// </summary>
public class SceneExit : MonoBehaviour
{
    public string escena;
    [Tooltip("Nombre del GameObject vacío donde aparece el jugador en la escena destino.")]
    public string puntoAparicion;

    public void Cargar() => SceneLoader.CargarEscena(escena, puntoAparicion);
}
