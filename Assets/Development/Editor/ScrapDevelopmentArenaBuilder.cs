using System;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class ScrapDevelopmentArenaBuilder
{
    public const string ScenePath = "Assets/Development/Dev_CombatLab.unity";
    private const string OverrideKey = "SCRAP.DevLab.PlayStartOverride";
    private const string PreviousKey = "SCRAP.DevLab.PreviousPlayStart";

    static ScrapDevelopmentArenaBuilder()
    {
        EditorSceneManager.sceneOpened += (scene, mode) => EditorApplication.delayCall += SyncPlayStartScene;
        EditorSceneManager.sceneClosed += scene => EditorApplication.delayCall += SyncPlayStartScene;
        EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.EnteredEditMode) SyncPlayStartScene(); };
        EditorApplication.delayCall += SyncPlayStartScene;
    }

    // The campaign starts at MainMenu even when another scene is open. Override only
    // while the lab is open, then restore the user's previous editor preference.
    public static void SyncPlayStartScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        bool labOpen = Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).path == ScenePath);
        if (labOpen)
        {
            if (!SessionState.GetBool(OverrideKey, false))
            {
                SessionState.SetString(PreviousKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
                SessionState.SetBool(OverrideKey, true);
            }
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        }
        else if (SessionState.GetBool(OverrideKey, false))
        {
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(PreviousKey, ""));
            SessionState.SetBool(OverrideKey, false);
        }
    }

    [MenuItem("SCRAP/Desarrollo/Abrir campo de pruebas")]
    public static void Open()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Sal de Play antes de abrir el laboratorio.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        SyncPlayStartScene();
    }

    [MenuItem("SCRAP/Desarrollo/Crear campo de pruebas")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Sal de Play antes de crear la escena.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) throw new InvalidOperationException("La escena ya existe; ábrela para conservar tus cambios.");
        var scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToArray();
        if (scenes.Any(s => s.isDirty)) throw new InvalidOperationException("Guarda las escenas abiertas antes de crear el laboratorio.");
        var source = Object.FindAnyObjectByType<ScrapFirstPersonPlayer>();
        if (!source) throw new InvalidOperationException("Abre el Taller y el Exterior para copiar el jugador y los enemigos reales.");
        var drones = Object.FindObjectsByType<ScrapDroneEnemy>();
        var heavy = Object.FindObjectsByType<ScrapHeavyRobotEnemy>();
        if (drones.Length == 0 || heavy.Length < 2) throw new InvalidOperationException("Faltan los enemigos del Exterior.");
        EditorSceneManager.SaveScene(source.gameObject.scene, ScenePath, true);
        var lab = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(lab);
        foreach (var root in lab.GetRootGameObjects())
            if (!root.GetComponent<ScrapFirstPersonPlayer>() && !root.GetComponentInChildren<ScrapBatteryHud>(true)) Object.DestroyImmediate(root);
        var player = lab.GetRootGameObjects().Select(g => g.GetComponent<ScrapFirstPersonPlayer>()).First(p => p);
        player.enabled = true;
        Object.DestroyImmediate(player.GetComponent<ScrapSaveSystem>());
        player.transform.SetPositionAndRotation(new Vector3(0, .1f, -32), Quaternion.identity);
        var controller = new GameObject("DEV · Control de pruebas").AddComponent<ScrapDevelopmentArena>();
        controller.player = player;
        var hud = lab.GetRootGameObjects().Select(g => g.GetComponentInChildren<ScrapBatteryHud>(true)).First(h => h);
        var hudFields = new SerializedObject(hud);
        controller.objective = hudFields.FindProperty("objectiveText").objectReferenceValue as TextMeshProUGUI;
        controller.location = hudFields.FindProperty("locationText").objectReferenceValue as TextMeshProUGUI;
        foreach (var map in hud.GetComponentsInChildren<ScrapMinimap>(true)) map.gameObject.SetActive(false);
        foreach (var text in hud.GetComponentsInChildren<TextMeshProUGUI>(true)) if (text.text == "OBJETIVO ACTUAL") text.text = "PRUEBAS / DEV";
        var geometry = new GameObject("DEV · Geometría y navegación").transform;
        var floor = Material("Suelo", new Color(.12f, .18f, .19f));
        var metal = Material("Metal", new Color(.24f, .30f, .31f));
        var teal = Material("Turquesa", new Color(.04f, .62f, .56f));
        var amber = Material("Ámbar", new Color(.85f, .42f, .08f));
        Box("Plataforma", geometry, new Vector3(0, -.5f, 5), new Vector3(80, 1, 90), floor);
        Box("Muro norte", geometry, new Vector3(0, 3, 50), new Vector3(80, 6, 1), metal);
        Box("Muro sur", geometry, new Vector3(0, 3, -40), new Vector3(80, 6, 1), metal);
        Box("Muro oeste", geometry, new Vector3(-40, 3, 5), new Vector3(1, 6, 90), metal);
        Box("Muro este", geometry, new Vector3(40, 3, 5), new Vector3(1, 6, 90), metal);
        // Entry bay is shielded from the combat arena by walls and distance.
        Box("Refugio inicio · izquierda", geometry, new Vector3(-7, 2, -29), new Vector3(1, 4, 13), metal);
        Box("Refugio inicio · derecha", geometry, new Vector3(7, 2, -29), new Vector3(1, 4, 13), metal);
        Label("LABORATORIO SCRAP\nSOLO DESARROLLO", new Vector3(0, 4.3f, -24), 4, teal.color);
        Label("MOVIMIENTO / SALTO", new Vector3(-24, 4, -17), 2, teal.color);
        float[] heights = { .65f, 1.2f, 1.8f, 2.4f };
        for (int i = 0; i < heights.Length; i++)
        {
            Box("Salto " + heights[i] + " m", geometry, new Vector3(-29 + i * 6, heights[i] / 2, -8), new Vector3(3.5f, heights[i], 4), teal);
            Label(heights[i] + " m", new Vector3(-29 + i * 6, heights[i] + .7f, -10.1f), .8f, Color.white);
        }
        Box("Obstáculo agacharse", geometry, new Vector3(-25, 1.65f, -24), new Vector3(12, .5f, 4), metal);
        for (int i = 0; i < 5; i++) Box("Marca impulsor " + i, geometry, new Vector3(-15, .012f, -30 + i * 2), new Vector3(4, .02f, .12f), amber);
        Label("LINTERNA / OSCURIDAD", new Vector3(25, 4, -21), 1.8f, teal.color);
        Box("Túnel pared izquierda", geometry, new Vector3(19, 2.5f, -29), new Vector3(1, 5, 18), metal);
        Box("Túnel pared derecha", geometry, new Vector3(31, 2.5f, -29), new Vector3(1, 5, 18), metal);
        Box("Túnel techo", geometry, new Vector3(25, 5, -29), new Vector3(13, .5f, 18), metal);
        Box("Túnel fondo", geometry, new Vector3(25, 2.5f, -38), new Vector3(13, 5, 1), metal);
        Label("PRUEBA DE HAZ", new Vector3(25, 2.5f, -37.4f), 1, Color.gray, 180);
        Label("TIRO / BLANCOS PASIVOS", new Vector3(-22, 4.5f, 5), 2, teal.color);
        Label("COMBATE / ENEMIGOS ACTIVOS", new Vector3(18, 5, 10), 2, amber.color);
        for (int i = 0; i < 3; i++) Box("Cobertura " + i, geometry, new Vector3(8 + i * 10, .85f, 12 + (i % 2) * 7), new Vector3(4, 1.7f, 1.2f), metal);
        var crate = Box("Caja de fuerza", geometry, new Vector3(-10, .75f, -18), new Vector3(1.5f, 1.5f, 1.5f), amber);
        crate.AddComponent<ScrapPushCrate>();
        var navTypes = drones.Select(d => d.GetComponent<NavMeshAgent>().agentTypeID).Concat(heavy.Select(h => h.GetComponent<NavMeshAgent>().agentTypeID)).Distinct();
        foreach (int type in navTypes)
        {
            var surface = geometry.gameObject.AddComponent<NavMeshSurface>(); surface.agentTypeID = type;
            surface.collectObjects = CollectObjects.Children; surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            if (!surface.navMeshData) throw new InvalidOperationException("No se pudo generar la navegación.");
            AssetDatabase.CreateAsset(surface.navMeshData, "Assets/Development/LabNavigation_" + type + ".asset");
        }
        var enemies = new System.Collections.Generic.List<ScrapEnemyVitality>();
        for (int i = 0; i < 6; i++)
        {
            var drone = Object.Instantiate(drones[i % drones.Length]); SceneManager.MoveGameObjectToScene(drone.gameObject, lab);
            drone.name = i < 3 ? "Blanco pasivo " + (i + 1) : "Dron combate " + (i - 2);
            var pos = i < 3 ? new Vector3(-26 + i * 8, .1f, 25 + i * 6) : new Vector3(6 + (i - 3) * 8, .1f, 27);
            Place(drone.gameObject, pos); drone.group = null; drone.patrolPoints = new[] { pos, pos + Vector3.right * 3 };
            drone.detectionDistance = 14; drone.loseDistance = 20; drone.leashDistance = 22;
            if (i < 3) { drone.enabled = false; drone.GetComponent<NavMeshAgent>().enabled = false; }
            var vitality = drone.GetComponent<ScrapEnemyVitality>(); if (!vitality) vitality = drone.gameObject.AddComponent<ScrapEnemyVitality>();
            vitality.maximum = i < 3 ? 200 : 60; enemies.Add(vitality);
        }
        foreach (var template in heavy)
        {
            var enemy = Object.Instantiate(template); SceneManager.MoveGameObjectToScene(enemy.gameObject, lab);
            var pos = template.role == ScrapHeavyRobotEnemy.Role.Guardian ? new Vector3(12, .1f, 40) : new Vector3(30, .1f, 40);
            Place(enemy.gameObject, pos); enemy.name = "DEV · " + template.role; enemy.patrolPoints = new[] { pos, pos + Vector3.left * 4 };
            enemy.territoryRadius = 20; enemy.detectionDistance = 14;
            var vitality = enemy.GetComponent<ScrapEnemyVitality>(); if (!vitality) vitality = enemy.gameObject.AddComponent<ScrapEnemyVitality>();
            enemies.Add(vitality);
        }
        controller.enemies = enemies.ToArray();
        controller.enemyPositions = enemies.Select(e => e.transform.position).ToArray();
        controller.enemyRotations = enemies.Select(e => e.transform.rotation).ToArray();
        var sun = new GameObject("DEV · Luz general").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.3f; sun.transform.rotation = Quaternion.Euler(48, -35, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.10f, .13f, .15f); RenderSettings.fog = false;
        EditorSceneManager.SaveScene(lab);
        foreach (var scene in scenes) EditorSceneManager.CloseScene(scene, true);
        AssetDatabase.SaveAssets();
        SyncPlayStartScene();
        Selection.activeGameObject = controller.gameObject;
    }

    private static Material Material(string name, Color color)
    {
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Lab " + name, color = color };
        AssetDatabase.CreateAsset(mat, "Assets/Development/Lab_" + name + ".mat"); return mat;
    }
    private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent);
        go.transform.position = position; go.transform.localScale = size; go.GetComponent<Renderer>().sharedMaterial = material; return go;
    }
    private static void Label(string text, Vector3 position, float size, Color color, float yaw = 0)
    {
        var label = new GameObject(text).AddComponent<TextMeshPro>(); label.text = text; label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center; label.color = color; label.transform.position = position;
        label.transform.rotation = Quaternion.Euler(0, yaw, 0); label.rectTransform.sizeDelta = new Vector2(30, 5);
    }
    private static void Place(GameObject go, Vector3 position)
    {
        go.SetActive(true); go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 180, 0));
        foreach (var id in go.GetComponentsInChildren<ScrapPersistentId>(true)) Object.DestroyImmediate(id);
        var agent = go.GetComponent<NavMeshAgent>();
        if (agent && NavMesh.SamplePosition(position, out var hit, 3, new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = NavMesh.AllAreas })) go.transform.position = hit.position;
    }
}
