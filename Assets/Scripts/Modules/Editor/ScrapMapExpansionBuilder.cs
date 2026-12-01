#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Explicit, one-time authoring command. Never runs on import or in a build.</summary>
public static class ScrapMapExpansionBuilder
{
    const string Folder = "Assets/World/MapExpansion";
    const string Progress = "Library/SCRAP_QA/map-expansion-progress.txt";
    static Scene scene;
    static GameObject root;
    static ScrapHybridWorld world;
    static Terrain terrain;
    static readonly Vector3 Origin = new Vector3(-240, -.15f, -460);
    static readonly Vector3[] Sites = {
        new Vector3(-110,0,110), new Vector3(100,0,270), new Vector3(345,0,250),
        new Vector3(540,0,130), new Vector3(475,0,-230), new Vector3(160,0,-350)
    };
    static readonly string[] Names = {"REFUGIO DEL PINAR", "DEPÓSITO DEL NORTE", "CANTERA OLVIDADA", "PUESTO DEL ESTE", "DESGUACE DEL HUMEDAL", "PATIO DE RAÍCES"};
    static readonly Vector3[] Nodes = Sites.Select(p => p + Vector3.back * 40).ToArray();
    static readonly List<Vector3[]> Roads = new List<Vector3[]>();
    static Material road, gravel, ivory, ochre, stone, fern, reed, water, concrete;
    static TMP_FontAsset font;
    static int stage;
    static Action refinement;
    static void RefineTick(){EditorApplication.update-=RefineTick;var action=refinement;refinement=null;action?.Invoke();}

