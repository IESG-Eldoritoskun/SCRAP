using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class CreateExteriorFlyover
{
    public static object Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save open scenes and stop Play Mode first.");

        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Exterior_Fabrica.unity");
            var exterior = scene.GetRootGameObjects().Single(r => r.name == "EXTERIOR - Bosque industrial").transform;
            var old = exterior.Find("PRUEBA - Recorrido aereo");
            if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("PRUEBA - Recorrido aereo").transform;
            root.SetParent(exterior, false);
            var points = new[]
            {
                Waypoint(root, "01 - Casas y montanas", new Vector3(74, 17, -6), new Vector3(186, 30, 180)),
                Waypoint(root, "02 - Rumbo al horizonte", new Vector3(158, 38, 62), new Vector3(210, 72, 500)),
                Waypoint(root, "03 - Cordillera incendiada", new Vector3(237, 54, 137), new Vector3(300, 105, 650)),
                Waypoint(root, "04 - Patio de chatarra", new Vector3(258, 30, -77), new Vector3(250, 18, -175)),
                Waypoint(root, "05 - Nave y fuego lejano", new Vector3(357, 42, -20), new Vector3(580, 78, -40)),
                Waypoint(root, "06 - Vuelta al poblado", new Vector3(274, 27, 86), new Vector3(130, 23, 25)),
                Waypoint(root, "07 - Entrada", new Vector3(74, 15, 37), new Vector3(-150, 38, 200))
            };
            var cameraObject = new GameObject("Camara de vuelo F8");
            cameraObject.transform.SetParent(root, false);
            cameraObject.transform.SetPositionAndRotation(points[0].position, points[0].rotation);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 62;
            camera.farClipPlane = 900;
            camera.allowHDR = true;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.depth = 100;
            cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var preview = cameraObject.AddComponent<ExteriorFlyoverPreview>();
            var data = new SerializedObject(preview);
            data.FindProperty("waypoints").arraySize = points.Length;
            for (int i = 0; i < points.Length; i++)
                data.FindProperty("waypoints").GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            data.FindProperty("secondsPerSegment").floatValue = 6.5f;
            data.FindProperty("loop").boolValue = true;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save flyover.");
            return new { camera=cameraObject.name, activation="F8", waypoints=points.Length, farClip=camera.farClipPlane };
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    static Transform Waypoint(Transform parent, string name, Vector3 position, Vector3 target)
    {
        var point = new GameObject(name).transform;
        point.SetParent(parent, false);
        point.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));
        return point;
    }
}
