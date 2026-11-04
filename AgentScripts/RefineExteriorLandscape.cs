using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class RefineExteriorLandscape
{
    const string Exterior = "Assets/Scenes/Exterior_Fabrica.unity";
    const string Workshop = "Assets/Scenes/Zone01_Taller.unity";
    const string Folder = "Assets/ExteriorUpgrade";
    const string ShrubGroup = "06 - Matorrales y vegetacion de borde";

    public static object Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save open scenes and stop Play Mode first.");

        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(Exterior);
            var roots = scene.GetRootGameObjects();
            var objects = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var forest = objects.Single(t => t.name == "03 - Bosques");
            var terrain = objects.Select(t => t.GetComponent<Terrain>()).Single(t => t);
            var design = roots.Single(r => r.name == "DISENO - Colonia industrial abandonada");
            var roads = objects.Where(t => t.name == "Camino de concreto").Select(t => (
                a: Flat(t.TransformPoint(new Vector3(0, 0, -.5f))),
                b: Flat(t.TransformPoint(new Vector3(0, 0, .5f))))).ToArray();
            var obstacles = roots.SelectMany(r => r.GetComponentsInChildren<Collider>())
                .Where(c => c.enabled && !c.isTrigger && !(c is TerrainCollider) &&
                    !c.transform.IsChildOf(forest) && c.name != "Camino de concreto")
                .Select(c => c.bounds).ToList();
            var lots = design.transform.Cast<Transform>()
                .Where(t => t.name.Length > 4 && t.name[2] == ' ' && char.IsDigit(t.name[0]))
                .Select(t => t.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger)
                    .Select(c => c.bounds).ToArray())
                .Where(bounds => bounds.Length > 0)
                .Select(bounds => bounds.Aggregate((a, b) => { a.Encapsulate(b); return a; })).ToList();
            lots.Add(new Bounds(new Vector3(13.4f, 0, 0), new Vector3(36, 30, 32)));
            lots.Add(new Bounds(new Vector3(200, 0, 90), new Vector3(33, 30, 37)));
            lots.Add(new Bounds(new Vector3(190, 0, -150), new Vector3(33, 30, 43)));
            lots.Add(new Bounds(new Vector3(420, 0, 1.4125f), new Vector3(33, 30, 33)));
            foreach (var station in objects.Where(t => t.name == "04 - Estaciones y senales").SelectMany(t => t.Cast<Transform>()))
                obstacles.Add(new Bounds(station.position, new Vector3(7, 8, 7)));

            var random = new System.Random(59360);
            float Range(float lo, float hi) => Mathf.Lerp(lo, hi, (float)random.NextDouble());
            float RoadDistance(Vector2 p) => roads.Min(r => SegmentDistance(p, r.a, r.b));
            var origin = terrain.GetPosition();
            var size = terrain.terrainData.size;
            Vector2 Candidate() => new Vector2(origin.x + Range(6, size.x - 6), origin.z + Range(6, size.z - 6));
            Vector3 Ground(Vector2 p)
            {
                var point = new Vector3(p.x, 0, p.y);
                point.y = terrain.SampleHeight(point) + origin.y;
                return point;
            }

            var trees = forest.Cast<Transform>().Where(t => t.gameObject.activeSelf).ToArray();
            var treePositions = new List<Vector2>();
            var shrubPositions = new List<Vector2>();
            var shrubScales = new List<float>();
            for (int attempt = 0; attempt < 30000 && treePositions.Count < trees.Length; attempt++)
            {
                var p = Candidate();
                float grove = Mathf.PerlinNoise(17.1f + p.x / 40f, 6.2f + p.y / 40f);
                if (Range(0, 1) > Mathf.Lerp(.025f, .93f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.36f, .69f, grove))) ||
                    RoadDistance(p) < 7 || lots.Any(b => Overlaps(p, b, 4.8f)) ||
                    obstacles.Any(b => Overlaps(p, b, 2.7f)) ||
                    treePositions.Any(q => (q - p).sqrMagnitude < 5.4f * 5.4f))
                    continue;
                treePositions.Add(p);
            }
            for (int attempt = 0; attempt < 17000 && shrubPositions.Count < 210; attempt++)
            {
                var p = Candidate();
                float road = RoadDistance(p);
                float scale = Range(.55f, 1.22f);
                if (road < 4.6f || (road > 23f && Range(0, 1) > .17f) ||
                    lots.Any(b => Overlaps(p, b, 1.7f)) || obstacles.Any(b => Overlaps(p, b, 1.6f)) ||
                    treePositions.Any(q => (q - p).sqrMagnitude < 2.05f * 2.05f) ||
                    shrubPositions.Any(q => (q - p).sqrMagnitude < 2.7f * 2.7f))
                    continue;
                shrubPositions.Add(p);
                shrubScales.Add(scale);
            }
            if (treePositions.Count != trees.Length || shrubPositions.Count < 190)
                throw new InvalidOperationException("Not enough clear locations for vegetation.");

            var leaf = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Materials/Follaje.mat");
            const string shaderPath = Folder + "/CloudSky.shader";
            AssetDatabase.ImportAsset(shaderPath, ImportAssetOptions.ForceSynchronousImport);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
            if (!leaf || !shader || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Missing foliage material or cloud shader.");
            var foliage = new[] {
                Foliage(leaf, "Follaje musgo", new Color(.19f, .29f, .11f)),
                Foliage(leaf, "Follaje pino", new Color(.105f, .205f, .105f)),
                Foliage(leaf, "Follaje olivo", new Color(.255f, .31f, .135f)),
                Foliage(leaf, "Follaje seco", new Color(.32f, .285f, .13f))
            };
            var shrubMeshes = Enumerable.Range(0, 3).Select(ShrubMesh).ToArray();
            for (int i = 0; i < trees.Length; i++)
            {
                var tree = trees[i];
                tree.position = Ground(treePositions[i]) - Vector3.up * .10f;
                tree.rotation = Quaternion.Euler(Range(-3, 3), Range(0, 360), Range(-3, 3));
                float scale = Range(.67f, 1.36f);
                tree.localScale = new Vector3(scale * Range(.8f, 1.16f), scale * Range(.84f, 1.2f), scale * Range(.85f, 1.12f));
                Record(tree);
                var color = foliage[random.NextDouble() < .12 ? 3 : random.Next(3)];
                foreach (var crown in tree.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "Copa"))
                {
                    crown.sharedMaterial = color;
                    crown.renderingLayerMask = 2;
                    Record(crown);
                    if (i % 4 == 0)
                    {
                        var filter = crown.GetComponent<MeshFilter>();
                        filter.sharedMesh = shrubMeshes[i % shrubMeshes.Length];
                        Record(filter);
                    }
                }
            }

            var oldShrubs = objects.FirstOrDefault(t => t.name == ShrubGroup);
            if (oldShrubs) UnityEngine.Object.DestroyImmediate(oldShrubs.gameObject);
            var shrubs = new GameObject(ShrubGroup);
            shrubs.transform.SetParent(roots.Single(r => r.name == "EXTERIOR - Bosque industrial").transform, false);
            for (int i = 0; i < shrubPositions.Count; i++)
            {
                var g = new GameObject("Matorral");
                g.transform.SetParent(shrubs.transform, false);
                g.transform.SetPositionAndRotation(Ground(shrubPositions[i]) - Vector3.up * .055f, Quaternion.Euler(0, Range(0, 360), 0));
                g.transform.localScale = Vector3.one * shrubScales[i];
                g.AddComponent<MeshFilter>().sharedMesh = shrubMeshes[i % shrubMeshes.Length];
                var renderer = g.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = foliage[random.Next(foliage.Length)];
                renderer.renderingLayerMask = 2;
                renderer.lightProbeUsage = LightProbeUsage.Off;
            }

            var sun = objects.Single(t => t && t.name == "Luz oblicua del exterior - capa 2").GetComponent<Light>();
            var light = sun.GetComponent<UniversalAdditionalLightData>();
            // The factory walls can cast shadows outdoors while remaining lit by their own fixtures.
            light.customShadowLayers = true;
            light.shadowRenderingLayers = 3;
            Record(light);
            RenderSettings.sun = sun;
            var fill = objects.FirstOrDefault(t => t && t.name == "Rebote del cielo - capa 2");
            if (!fill)
            {
                fill = new GameObject("Rebote del cielo - capa 2").transform;
                fill.SetParent(design.transform, false);
                fill.rotation = Quaternion.Euler(53, 137, 0);
                var skyLight = fill.gameObject.AddComponent<Light>();
                skyLight.type = LightType.Directional;
                skyLight.intensity = .29f;
                skyLight.color = new Color(.69f, .79f, 1);
                fill.gameObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = 2;
            }
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Cielo industrial.mat");
            if (!sky)
            {
                sky = new Material(shader);
                AssetDatabase.CreateAsset(sky, Folder + "/Materials/Cielo industrial.mat");
            }
            RenderSettings.skybox = sky;
            // Keep the ambient contribution stable with the new sky material.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.212f, .227f, .259f);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            var workshop = EditorSceneManager.OpenScene(Workshop);
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Cielo industrial.mat");
            EditorSceneManager.MarkSceneDirty(workshop);
            EditorSceneManager.SaveScene(workshop);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/assets/PC_RPAsset_DC.asset");
            var settings = new SerializedObject(pipeline);
            settings.FindProperty("m_ShadowDistance").floatValue = 65;
            settings.FindProperty("m_Cascade4Split").vector3Value = new Vector3(.1f, .25f, .52f);
            settings.FindProperty("m_CascadeBorder").floatValue = .20f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return new { trees = trees.Length, shrubs = shrubPositions.Count, roads = roads.Length, shadowDistance = 65 };
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

    static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 d = b - a;
        return Vector2.Distance(p, a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude));
    }

    static bool Overlaps(Vector2 p, Bounds b, float margin) =>
        p.x >= b.min.x - margin && p.x <= b.max.x + margin &&
        p.y >= b.min.z - margin && p.y <= b.max.z + margin;

    static void Record(Component c)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(c))
            PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        EditorUtility.SetDirty(c);
    }

    static Material Foliage(Material template, string name, Color tint)
    {
        string path = Folder + "/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(template) { name = name, color = tint, enableInstancing = true };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Mesh ShrubMesh(int variant)
    {
        string path = Folder + "/Meshes/Matorral_" + variant + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        var random = new System.Random(6827 + variant);
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var indices = new List<int>();
        const int rings = 6, sides = 10;
        for (int i = 0; i < 5; i++)
        {
            float angle = i * Mathf.PI * .5f + variant * .65f;
            float radius = i == 0 ? 0 : .5f + (float)random.NextDouble() * .15f;
            float height = i == 0 ? .69f : .33f + (float)random.NextDouble() * .17f;
            var extent = new Vector3(.51f, height, .46f);
            var center = new Vector3(Mathf.Cos(angle) * radius, height * .86f, Mathf.Sin(angle) * radius);
            int start = vertices.Count;
            for (int ring = 0; ring <= rings; ring++)
            for (int side = 0; side < sides; side++)
            {
                float latitude = Mathf.PI * ring / rings;
                float longitude = 2 * Mathf.PI * side / sides;
                var n = new Vector3(Mathf.Sin(latitude) * Mathf.Cos(longitude), Mathf.Cos(latitude),
                    Mathf.Sin(latitude) * Mathf.Sin(longitude));
                float roughness = 1 + .15f * Mathf.Sin(longitude * 3 + i) * Mathf.Sin(latitude * 2);
                vertices.Add(center + Vector3.Scale(n, extent) * roughness);
                normals.Add(new Vector3(n.x / extent.x, n.y / extent.y, n.z / extent.z).normalized);
                if (ring == rings) continue;
                int a = start + ring * sides + side;
                int b = start + ring * sides + (side + 1) % sides;
                if (ring != 0) indices.AddRange(new[] { a, b, a + sides });
                if (ring != rings - 1) indices.AddRange(new[] { b, b + sides, a + sides });
            }
        }
        bool exists = mesh;
        if (!exists) mesh = new Mesh { name = "Matorral " + variant };
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(indices, 0);
        if (exists) EditorUtility.SetDirty(mesh);
        else AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}