    [MenuItem("SCRAP/Mapa/Crear ampliación híbrida (una vez)")]
    public static void QueueBuild()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Salir de Play antes de ampliar el mapa.");
        scene = SceneManager.GetSceneByName("Exterior_Fabrica");
        if (!scene.isLoaded) throw new InvalidOperationException("Abrir Exterior_Fabrica antes de construir.");
        if (scene.GetRootGameObjects().Any(g => g.name == "SCRAP · Mapa ampliado"))
            throw new InvalidOperationException("La ampliación ya existe. No se duplicará.");
        Directory.CreateDirectory(Folder); Directory.CreateDirectory("Library/SCRAP_QA");
        root = new GameObject("SCRAP · Mapa ampliado"); SceneManager.MoveGameObjectToScene(root, scene);
        world = root.AddComponent<ScrapHybridWorld>();
        terrain = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>()).Single();
        stage = 0; File.WriteAllText(Progress, "En cola");
        EditorApplication.update += Tick;
    }
    static void Tick()
    {
        try
        {
            switch (stage++)
            {
                case 0: MaterialsAndRoutes(); File.WriteAllText(Progress,"Materiales y rutas listos"); break;
                case 1: ExpandTerrain(); File.WriteAllText(Progress,"Terreno ampliado"); break;
                case 2: BuildRoads(); File.WriteAllText(Progress,"Carreteras conectadas"); break;
                case 3: BuildSites(); File.WriteAllText(Progress,"Seis sectores secundarios listos"); break;
                case 4: BuildNature(); File.WriteAllText(Progress,"Vegetación y biomas listos"); break;
                default:
                    EditorApplication.update -= Tick;
                    EditorSceneManager.MarkSceneDirty(scene); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene);
                    File.WriteAllText(Progress,"COMPLETO"); ScrapMapStyleContinuity.Queue(); break;
            }
        }
        catch (Exception ex) { EditorApplication.update -= Tick; File.WriteAllText(Progress,"ERROR: " + ex); Debug.LogException(ex); }
    }
    public static void ResumeStructures()
    {
        scene=SceneManager.GetSceneByName("Exterior_Fabrica");
        root=scene.GetRootGameObjects().Single(g=>g.name=="SCRAP · Mapa ampliado");
        world=root.GetComponent<ScrapHybridWorld>();
        terrain=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Terrain>()).Single();
        foreach(string name in new[]{"02 · Sectores secundarios","03 · Recarga para viajes largos"})
        {var child=root.transform.Find(name);if(child)Object.DestroyImmediate(child.gameObject);}
        MaterialsAndRoutes();stage=3;EditorApplication.update+=Tick;
    }
    static GameObject Group(string name, Transform parent = null)
    {
        var g = new GameObject(name); g.transform.SetParent(parent ? parent : root.transform, false); return g;
    }
    static T Asset<T>(T asset, string filename) where T : Object
    {
        string path = Folder + "/" + filename;
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing) { EditorUtility.CopySerialized(asset, existing); Object.DestroyImmediate(asset); return existing; }
        AssetDatabase.CreateAsset(asset, path); return asset;
    }
    static Material Mat(string name, string color, float smooth = .08f)
    {
        ColorUtility.TryParseHtmlString(color, out var c);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name=name, enableInstancing=true };
        m.color=c; m.SetFloat("_Smoothness",smooth); return Asset(m,name+".mat");
    }
    static void MaterialsAndRoutes()
    {
        road=AssetDatabase.LoadAssetAtPath<Material>("Assets/World/RoadFinish/Asfalto industrial mate.mat");
        gravel=Mat("Grava gris azul","#738076"); ivory=Mat("Marcas desgastadas","#B9B5A0");
        ochre=Mat("Señal ocre","#B7864C"); stone=Mat("Roca pizarra","#7D8792");
        fern=Mat("Helechos vivos","#548D48"); reed=Mat("Juncos del humedal","#7A944F");
        water=Mat("Agua del humedal","#35746D",.55f); concrete=Mat("Hormigón de explanadas","#8E9185");
        font=AssetDatabase.FindAssets("t:TMP_FontAsset",new[]{"Assets/Fonts/Barlow"}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>).FirstOrDefault();
        Roads.Clear();
        void Route(params Vector3[] p) => Roads.Add(Smooth(p));
        Vector3 P(float x,float z)=>new Vector3(x,0,z);
        Route(Nodes[0],P(-150,160),P(-40,240),Nodes[1],P(220,290),Nodes[2],P(460,240),Nodes[3],P(580,-80),Nodes[4],P(340,-390),Nodes[5],P(-20,-300),P(-130,-110),Nodes[0]);
        Route(Nodes[0],P(-40,25),P(47,5));
        Route(Nodes[1],P(235,180),P(235,130),P(200,115));
        Route(Nodes[3],P(500,60),P(470,-45),P(424,-33));
        Route(Nodes[5],P(140,-290),P(160,-235),P(164,-195),P(171.5f,-158));
        foreach(var p in Sites) Route(p+Vector3.back*40,p+Vector3.back*16);
        world.routes=Roads.Select(p=>new ScrapHybridWorld.Route{points=p}).ToArray();
    }
    public static void QueueSurfaceRefinement()
    {
        scene=SceneManager.GetSceneByName("Exterior_Fabrica");root=scene.GetRootGameObjects().Single(g=>g.name=="SCRAP · Mapa ampliado");
        world=root.GetComponent<ScrapHybridWorld>();terrain=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Terrain>()).Single();
        MaterialsAndRoutes();File.WriteAllText(Progress,"Ajustando superficies e iluminación");
        EditorApplication.update+=RefineTick;
        refinement=()=>
        {
            try
            {
                var data=terrain.terrainData;var old=AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/World/Forest/ExteriorTerrain.asset");
                var oldAlpha=old.GetAlphamaps(0,0,old.alphamapWidth,old.alphamapHeight);int ar=data.alphamapResolution;
                var alpha=new float[ar,ar,data.terrainLayers.Length];
                for(int z=0;z<ar;z++)for(int x=0;x<ar;x++)
                {
                    float wx=Origin.x+x*900f/(ar-1),wz=Origin.z+z*850f/(ar-1);float nx=(wx+40)/500,nz=(wz+230)/400;
                    if(nx>=0&&nx<=1&&nz>=0&&nz<=1)for(int k=0;k<old.terrainLayers.Length;k++)alpha[z,x,k]=oldAlpha[Mathf.RoundToInt(nz*(old.alphamapHeight-1)),Mathf.RoundToInt(nx*(old.alphamapWidth-1)),k];
                    else alpha[z,x,data.terrainLayers.Length-5+Biome(wx,wz)]=1;
                    if(!Protected(wx,wz))
                    {
                        float paint=1-Mathf.Clamp01(Mathf.Min(SiteDistance(wx,wz),RoadDistance(wx,wz)-4)/8);
                        for(int k=0;k<data.terrainLayers.Length;k++)alpha[z,x,k]*=1-paint;alpha[z,x,data.terrainLayers.Length-1]+=paint;
                    }
                }
                data.SetAlphamaps(0,0,alpha);terrain.Flush();EditorUtility.SetDirty(data);
                var roads=root.transform.Find("01 · Red exterior de exploración");
                for(int r=0;r<Roads.Count;r++)
                {
                    float width=r<5?6.4f:5;
                    var group=roads.Find("Ruta "+r);
                    var a=Asset(Strip(Roads[r],width+1.8f,.015f),"Arcen"+r+".asset");group.Find("Arcén de grava").GetComponent<MeshFilter>().sharedMesh=a;
                    var m=Asset(Strip(Roads[r],width,.06f),"Calzada"+r+".asset");var roadObject=group.Find("Asfalto continuo");roadObject.GetComponent<MeshFilter>().sharedMesh=m;roadObject.GetComponent<MeshCollider>().sharedMesh=null;roadObject.GetComponent<MeshCollider>().sharedMesh=m;
                    var marks=group.Find("Marcas centrales gastadas");if(marks){var mesh=marks.GetComponent<MeshFilter>().sharedMesh;var vv=mesh.vertices;for(int k=0;k<vv.Length;k++)vv[k].y=Ground(vv[k])+.071f;mesh.vertices=vv;mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);}
                }
                foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))renderer.renderingLayerMask=3;
                foreach(var file in AssetDatabase.FindAssets("t:Prefab",new[]{Folder}))
                {
                    string path=AssetDatabase.GUIDToAssetPath(file);var prefab=PrefabUtility.LoadPrefabContents(path);foreach(var renderer in prefab.GetComponentsInChildren<Renderer>(true))renderer.renderingLayerMask=3;PrefabUtility.SaveAsPrefabAsset(prefab,path);PrefabUtility.UnloadPrefabContents(prefab);
                }
                var station=root.GetComponentsInChildren<ScrapChargingStation>().Single(s=>s.name=="Recarga exterior · 6");var p=new Vector3(340,0,-385);p.y=Ground(p);station.transform.position=p;
                EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);File.WriteAllText(Progress,"SUPERFICIES LISTAS");
            }
            catch(Exception ex){File.WriteAllText(Progress,"ERROR: "+ex);Debug.LogException(ex);}
        };
    }
    static Vector3[] Smooth(Vector3[] input)
    {
        var result=new List<Vector3>();
        for(int i=0;i<input.Length-1;i++)
        {
            var a=input[Mathf.Max(0,i-1)];var b=input[i];var c=input[i+1];var d=input[Mathf.Min(input.Length-1,i+2)];
            int count=Mathf.CeilToInt(Vector3.Distance(b,c)/6);
            for(int j=0;j<count;j++){float t=j/(float)count;result.Add(.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t));}
        }
        result.Add(input[input.Length-1]);return result.ToArray();
    }
    static float RoadDistance(float x,float z)
    {
        float best=float.MaxValue; var p=new Vector2(x,z);
        foreach(var line in Roads) for(int i=1;i<line.Length;i++)
        {
            var a=new Vector2(line[i-1].x,line[i-1].z);var b=new Vector2(line[i].x,line[i].z);var ab=b-a;
            float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude);best=Mathf.Min(best,(p-a-ab*t).sqrMagnitude);
        }
        return Mathf.Sqrt(best);
    }
    static float SiteDistance(float x,float z)
    {
        float best=999;
        foreach(var p in Sites)best=Mathf.Min(best,Mathf.Max(Mathf.Abs(x-p.x)-25,Mathf.Abs(z-p.z)-23));
        return best;
    }
    static bool Protected(float x,float z)
    {
        return (Mathf.Abs(x-18)<38&&Mathf.Abs(z)<38)||(Mathf.Abs(x-200)<31&&Mathf.Abs(z-83)<38)||
            (Mathf.Abs(x-196)<32&&Mathf.Abs(z+150)<30)||(Mathf.Abs(x-420)<32&&Mathf.Abs(z)<34);
    }
    static void ExpandTerrain()
    {
        var old=terrain.terrainData;var oldPos=terrain.transform.position;
        const int res=513; var data=new TerrainData{heightmapResolution=res,size=new Vector3(900,40,850),baseMapResolution=1024};
        data.SetDetailResolution(512,16);data.alphamapResolution=512;
        var height=new float[res,res];
        for(int z=0;z<res;z++)for(int x=0;x<res;x++)
        {
            float wx=Origin.x+x*900f/(res-1),wz=Origin.z+z*850f/(res-1);
            float nx=(wx-oldPos.x)/old.size.x,nz=(wz-oldPos.z)/old.size.z;
            float clamped=old.GetInterpolatedHeight(Mathf.Clamp01(nx),Mathf.Clamp01(nz))+oldPos.y;
            bool inside=nx>=0&&nx<=1&&nz>=0&&nz<=1;
            float h=2+Mathf.PerlinNoise(wx*.009f+20,wz*.009f+20)*6+Mathf.PerlinNoise(wx*.025f+2,wz*.025f+6)*1.4f;
            if(wx>260&&wz>155)h+=Mathf.PerlinNoise(wx*.018f,wz*.018f)*6;
            float edge=Mathf.Max(Mathf.Max(oldPos.x-wx,wx-oldPos.x-old.size.x),Mathf.Max(oldPos.z-wz,wz-oldPos.z-old.size.z));
            h=inside?clamped:Mathf.Lerp(clamped,h,Mathf.SmoothStep(0,1,Mathf.Clamp01(edge/35)));
            float clearing=Mathf.Min(SiteDistance(wx,wz),RoadDistance(wx,wz)-6);
            if(!Protected(wx,wz))h=Mathf.Lerp(0,h,Mathf.SmoothStep(0,1,Mathf.Clamp01(clearing/14)));
            float marsh=Mathf.Sqrt(Mathf.Pow((wx-455)/47,2)+Mathf.Pow((wz+302)/24,2));
            if(marsh<1.2f)h=Mathf.Lerp(-.5f,h,Mathf.SmoothStep(0,1,Mathf.Clamp01((marsh-.8f)/.4f)));
            height[z,x]=Mathf.Clamp01((h-Origin.y)/40);
        }
        data.SetHeights(0,0,height);
        var layers=new List<TerrainLayer>(old.terrainLayers);
        string[] colors={"#5A874B","#709C51","#8B8F82","#4C6B4D","#9B8B6A"};
        string[] titles={"Pinar","Pradera","Cantera","Humedal","Tierra de sendero"};
        for(int i=0;i<colors.Length;i++)
        {
            ColorUtility.TryParseHtmlString(colors[i],out var c);var t=new Texture2D(64,64,TextureFormat.RGB24,true){name=titles[i],wrapMode=TextureWrapMode.Repeat};
            for(int z=0;z<64;z++)for(int x=0;x<64;x++)t.SetPixel(x,z,c*Mathf.Lerp(.92f,1.06f,Mathf.PerlinNoise(x*.15f+i,z*.15f+i)));
            t.Apply();t=Asset(t,titles[i]+".asset");
            layers.Add(Asset(new TerrainLayer{diffuseTexture=t,tileSize=new Vector2(8,8),smoothness=.02f},titles[i]+".terrainlayer"));
        }
        data.terrainLayers=layers.ToArray();var oldAlpha=old.GetAlphamaps(0,0,old.alphamapWidth,old.alphamapHeight);
        int ar=data.alphamapResolution;var alpha=new float[ar,ar,layers.Count];
        for(int z=0;z<ar;z++)for(int x=0;x<ar;x++)
        {
            float wx=Origin.x+x*900f/(ar-1),wz=Origin.z+z*850f/(ar-1);
            float nx=(wx-oldPos.x)/old.size.x,nz=(wz-oldPos.z)/old.size.z;
            if(nx>=0&&nx<=1&&nz>=0&&nz<=1)
                for(int k=0;k<old.terrainLayers.Length;k++)alpha[z,x,k]=oldAlpha[Mathf.RoundToInt(nz*(old.alphamapHeight-1)),Mathf.RoundToInt(nx*(old.alphamapWidth-1)),k];
            else { int b=Biome(wx,wz);alpha[z,x,old.terrainLayers.Length+b]=1; }
            if(!Protected(wx,wz))
            {
                float paint=1-Mathf.Clamp01(Mathf.Min(SiteDistance(wx,wz),RoadDistance(wx,wz)-4)/8);
                for(int k=0;k<layers.Count;k++)alpha[z,x,k]*=1-paint;
                alpha[z,x,layers.Count-1]+=paint;
            }
        }
        data=Asset(data,"Terreno ampliado 900x850.asset");data.SetAlphamaps(0,0,alpha);
        terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;terrain.transform.position=Origin;
        terrain.name="Terreno exterior 900 x 850 m";terrain.heightmapPixelError=7;terrain.basemapDistance=350;
        // Move only the existing distant silhouettes beyond the enlarged playable perimeter.
        var mountains=scene.GetRootGameObjects().First(g=>g.name.StartsWith("EXTERIOR - Bosque")).transform.Find("07 - Montanas boscosas del horizonte");
        var center=new Vector3(210,0,-35);
        foreach(Transform mountain in mountains){var p=mountain.position;mountain.position=center+(p-center)*1.9f;}
    }
    static int Biome(float x,float z)=>z< -205&&x>300?3:x>270&&z>150?2:x<30?0:1;
    static float Ground(Vector3 p)=>terrain.SampleHeight(p)+terrain.transform.position.y;
    static GameObject MeshObject(string name,Mesh mesh,Material material,Transform parent,bool collider=false)
    {
        var go=Group(name,parent);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.renderingLayerMask=3;
        if(collider)go.AddComponent<MeshCollider>().sharedMesh=mesh;return go;
    }
    static Mesh Strip(Vector3[] points,float width,float y)
    {
        var v=new Vector3[points.Length*2];var uv=new Vector2[v.Length];var tris=new int[(points.Length-1)*6];float length=0;
        for(int i=0;i<points.Length;i++)
        {
            var f=points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(0,i-1)];var side=Vector3.Cross(Vector3.up,f.normalized)*width*.5f;
            float baseY=terrain?Mathf.Max(Ground(points[i]),Mathf.Max(Ground(points[i]-side),Ground(points[i]+side))):0;
            v[i*2]=points[i]-side+Vector3.up*(y+baseY);v[i*2+1]=points[i]+side+Vector3.up*(y+baseY);
            if(i>0)length+=Vector3.Distance(points[i],points[i-1]);uv[i*2]=new Vector2(0,length/6);uv[i*2+1]=new Vector2(1,length/6);
            if(i<points.Length-1){int k=i*6,j=i*2;tris[k]=j;tris[k+1]=j+2;tris[k+2]=j+1;tris[k+3]=j+1;tris[k+4]=j+2;tris[k+5]=j+3;}
        }
        var m=new Mesh{name="Calzada continua"};m.vertices=v;m.uv=uv;m.triangles=tris;m.RecalculateNormals();m.RecalculateBounds();return m;
    }
    static GameObject Box(string name,Vector3 pos,Vector3 scale,Material mat,Transform parent,bool collision=true)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.position=pos;g.transform.localScale=scale;
        g.GetComponent<Renderer>().sharedMaterial=mat;if(!collision)Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }
    static void BuildRoads()
    {
        var roads=Group("01 · Red exterior de exploración");
        for(int r=0;r<Roads.Count;r++)
        {
            var p=Roads[r];var group=Group("Ruta "+r,roads.transform);float width=r<5?6.4f:5;
            MeshObject("Arcén de grava",Asset(Strip(p,width+1.8f,.015f),"Arcen"+r+".asset"),gravel,group.transform);
            MeshObject("Asfalto continuo",Asset(Strip(p,width,.06f),"Calzada"+r+".asset"),road,group.transform,true);
            // Sparse worn dashes, combined into one mesh instead of hundreds of renderers.
            var combine=new List<CombineInstance>();float distance=0;
            for(int i=1;i<p.Length;i++)
            {
                distance+=Vector3.Distance(p[i-1],p[i]);if(distance<14||r>=5)continue;distance=0;
                var mid=(p[i]+p[i-1])*.5f;var direction=(p[i]-p[i-1]).normalized;
                var dash=Strip(new[]{mid-direction*1.2f,mid+direction*1.2f},.12f,.071f);
                combine.Add(new CombineInstance{mesh=dash,transform=Matrix4x4.identity});
            }
            if(combine.Count>0){var m=new Mesh();m.CombineMeshes(combine.ToArray(),true,true);foreach(var c in combine)Object.DestroyImmediate(c.mesh);MeshObject("Marcas centrales gastadas",Asset(m,"Marcas"+r+".asset"),ivory,group.transform);}
        }
        // Existing generated trees must not obstruct the new connections to the original map.
        var oldForest=scene.GetRootGameObjects().First(g=>g.name.StartsWith("EXTERIOR - Bosque")).transform.Find("03 - Bosques");
        foreach(Transform tree in oldForest)
        {
            var p=tree.position;if(Protected(p.x,p.z)||RoadDistance(p.x,p.z)>8)continue;
            for(int k=0;k<12&&RoadDistance(p.x,p.z)<10;k++)p+=Vector3.left*3;
            p.y=Ground(p);tree.position=p;
        }
    }
    static void Text(string text,Vector3 pos,Transform parent,float size=1)
    {
        var g=Group("Rótulo · "+text,parent);g.transform.position=pos;g.transform.rotation=Quaternion.Euler(0,180,0);
        var t=g.AddComponent<TextMeshPro>();t.font=font;t.text=text;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.color=new Color(.85f,.84f,.72f);t.rectTransform.sizeDelta=new Vector2(8,2);t.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    static void PersistSceneMeshes(GameObject clone)
    {
        foreach(var filter in clone.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!filter.sharedMesh||!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(filter.sharedMesh)))continue;
            var old=filter.sharedMesh;var mesh=Asset(Object.Instantiate(old),"Arquitectura_"+old.GetEntityId().ToString().Replace(":","_")+".asset");filter.sharedMesh=mesh;
            foreach(var col in clone.GetComponentsInChildren<MeshCollider>(true))if(col.sharedMesh==old)col.sharedMesh=mesh;
        }
    }
    static void BuildSites()
    {
        var colony=scene.GetRootGameObjects().First(g=>g.name.StartsWith("DISENO - Colonia"));
        string[] templates={"05 - Almacen de expediciones","07 - Taller de carretera en ruinas","06 - Patio de chatarra"};
        var stationSource=Object.FindObjectsByType<ScrapChargingStation>().First(x=>x.name=="Refugio del Taller").gameObject;
        var items=AssetDatabase.FindAssets("t:ScrapUpgradeItem").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ScrapUpgradeItem>).Where(i=>i&&i.inventoryModel&&i.kind!=ScrapItemKind.Ability&&i.rarity<=ScrapRarity.Rare).OrderBy(i=>i.id).ToArray();
        if(items.Length<3)throw new InvalidOperationException("Faltan materiales de mejora para poblar los sectores.");
        var sitesRoot=Group("02 · Sectores secundarios");world.sites=new ScrapHybridWorld.Site[Sites.Length];
        for(int s=0;s<Sites.Length;s++)
        {
            var p=Sites[s];var siteRoot=Group(Names[s],sitesRoot.transform);
            var site=new ScrapHybridWorld.Site{id="sector."+s,label=Names[s],position=p,variants=new GameObject[3]};world.sites[s]=site;
            Box("Explanada recuperada",p+Vector3.down*.13f,new Vector3(45,.26f,38),concrete,siteRoot.transform);
            for(int v=0;v<3;v++)
            {
                var source=colony.transform.Find(templates[v]);if(!source)throw new InvalidOperationException("No existe "+templates[v]);
                var clone=Object.Instantiate(source.gameObject,siteRoot.transform);clone.name="Variante "+v+" · "+source.name;
                foreach(var component in clone.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(component);
                foreach(var light in clone.GetComponentsInChildren<Light>(true))Object.DestroyImmediate(light);
                foreach(var audio in clone.GetComponentsInChildren<AudioSource>(true))Object.DestroyImmediate(audio);
                var renderers=clone.GetComponentsInChildren<Renderer>(true);var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                clone.transform.position+=new Vector3(p.x-bounds.center.x,-.18f-bounds.min.y,p.z-bounds.center.z);
                PersistSceneMeshes(clone);var tag=clone.AddComponent<ScrapHybridVariant>();tag.site=s;tag.variant=v;site.variants[v]=clone;
                // A visible cache at the entrance makes each outpost worth investigating, without copying mission state.
                var workbench=Group("Banco de recuperación",clone.transform);var bench=p+new Vector3(12,0,-15);
                Box("Tablero de banco",bench+Vector3.up*.72f,new Vector3(2.6f,.18f,1),ochre,workbench.transform);
                foreach(float x in new[]{-.9f,.9f})Box("Pata",bench+new Vector3(x,.32f,0),new Vector3(.15f,.64f,.7f),stone,workbench.transform);
                for(int k=0;k<3;k++)
                {
                    var item=items[(s*5+v*3+k)%items.Length];var pickup=Group("Material · "+item.displayName,clone.transform);pickup.transform.position=bench+new Vector3((k-1)*.72f,1.02f,0);
                    var visual=Object.Instantiate(item.inventoryModel,pickup.transform);visual.name="Modelo";visual.transform.localPosition=Vector3.zero;
                    foreach(var c in visual.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
                    foreach(var c in visual.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(c);
                    var rr=visual.GetComponentsInChildren<Renderer>();if(rr.Length>0){var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);float size=Mathf.Max(b.size.x,b.size.y,b.size.z);visual.transform.localScale*=.36f/Mathf.Max(.01f,size);var b2=rr[0].bounds;foreach(var r in rr)b2.Encapsulate(r.bounds);visual.transform.position+=pickup.transform.position-b2.center;}
                    var pick=pickup.AddComponent<ScrapUpgradePickup>();pick.item=item;pick.quantity=1;pickup.AddComponent<ScrapPersistentId>().id="hybrid.site"+s+".v"+v+".loot"+k;
                }
                clone.SetActive(v==0);
            }
            // Signs face the approach from the road, retaining weathered industrial colours.
            Box("Poste de señal",p+new Vector3(-14,1.3f,-20),new Vector3(.16f,2.6f,.16f),stone,siteRoot.transform);
            Box("Panel de destino",p+new Vector3(-14,2.2f,-20),new Vector3(7.5f,1.25f,.15f),stone,siteRoot.transform);
            Text(Names[s],p+new Vector3(-14,2.2f,-20.09f),siteRoot.transform,.65f);
        }
        var charging=Group("03 · Recarga para viajes largos");
        var chargers=new[]{Sites[0]+new Vector3(-18,0,-17),Sites[1]+new Vector3(-18,0,-17),Sites[2]+new Vector3(-18,0,-17),Sites[3]+new Vector3(-18,0,-17),Sites[5]+new Vector3(-18,0,-17),new Vector3(543,0,-171),new Vector3(335,0,-373),new Vector3(-130,0,-110),new Vector3(-20,0,-300)};
        for(int i=0;i<chargers.Length;i++)
        {
            var p=chargers[i];p.y=Ground(p);
            var g=Object.Instantiate(stationSource,charging.transform);g.name="Recarga exterior · "+i;g.transform.position=p;
            foreach(var id in g.GetComponentsInChildren<ScrapPersistentId>(true))Object.DestroyImmediate(id);
            PersistSceneMeshes(g);
        }
    }
    static Mesh Boulder()
    {
        var vertices=new List<Vector3>();var triangles=new List<int>();
        var rings=new[]{new Vector3(0,1,0),new Vector3(0,-.2f,0)};
        for(int i=0;i<7;i++)
        {
            float a=i*Mathf.PI*2/7,b=(i+1)*Mathf.PI*2/7;
            var p=new Vector3(Mathf.Cos(a),.15f+(i%2)*.12f,Mathf.Sin(a));var q=new Vector3(Mathf.Cos(b),.15f+((i+1)%2)*.12f,Mathf.Sin(b));
            foreach(var pole in rings){int k=vertices.Count;if(pole.y>0){vertices.Add(p);vertices.Add(pole);vertices.Add(q);}else{vertices.Add(q);vertices.Add(pole);vertices.Add(p);}triangles.Add(k);triangles.Add(k+1);triangles.Add(k+2);}
        }
        var m=new Mesh{name="Roca facetada"};m.SetVertices(vertices);m.SetTriangles(triangles,0);m.RecalculateNormals();return Asset(m,"Roca facetada.asset");
    }
    static void BuildNature()
    {
        var trees=new GameObject[12];var palette=AssetDatabase.LoadAssetAtPath<Material>("Assets/World/LowPolyNature/VegetationPalette.mat");
        for(int i=0;i<12;i++)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cartoon low poly tree/Prefabs/tree"+(i+1).ToString("00")+".prefab");
            var instance=Object.Instantiate(source);foreach(var r in instance.GetComponentsInChildren<Renderer>(true)){r.sharedMaterials=r.sharedMaterials.Select(_=>palette).ToArray();r.renderingLayerMask=3;}
            foreach(var col in instance.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(col);
            trees[i]=PrefabUtility.SaveAsPrefabAsset(instance,Folder+"/Arbol_"+(i+1).ToString("00")+".prefab");Object.DestroyImmediate(instance);
        }
        var nature=Group("04 · Bosques, cantera y humedal");var cells=new List<ScrapHybridWorld.VegetationCell>();var random=new System.Random(293731);
        var rockMesh=Boulder();float Rand(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        var wind=new List<ScrapEnvironmentalMotion.Element>();
        int treeCount=0,rockCount=0;
        for(int cz=0;cz<10;cz++)for(int cx=0;cx<11;cx++)
        {
            var center=Origin+new Vector3(45+cx*80,0,45+cz*80);var cell=Group("Bosquete "+cx+"_"+cz,nature.transform);
            for(int t=0;t<10;t++)
            {
                var p=center+new Vector3(Rand(-38,38),0,Rand(-38,38));
                // Preserve everything already authored inside the original terrain rectangle.
                if(p.x> -40&&p.x<460&&p.z> -230&&p.z<170)continue;
                if(RoadDistance(p.x,p.z)<13||SiteDistance(p.x,p.z)<12)continue;
                p.y=Ground(p);int biome=Biome(p.x,p.z);
                if(biome==2&&random.NextDouble()<.65)
                {
                    var rock=MeshObject("Afloramiento de cantera",rockMesh,stone,cell.transform);rock.transform.position=p;rock.transform.localScale=new Vector3(Rand(2,5),Rand(2,6),Rand(2,5));rock.transform.rotation=Quaternion.Euler(0,Rand(0,360),0);rock.AddComponent<MeshCollider>().sharedMesh=rockMesh;rockCount++;continue;
                }
                int index=biome==0?new[]{6,9,10}[random.Next(3)]:biome==3?new[]{2,4,8}[random.Next(3)]:random.Next(12);
                var tree=(GameObject)PrefabUtility.InstantiatePrefab(trees[index],cell.transform);tree.transform.position=p;
                var rr=tree.GetComponentsInChildren<Renderer>();var bounds=rr[0].bounds;foreach(var r in rr)bounds.Encapsulate(r.bounds);
                tree.transform.localScale*=Rand(5,11)/Mathf.Max(.1f,bounds.size.y);tree.transform.rotation=Quaternion.Euler(0,Rand(0,360),0);
                bounds=rr[0].bounds;foreach(var r in rr)bounds.Encapsulate(r.bounds);tree.transform.position+=Vector3.up*(p.y-bounds.min.y-.06f);
                var trunk=Group("Colisión del tronco",tree.transform);var capsule=trunk.AddComponent<CapsuleCollider>();capsule.center=Vector3.up*.3f;capsule.height=.6f;capsule.radius=.035f;
                treeCount++;if(treeCount%3==0)wind.Add(new ScrapEnvironmentalMotion.Element{target=tree.transform,motion=ScrapEnvironmentalMotion.Motion.TreeWind,phase=Rand(0,20)});
            }
            // Low-poly reeds and fern fans are batched per cell, with no grass colliders.
            var verts=new List<Vector3>();var tris=new List<int>();
            for(int f=0;f<28;f++)
            {
                var p=center+new Vector3(Rand(-40,40),0,Rand(-40,40));if(p.x> -40&&p.x<460&&p.z> -230&&p.z<170)continue;
                if(RoadDistance(p.x,p.z)<5||SiteDistance(p.x,p.z)<7)continue;p.y=Ground(p)+.02f;
                for(int b=0;b<5;b++)
                {
                    float angle=Rand(0,Mathf.PI*2);var side=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));float height=Biome(p.x,p.z)==3?Rand(.8f,1.6f):Rand(.3f,.7f);
                    int k=verts.Count;verts.Add(p-side*.14f);verts.Add(p+Vector3.up*height+side*.2f);verts.Add(p+side*.14f);tris.Add(k);tris.Add(k+1);tris.Add(k+2);tris.Add(k+2);tris.Add(k+1);tris.Add(k);
                }
            }
            if(verts.Count>0){var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();MeshObject("Helechos y sotobosque",Asset(mesh,"Sotobosque_"+cx+"_"+cz+".asset"),Biome(center.x,center.z)==3?reed:fern,cell.transform);}
            cells.Add(new ScrapHybridWorld.VegetationCell{root=cell,center=center,radius=58});
        }
        world.vegetation=cells.ToArray();
        var motion=nature.AddComponent<ScrapEnvironmentalMotion>();var so=new SerializedObject(motion);var array=so.FindProperty("elements");array.arraySize=wind.Count;
        for(int i=0;i<wind.Count;i++){var e=array.GetArrayElementAtIndex(i);e.FindPropertyRelative("target").objectReferenceValue=wind[i].target;e.FindPropertyRelative("motion").enumValueIndex=(int)wind[i].motion;e.FindPropertyRelative("phase").floatValue=wind[i].phase;}so.ApplyModifiedPropertiesWithoutUndo();
        var pond=GameObject.CreatePrimitive(PrimitiveType.Cylinder);pond.name="Lámina de agua entre juncos";pond.transform.SetParent(root.transform,false);pond.transform.position=new Vector3(455,-.07f,-302);pond.transform.localScale=new Vector3(75,.02f,35);pond.GetComponent<Renderer>().sharedMaterial=water;Object.DestroyImmediate(pond.GetComponent<Collider>());
        File.WriteAllText("Library/SCRAP_QA/map-expansion-counts.txt","Árboles nuevos: "+treeCount+"\nRocas nuevas: "+rockCount+"\nCeldas: "+cells.Count);
    }
}
#endif



