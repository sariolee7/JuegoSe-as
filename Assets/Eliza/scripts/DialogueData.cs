using UnityEngine;

/// <summary>
/// Conversación reutilizable. Crear con: clic derecho en Project > Create > Juego Señas > Diálogo.
/// La interfaz 2D de diálogo leerá estos datos.
/// </summary>
[CreateAssetMenu(fileName = "NuevoDialogo", menuName = "Juego Señas/Diálogo")]
public class DialogueData : ScriptableObject
{
    [System.Serializable]
    public class Line
    {
        public string speakerName;
        [TextArea(2, 5)] public string text;
        [Tooltip("Retrato del personaje para la vista 2D.")]
        public Sprite portrait;
        [Tooltip("Animación/clip de la seña que acompaña la línea (opcional).")]
        public AnimationClip signClip;
        [Tooltip("Palabra o seña que se enseña en esta línea (opcional).")]
        public string signWord;
    }

    public Line[] lines;
}
