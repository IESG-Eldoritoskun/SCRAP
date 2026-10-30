using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Run through Unity Pipeline's run_script; this file is not a runtime component.
public static class UpgradeZoneInteriors
{
    const string Folder = "Assets/EnvironmentUpgrade";
    const string GroupName = "ACABADO - Cerramientos y detalle industrial";
    static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    static readonly Dictionary<string, Texture2D> Masks = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
    static Material steel, concrete, ivory, petrol, glass, amber;

    public static object Main()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play and wait for compilation first.");
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save current scene changes before running this builder.");
        EnsureFolder(Folder); EnsureFolder(Folder + "/Materials");
        EnsureFolder(Folder + "/Masks"); EnsureFolder(Folder + "/Meshes"); EnsureFolder(Folder + "/Reflections");
        steel = Surface("GalvanizedFrames", "Assets/Textures/metal/painted_metal_chipped/painted_metal_chipped_darkGrey_base.png", new Color(.48f,.53f,.52f), "chipped");
        concrete = Surface("AgedConcretePanels", "Assets/Textures/concrete/smeared_cement_wall/smeared_cement_wall_base.png", new Color(.7f,.67f,.59f), "concrete");
        ivory = Surface("OldEnamelPanels", "Assets/Textures/metal/painted_metal_scratched/painted_metal_scratched_beige_base.png", new Color(.76f,.72f,.61f), "scratched");
        petrol = Surface("OxidizedPetrolPanels", "Assets/Textures/metal/painted_metal_chipped/painted_metal_chipped_tealGreen_base.png", new Color(.42f,.61f,.58f), "chipped");
        amber = Surface("WornSafetyYellow", "Assets/Textures/metal/painted_metal_chipped/painted_metal_chipped_yellow_base.png", new Color(.85f,.65f,.3f), "yellow");
        glass = Surface("SealedFrostedGlass", null, new Color(.24f,.37f,.38f), "scratched");
        glass.SetFloat("_Metallic", 0); glass.SetFloat("_BumpScale", .18f);
        glass.SetTexture("_MetallicGlossMap",null); glass.DisableKeyword("_METALLICSPECGLOSSMAP"); glass.SetFloat("_Smoothness",.35f);
        glass.EnableKeyword("_EMISSION"); glass.SetColor("_EmissionColor", new Color(.12f,.21f,.22f));
        EditorUtility.SetDirty(glass);
        var setup = EditorSceneManager.GetSceneManagerSetup();
        var results = new List<object>();
        try
        {
            foreach (var entry in EditorBuildSettings.scenes.Where(e => e.path.Contains("Zone0")))
            {
                var scene = EditorSceneManager.OpenScene(entry.path);
                int upgraded = 0, mapped = 0;
                // Exclude the old exterior embedded in Zone01: it is not part of this interior pass.
                var renderers = scene.GetRootGameObjects().Where(r => !r.name.StartsWith("EXTERIOR"))
                    .SelectMany(r => r.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
                foreach (var r in renderers)
                {
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i=0; i<mats.Length; i++)
                    {
                        var replacement = UpgradeMaterial(mats[i]);
                        if (replacement != mats[i]) { mats[i]=replacement; changed=true; }
                    }
                    if (changed) { r.sharedMaterials=mats; upgraded++; }
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf && mf.sharedMesh && mats.Length == 1 && IsUpgraded(mats[0]) &&
                        mf.sharedMesh.vertexCount <= 128 && mf.sharedMesh.name != "Cylinder" &&
                        mf.sharedMesh.name != "Sphere" && mf.sharedMesh.name != "Capsule" &&
                        Mathf.Max(r.bounds.size.x, r.bounds.size.y, r.bounds.size.z) > 2.5f)
                    { MapPhysicalUV(mf); mapped++; }
                }
                foreach(var old in scene.GetRootGameObjects().Where(g => g.name == GroupName).ToArray())
                    UnityEngine.Object.DestroyImmediate(old);
                var root = new GameObject(GroupName).transform;
                if(entry.path.Contains("Zone01")) Workshop(root);
                if(entry.path.Contains("Zone02")) Assembly(root);
                if(entry.path.Contains("Zone03")) Recycling(root);
                if(entry.path.Contains("Zone04")) Reactor(root);
                BakeRoomReflection(root, scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                results.Add(new { entry.path, upgradedRenderers=upgraded, physicalUVSurfaces=mapped,
                    addedObjects=root.GetComponentsInChildren<Transform>(true).Length });
            }
            AssetDatabase.SaveAssets();
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        return results;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\','/'));
        AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(path).Replace('\\','/'),System.IO.Path.GetFileName(path));
    }
    static bool IsUpgraded(Material m) => m && AssetDatabase.GetAssetPath(m).StartsWith(Folder);
    static Material UpgradeMaterial(Material source)
    {
        if (!source || IsUpgraded(source)) return source;
        string path=AssetDatabase.GetAssetPath(source);
        if (!path.StartsWith("Assets/Zone0") || source.shader.name != "Universal Render Pipeline/Lit") return source;
        string tex=AssetDatabase.GetAssetPath(source.GetTexture("_BaseMap"));
        string family = tex.Contains("painted_metal_chipped_yellow") ? "yellow" :
            tex.Contains("painted_metal_chipped") ? "chipped" :
            tex.Contains("painted_metal_scratched") ? "scratched" :
            tex.Contains("concrete") ? "concrete" : null;
        if (family == null) return source;
        string key=AssetDatabase.AssetPathToGUID(path);
        if (Materials.TryGetValue(key,out var existing)) return existing;
        string target=Folder+"/Materials/"+source.name+"_"+key.Substring(0,8)+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(target);
        if (!m) {m=new Material(source); AssetDatabase.CreateAsset(m,target);}
        Color c=source.GetColor("_BaseColor");
        c.r=Mathf.Min(.88f,c.r*1.22f); c.g=Mathf.Min(.88f,c.g*1.22f); c.b=Mathf.Min(.88f,c.b*1.22f);
        m.SetColor("_BaseColor",c);
        m.SetTextureScale("_BaseMap",Vector2.one); m.SetTextureScale("_MainTex",Vector2.one);
        ApplyPBR(m,family);
        m.enableInstancing=true; EditorUtility.SetDirty(m); Materials[key]=m; return m;
    }
    static Material Surface(string name,string texture,Color color,string family)
    {
        string path=Folder+"/Materials/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m) {m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path);}
        m.SetColor("_BaseColor",color);
        if(texture!=null) m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
        ApplyPBR(m,family); m.enableInstancing=true; EditorUtility.SetDirty(m); return m;
    }
    static void ApplyPBR(Material m,string family)
    {
        string stem=family=="concrete" ? "Assets/Textures/concrete/smeared_cement_wall/smeared_cement_wall" :
            family=="scratched" ? "Assets/Textures/metal/painted_metal_scratched/painted_metal_scratched" :
            family=="yellow" ? "Assets/Textures/metal/painted_metal_chipped/painted_metal_chipped_yellow" :
            "Assets/Textures/metal/painted_metal_chipped/painted_metal_chipped";
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(stem+"_normal.png");
        if(normal) {m.SetTexture("_BumpMap",normal); m.SetFloat("_BumpScale",family=="concrete"?.7f:.65f); m.EnableKeyword("_NORMALMAP");}
        m.SetTexture("_MetallicGlossMap",Mask(family,stem));
        m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness",1f);
        m.SetFloat("_SmoothnessTextureChannel",0); m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
    }
    static Texture2D ReadTexture(string path)
    {
        var src=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!src) return null;
        var rt=RenderTexture.GetTemporary(512,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        var old=RenderTexture.active; Graphics.Blit(src,rt); RenderTexture.active=rt;
        var t=new Texture2D(512,512,TextureFormat.RGBA32,false,true);
        t.ReadPixels(new Rect(0,0,512,512),0,0); t.Apply(); RenderTexture.active=old; RenderTexture.ReleaseTemporary(rt); return t;
    }
    static Texture2D Mask(string family,string stem)
    {
        if(Masks.TryGetValue(family,out var found)) return found;
        string path=Folder+"/Masks/"+family+"_MetallicSmoothness.png";
        var result=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        // Rebuild the packed data when this authoring pass is explicitly rerun.
        {
            var rough=ReadTexture(stem+"_rough.png"); var metal=family=="concrete"?null:ReadTexture(stem+"_metal.png");
            var rr=rough?rough.GetPixels32():null; var mm=metal?metal.GetPixels32():null;
            var pixels=new Color32[512*512];
            for(int i=0;i<pixels.Length;i++)
            {
                float r=rr==null?.72f:rr[i].r/255f;
                // This source pack marks the intact paint white. Keep paint dielectric;
                // reserve stronger metal response for exposed chips instead of blackening the whole panel.
                float metallic=family=="concrete"?0:mm==null?.18f:.08f+.52f*(1-mm[i].r/255f);
                float smooth=family=="concrete"?Mathf.Lerp(.12f,.32f,1-r):Mathf.Lerp(.22f,.58f,1-r);
                pixels[i]=new Color32((byte)(metallic*255),0,0,(byte)(smooth*255));
            }
            var packed=new Texture2D(512,512,TextureFormat.RGBA32,false,true); packed.SetPixels32(pixels); packed.Apply();
            System.IO.File.WriteAllBytes(path,packed.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(packed); if(rough)UnityEngine.Object.DestroyImmediate(rough); if(metal)UnityEngine.Object.DestroyImmediate(metal);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path); importer.sRGBTexture=false;
            importer.wrapMode=TextureWrapMode.Repeat; importer.alphaSource=TextureImporterAlphaSource.FromInput;
            importer.textureCompression=TextureImporterCompression.CompressedHQ; importer.SaveAndReimport();
            result=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        Masks[family]=result; return result;
    }
    static void MapPhysicalUV(MeshFilter filter)
    {
        if(AssetDatabase.GetAssetPath(filter.sharedMesh).StartsWith(Folder)) return;
        var src=filter.sharedMesh; var scale=filter.transform.lossyScale;
        string signature=AssetDatabase.GetAssetPath(src)+":"+src.name+":"+scale.ToString("F3");
        string key=Hash128.Compute(signature).ToString();
        if(!Meshes.TryGetValue(key,out var mesh))
        {
            string path=Folder+"/Meshes/UV_"+key+".asset";
            mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh)
            {
                mesh=UnityEngine.Object.Instantiate(src); mesh.name="PhysicalUV_"+src.name;
                var v=mesh.vertices; var n=mesh.normals; var uv=new Vector2[v.Length];
                for(int i=0;i<v.Length;i++)
                {
                    Vector3 p=Vector3.Scale(v[i],scale); Vector3 normal=n[i];
                    if(Mathf.Abs(normal.y)>.7f) uv[i]=new Vector2(p.x,p.z)*.5f;
                    else if(Mathf.Abs(normal.x)>.7f) uv[i]=new Vector2(p.z,p.y)*.5f;
                    else uv[i]=new Vector2(p.x,p.y)*.5f;
                }
                mesh.uv=uv; mesh.RecalculateTangents(); AssetDatabase.CreateAsset(mesh,path);
            }
            Meshes[key]=mesh;
        }
        filter.sharedMesh=mesh;
    }
    static Transform Group(Transform parent,string name)
    {var t=new GameObject(name).transform; t.SetParent(parent,false); return t;}
    static GameObject Box(Transform parent,string name,Vector3 pos,Vector3 size,Material material,bool solid=false,float yaw=0)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
        go.transform.SetParent(parent,false); go.transform.localPosition=pos; go.transform.localScale=size;
        go.transform.localRotation=Quaternion.Euler(0,yaw,0); go.GetComponent<Renderer>().sharedMaterial=material;
        if(!solid) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        MapPhysicalUV(go.GetComponent<MeshFilter>());
        go.isStatic=true; return go;
    }
    static void Lamp(Transform parent,Vector3 p,Color color,float intensity=2,float range=7)
    {
        Box(parent,"Luminaria de servicio",p,new Vector3(1,.12f,.22f),ivory);
        var go=new GameObject("Luz rasante de servicio"); go.transform.SetParent(parent,false); go.transform.localPosition=p+Vector3.down*.25f;
        var l=go.AddComponent<Light>(); l.type=LightType.Point; l.color=color; l.intensity=intensity; l.range=range; l.shadows=LightShadows.None;
    }
    static void Window(Transform parent,Vector3 pos,float width,float height,float yaw=0)
    {
        var t=Group(parent,"Ventana industrial sellada - vidrio opaco"); t.localPosition=pos; t.localRotation=Quaternion.Euler(0,yaw,0);
        Box(t,"Receso y marco",Vector3.zero,new Vector3(width+.22f,height+.22f,.16f),steel);
        Box(t,"Vidrio esmerilado cerrado",new Vector3(0,0,-.095f),new Vector3(width,height,.045f),glass);
        for(int i=1;i<4;i++) Box(t,"Montante",new Vector3(-width/2+width*i/4,0,-.14f),new Vector3(.045f,height,.05f),steel);
        Box(t,"Travesano",new Vector3(0,0,-.14f),new Vector3(width,.045f,.05f),steel);
        Box(t,"Vierteaguas",new Vector3(0,-height/2-.1f,-.1f),new Vector3(width+.3f,.09f,.3f),ivory);
    }
    static void ServicePanel(Transform parent,Vector3 pos,float yaw=0,Material panel=null)
    {
        var t=Group(parent,"Panel atornillado de mantenimiento"); t.localPosition=pos; t.localRotation=Quaternion.Euler(0,yaw,0);
        Box(t,"Junta de sombra",Vector3.zero,new Vector3(1.65f,2.1f,.08f),steel);
        Box(t,"Chapa con pintura gastada",new Vector3(0,0,-.06f),new Vector3(1.5f,1.95f,.07f),panel?panel:petrol);
        for(int x=-1;x<=1;x+=2) for(int y=-1;y<=1;y+=2)
            Box(t,"Cabeza de tornillo",new Vector3(x*.65f,y*.85f,-.112f),new Vector3(.065f,.065f,.035f),steel);
        for(int i=0;i<5;i++) Box(t,"Lama de ventilacion",new Vector3(0,.3f+i*.11f,-.12f),new Vector3(.85f,.035f,.07f),steel);
        Box(t,"Tirador",new Vector3(.47f,-.18f,-.16f),new Vector3(.055f,.3f,.09f),ivory);
    }
    static void Workshop(Transform root)
    {
        root.position=new Vector3(18.4f,0,0);
        var shell=Group(root,"01 - Envolvente continua");
        Box(shell,"Cubierta sellada taller",new Vector3(0,7.64f,0),new Vector3(16.8f,.32f,22.8f),steel,true);
        Box(shell,"Cubierta sellada bahia",new Vector3(-13,7.64f,0),new Vector3(10.6f,.32f,12.8f),steel,true);
        // Elevated gate: close the void below the catwalk and the oversized jambs.
        Box(shell,"Cierre bajo pasarela",new Vector3(8.2f,1.08f,0),new Vector3(.4f,2.16f,5.6f),concrete,true);
        foreach(float z in new[]{-2.27f,2.27f}) Box(shell,"Jamba continua de salida",new Vector3(8.2f,3.65f,z),new Vector3(.4f,3,1.14f),concrete,true);
        Box(shell,"Remate sobre puerta",new Vector3(8.2f,5.08f,0),new Vector3(.4f,.18f,3.5f),steel,true);
        var detail=Group(root,"02 - Carpinteria y paneles");
        Window(detail,new Vector3(-4.7f,6.15f,10.9f),3.1f,1.2f);
        Window(detail,new Vector3(2.1f,6.15f,10.9f),3.1f,1.2f);
        foreach(float x in new[]{-4.2f,0f,4.2f}) ServicePanel(detail,new Vector3(x,2,-10.9f),180,ivory);
        foreach(float z in new[]{-8f,-4f,0f,4f,8f})
            Box(detail,"Junta y nervio de cubierta",new Vector3(0,7.48f,z),new Vector3(16.4f,.12f,.1f),steel);
        Lamp(detail,new Vector3(-4,4.1f,-9.8f),new Color(1,.76f,.49f),2.5f,8);
        Lamp(detail,new Vector3(1,5.7f,9.8f),new Color(.56f,.76f,1),2.2f,9);
    }
    static void Assembly(Transform root)
    {
        root.position=new Vector3(200,0,90);
        var shell=Group(root,"01 - Cerramiento de nave");
        Box(shell,"Cubierta continua sin ranuras",new Vector3(0,7.94f,0),new Vector3(24.8f,.32f,28.8f),steel,true);
        // The old walls ended at 7.5 m; the suspended ceiling starts at 7.8 m.
        Box(shell,"Coronacion norte",new Vector3(0,7.65f,14.2f),new Vector3(24.8f,.4f,.4f),concrete,true);
        Box(shell,"Coronacion sur",new Vector3(0,7.65f,-14.2f),new Vector3(24.8f,.4f,.4f),concrete,true);
        foreach(float x in new[]{-12.2f,12.2f}) Box(shell,"Coronacion lateral",new Vector3(x,7.65f,0),new Vector3(.4f,.4f,28.8f),concrete,true);
        Box(shell,"Remate sobre salida",new Vector3(12.2f,4.27f,9),new Vector3(.4f,.55f,2),steel,true);
        foreach(float x in new[]{-12.1f,12.1f}) foreach(float z in new[]{-14.1f,14.1f})
            Box(shell,"Cubrejunta macizo de esquina",new Vector3(x,3.85f,z),new Vector3(.6f,7.8f,.6f),steel,true);
        var detail=Group(root,"02 - Paneles y luz rasante");
        foreach(float x in new[]{-8f,-2f,4f}) Window(detail,new Vector3(x,6.1f,13.93f),3.5f,1.3f);
        foreach(float x in new[]{-8f,-3.5f,1f,5.5f,10f}) ServicePanel(detail,new Vector3(x,2.1f,-13.93f),180);
        for(float z=-12;z<=12;z+=3)
        {
            Box(detail,"Nervio de chapa lateral",new Vector3(11.94f,5.3f,z),new Vector3(.1f,3.6f,.09f),steel);
            Box(detail,"Nervio de chapa lateral",new Vector3(-11.94f,5.3f,z),new Vector3(.1f,3.6f,.09f),steel);
        }
        Lamp(detail,new Vector3(-7,5.4f,12.8f),new Color(.62f,.79f,1),2.6f,10);
        Lamp(detail,new Vector3(4,4.2f,-12.8f),new Color(1,.73f,.42f),3,10);
    }
    static void Recycling(Transform root)
    {
        root.position=new Vector3(190,0,-150);
        var shell=Group(root,"01 - Deposito cerrado y tragaluces");
        Box(shell,"Cubierta continua deposito",new Vector3(0,9.05f,0),new Vector3(24.8f,.3f,34.8f),steel,true);
        Box(shell,"Cierre alto sur",new Vector3(0,7.95f,-17.2f),new Vector3(24.8f,2.3f,.4f),concrete,true);
        Box(shell,"Cierre alto oeste",new Vector3(-12.2f,7.95f,0),new Vector3(.4f,2.3f,34.8f),concrete,true);
        Box(shell,"Remate alto norte",new Vector3(0,8.92f,17.2f),new Vector3(24.8f,.45f,.4f),concrete,true);
        Box(shell,"Remate alto este",new Vector3(12.2f,8.92f,0),new Vector3(.4f,.45f,34.8f),concrete,true);
        Box(shell,"Panel recuperado brecha oeste 1",new Vector3(-12.2f,3.3f,-4),new Vector3(.4f,7,2.06f),petrol,true);
        Box(shell,"Panel recuperado brecha oeste 2",new Vector3(-12.2f,3.3f,10.5f),new Vector3(.4f,7,5.06f),petrol,true);
        Box(shell,"Dintel sobre acceso conservado",new Vector3(-12.2f,6.05f,-13.5f),new Vector3(.4f,5.7f,3.1f),concrete,true);
        var detail=Group(root,"02 - Cristales opacos y reparaciones");
        foreach(float z in new[]{-10f,0f,10f})
        {
            Window(detail,new Vector3(-11.93f,7.75f,z),3.4f,1.25f,-90);
            // Solid backed roof lights: no sky/void is visible through these surfaces.
            var sky=Group(detail,"Tragaluz sellado"); sky.localPosition=new Vector3(0,8.86f,z);
            Box(sky,"Bastidor del tragaluz",Vector3.zero,new Vector3(5,.12f,2.1f),steel);
            Box(sky,"Vidrio opaco inferior",new Vector3(0,-.08f,0),new Vector3(4.7f,.045f,1.8f),glass);
            for(int k=-2;k<=2;k++) Box(sky,"Montante de tragaluz",new Vector3(k*.88f,-.12f,0),new Vector3(.055f,.055f,1.9f),steel);
        }
        foreach(float x in new[]{-8f,0f,8f}) ServicePanel(detail,new Vector3(x,3.8f,-16.93f),180,petrol);
        for(float z=-15;z<=15;z+=5) Box(detail,"Costilla transversal de cubierta",new Vector3(0,8.68f,z),new Vector3(24,.22f,.16f),steel);
        Lamp(detail,new Vector3(-10.8f,5.8f,-8),new Color(.63f,.83f,.75f),3.2f,11);
        Lamp(detail,new Vector3(10.8f,6,7),new Color(1,.72f,.39f),3.4f,11);
    }
    static void Reactor(Transform root)
    {
        root.position=new Vector3(420,0,1.41250038f);
        var shell=Group(root,"01 - Sellado octagonal");
        Vector3[] points={new Vector3(-5,0,-12),new Vector3(5,0,-12),new Vector3(12,0,-5),new Vector3(12,0,5),new Vector3(5,0,12),new Vector3(-5,0,12),new Vector3(-12,0,5),new Vector3(-12,0,-5)};
        var cap=OctagonalCap(points);
        var roof=new GameObject("Cubierta octagonal de doble cara"); roof.transform.SetParent(shell,false); roof.transform.localPosition=Vector3.up*7.2f;
        roof.AddComponent<MeshFilter>().sharedMesh=cap; roof.AddComponent<MeshRenderer>().sharedMaterial=steel; roof.AddComponent<MeshCollider>().sharedMesh=cap; roof.isStatic=true;
        Box(shell,"Dintel cerrado sobre vestibulo",new Vector3(0,5.55f,-12),new Vector3(3.65f,3.3f,.35f),steel,true);
        Box(shell,"Techo del vestibulo",new Vector3(0,4.08f,-13.5f),new Vector3(4.2f,.2f,3.5f),steel,true);
        var detail=Group(root,"02 - Refuerzos de contencion");
        for(int i=0;i<points.Length;i++)
        {
            var a=points[i]; var b=points[(i+1)%points.Length]; var mid=(a+b)*.5f;
            var delta=b-a; float length=delta.magnitude+.16f; float yaw=-Mathf.Atan2(delta.z,delta.x)*Mathf.Rad2Deg;
            Box(shell,"Coronacion continua octagonal",mid+Vector3.up*7.05f,new Vector3(length,.3f,.42f),steel,true,yaw);
            var inset=a*.986f;
            Box(detail,"Cubrejunta vertical de esquina",inset+Vector3.up*3.45f,new Vector3(.28f,6.9f,.28f),ivory);
            if(i!=0)
            {
                Box(detail,"Zocalo de contencion",mid*.98f+Vector3.up*.32f,new Vector3(length,.5f,.14f),petrol,false,yaw);
                Box(detail,"Junta horizontal de panel",mid*.98f+Vector3.up*4.3f,new Vector3(length,.065f,.14f),steel,false,yaw);
            }
        }
        Window(detail,new Vector3(0,5.5f,11.72f),4.1f,1.4f);
        Window(detail,new Vector3(11.72f,5.5f,0),3.6f,1.4f,90);
        Window(detail,new Vector3(-11.72f,5.5f,0),3.6f,1.4f,-90);
        ServicePanel(detail,new Vector3(-6.8f,2.4f,10),-45,ivory);
        ServicePanel(detail,new Vector3(6.8f,2.4f,10),45,ivory);
        Lamp(detail,new Vector3(-10.7f,5.8f,1),new Color(.51f,.65f,1),2.5f,9);
        Lamp(detail,new Vector3(10.7f,5.8f,1),new Color(1,.7f,.44f),2.5f,9);
    }
    static void BakeRoomReflection(Transform root,Scene scene)
    {
        var camera=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>()).FirstOrDefault();
        var holder=new GameObject("03 - Reflejo interior horneado"); holder.transform.SetParent(root,false);
        holder.transform.position=camera?camera.transform.position+Vector3.up*.6f:root.position+Vector3.up*3.5f;
        var probe=holder.AddComponent<ReflectionProbe>(); probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Baked;
        probe.resolution=128; probe.boxProjection=true; probe.blendDistance=1; probe.intensity=1;
        bool workshop=scene.path.Contains("Zone01");
        probe.size=scene.path.Contains("Zone03")?new Vector3(25,10,35):workshop?new Vector3(28,9,24):new Vector3(26,9,30);
        var roomCenter=root.position+Vector3.up*3.5f+(workshop?Vector3.left*5:Vector3.zero);
        probe.center=roomCenter-holder.transform.position; probe.nearClipPlane=.15f; probe.farClipPlane=60;
        string path=Folder+"/Reflections/"+System.IO.Path.GetFileNameWithoutExtension(scene.path)+".exr";
        if(!Lightmapping.BakeReflectionProbe(probe,path)) throw new InvalidOperationException("Reflection probe bake failed: "+scene.path);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureShape=TextureImporterShape.TextureCube;
        importer.generateCubemap=TextureImporterGenerateCubemap.AutoCubemap;
        var settings=new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.cubemapConvolution=TextureImporterCubemapConvolution.Specular; importer.SetTextureSettings(settings);
        importer.mipmapEnabled=true; importer.sRGBTexture=false; importer.SaveAndReimport();
        probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Custom;
        probe.customBakedTexture=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
        if(!probe.customBakedTexture)throw new InvalidOperationException("Missing interior cubemap: "+path);
    }
    static Mesh OctagonalCap(Vector3[] points)
    {
        string path=Folder+"/Meshes/ClosedOctagonalRoof.asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path); if(existing)return existing;
        var vertices=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();
        Action<Vector3,Vector3,Vector3> triangle=(a,b,c)=>{int n=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);uv.Add(new Vector2(a.x,a.z)*.5f);uv.Add(new Vector2(b.x,b.z)*.5f);uv.Add(new Vector2(c.x,c.z)*.5f);};
        for(int i=0;i<8;i++)
        {
            Vector3 a=points[i],b=points[(i+1)%8],up=Vector3.up*.16f;
            triangle(Vector3.zero,a,b); triangle(up,b+up,a+up);
            triangle(a,a+up,b); triangle(b,a+up,b+up);
        }
        var mesh=new Mesh{name="ClosedOctagonalRoof"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
}
