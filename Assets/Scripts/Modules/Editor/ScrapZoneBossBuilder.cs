#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

/// <summary>Authors the three arena encounters without modifying dialogue canvases or their layout.</summary>
public static class ScrapZoneBossBuilder
{
    const string Folder = "Assets/World/BossEncounters";
    const string Status = "Library/SCRAP_QA/ZoneBosses/build-status.txt";
    static readonly Dictionary<ScrapRobotVisualMotion.Kind, GameObject> templates = new Dictionary<ScrapRobotVisualMotion.Kind, GameObject>();
    static readonly string[] Scenes = { "Zone02_Ensamblaje", "Zone03_Reciclaje", "Zone04_NucleoEnergetico" };
    static readonly string[] Titles = { "Prensador A-02", "Dron de contención R-03", "Custodio del Núcleo" };
    static int step;
    static NavMeshSurface[] rebuildSurfaces;
    static AsyncOperation rebuildOperation;
    static int rebuildIndex;

    [MenuItem("SCRAP/Combate/Reconstruir navegación de custodios")]
    public static void RebuildNavigation()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Salir de Play antes de reconstruir navegación.");
        if (rebuildSurfaces != null) throw new InvalidOperationException("Ya hay una reconstrucción en curso.");
        rebuildSurfaces = Object.FindObjectsByType<ScrapZoneBossEncounter>().Select(e => e.GetComponentInChildren<NavMeshSurface>()).ToArray();
        rebuildIndex = 0; rebuildOperation = null; EditorApplication.update += RebuildTick;
    }
    static void RebuildTick()
    {
        try
        {
            if (rebuildOperation != null)
            {
                if (!rebuildOperation.isDone) return;
                EditorUtility.SetDirty(rebuildSurfaces[rebuildIndex - 1].navMeshData); rebuildOperation = null;
            }
            if (rebuildIndex >= rebuildSurfaces.Length)
            {
                AssetDatabase.SaveAssets(); EditorApplication.update -= RebuildTick; rebuildSurfaces = null; return;
            }
            var nav = rebuildSurfaces[rebuildIndex++];
            bool flying = nav.GetComponentInParent<ScrapZoneBossEncounter>().brain.lightVariant;
            var settings = nav.GetBuildSettings(); settings.agentHeight = flying ? 2 : 3.4f; settings.agentRadius = .6f;
            var method = typeof(NavMeshSurface).GetMethod("CollectSources", BindingFlags.NonPublic | BindingFlags.Instance);
            var sources = (List<NavMeshBuildSource>)method.Invoke(nav, null);
            rebuildOperation = NavMeshBuilder.UpdateNavMeshDataAsync(nav.navMeshData, settings, sources, new Bounds(nav.center, nav.size));
        }
        catch (Exception e) { EditorApplication.update -= RebuildTick; rebuildSurfaces = null; Debug.LogException(e); }
    }

    [MenuItem("SCRAP/Combate/Añadir custodios de zona")]
    public static void Queue()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Salir de Play antes de crear los encuentros.");
        templates.Clear();
        foreach (var kind in new[] { ScrapRobotVisualMotion.Kind.HeavyGuardian, ScrapRobotVisualMotion.Kind.HeavyGunner, ScrapRobotVisualMotion.Kind.Scout })
        {
            var motion = Object.FindObjectsByType<ScrapRobotVisualMotion>(FindObjectsInactive.Include).First(m => m.kind == kind && m.gameObject.scene.name == "Exterior_Fabrica" && !m.GetComponentInParent<ScrapZoneBossEncounter>());
            templates[kind] = motion.GetComponentInParent<NavMeshAgent>().gameObject;
        }
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/World", "BossEncounters");
        Directory.CreateDirectory("Library/SCRAP_QA/ZoneBosses");
        step = 0; EditorApplication.update += Tick;
    }
    static void Tick()
    {
        try
        {
            if (step < 3) { Build(step++); File.WriteAllText(Status, "Zonas " + step + "/3"); return; }
            EditorApplication.update -= Tick;
            var player = Object.FindAnyObjectByType<ScrapFirstPersonPlayer>();
            var guard = player.GetComponent<ScrapGameplayViewGuard>();
            if (!guard) guard = player.gameObject.AddComponent<ScrapGameplayViewGuard>();
            guard.gameplayCamera = player.GetComponentInChildren<Camera>();
            EditorSceneManager.MarkSceneDirty(player.gameObject.scene); EditorSceneManager.SaveScene(player.gameObject.scene);
            AssetDatabase.SaveAssets(); File.WriteAllText(Status, "COMPLETE: 3 custodios y control de vista/audio");
        }
        catch (Exception e) { EditorApplication.update -= Tick; File.WriteAllText(Status, e.ToString()); }
    }
    static Material Material(string name, Color color)
    {
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", color); AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }
    static Bounds VisualBounds(ScrapRobotVisualMotion motion)
    {
        var renderers = motion.GetComponentsInChildren<Renderer>().Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToArray();
        var bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds); return bounds;
    }
    static void Build(int index)
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(Scenes[index]);
        if (!scene.isLoaded) throw new InvalidOperationException("Abrir " + Scenes[index]);
        if (scene.GetRootGameObjects().Any(g => g.name == "SCRAP · Custodio de zona")) throw new InvalidOperationException("El custodio ya existe en " + scene.name);
        var gate = Object.FindObjectsByType<ScrapAssemblyLockdown>().First(g => g.gameObject.scene == scene);
        var root = new GameObject("SCRAP · Custodio de zona"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
        var encounter = root.AddComponent<ScrapZoneBossEncounter>(); encounter.title = Titles[index]; encounter.gate = gate; encounter.arenaBounds = gate.RoomBounds;
        gate.combatEncounter = encounter;
        var node = new GameObject("Navegación de arena · altura exacta"); node.transform.SetParent(root.transform);
        node.transform.position = new Vector3(gate.RoomBounds.center.x, 0, gate.RoomBounds.center.z);
        var nav = node.AddComponent<NavMeshSurface>(); nav.agentTypeID = 0; nav.collectObjects = CollectObjects.Volume;
        nav.center = new Vector3(0, 4, 0); nav.size = new Vector3(gate.RoomBounds.size.x + 4, 16, gate.RoomBounds.size.z + 4);
        nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders; nav.ignoreNavMeshAgent = true; nav.ignoreNavMeshObstacle = true;
        nav.overrideVoxelSize = true; nav.voxelSize = .12f; nav.overrideTileSize = true; nav.tileSize = 128; nav.buildHeightMesh = true;
        // CollectSources is internal in the installed AI Navigation 2.x package. Preserve its modifier and agent filtering.
        var method = typeof(NavMeshSurface).GetMethod("CollectSources", BindingFlags.NonPublic | BindingFlags.Instance);
        var sources = (List<NavMeshBuildSource>)method.Invoke(nav, null);
        var settings = nav.GetBuildSettings(); settings.agentHeight = index == 1 ? 2 : 3.4f; settings.agentRadius = .6f;
        var data = NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(nav.center, nav.size), node.transform.position, Quaternion.identity);
        if (!data) throw new InvalidOperationException("No se pudo construir la navegación de " + scene.name);
        data.name = "NavMesh_" + Scenes[index]; AssetDatabase.CreateAsset(data, Folder + "/" + data.name + ".asset");
        nav.navMeshData = data; nav.AddData();
        bool flying = index == 1;
        var kind = flying ? ScrapRobotVisualMotion.Kind.Scout : index == 0 ? ScrapRobotVisualMotion.Kind.HeavyGuardian : ScrapRobotVisualMotion.Kind.HeavyGunner;
        var actor = Object.Instantiate(templates[kind], root.transform); actor.name = Titles[index]; actor.transform.localScale = Vector3.one;
        var agent = actor.GetComponent<NavMeshAgent>(); agent.enabled = false;
        var wanted = index == 0 ? new Vector3(202, 0, 88) : flying ? new Vector3(208, 0, -150) : new Vector3(428, 0, 6);
        if (!NavMesh.SamplePosition(wanted, out var spawn, 4, NavMesh.AllAreas)) throw new InvalidOperationException("Sin suelo navegable para " + actor.name);
        actor.transform.SetPositionAndRotation(spawn.position, Quaternion.identity);
        var oldDrone = actor.GetComponent<ScrapDroneEnemy>(); if (oldDrone) oldDrone.enabled = false;
        var brain = actor.GetComponent<ScrapHeavyRobotEnemy>(); if (!brain) brain = actor.AddComponent<ScrapHeavyRobotEnemy>();
        brain.enabled = false; brain.group = null; brain.role = index == 0 ? ScrapHeavyRobotEnemy.Role.Guardian : ScrapHeavyRobotEnemy.Role.Gunner;
        brain.lightVariant = flying; brain.territoryRadius = 80; brain.detectionDistance = flying ? 38 : 30;
        brain.attackRange = index == 0 ? 3.1f : flying ? 30 : 24;
        brain.damage = index == 0 ? 20 : flying ? 6 : 5; brain.windup = index == 0 ? 1.5f : 1.7f;
        brain.recovery = 3.2f; brain.burstShots = index == 2 ? 6 : 3; brain.shotInterval = index == 2 ? .15f : .2f;
        brain.patrolSpeed = .7f; brain.chaseSpeed = index == 0 ? 1.4f : .85f; brain.recoveryStrafeSpeed = flying ? .85f : 0;
        var motion = actor.GetComponentInChildren<ScrapRobotVisualMotion>();
        if (flying)
        {
            motion.transform.localScale *= 1.6f;
            var bounds = VisualBounds(motion); motion.transform.position += Vector3.up * (spawn.position.y + 1.8f - bounds.min.y);
            bounds = VisualBounds(motion); var box = actor.GetComponent<BoxCollider>(); if (!box) box = actor.AddComponent<BoxCollider>();
            box.center = actor.transform.InverseTransformPoint(bounds.center); box.size = bounds.size + Vector3.one * .06f;
            var muzzle = new GameObject("Emisor de contención"); muzzle.transform.SetParent(motion.transform); muzzle.transform.position = new Vector3(bounds.center.x, bounds.center.y, bounds.max.z + .08f);
            brain.muzzle = muzzle.transform; brain.animator = null;
            brain.shotMaterial = templates[ScrapRobotVisualMotion.Kind.HeavyGunner].GetComponent<ScrapHeavyRobotEnemy>().shotMaterial;
            var line = new GameObject("Aviso de tiro").AddComponent<LineRenderer>(); line.transform.SetParent(actor.transform); line.sharedMaterial = brain.shotMaterial; line.useWorldSpace = true; brain.warning = line;
            brain.patrolPoints = new[] { spawn.position + new Vector3(0, 0, -6), spawn.position + new Vector3(0, 0, 6) };
        }
        else
        {
            float target = index == 0 ? 3.05f : 3.25f; motion.transform.localScale *= target / motion.stature; motion.stature = target;
            brain.patrolPoints = new[] { spawn.position, encounter.Constrain(spawn.position + Vector3.right * 3) };
            var capsule = actor.GetComponent<CapsuleCollider>(); capsule.height = target; capsule.center = Vector3.up * (target * .5f + .02f);
        }
        agent.height = flying ? 3.5f : 3.3f; agent.radius = .55f; agent.baseOffset = 0; agent.enabled = true;
        var vitality = actor.GetComponent<ScrapEnemyVitality>(); vitality.maximum = index == 0 ? 260 : flying ? 190 : 420;
        var id = actor.GetComponent<ScrapPersistentId>(); id.id = "arena.boss." + Scenes[index];
        encounter.boss = vitality; encounter.brain = brain; encounter.labelHeight = flying ? VisualBounds(motion).max.y - actor.transform.position.y + .6f : motion.stature + .65f;
        var label = new GameObject("Nombre y vida del custodio"); label.transform.SetParent(actor.transform, false);
        var text = new GameObject("Estado", typeof(TMPro.TextMeshPro)).GetComponent<TMPro.TextMeshPro>(); text.transform.SetParent(label.transform, false);
        text.font = ScrapUiTheme.Body; text.fontSize = 2; text.enableAutoSizing = true; text.fontSizeMin = 1.3f; text.fontSizeMax = 2;
        text.color = ScrapUiTheme.Text; text.alignment = TMPro.TextAlignmentOptions.Center; text.rectTransform.sizeDelta = new Vector2(3.5f, .6f); encounter.nameplate = text;
        foreach (bool fill in new[] { false, true })
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube); bar.name = fill ? "Integridad" : "Fondo"; bar.transform.SetParent(label.transform, false);
            bar.transform.localPosition = new Vector3(0, -.4f, fill ? 0 : .025f); bar.transform.localScale = new Vector3(fill ? 2.4f : 2.5f, fill ? .07f : .12f, .035f);
            Object.DestroyImmediate(bar.GetComponent<Collider>()); bar.GetComponent<Renderer>().sharedMaterial = Material(fill ? "Vida del custodio" : "Fondo de integridad", fill ? new Color(.95f, .38f, .1f) : new Color(.035f, .05f, .06f));
            if (fill) encounter.healthFill = bar.transform;
        }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
}
#endif
