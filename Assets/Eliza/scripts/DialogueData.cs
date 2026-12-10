using UnityEngine;

/// <summary>
/// Conversación reutilizable. Crear con: clic derecho en Project > Create > Juego Señas > Diálogo.
/// Una línea puede tener opciones (decisiones) que saltan a otra línea o terminan la charla.
/// </summary>
[CreateAssetMenu(fileName = "NuevoDialogo", menuName = "Juego Señas/Diálogo")]
public class DialogueData : ScriptableObject
{
    [System.Serializable]
    public class Choice
    {
        [Tooltip("Texto del botón de la opción.")]
        public string text;
        [Tooltip("Índice (empieza en 0) de la línea a la que salta al elegir esta opción.")]
        public int nextLine;
        [Tooltip("Si se marca, la conversación termina al elegir esta opción.")]
        public bool endsDialogue;
        [Tooltip("ID opcional que se envía por DialoguePanelUI.ChoiceSelected (ej. 'acepta_mision').")]
        public string eventId;
    }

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

        [Header("Decisiones (opcional)")]
        [Tooltip("Si tiene opciones, el jugador debe elegir una; las demás opciones de abajo se ignoran.")]
        public Choice[] choices;

        [Header("Flujo (solo si NO hay opciones)")]
        [Tooltip("Termina la conversación después de esta línea.")]
        public bool endsDialogue;
        [Tooltip("Salta a la línea 'Jump To' en vez de pasar a la siguiente.")]
        public bool useJump;
        public int jumpTo;
    }

    public Line[] lines;
}