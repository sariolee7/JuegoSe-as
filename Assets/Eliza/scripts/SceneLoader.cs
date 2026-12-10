using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Carga de escenas con fundido a negro. Uso desde cualquier script:
///     SceneLoader.CargarEscena("Nivel2", "Spawn_Entrada");
/// El punto de aparición es el NOMBRE de un GameObject vacío en la escena destino.
/// La escena debe estar en File > Build Settings. Se crea solo la primera vez que se usa.
/// </summary>
public class SceneLoader : MonoBehaviour
{
    private static SceneLoader instance;
    private static SceneLoader Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("SceneLoader");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SceneLoader>();   // Awake construye el fundido
            }
            return instance;
        }
    }

    /// <summary>True mientras hay un cambio de escena en curso (bloquea nuevas interacciones).</summary>
    public static bool IsBusy => instance != null && instance.busy;

    [SerializeField] private float fadeTime = 0.5f;

    private CanvasGroup group;
    private bool busy;

    public static void CargarEscena(string nombre, string puntoAparicion = null)
    {
        var loader = Instance;
        if (loader.busy) return;
        if (!Application.CanStreamedLevelBeLoaded(nombre))
        {
            Debug.LogError($"SceneLoader: la escena '{nombre}' no está en Build Settings.");
            return;
        }
        loader.StartCoroutine(loader.Routine(nombre, puntoAparicion));
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        BuildFader();
    }

    private IEnumerator Routine(string scene, string spawnName)
    {
        busy = true;

        var player = FindObjectOfType<PlayerController>();
        yield return Fade(1f, player);

        var op = SceneManager.LoadSceneAsync(scene);
        while (!op.isDone) yield return null;
        yield return null;   // dos frames para que corran Awake/Start de la escena nueva
        yield return null;

        player = FindObjectOfType<PlayerController>();
        if (player)
        {
            PlaceAtSpawn(player, spawnName);
            player.CanMove = false;   // quieto hasta que termine el fundido de entrada
        }

        yield return Fade(0f, player);

        if (player) player.CanMove = true;
        busy = false;
    }

    private IEnumerator Fade(float target, PlayerController player)
    {
        group.blocksRaycasts = true;
        float start = group.alpha;
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(start, target, t / fadeTime);
            if (player) player.CanMove = false;
            yield return null;
        }
        group.alpha = target;
        group.blocksRaycasts = target > 0.5f;
    }

    private static void PlaceAtSpawn(PlayerController player, string spawnName)
    {
        if (string.IsNullOrEmpty(spawnName)) return;

        var spawn = GameObject.Find(spawnName);
        if (spawn == null)
        {
            Debug.LogWarning($"SceneLoader: no existe un objeto llamado '{spawnName}' en la escena.");
            return;
        }

        // El CharacterController pisa la posición si no se desactiva al teletransportar
        var cc = player.GetComponent<CharacterController>();
        if (cc) cc.enabled = false;
        player.transform.SetPositionAndRotation(spawn.transform.position, spawn.transform.rotation);
        if (cc) cc.enabled = true;

        var cam = FindObjectOfType<ThirdPersonCamera>();
        if (cam) cam.SnapToTarget(spawn.transform.eulerAngles.y);
    }

    private void BuildFader()
    {
        var canvasGO = new GameObject("FadeCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        canvasGO.AddComponent<GraphicRaycaster>();
        group = canvasGO.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        var black = new GameObject("Negro", typeof(RectTransform), typeof(Image));
        black.transform.SetParent(canvasGO.transform, false);
        var rt = (RectTransform)black.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        black.GetComponent<Image>().color = Color.black;
    }
}