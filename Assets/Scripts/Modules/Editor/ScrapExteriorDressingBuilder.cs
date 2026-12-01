#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>One-time scenery pass. Gameplay and persistent IDs are never duplicated.</summary>
public static class ScrapExteriorDressingBuilder
{
    const string Folder="Assets/World/MapExpansion/Dressing";
    const string Status="Library/SCRAP_QA/dressing-status.txt";
    static ScrapHybridWorld world;
    static Terrain terrain;
    static GameObject root;
    static int structureIndex,cellIndex;
    static readonly List<Site> sites=new List<Site>();
    static readonly List<Vector3> roadSamples=new List<Vector3>();
    static Material concrete;
    static Plant[] plants;
    static System.Random random;
    static Vector3[] stations;
    static int grassCount,bushCount,fernCount,relocatedTrees;
    sealed class Site { public Vector3 center,road;public Quaternion rotation;public Vector2 size;public GameObject source;public string name; }
    sealed class Plant { public Mesh mesh;public Material[] materials;public Matrix4x4 normalize; }

    [MenuItem("SCRAP/Mapa/Añadir estructuras y sotobosque")]
    public static void Queue()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Salir de Play.");
        world=Object.FindAnyObjectByType<ScrapHybridWorld>();if(!world)throw new InvalidOperationException("Abrir Exterior_Fabrica.");
        if(world.transform.Find("06 · Estructuras y vegetación adicional"))throw new InvalidOperationException("Esta pasada ya existe; no se duplicará.");
        terrain=world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Terrain>()).Single();
        root=new GameObject("06 · Estructuras y vegetación adicional");root.transform.SetParent(world.transform,false);
        Directory.CreateDirectory(Folder);Directory.CreateDirectory("Library/SCRAP_QA");
        concrete=AssetDatabase.LoadAssetAtPath<Material>("Assets/ExteriorUpgrade/Materials/Hormigon erosionado.mat");
        random=new System.Random(813209);sites.Clear();roadSamples.Clear();roadSamples.AddRange(world.routes.SelectMany(r=>r.points));stations=Object.FindObjectsByType<ScrapChargingStation>().Select(s=>s.transform.position).ToArray();
        PlanStructures();
        plants=new[]{"Pasto verde","Pasto seco","Arbusto silvestre","Helecho"}.Select(LoadPlant).ToArray();
        structureIndex=cellIndex=grassCount=bushCount=fernCount=relocatedTrees=0;
        EditorApplication.update+=Tick;File.WriteAllText(Status,"En cola");
    }
    static float Rand(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
    static bool Original(Vector3 p)=>p.x> -45&&p.x<465&&p.z> -235&&p.z<175;
    static float Ground(Vector3 p)=>terrain.SampleHeight(p)+terrain.transform.position.y;
    static Vector3 Local(Site s,Vector3 p)=>Quaternion.Inverse(s.rotation)*(p-s.center);
    static float RectDistance(Site s,Vector3 p)
    {
        var q=Local(s,p);return Mathf.Max(Mathf.Abs(q.x)-s.size.x*.5f,Mathf.Abs(q.z)-s.size.y*.5f);
    }
    static float RoadDistance(Vector3 p)
    {
        float best=999999;
        foreach(var sample in roadSamples){float dx=p.x-sample.x,dz=p.z-sample.z;best=Mathf.Min(best,dx*dx+dz*dz);}
        return Mathf.Sqrt(best);
    }
    static Bounds Bounds(GameObject go)
    {
        var rr=go.GetComponentsInChildren<Renderer>(true);var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;
    }
    static void PlanStructures()
    {
        var colony=world.gameObject.scene.GetRootGameObjects().First(g=>g.name.StartsWith("DISENO - Colonia"));
        string[] templates={"01 - Caseta de acceso","07 - Taller de carretera en ruinas","03 - Estacionamiento clausurado","05 - Almacen de expediciones"};
        string[] labels={"Caseta de inspección abandonada","Taller auxiliar en ruinas","Patio de vehículos abandonados","Almacén de suministros clausurado"};
        var path=world.routes[0].points;float length=0;var cumulative=new float[path.Length];
        for(int i=1;i<path.Length;i++){length+=Vector3.Distance(path[i-1],path[i]);cumulative[i]=length;}
        for(int n=0;n<12;n++)
        {
            var source=colony.transform.Find(templates[n%4]).gameObject;var b=Bounds(source);
            var size=new Vector2(b.size.x+5,b.size.z+5);bool found=false;
            for(int attempt=0;attempt<24&&!found;attempt++)
            {
                float target=length*((n+.35f)/12f)+attempt*7;
                int ix=Array.FindIndex(cumulative,d=>d>=target);if(ix<1||ix>=path.Length-1)continue;
                var road=path[ix];var tangent=(path[ix+1]-path[ix-1]).normalized;var side=Vector3.Cross(Vector3.up,tangent)*(n%2==0?1:-1);
                var center=road+side*(size.y*.5f+12);center.y=Ground(road);
                var site=new Site{center=center,road=road,rotation=Quaternion.LookRotation(side),size=size,source=source,name=labels[n%4]};
                // Reserve the original complex, existing discoveries, recharge points and neighbouring outposts.
                if(Original(center)||world.sites.Any(s=>Vector2.Distance(new Vector2(s.position.x,s.position.z),new Vector2(center.x,center.z))<66))continue;
                if(sites.Any(s=>Vector3.Distance(s.center,center)<60))continue;
                if(stations.Any(p=>Vector3.Distance(p,center)<size.magnitude*.5f+8))continue;
                if(center.x< -210||center.x>625||center.z< -425||center.z>360)continue;
                sites.Add(site);found=true;
            }
        }
        if(sites.Count<10)throw new InvalidOperationException("No hay suficientes solares libres: "+sites.Count);
    }
    static void Tick()
    {
        try
        {
            if(structureIndex<sites.Count)
            {
                BuildStructure(sites[structureIndex++]);File.WriteAllText(Status,"Estructuras "+structureIndex+" / "+sites.Count);return;
            }
            if(cellIndex==0){ClearAndReseatNature();terrain.Flush();}
            if(cellIndex<world.vegetation.Length)
            {
                AddPlants(world.vegetation[cellIndex],cellIndex);cellIndex++;File.WriteAllText(Status,"Vegetación "+cellIndex+" / "+world.vegetation.Length);return;
            }
            EditorApplication.update-=Tick;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(world.gameObject.scene);EditorSceneManager.SaveScene(world.gameObject.scene);
            File.WriteAllText(Status,"COMPLETO");
            File.WriteAllText("Library/SCRAP_QA/dressing-counts.json",JsonUtility.ToJson(new Counts{structures=sites.Count,grass=grassCount,bushes=bushCount,ferns=fernCount,treesMoved=relocatedTrees},true));
        }
        catch(Exception ex){EditorApplication.update-=Tick;File.WriteAllText(Status,"ERROR: "+ex);Debug.LogException(ex);}
    }
    [Serializable] sealed class Counts { public int structures,grass,bushes,ferns,treesMoved; }
    static void Flatten(Site site)
    {
        var data=terrain.terrainData;int resolution=data.heightmapResolution;
        float radius=site.size.magnitude*.5f+15;
        int x0=Mathf.Clamp(Mathf.FloorToInt((site.center.x-radius-terrain.transform.position.x)/data.size.x*(resolution-1)),0,resolution-1);
        int z0=Mathf.Clamp(Mathf.FloorToInt((site.center.z-radius-terrain.transform.position.z)/data.size.z*(resolution-1)),0,resolution-1);
        int x1=Mathf.Clamp(Mathf.CeilToInt((site.center.x+radius-terrain.transform.position.x)/data.size.x*(resolution-1)),0,resolution-1);
        int z1=Mathf.Clamp(Mathf.CeilToInt((site.center.z+radius-terrain.transform.position.z)/data.size.z*(resolution-1)),0,resolution-1);
        var h=data.GetHeights(x0,z0,x1-x0+1,z1-z0+1);
        for(int z=0;z<h.GetLength(0);z++)for(int x=0;x<h.GetLength(1);x++)
        {
            var p=terrain.transform.position+new Vector3((x+x0)*data.size.x/(resolution-1),0,(z+z0)*data.size.z/(resolution-1));if(Original(p))continue;
            var d=site.road-site.center;d.y=0;var q=p-site.center;q.y=0;float t=Mathf.Clamp01(Vector3.Dot(q,d)/d.sqrMagnitude);
            float pathDistance=(q-d*t).magnitude-2.5f;
            float distance=Mathf.Min(RectDistance(site,p),pathDistance);
            float blend=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(distance/9));
            h[z,x]=Mathf.Lerp(h[z,x],(site.center.y-terrain.transform.position.y)/data.size.y,blend);
        }
        data.SetHeights(x0,z0,h);EditorUtility.SetDirty(data);
    }
    static void BuildStructure(Site site)
    {
        Flatten(site);var group=new GameObject(site.name);group.transform.SetParent(root.transform,false);
        var clone=Object.Instantiate(site.source,group.transform);clone.name="Edificio y utilería";
        foreach(var c in clone.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(c);
        foreach(var c in clone.GetComponentsInChildren<Light>(true))Object.DestroyImmediate(c);
        foreach(var c in clone.GetComponentsInChildren<AudioSource>(true))Object.DestroyImmediate(c);
        var b=Bounds(clone);clone.transform.position+=new Vector3(-b.center.x,-.16f-b.min.y,-b.center.z);
        var pad=GameObject.CreatePrimitive(PrimitiveType.Cube);pad.name="Solar de concreto erosionado";pad.transform.SetParent(group.transform,false);pad.transform.localPosition=Vector3.down*.12f;pad.transform.localScale=new Vector3(site.size.x,.24f,site.size.y);pad.GetComponent<Renderer>().sharedMaterial=concrete;
        group.transform.SetPositionAndRotation(site.center,site.rotation);
        foreach(var r in group.GetComponentsInChildren<Renderer>(true))r.renderingLayerMask=terrain.renderingLayerMask;
        foreach(var f in clone.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!f.sharedMesh||!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(f.sharedMesh)))continue;
            var old=f.sharedMesh;string path=Folder+"/Utileria_"+old.GetEntityId().ToString().Replace(":","_")+".asset";
            var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!asset){asset=Object.Instantiate(old);AssetDatabase.CreateAsset(asset,path);}f.sharedMesh=asset;
            foreach(var c in clone.GetComponentsInChildren<MeshCollider>(true))if(c.sharedMesh==old)c.sharedMesh=asset;
        }
    }
    static void ClearAndReseatNature()
    {
        foreach(var rock in world.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="Afloramiento de cantera"))
        {
            var site=sites.FirstOrDefault(s=>RectDistance(s,rock.transform.position)<14);if(site==null)continue;
            var local=Local(site,rock.transform.position);if(RectDistance(site,rock.transform.position)<7)local.x=(local.x<0?-1:1)*(site.size.x*.5f+10+Rand(0,5));var p=site.center+site.rotation*local;
            float offset=rock.transform.position.y-rock.bounds.min.y;p.y=Ground(p)+offset-.12f;rock.transform.position=p;
        }
        foreach(var capsule in world.GetComponentsInChildren<CapsuleCollider>(true).Where(c=>c.name=="Colisión del tronco"))
        {
            var tree=capsule.transform.parent;var site=sites.FirstOrDefault(s=>RectDistance(s,tree.position)<14);if(site==null)continue;
            var local=Local(site,tree.position);bool move=RectDistance(site,tree.position)<4;if(move)local.x=(local.x<0?-1:1)*(site.size.x*.5f+7+Rand(0,5));var p=site.center+site.rotation*local;
            if(move&&RoadDistance(p)<9)p+=site.rotation*Vector3.forward*12;
            var b=Bounds(tree.gameObject);float offset=tree.position.y-b.min.y;p.y=Ground(p)+offset-.04f;tree.position=p;relocatedTrees++;
        }
        foreach(var f in world.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name=="Helechos y sotobosque"))
        {
            var mesh=f.sharedMesh;var v=mesh.vertices;var triangles=mesh.triangles;var keep=new List<int>();
            // Original fan clumps contain five blades (15 vertices) each; keep every clump on the sculpted ground.
            for(int k=0;k+14<v.Length;k+=15)
            {
                var anchor=f.transform.TransformPoint((v[k]+v[k+2])*.5f);if(!sites.Any(s=>RectDistance(s,anchor)<14))continue;
                float shift=(Ground(anchor)+.02f-anchor.y)/f.transform.lossyScale.y;
                for(int j=0;j<15;j++)v[k+j].y+=shift;
            }
            mesh.vertices=v;mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            for(int i=0;i<triangles.Length;i+=3)
            {
                var p=f.transform.TransformPoint((v[triangles[i]]+v[triangles[i+1]]+v[triangles[i+2]])/3);
                if(sites.Any(s=>RectDistance(s,p)<5))continue;
                keep.Add(triangles[i]);keep.Add(triangles[i+1]);keep.Add(triangles[i+2]);
            }
            if(keep.Count!=triangles.Length){mesh.SetTriangles(keep,0);EditorUtility.SetDirty(mesh);}
        }
    }
    public static void RepairGrounding()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Salir de Play.");
        world=Object.FindAnyObjectByType<ScrapHybridWorld>();terrain=world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Terrain>()).Single();
        root=world.transform.Find("06 · Estructuras y vegetación adicional").gameObject;
        random=new System.Random(813209);roadSamples.Clear();roadSamples.AddRange(world.routes.SelectMany(r=>r.points));sites.Clear();
        foreach(Transform group in root.transform)
        {
            var pad=group.Find("Solar de concreto erosionado");sites.Add(new Site{center=group.position,rotation=group.rotation,size=new Vector2(pad.localScale.x,pad.localScale.z)});
        }
        ClearAndReseatNature();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(world.gameObject.scene);EditorSceneManager.SaveScene(world.gameObject.scene);
    }
    static Plant LoadPlant(string name)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ExteriorUpgrade/VegetacionLowPoly/"+name+".prefab");
        var f=source.GetComponentInChildren<MeshFilter>();var b=f.sharedMesh.bounds;
        return new Plant{mesh=f.sharedMesh,materials=f.GetComponent<Renderer>().sharedMaterials,normalize=Matrix4x4.Scale(Vector3.one/b.size.y)*Matrix4x4.Translate(new Vector3(-b.center.x,-b.min.y,-b.center.z))};
    }
    static bool FreePlant(Vector3 p)
    {
        if(Original(p)||RoadDistance(p)<5.8f||sites.Any(s=>RectDistance(s,p)<5))return false;
        if(world.sites.Any(s=>Mathf.Abs(p.x-s.position.x)<30&&Mathf.Abs(p.z-s.position.z)<28))return false;
        if(Mathf.Pow((p.x-455)/44,2)+Mathf.Pow((p.z+302)/22,2)<1.1f)return false;
        if(stations.Any(c=>(p-c).sqrMagnitude<36))return false;
        return true;
    }
    static void AddPlants(ScrapHybridWorld.VegetationCell cell,int index)
    {
        var batches=new Dictionary<Material,List<CombineInstance>>();
        // A few compact patches leave open ground between them, instead of an even carpet.
        int count=0;
        for(int patch=0;patch<6;patch++)
        {
            var center=cell.center+new Vector3(Rand(-34,34),0,Rand(-34,34));
            for(int j=0;j<9;j++)
            {
                var p=center+new Vector3(Rand(-4,4),0,Rand(-4,4));if(!FreePlant(p))continue;p.y=Ground(p);
                int type=j==0?2:j==1&&patch%2==0?3:j==2?1:0;
                float height=type==2?Rand(.6f,1.15f):type==3?Rand(.4f,.65f):Rand(.28f,.55f);
                var plant=plants[type];var matrix=cell.root.transform.worldToLocalMatrix*Matrix4x4.TRS(p,Quaternion.Euler(0,Rand(0,360),0),Vector3.one*height)*plant.normalize;
                for(int s=0;s<plant.mesh.subMeshCount;s++)
                {
                    var material=plant.materials[Mathf.Min(s,plant.materials.Length-1)];
                    if(!batches.TryGetValue(material,out var list))batches.Add(material,list=new List<CombineInstance>());
                    list.Add(new CombineInstance{mesh=plant.mesh,subMeshIndex=s,transform=matrix});
                }
                if(type==2)bushCount++;else if(type==3)fernCount++;else grassCount++;count++;
            }
        }
        if(count==0)return;
        var combined=new List<CombineInstance>();
        foreach(var pair in batches)
        {
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(pair.Value.ToArray(),true,true);
            combined.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.identity});
        }
        var final=new Mesh{name="Sotobosque adicional "+index,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};final.CombineMeshes(combined.ToArray(),false,true);final.RecalculateBounds();
        foreach(var part in combined)Object.DestroyImmediate(part.mesh);
        AssetDatabase.CreateAsset(final,Folder+"/Vegetacion_"+index.ToString("000")+".asset");
        var group=new GameObject("Pasto y arbustos adicionales");group.transform.SetParent(cell.root.transform,false);group.AddComponent<MeshFilter>().sharedMesh=final;
        var renderer=group.AddComponent<MeshRenderer>();renderer.sharedMaterials=batches.Keys.ToArray();renderer.renderingLayerMask=terrain.renderingLayerMask;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var lod=group.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.12f,new Renderer[]{renderer})});lod.localReferencePoint=final.bounds.center;lod.size=25;
    }
}
#endif
