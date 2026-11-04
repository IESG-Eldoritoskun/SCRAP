using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DetailExteriorTrees
{
    const string ScenePath = "Assets/Scenes/Exterior_Fabrica.unity";
    const string Folder = "Assets/ExteriorUpgrade/TreeDetail";

    public static object Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save the open scenes and stop Play Mode first.");

        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var forest = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>())
                .Single(t => t.name == "03 - Bosques");
            var trees = forest.Cast<Transform>()
                .Where(t => t.gameObject.activeSelf && t.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.name == "Tronco"))
                .ToArray();
            if (trees.Length == 0)
                throw new InvalidOperationException("No compatible trees found. First forest objects: " +
                    string.Join(", ", forest.Cast<Transform>().Take(8).Select(t => t.name + ": " +
                        string.Join("/", t.GetComponentsInChildren<MeshRenderer>(true).Select(r => r.name)))));
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/ExteriorUpgrade", "TreeDetail");

            var foliage = new[] { Foliage(false), Foliage(true) };
            var bark = Bark();
            var crowns = new Mesh[6];
            var trunks = new Mesh[6];
            for (int i = 0; i < crowns.Length; i++)
                BuildTree(i, out crowns[i], out trunks[i]);

            for (int i = 0; i < trees.Length; i++)
            {
                var tree = trees[i];
                int variant = i % 4 == 0 ? 3 + (i / 4) % 3 : i % 3;
                var parts = tree.GetComponentsInChildren<MeshRenderer>(true);
                var oldCrowns = parts.Where(r => r.name == "Copa").ToArray();
                var trunk = parts.Single(r => r.name == "Tronco");
                var crown = oldCrowns[0];
                crown.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                crown.transform.localScale = Vector3.one;
                Record(crown.transform);
                SetMesh(crown, crowns[variant], foliage[variant / 3]);
                SetMesh(trunk, trunks[variant], bark);
                foreach (var extra in oldCrowns.Skip(1))
                {
                    extra.enabled = false;
                    Record(extra);
                }
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save " + ScenePath);
            return new { trees = trees.Length, pineVariants = 3, deciduousVariants = 3,
                maxCrownTriangles = crowns.Max(m => m.GetIndexCount(0) / 3) };
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    static void SetMesh(MeshRenderer renderer, Mesh mesh, Material material)
    {
        var filter = renderer.GetComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        renderer.sharedMaterial = material;
        renderer.renderingLayerMask = 2;
        Record(filter);
        Record(renderer);
    }

    static void Record(Component component)
    {
        PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        EditorUtility.SetDirty(component);
    }

    static void BuildTree(int variant, out Mesh crown, out Mesh trunk)
    {
        bool broadleaf = variant >= 3;
        var random = new System.Random(35401 + variant);
        var leaves = new Geometry();
        var wood = new Geometry();
        Vector3 Bend(float y) => new Vector3(.10f * Mathf.Sin(y * .8f + variant) * y / 5f, y,
            .14f * Mathf.Sin(y * .51f) * y / 5f);
        float top = broadleaf ? 6.6f : 7.7f;
        for (int segment = 0; segment < 7; segment++)
        {
            float a = segment / 7f, b = (segment + 1) / 7f;
            wood.Tube(Bend(a * top), Bend(b * top), .28f * (1-a) + .014f, .28f * (1-b) + .014f, 8);
        }
        int branches = broadleaf ? 21 : 36;
        for (int i = 0; i < branches; i++)
        {
            float t = (i + Range(random, .1f, .9f)) / branches;
            float angle = i * 2.39996f + Range(random, -.19f, .19f);
            var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            var side = Vector3.Cross(Vector3.up, radial);
            var start = Bend(Mathf.Lerp(2.55f, broadleaf ? 6.1f : 7.65f, t));
            float profile = broadleaf ? .65f + .52f * Mathf.Sin(t * Mathf.PI) : Mathf.Lerp(1.04f, .19f, t);
            float length = (broadleaf ? 2.0f : 2.5f) * profile * Range(random, .8f, 1.16f);
            var elbow = start + radial * length * .56f + Vector3.up * (broadleaf ? .44f : -.11f);
            var tip = start + radial * length + Vector3.up * (broadleaf ? Range(random, .45f, 1.02f) : Range(random, -.27f, .17f));
            float radius = (broadleaf ? .08f : .056f) * (1 - .7f * t);
            wood.Tube(start, elbow, radius, radius * .55f, 5);
            wood.Tube(elbow, tip, radius * .55f, .009f, 5);

            int sprays = broadleaf ? 5 : 4;
            for (int j = 0; j < sprays; j++)
            {
                float fraction = .25f + .16f * j;
                var basePoint = fraction < .56f ? Vector3.Lerp(start, elbow, fraction / .56f)
                    : Vector3.Lerp(elbow, tip, (fraction - .56f) / .44f);
                var direction = (radial * Range(random, .35f, .9f) + side * (j % 2 == 0 ? -.76f : .76f)
                    + Vector3.up * Range(random, broadleaf ? .42f : -.08f, broadleaf ? .95f : .3f)).normalized;
                float sprayLength = (broadleaf ? 1.18f : 1.13f) * Mathf.Clamp(profile, .43f, 1.05f) * Range(random, .78f, 1.18f);
                var end = basePoint + direction * sprayLength;
                float width = sprayLength * (broadleaf ? 1.18f : 1.08f);
                leaves.Card(basePoint, end, width, Range(random, -43, 43));
                leaves.Card(basePoint, end, width * .86f, Range(random, 62, 117));
            }
        }

        if (!broadleaf)
        {
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * .5f;
                leaves.Card(Bend(7.1f), Bend(8.04f) + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * .24f, .53f, i * 25);
            }
        }
        crown = leaves.Save("Copa_" + variant);
        // Keep the prefab's trunk transform and capsule collider exactly as authored.
        wood.Transform(Matrix4x4.TRS(new Vector3(0, 2.8f, 0), Quaternion.identity, new Vector3(.55f, 2.8f, .55f)).inverse);
        trunk = wood.Save("Ramas_" + variant);
    }

    static Material Foliage(bool broadleaf)
    {
        string name = broadleaf ? "Hojas del bosque" : "Aciculas de pino";
        var pixels = new Color[256 * 256];
        var random = new System.Random(broadleaf ? 731 : 862);
        var twig = new Color(.25f, .20f, .105f);
        Stroke(pixels, new Vector2(.5f, .015f), new Vector2(.5f, .96f), .008f, twig);
        for (int i = 0; i < 14; i++)
        {
            float y = .08f + i * .054f;
            float spread = (.48f - y * .34f) * Range(random, .8f, 1.03f);
            for (int side = -1; side <= 1; side += 2)
            {
                var a = new Vector2(.5f, y);
                var b = a + new Vector2(side * spread, Range(random, .10f, .17f));
                Stroke(pixels, a, b, .0036f, twig);
                int count = broadleaf ? 9 : 19;
                for (int j = 1; j <= count; j++)
                {
                    var p = Vector2.Lerp(a, b, j / (float)count);
                    float shade = Range(random, .64f, 1.14f);
                    var leaf = (broadleaf ? new Color(.36f, .49f, .19f) : new Color(.28f, .42f, .18f)) * shade;
                    leaf.a = 1;
                    if (broadleaf)
                    {
                        var end = p + new Vector2(side * Range(random, .012f, .043f), (j % 2 == 0 ? 1 : -1) * Range(random, .019f, .053f));
                        Stroke(pixels, p, end, Range(random, .011f, .023f), leaf);
                        Stroke(pixels, p, Vector2.Lerp(p, end, .8f), .0024f, leaf * new Color(1.15f, 1.13f, 1.08f, 1));
                    }
                    else
                    {
                        float needle = Range(random, .023f, .064f) * (1 - y * .5f);
                        Stroke(pixels, p, p + new Vector2(side * needle * .64f, needle), .0029f, leaf);
                        Stroke(pixels, p, p + new Vector2(side * needle, -.64f * needle), .0026f, leaf);
                    }
                }
            }
        }

        var material = GetMaterial(name, "Assets/World/Materials/Follaje.mat");
        material.SetTexture("_BaseMap", SaveTexture(name, 256, 256, pixels, true));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Cull", 0);
        material.SetFloat("_AlphaClip", 1);
        material.SetFloat("_Cutoff", .39f);
        material.SetFloat("_Smoothness", .08f);
        material.SetFloat("_SpecularHighlights", 0);
        material.EnableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        material.SetOverrideTag("RenderType", "TransparentCutout");
        material.renderQueue = 2450;
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material Bark()
    {
        const string name = "Corteza estriada";
        const int width = 256, height = 256;
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float u = (float)x / width, v = (float)y / height;
            float ridge = Mathf.Sin((u * 29f + .56f * Mathf.Sin(v * 6.28f) +
                .19f * Mathf.Sin(v * 18.85f + u * 12.57f)) * 6.283185f);
            float grain = Mathf.PerlinNoise(6 + u * 49, v * 4);
            float coarse = Mathf.PerlinNoise(u * 20, 8 + v * 2);
            float amount = Mathf.Clamp01(.34f + grain * .34f + coarse * .25f - Mathf.Pow((ridge + 1) * .5f, 7) * .38f);
            pixels[y * width + x] = Color.Lerp(new Color(.12f, .084f, .059f), new Color(.50f, .40f, .29f), amount);
        }
        var material = GetMaterial(name, "Assets/World/Materials/Tronco.mat");
        material.SetTexture("_BaseMap", SaveTexture(name, width, height, pixels, false));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", .13f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material GetMaterial(string name, string template)
    {
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(AssetDatabase.LoadAssetAtPath<Material>(template)) { name = name, enableInstancing = true };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Texture2D SaveTexture(string name, int width, int height, Color[] pixels, bool cutout)
    {
        string path = Folder + "/" + name + ".png";
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency = cutout;
        importer.mipMapsPreserveCoverage = cutout;
        importer.alphaTestReferenceValue = .39f;
        importer.wrapMode = cutout ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void Stroke(Color[] pixels, Vector2 a, Vector2 b, float width, Color color)
    {
        const int size = 256;
        float padding = width + .005f;
        int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - padding) * size));
        int x1 = Mathf.Min(size - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + padding) * size));
        int y0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - padding) * size));
        int y1 = Mathf.Min(size - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + padding) * size));
        Vector2 d = b - a;
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            var p = new Vector2((x + .5f) / size, (y + .5f) / size);
            float distance = Vector2.Distance(p, a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude));
            float alpha = Mathf.Clamp01((width - distance) * size + .5f);
            if (alpha <= 0) continue;
            int i = y * size + x;
            var old = pixels[i];
            float coverage = alpha + old.a * (1 - alpha);
            pixels[i] = Color.Lerp(old, color, alpha / coverage);
            pixels[i].a = coverage;
        }
    }

    static float Range(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

    sealed class Geometry
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> indices = new List<int>();

        public void Card(Vector3 start, Vector3 end, float width, float roll)
        {
            var axis = (end - start).normalized;
            var right = Quaternion.AngleAxis(roll, axis) * Vector3.Cross(Vector3.up, axis).normalized;
            var normal = (Vector3.up + axis * .22f).normalized;
            var span = right * width * .5f;
            int i = vertices.Count;
            vertices.AddRange(new[] { start - span, start + span, end - span, end + span });
            normals.AddRange(Enumerable.Repeat(normal, 4));
            uv.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one });
            indices.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 });
        }

        public void Tube(Vector3 start, Vector3 end, float lower, float upper, int sides)
        {
            int first = vertices.Count;
            var axis = (end - start).normalized;
            var x = Vector3.Cross(axis, Vector3.forward).normalized;
            var z = Vector3.Cross(x, axis);
            for (int i = 0; i <= sides; i++)
            {
                float u = i / (float)sides, angle = u * Mathf.PI * 2;
                var n = x * Mathf.Cos(angle) + z * Mathf.Sin(angle);
                vertices.Add(start + n * lower);
                vertices.Add(end + n * upper);
                normals.Add(n);
                normals.Add(n);
                uv.Add(new Vector2(u, start.y * .47f));
                uv.Add(new Vector2(u, start.y * .47f + Vector3.Distance(start, end) * .47f));
                if (i < sides)
                {
                    int j = first + i * 2;
                    indices.AddRange(new[] { j, j + 1, j + 2, j + 1, j + 3, j + 2 });
                }
            }
        }

        public void Transform(Matrix4x4 matrix)
        {
            var normalMatrix = matrix.inverse.transpose;
            for (int i = 0; i < vertices.Count; i++)
            {
                vertices[i] = matrix.MultiplyPoint3x4(vertices[i]);
                normals[i] = normalMatrix.MultiplyVector(normals[i]).normalized;
            }
        }

        public Mesh Save(string name)
        {
            string path = Folder + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool exists = mesh;
            if (!exists) mesh = new Mesh { name = name };
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            if (exists) EditorUtility.SetDirty(mesh);
            else AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
