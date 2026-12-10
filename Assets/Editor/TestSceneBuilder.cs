using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Poner en una carpeta llamada "Editor" (Assets/Editor).
/// Menú: Juego Señas > Crear escenas de prueba
/// Genera EscenaPruebaA (NPC con decisiones, cartel y puerta) y EscenaPruebaB, y las agrega a Build Settings.
/// </summary>
public static class TestSceneBuilder
{
    const string Folder = "Assets/EscenasPrueba";

    [MenuItem("Juego Señas/Crear escenas de prueba")]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory(Folder);
        var dialogue = CreateDialogue();

        BuildScene("EscenaPruebaA", "Spawn_Inicio", dialogue, "EscenaPruebaB", "Spawn_Retorno", true);
        BuildScene("EscenaPruebaB", "Spawn_Retorno", null, "EscenaPruebaA", "Spawn_Inicio", false);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(Folder + "/EscenaPruebaA.unity", true),
            new EditorBuildSettingsScene(Folder + "/EscenaPruebaB.unity", true),
        };

        EditorSceneManager.OpenScene(Folder + "/EscenaPruebaA.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("Escenas de prueba listas. Abre EscenaPruebaA y pulsa Play.");
    }

    static DialogueData CreateDialogue()
    {
        var d = ScriptableObject.CreateInstance<DialogueData>();
        d.lines = new[]
        {
            new DialogueData.Line
            {
                speakerName = "Guía",
                text = "¡Hola! ¿Quieres aprender tu primera seña?",
                choices = new[]
                {
                    new DialogueData.Choice { text = "Sí, enséñame", nextLine = 1, eventId = "acepta" },
                    new DialogueData.Choice { text = "Ahora no", nextLine = 2, eventId = "rechaza" },
                }
            },
            new DialogueData.Line { speakerName = "Guía", text = "¡Genial! Empecemos con un saludo.", signWord = "Hola", endsDialogue = true },
            new DialogueData.Line { speakerName = "Guía", text = "Sin problema, vuelve cuando quieras.", endsDialogue = true },
        };
        AssetDatabase.CreateAsset(d, Folder + "/DialogoGuia.asset");
        return d;
    }

    static void BuildScene(string sceneName, string ownSpawn, DialogueData dialogue,
                           string doorScene, string doorSpawn, bool full)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Luz y suelo
        var lightGO = new GameObject("Luz");
        lightGO.AddComponent<Light>().type = LightType.Directional;
        lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Suelo";
        ground.transform.localScale = new Vector3(2f, 1f, 2f);   // 20 x 20 m

        // Paredes (con collider: el jugador no las atraviesa)
        Prim(PrimitiveType.Cube, "Pared_N", new Vector3(0f, 1.5f, 10f), new Vector3(20f, 3f, 0.5f));
        Prim(PrimitiveType.Cube, "Pared_S", new Vector3(0f, 1.5f, -10f), new Vector3(20f, 3f, 0.5f));
        Prim(PrimitiveType.Cube, "Pared_E", new Vector3(10f, 1.5f, 0f), new Vector3(0.5f, 3f, 20f));
        Prim(PrimitiveType.Cube, "Pared_O", new Vector3(-10f, 1.5f, 0f), new Vector3(0.5f, 3f, 20f));

        // Punto de aparición
        var spawn = new GameObject(ownSpawn);
        spawn.transform.position = new Vector3(0f, 0f, -6f);

        // Jugador
        var player = Prim(PrimitiveType.Capsule, "Player", spawn.transform.position + Vector3.up, Vector3.one);
        player.tag = "Player";
        Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());   // lo reemplaza el CharacterController
        var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);          // marca hacia dónde mira
        nose.name = "Frente";
        nose.transform.SetParent(player.transform, false);
        nose.transform.localPosition = new Vector3(0f, 0.5f, 0.45f);
        nose.transform.localScale = Vector3.one * 0.3f;
        Object.DestroyImmediate(nose.GetComponent<BoxCollider>());
        player.AddComponent<CharacterController>();
        player.AddComponent<PlayerController>();
        player.AddComponent<PlayerInteractor>();

        // Cámara
        var cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        cam.AddComponent<Camera>();
        cam.AddComponent<AudioListener>();
        cam.AddComponent<ThirdPersonCamera>();
        cam.transform.position = player.transform.position + new Vector3(0f, 3f, -5f);

        // Sistemas
        var gm = new GameObject("GameManager");
        gm.AddComponent<GameStateManager>();
        gm.AddComponent<DialoguePanelUI>();
        gm.AddComponent<InteractionPromptUI>();

        if (full)
        {
            // 1) NPC con decisiones
            var npcGO = Prim(PrimitiveType.Capsule, "NPC_Guia", new Vector3(-4f, 1f, 2f), Vector3.one);
            var npc = npcGO.AddComponent<NPCInteractable>();
            SetString(npc, "npcName", "Guía");
            SetObject(npc, "dialogue", dialogue);

            // 2) Cartel: solo escribe en consola (ejemplo de evento sencillo)
            var signGO = Prim(PrimitiveType.Cube, "Cartel", new Vector3(0f, 1f, 3f), new Vector3(1.2f, 2f, 0.2f));
            var sign = signGO.AddComponent<InteractableObject>();
            SetString(sign, "prompt", "Leer cartel");
            SetString(sign, "debugMessage", "El cartel dice: bienvenido a la escena de prueba.");
        }

        // 3) Puerta: onInteract -> SceneExit.Cargar (fundido + cambio de escena)
        var doorGO = Prim(PrimitiveType.Cube, "Puerta", new Vector3(4f, 1.5f, 2f), new Vector3(2f, 3f, 0.3f));
        var door = doorGO.AddComponent<InteractableObject>();
        SetString(door, "prompt", "Entrar");
        var exit = doorGO.AddComponent<SceneExit>();
        exit.escena = doorScene;
        exit.puntoAparicion = doorSpawn;
        UnityEventTools.AddVoidPersistentListener(door.onInteract, exit.Cargar);

        EditorSceneManager.SaveScene(scene, Folder + "/" + sceneName + ".unity");
    }

    static GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        return go;
    }

    static void SetString(Object o, string field, string value)
    {
        var so = new SerializedObject(o);
        so.FindProperty(field).stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetObject(Object o, string field, Object value)
    {
        var so = new SerializedObject(o);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}