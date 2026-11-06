using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class EnrichShrubsAndHorizon
{
    const string ScenePath = "Assets/Scenes/Exterior_Fabrica.unity";
    const string Folder = "Assets/ExteriorUpgrade/HorizonChaos";
    const string ShrubGroup = "06 - Matorrales y vegetacion de borde";
    const string HorizonGroup = "07 - Horizonte de montanas y caos";

    public static object Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save the open scenes and stop Play Mode first.");

        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var roots = scene.GetRootGameObjects();
            var exterior = roots.Single(r => r.name == "EXTERIOR - Bosque industrial").transform;
            var terrain = roots.SelectMany(r => r.GetComponentsInChildren<Terrain>(true)).Single();
            var shrubs = exterior.GetComponentsInChildren<Transform>(true).Single(t => t.name == ShrubGroup);
            EnsureFolder();
            var bushMaterials = new[] { PlantMaterial("Matorral verde", new Color(.17f, .30f, .105f)),
                PlantMaterial("Matorral olivo", new Color(.28f, .32f, .105f)),
                PlantMaterial("Matorral seco", new Color(.34f, .27f, .095f)) };
            var bark = SolidMaterial("Ramas de matorral", new Color(.13f, .085f, .045f), .03f);
            var bushMeshes = Enumerable.Range(0, 4).Select(DetailedBushMesh).ToArray();
            var bushCount = 0;
            foreach (var shrub in shrubs.Cast<Transform>().Where(t => t.name == "Matorral"))
            {
                var renderer = shrub.GetComponent<MeshRenderer>();
                var filter = shrub.GetComponent<MeshFilter>();
                int variant = bushCount % bushMeshes.Length;
                filter.sharedMesh = bushMeshes[variant];
                renderer.sharedMaterial = bushMaterials[bushCount % bushMaterials.Length];
                renderer.renderingLayerMask = 2;
                Record(filter);
                Record(renderer);

                var branches = shrub.Find("Ramas");
                if (!branches)
                {
                    branches = new GameObject("Ramas").transform;
                    branches.SetParent(shrub, false);
                    var branchFilter = branches.gameObject.AddComponent<MeshFilter>();
                    var branchRenderer = branches.gameObject.AddComponent<MeshRenderer>();
                    branchFilter.sharedMesh = BushBranches(variant);
                    branchRenderer.sharedMaterial = bark;
                    branchRenderer.renderingLayerMask = 2;
                }
                bushCount++;
            }

            var oldHorizon = exterior.Find(HorizonGroup);
            if (oldHorizon) UnityEngine.Object.DestroyImmediate(oldHorizon.gameObject);
            var horizon = new GameObject(HorizonGroup).transform;
            horizon.SetParent(exterior, false);
            var mountain = SolidMaterial("Montanas de ceniza", new Color(.094f, .078f, .072f), .68f);
            var ridge = SolidMaterial("Roca iluminada", new Color(.19f, .095f, .055f), .62f);
            var smoke = SolidMaterial("Humo del horizonte", new Color(.31f, .27f, .25f), .06f);
            smoke.EnableKeyword("_EMISSION");
            smoke.SetColor("_EmissionColor", new Color(.018f, .011f, .008f));
            EditorUtility.SetDirty(smoke);
            var ember = SolidMaterial("Fuego distante", new Color(1f, .115f, .005f), .1f);
            ember.EnableKeyword("_EMISSION");
            ember.SetColor("_EmissionColor", new Color(5.2f, .18f, .01f));
            EditorUtility.SetDirty(ember);

            var random = new System.Random(61125);
            var positions = new[] {
                new Vector3(-290, 0, 212), new Vector3(-205, 0, 520), new Vector3(35, 0, 610),
                new Vector3(205, 0, 650), new Vector3(435, 0, 580), new Vector3(665, 0, 240),
                new Vector3(650, 0, -30), new Vector3(500, 0, -330), new Vector3(220, 0, -405),
                new Vector3(-45, 0, -335), new Vector3(-260, 0, -120)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                float scale = Range(random, 64, 105);
                var peak = AddMesh(horizon, "Montana de ceniza", MountainMesh(i), mountain);
                peak.transform.position = positions[i];
                peak.transform.rotation = Quaternion.Euler(0, i * 31, 0);
                peak.transform.localScale = new Vector3(scale * Range(random, .9f, 1.4f), scale * Range(random, .7f, 1.22f), scale);
                if (i % 2 == 0)
                {
                    var line = AddMesh(peak.transform, "Veta de lava", LavaRidge(i), ridge);
                    line.transform.localScale = Vector3.one * 1.012f;
                }
                if (i % 3 == 1 || i == 8)
                    FireAndSmoke(peak.transform, ember, smoke, i);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + ScenePath);
            return new { shrubs = bushCount, mountains = positions.Length, fires = 5 };
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/ExteriorUpgrade", "HorizonChaos");
    }

    static GameObject AddMesh(Transform parent, string name, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderingLayerMask = 2;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return go;
    }

    static void FireAndSmoke(Transform mountain, Material fire, Material smoke, int id)
    {
        var flame = AddMesh(mountain, "Incendio lejano", FlameMesh(id), fire);
        flame.transform.localPosition = new Vector3(0, .8f, 0);
        flame.transform.localScale = Vector3.one * .016f;
        for (int i = 0; i < 3; i++)
        {
            var cloud = AddMesh(mountain, "Columna de humo", SmokeMesh(id * 4 + i), smoke);
            cloud.transform.localPosition = new Vector3((i - 1) * .13f, 1.12f + i * .39f, .03f);
            cloud.transform.localScale = Vector3.one * (.0048f + i * .0021f);
        }
    }

    static Mesh DetailedBushMesh(int variant)
    {
        string path = Folder + "/Matorral_hojas_" + variant + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh) return mesh;
        var random = new System.Random(8371 + variant);
        var data = new Geometry();
        for (int i = 0; i < 34; i++)
        {
            float angle = i * 2.39996f + Range(random, -.2f, .2f);
            float height = Range(random, .12f, .94f);
            float radius = Mathf.Lerp(.82f, .24f, height) * Range(random, .48f, 1.08f);
            var basePoint = new Vector3(Mathf.Cos(angle) * radius * .32f, height * .55f, Mathf.Sin(angle) * radius * .32f);
            var end = new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
            data.Card(basePoint, end, Range(random, .28f, .47f), Range(random, 0, 180));
            data.Card(basePoint, end, Range(random, .24f, .42f), Range(random, 70, 160));
        }
        return data.Save(path, "Matorral con hojas " + variant);
    }

    static Mesh BushBranches(int variant)
    {
        string path = Folder + "/Ramas_matorral_" + variant + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh) return mesh;
        var random = new System.Random(2771 + variant);
        var data = new Geometry();
        for (int i = 0; i < 15; i++)
        {
            float angle = i * 2.39996f;
            var start = new Vector3(0, .05f, 0);
            var end = new Vector3(Mathf.Cos(angle) * Range(random, .45f, .85f), Range(random, .28f, .79f), Mathf.Sin(angle) * Range(random, .45f, .85f));
            data.Tube(start, end, .037f, .008f, 5);
        }
        return data.Save(path, "Ramas matorral " + variant);
    }

    static Mesh MountainMesh(int variant)
    {
        string path = Folder + "/Montana_" + variant + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh) return mesh;
        var random = new System.Random(4102 + variant);
        var data = new Geometry();
        data.Mountain(11, 7, random, false);
        return data.Save(path, "Montana de ceniza " + variant);
    }

    static Mesh LavaRidge(int variant)
    {
        string path = Folder + "/Veta_" + variant + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh) return mesh;
        var random = new System.Random(9781 + variant);
        var data = new Geometry();
        data.Mountain(11, 7, random, true);
        return data.Save(path, "Veta volcanica " + variant);
    }

    static Mesh FlameMesh(int variant)
    {
        string path = Folder + "/Fuego_" + variant + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh) return mesh;
        var random = new System.Random(1701 + variant);
        var data = new Geometry();
        for (int i = 0; i < 8; i++)
        {
            float angle = i * .78f;
            var start = new Vector3(Mathf.Cos(angle) * .22f, 0, Mathf.Sin(angle) * .22f);
            var end = start + new Vector3(Range(random, -.14f, .14f), Range(random, .6f, 1.35f), Range(random, -.14f, .14f));
            data.Card(start, end, Range(random, .16f, .32f), i * 45);
        }
        return data.Save(path, "Llamas " + variant);
    }

    static Mesh SmokeMesh(int variant)
    {
        string path = Folder + "/Humo_" + variant + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh) return mesh;
        var random = new System.Random(6001 + variant);
        var data = new Geometry();
        data.Icosphere(new Vector3(Range(random,-.16f,.16f),0,Range(random,-.16f,.16f)), Range(random,.25f,.45f), 2);
        return data.Save(path, "Humo " + variant);
    }

    static Material PlantMaterial(string name, Color tint)
    {
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Materials/Follaje.mat")) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_Cull", 0);
        material.SetFloat("_AlphaClip", 1);
        material.SetFloat("_Cutoff", .35f);
        material.SetFloat("_Smoothness", .06f);
        material.EnableKeyword("_ALPHATEST_ON");
        material.renderQueue = 2450;
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material SolidMaterial(string name, Color color, float smoothness)
    {
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void Record(Component component)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(component)) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        EditorUtility.SetDirty(component);
    }

    static float Range(System.Random r, float min, float max) => Mathf.Lerp(min, max, (float)r.NextDouble());

    sealed class Geometry
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        public void Card(Vector3 start, Vector3 end, float width, float roll)
        {
            var axis = (end - start).normalized;
            var side = Quaternion.AngleAxis(roll, axis) * Vector3.Cross(Vector3.up, axis).normalized;
            int n = vertices.Count;
            vertices.AddRange(new[]{start-side*width,start+side*width,end-side*width*.58f,end+side*width*.58f});
            normals.AddRange(Enumerable.Repeat((Vector3.up+axis*.14f).normalized,4));
            uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one});
            triangles.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});
        }

        public void Tube(Vector3 a, Vector3 b, float r0, float r1, int sides)
        {
            var axis=(b-a).normalized;var x=Vector3.Cross(axis,Vector3.forward).normalized;var z=Vector3.Cross(x,axis);int n=vertices.Count;
            for(int i=0;i<=sides;i++){float u=i/(float)sides,angle=u*Mathf.PI*2;var normal=x*Mathf.Cos(angle)+z*Mathf.Sin(angle);
                vertices.Add(a+normal*r0);vertices.Add(b+normal*r1);normals.Add(normal);normals.Add(normal);uv.Add(new Vector2(u,0));uv.Add(new Vector2(u,1));
                if(i<sides)triangles.AddRange(new[]{n+i*2,n+i*2+1,n+i*2+2,n+i*2+1,n+i*2+3,n+i*2+2});}
        }

        public void Mountain(int radial, int rings, System.Random random, bool ridge)
        {
            for(int y=0;y<=rings;y++)for(int x=0;x<radial;x++){float v=y/(float)rings,u=x/(float)radial,angle=u*Mathf.PI*2;
                float waviness=1+Mathf.Sin(angle*3+random.Next(-1,2))*.15f;
                float radius=(1-v)*(ridge?.32f:1f)*waviness;
                var p=new Vector3(Mathf.Cos(angle)*radius,v*1.05f,Mathf.Sin(angle)*radius);
                if(ridge)p+=new Vector3(Mathf.Sin(v*13+angle)*.07f,0,Mathf.Cos(v*9-angle)*.07f);
                vertices.Add(p);normals.Add(p.normalized);uv.Add(new Vector2(u,v));
                if(y<rings){int n=y*radial+x,next=y*radial+(x+1)%radial;triangles.AddRange(new[]{n,next,n+radial,next,next+radial,n+radial});}}}

        public void Icosphere(Vector3 center,float radius,int subdivisions)
        {
            int rings=4+subdivisions*2,sides=8+subdivisions*4;
            for(int y=0;y<=rings;y++)for(int x=0;x<sides;x++){float v=y/(float)rings,u=x/(float)sides,phi=v*Mathf.PI,theta=u*Mathf.PI*2;
                var n=new Vector3(Mathf.Sin(phi)*Mathf.Cos(theta),Mathf.Cos(phi),Mathf.Sin(phi)*Mathf.Sin(theta));vertices.Add(center+n*radius);normals.Add(n);uv.Add(new Vector2(u,v));
                if(y<rings){int a=y*sides+x,b=y*sides+(x+1)%sides;triangles.AddRange(new[]{a,b,a+sides,b,b+sides,a+sides});}}}

        public Mesh Save(string path,string name)
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh{name=name};AssetDatabase.CreateAsset(mesh,path);}
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);EditorUtility.SetDirty(mesh);return mesh;
        }
    }
}
