using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class ReplaceLumpsWithMountains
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
            var old = exterior.Find("07 - Cordillera verde y bosque lejano");
            if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("07 - Montanas boscosas del horizonte").transform;
            root.SetParent(exterior, false);
            var rock = Material("Roca boscosa", new Color(.075f, .13f, .085f), .74f);
            var grass = Material("Crestas cubiertas de bosque", new Color(.115f, .24f, .10f), .21f);
            var mist = Material("Niebla verde de montana", new Color(.13f, .23f, .16f), .0f);
            mist.EnableKeyword("_EMISSION");
            mist.SetColor("_EmissionColor", new Color(.015f, .032f, .02f));
            EditorUtility.SetDirty(mist);

            var ranges = new[]
            {
                new {pos=new Vector3(-155,0,390), yaw=13f, width=300f, depth=145f, height=115f},
                new {pos=new Vector3(125,0,585), yaw=-5f, width=370f, depth=165f, height=145f},
                new {pos=new Vector3(470,0,390), yaw=-34f, width=330f, depth=145f, height=122f},
                new {pos=new Vector3(520,0,-70), yaw=-82f, width=315f, depth=145f, height=105f},
                new {pos=new Vector3(285,0,-370), yaw=-3f, width=400f, depth=175f, height=142f},
                new {pos=new Vector3(-90,0,-220), yaw=39f, width=310f, depth=150f, height=112f}
            };
            for (int i=0;i<ranges.Length;i++)
            {
                var data=ranges[i];
                var mountain=MeshObject(root,"Cordillera rocosa",RidgeMesh(i,data.width,data.depth,data.height),rock);
                mountain.transform.SetPositionAndRotation(data.pos,Quaternion.Euler(0,data.yaw,0));
                var cap=MeshObject(mountain.transform,"Vegetacion de cresta",RidgeCapMesh(i,data.width,data.depth,data.height),grass);
                cap.transform.localScale=Vector3.one*1.002f;
                for(int cloud=0;cloud<3;cloud++)
                {
                    var fog=MeshObject(mountain.transform,"Banco de niebla",MistMesh(i*3+cloud),mist);
                    fog.transform.localPosition=new Vector3((cloud-1)*data.width*.16f,data.height*(.30f+cloud*.07f),data.depth*.03f);
                    fog.transform.localScale=new Vector3(data.width*.18f,data.height*.08f,data.depth*.16f);
                }
            }

            var sun=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Light>(true))
                .FirstOrDefault(l=>l.name=="Luz oblicua del exterior - capa 2");
            if(sun)
            {
                sun.color=new Color(.47f,.61f,.50f);
                sun.intensity=.48f;
                sun.shadowStrength=.86f;
                sun.transform.rotation=Quaternion.Euler(24f,-30f,0);
                EditorUtility.SetDirty(sun);
            }
            var fill=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Light>(true))
                .FirstOrDefault(l=>l.name=="Rebote del cielo - capa 2");
            if(fill){fill.color=new Color(.18f,.34f,.26f);fill.intensity=.12f;EditorUtility.SetDirty(fill);}
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.055f,.085f,.068f);
            RenderSettings.fog=true;
            RenderSettings.fogColor=new Color(.075f,.135f,.095f);
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.0036f;
            var sky=AssetDatabase.LoadAssetAtPath<Material>("Assets/ExteriorUpgrade/Materials/Cielo industrial.mat");
            sky.SetColor("_Horizon",new Color(.065f,.14f,.105f));
            sky.SetColor("_Ground",new Color(.045f,.10f,.068f));
            sky.SetColor("_CloudLight",new Color(.36f,.47f,.38f));
            sky.SetColor("_CloudShade",new Color(.12f,.22f,.16f));
            EditorUtility.SetDirty(sky);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save exterior scene.");
            return new{ranges=ranges.Length,fogDensity=.0036f,exteriorSun=sun?sun.intensity:0};
        }
        finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
    }

    static GameObject MeshObject(Transform parent,string name,Mesh mesh,Material material)
    {
        var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.renderingLayerMask=2;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;return go;
    }
    static Material Material(string name,Color color,float smoothness)
    {
        string path=Folder+"/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};AssetDatabase.CreateAsset(material,path);}
        material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",smoothness);EditorUtility.SetDirty(material);return material;
    }
    static Mesh RidgeMesh(int seed,float width,float depth,float height)=>BuildRidge(seed,width,depth,height,false);
    static Mesh RidgeCapMesh(int seed,float width,float depth,float height)=>BuildRidge(seed,width,depth,height,true);
    static Mesh BuildRidge(int seed,float width,float depth,float height,bool cap)
    {
        string path=Folder+"/"+(cap?"Cresta_":"Cordillera_")+seed+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh)return mesh;
        const int columns=20,rows=9;var random=new System.Random(513+seed);var peaks=new float[columns+1];
        for(int i=0;i<=columns;i++)peaks[i]=Mathf.Lerp(.42f,1f,(float)random.NextDouble())*(i==0||i==columns?.38f:1);
        var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
        for(int z=0;z<=rows;z++)for(int x=0;x<=columns;x++)
        {
            float u=x/(float)columns,v=z/(float)rows,side=Mathf.Pow(1-Mathf.Abs(v-.5f)*2,.72f);
            float noise=Mathf.PerlinNoise(seed*7+u*5,seed*3+v*9)*.20f-.10f;
            float y=height*peaks[x]*side+height*noise*side;
            if(cap)y=height*(peaks[x]*side*.34f+noise*.08f)+height*.16f;
            vertices.Add(new Vector3((u-.5f)*width,y,(v-.5f)*depth));normals.Add(Vector3.up);uv.Add(new Vector2(u,v));
            if(x<columns&&z<rows){int a=z*(columns+1)+x;tri.AddRange(new[]{a,a+columns+1,a+1,a+1,a+columns+1,a+columns+2});}
        }
        mesh=new Mesh{name=cap?"Vegetacion de cresta":"Cordillera rocosa"};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    static Mesh MistMesh(int seed)
    {
        string path=Folder+"/Niebla_"+seed+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh)return mesh;
        mesh=new Mesh{name="Banco de niebla"};var v=new[]{new Vector3(-1,-.25f,0),new Vector3(1,-.25f,0),new Vector3(-.75f,.35f,0),new Vector3(.75f,.35f,0),new Vector3(0,.55f,0)};mesh.vertices=v;mesh.uv=new[]{Vector2.zero,Vector2.right,new Vector2(0,.6f),new Vector2(1,.6f),new Vector2(.5f,1)};mesh.triangles=new[]{0,1,2,1,3,2,2,3,4};mesh.RecalculateNormals();AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
}
