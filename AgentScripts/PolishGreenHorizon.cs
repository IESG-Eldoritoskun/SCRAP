using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PolishGreenHorizon
{
    const string ScenePath = "Assets/Scenes/Exterior_Fabrica.unity";
    const string Folder = "Assets/ExteriorUpgrade/HorizonChaos";

    public static object Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save open scenes and stop Play Mode first.");

        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var exterior = scene.GetRootGameObjects().Single(r => r.name == "EXTERIOR - Bosque industrial").transform;
            var shrubs = exterior.GetComponentsInChildren<Transform>(true).Single(t => t.name == "06 - Matorrales y vegetacion de borde");
            foreach (var existing in exterior.Cast<Transform>()
                .Where(t => t.name == "07 - Horizonte de montanas y caos" || t.name == "07 - Cordillera verde y bosque lejano")
                .ToArray())
                UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var foliage = new[]
            {
                LeafMaterial("Follaje arbusto esmeralda", new Color(.20f, .42f, .13f)),
                LeafMaterial("Follaje arbusto olivo", new Color(.31f, .43f, .14f)),
                LeafMaterial("Follaje arbusto sombra", new Color(.115f, .29f, .12f)),
                LeafMaterial("Follaje arbusto claro", new Color(.36f, .50f, .18f))
            };
            var branchMaterial = LitMaterial("Ramas finas", new Color(.27f, .16f, .07f), .02f);
            var meshes = Enumerable.Range(0, 5).Select(BushMesh).ToArray();
            var branches = Enumerable.Range(0, 5).Select(BushBranches).ToArray();
            int index = 0;
            foreach (var shrub in shrubs.Cast<Transform>().Where(t => t.name == "Matorral"))
            {
                var filter = shrub.GetComponent<MeshFilter>();
                var renderer = shrub.GetComponent<MeshRenderer>();
                int variant = index % meshes.Length;
                filter.sharedMesh = meshes[variant];
                renderer.sharedMaterial = foliage[index % foliage.Length];
                renderer.renderingLayerMask = 2;
                Record(filter); Record(renderer);
                var limbs = shrub.Find("Ramas");
                if (!limbs)
                {
                    limbs = new GameObject("Ramas").transform;
                    limbs.SetParent(shrub, false);
                    limbs.gameObject.AddComponent<MeshFilter>();
                    limbs.gameObject.AddComponent<MeshRenderer>();
                }
                limbs.GetComponent<MeshFilter>().sharedMesh = branches[variant];
                var limbRenderer = limbs.GetComponent<MeshRenderer>();
                limbRenderer.sharedMaterial = branchMaterial;
                limbRenderer.renderingLayerMask = 2;
                Record(limbs.GetComponent<MeshFilter>()); Record(limbRenderer);
                index++;
            }

            var horizonRoot = new GameObject("07 - Cordillera verde y bosque lejano").transform;
            horizonRoot.SetParent(exterior, false);
            var hillDark = LitMaterial("Lomas verdes profundas", new Color(.055f, .16f, .075f), .20f);
            var hillMid = LitMaterial("Lomas verdes", new Color(.10f, .25f, .11f), .24f);
            var hillLight = LitMaterial("Lomas verdes iluminadas", new Color(.18f, .34f, .14f), .18f);
            var canopy = LeafMaterial("Bosque de horizonte", new Color(.12f, .30f, .12f));
            var trunk = LitMaterial("Troncos de horizonte", new Color(.10f, .07f, .035f), .03f);
            var sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var cylinder = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            var random = new System.Random(44721);
            Vector2 center = new Vector2(210, -30);
            int hills = 0, trees = 0;
            for (int ring = 0; ring < 2; ring++)
            {
                float radius = ring == 0 ? 430 : 510;
                int count = ring == 0 ? 18 : 14;
                for (int i = 0; i < count; i++)
                {
                    float angle = (i + (ring == 0 ? .2f : .5f)) / count * Mathf.PI * 2;
                    float stretch = Mathf.Lerp(.86f, 1.18f, (float)random.NextDouble());
                    var pos = new Vector3(center.x + Mathf.Cos(angle) * radius * stretch, 0,
                        center.y + Mathf.Sin(angle) * radius * stretch);
                    var hill = MeshObject(horizonRoot, "Loma verde", sphere, ring == 0 ? hillMid : hillDark);
                    hill.transform.position = pos;
                    hill.transform.localScale = new Vector3(Range(random, 105, 185), Range(random, 48, 90), Range(random, 100, 170));
                    hills++;
                    if (ring == 0 && i % 2 == 0)
                    {
                        var cap = MeshObject(hill.transform, "Cresta iluminada", sphere, hillLight);
                        cap.transform.localPosition = new Vector3(-.18f, .28f, -.14f);
                        cap.transform.localScale = new Vector3(.72f, .67f, .72f);
                    }
                    if (ring == 0)
                    for (int t = 0; t < 7; t++)
                    {
                        float a = angle + Range(random, -.20f, .20f);
                        var tree = new GameObject("Arbol lejano").transform;
                        tree.SetParent(horizonRoot, false);
                        tree.position = pos + new Vector3(Mathf.Cos(a) * Range(random, 30, 90), Range(random, 14, 29), Mathf.Sin(a) * Range(random, 30, 90));
                        float s = Range(random, 6, 13);
                        var stem = MeshObject(tree, "Tronco", cylinder, trunk);
                        stem.transform.localPosition = Vector3.up * .5f;
                        stem.transform.localScale = new Vector3(.08f, .5f, .08f);
                        for (int c = 0; c < 3; c++)
                        {
                            var crown = MeshObject(tree, "Copa", sphere, canopy);
                            crown.transform.localPosition = new Vector3((c - 1) * .08f, .65f + c * .18f, 0);
                            crown.transform.localScale = new Vector3(.52f - c * .10f, .35f, .52f - c * .10f);
                        }
                        tree.localScale = Vector3.one * s;
                        trees++;
                    }
                }
            }

            var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/ExteriorUpgrade/Materials/Cielo industrial.mat");
            sky.SetColor("_Horizon", new Color(.18f, .29f, .20f));
            sky.SetColor("_Ground", new Color(.11f, .22f, .13f));
            sky.SetColor("_CloudLight", new Color(.62f, .71f, .63f));
            sky.SetColor("_CloudShade", new Color(.28f, .39f, .31f));
            EditorUtility.SetDirty(sky);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.17f, .28f, .18f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .0021f;
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save exterior scene.");
            return new { shrubs=index, hills, trees, fogDensity=.0021f };
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    static GameObject MeshObject(Transform parent, string name, Mesh mesh, Material material)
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

    static Material LeafMaterial(string name, Color tint)
    {
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/ExteriorUpgrade/TreeDetail/Hojas del bosque.mat");
            material = new Material(source) { name=name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_Cull", 0);
        material.SetFloat("_AlphaClip", 1);
        material.SetFloat("_Cutoff", .32f);
        material.EnableKeyword("_ALPHATEST_ON");
        material.renderQueue = 2450;
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material LitMaterial(string name, Color color, float smoothness)
    {
        string path=Folder+"/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};AssetDatabase.CreateAsset(material,path);}
        material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",smoothness);EditorUtility.SetDirty(material);return material;
    }

    static Mesh BushMesh(int variant)
    {
        string path=Folder+"/Arbusto_frondoso_"+variant+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        var random=new System.Random(2201+variant);var data=new Geometry();
        for(int i=0;i<74;i++)
        {
            float angle=i*2.39996f+Range(random,-.18f,.18f);
            float h=Range(random,.18f,.98f), radius=Mathf.Lerp(.82f,.23f,h)*Range(random,.55f,1.15f);
            var end=new Vector3(Mathf.Cos(angle)*radius,h,Mathf.Sin(angle)*radius);
            var start=end*.57f+new Vector3(Range(random,-.13f,.13f),Range(random,-.24f,.09f),Range(random,-.13f,.13f));
            data.Card(start,end,Range(random,.14f,.26f),Range(random,0,180));
        }
        if(!mesh) return data.Save(path,"Arbusto frondoso "+variant);
        mesh.Clear();mesh.SetVertices(data.vertices);mesh.SetNormals(data.normals);mesh.SetUVs(0,data.uv);mesh.SetTriangles(data.triangles,0);EditorUtility.SetDirty(mesh);return mesh;
    }

    static Mesh BushBranches(int variant)
    {
        string path=Folder+"/Ramas_finass_"+variant+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        var random=new System.Random(8801+variant);var data=new Geometry();
        for(int i=0;i<22;i++){float a=i*2.39996f;data.Tube(Vector3.zero,new Vector3(Mathf.Cos(a)*Range(random,.16f,.48f),Range(random,.18f,.58f),Mathf.Sin(a)*Range(random,.16f,.48f)),.018f,.004f,5);}
        if(!mesh) return data.Save(path,"Ramas finas "+variant);
        mesh.Clear();mesh.SetVertices(data.vertices);mesh.SetNormals(data.normals);mesh.SetUVs(0,data.uv);mesh.SetTriangles(data.triangles,0);EditorUtility.SetDirty(mesh);return mesh;
    }

    static void Record(Component component){if(PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);EditorUtility.SetDirty(component);}
    static float Range(System.Random r,float a,float b)=>Mathf.Lerp(a,b,(float)r.NextDouble());

    sealed class Geometry
    {
        public readonly List<Vector3> vertices=new List<Vector3>();public readonly List<Vector3> normals=new List<Vector3>();public readonly List<Vector2> uv=new List<Vector2>();public readonly List<int> triangles=new List<int>();
        public void Card(Vector3 a,Vector3 b,float width,float roll){var axis=(b-a).normalized;var side=Quaternion.AngleAxis(roll,axis)*Vector3.Cross(Vector3.up,axis).normalized;int i=vertices.Count;vertices.AddRange(new[]{a-side*width,a+side*width,b-side*width*.63f,b+side*width*.63f});normals.AddRange(Enumerable.Repeat((Vector3.up+axis*.15f).normalized,4));uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one});triangles.AddRange(new[]{i,i+1,i+2,i+1,i+3,i+2});}
        public void Tube(Vector3 a,Vector3 b,float r0,float r1,int sides){var axis=(b-a).normalized;var x=Vector3.Cross(axis,Vector3.forward).normalized;var z=Vector3.Cross(x,axis);int n=vertices.Count;for(int i=0;i<=sides;i++){float u=i/(float)sides,angle=u*Mathf.PI*2;var normal=x*Mathf.Cos(angle)+z*Mathf.Sin(angle);vertices.Add(a+normal*r0);vertices.Add(b+normal*r1);normals.Add(normal);normals.Add(normal);uv.Add(new Vector2(u,0));uv.Add(new Vector2(u,1));if(i<sides)triangles.AddRange(new[]{n+i*2,n+i*2+1,n+i*2+2,n+i*2+1,n+i*2+3,n+i*2+2});}}
        public Mesh Save(string path,string name){var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh{name=name};AssetDatabase.CreateAsset(mesh,path);}mesh.Clear();mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);EditorUtility.SetDirty(mesh);return mesh;}
    }
}
