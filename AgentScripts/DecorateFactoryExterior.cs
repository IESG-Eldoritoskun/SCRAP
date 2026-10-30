using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class DecorateFactoryExterior
{
    const string Folder="Assets/ExteriorUpgrade";
    const string RootName="DISENO - Colonia industrial abandonada";
    static readonly Dictionary<string,Mesh> MeshCache=new Dictionary<string,Mesh>();
    static readonly List<Bounds> Lots=new List<Bounds>();
    static readonly List<Vector2[]> Roads=new List<Vector2[]>();
    static readonly List<Bounds> Reserved=new List<Bounds>();
    static Terrain terrain;
    static Transform root;
    static Material concrete,plaster,brick,asphalt,roof,red,blue,ivory,glass,steel,rust,wood,rubber,grass,ochre;
    static System.Random random;

    public static object Main()
    {
        if(EditorApplication.isPlaying||EditorApplication.isCompiling)throw new InvalidOperationException("Stop Play first.");
        if(Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Save current scene changes first.");
        Ensure(Folder);foreach(var dir in new[]{"Materials","Meshes","Textures","Terrain"})Ensure(Folder+"/"+dir);
        var setup=EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Exterior_Fabrica.unity");
            if(scene.GetRootGameObjects().Any(g=>g.name==RootName))throw new InvalidOperationException("This exterior design is already present; edit its existing groups instead of duplicating it.");
            terrain=UnityEngine.Object.FindAnyObjectByType<Terrain>();if(!terrain)throw new InvalidOperationException("Exterior terrain missing.");
            random=new System.Random(71429);Lots.Clear();Roads.Clear();Reserved.Clear();MeshCache.Clear();Sites.Clear();buildingCount=0;vehicleCount=0;
            foreach(var r in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).Where(r=>r.name=="Camino de concreto"))
            {
                Vector3 a=r.transform.TransformPoint(new Vector3(0,0,-.5f)),b=r.transform.TransformPoint(new Vector3(0,0,.5f));
                Roads.Add(new[]{new Vector2(a.x,a.z),new Vector2(b.x,b.z)});
            }
            Reserved.Add(new Bounds(new Vector3(13.4f,0,0),new Vector3(34,30,30)));
            Reserved.Add(new Bounds(new Vector3(200,0,90),new Vector3(31,30,35)));
            Reserved.Add(new Bounds(new Vector3(190,0,-150),new Vector3(31,30,41)));
            Reserved.Add(new Bounds(new Vector3(420,0,1.4125f),new Vector3(31,30,31)));
            foreach(var t in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="Cargador"))
                Reserved.Add(new Bounds(t.position,new Vector3(8,30,8)));
            Materials();
            root=new GameObject(RootName).transform;
            Site gate=SiteAt("01 - Caseta de acceso",new Vector2(51,16),new Vector2(14,13));
            House(gate,new Vector3(0,0,0),6.5f,6,3.2f,ivory,false);Fence(gate.transform,new Vector3(-5,0,3),new Vector3(5,0,3));Car(gate.transform,new Vector3(4,0,-3),15,0,blue);
            Site village=SiteAt("02 - Viviendas de trabajadores",new Vector2(120,24),new Vector2(51,19));
            for(int i=0;i<3;i++){House(village,new Vector3((i-1)*16,0,1),9,7.5f,3.5f,i==1?brick:plaster,i==2);Car(village.transform,new Vector3((i-1)*16+4,0,-6),i*17-12,i%3,i==1?red:ivory);}
            Site parking=SiteAt("03 - Estacionamiento clausurado",new Vector2(154,-21),new Vector2(26,18));
            for(int i=0;i<5;i++){Car(parking.transform,new Vector3(-9+i*4.3f,0,-1),i%2==0?12:-8,i%3,i%2==0?blue:red);Box(parking.transform,"Linea de estacionamiento gastada",new Vector3(-11+i*4.3f,.025f,-1),new Vector3(.08f,.015f,6),ochre);}
            Fence(parking.transform,new Vector3(-12,0,7),new Vector3(12,0,7));
            Site admin=SiteAt("04 - Bloque administrativo",new Vector2(150,66),new Vector2(23,20));Block(admin,14,12,3);
            Site depot=SiteAt("05 - Almacen de expediciones",new Vector2(174,145),new Vector2(35,25));Warehouse(depot,27,17,8);
            Site scrap=SiteAt("06 - Patio de chatarra",new Vector2(246,-149),new Vector2(37,27));
            Warehouse(scrap,15,10,5,new Vector3(7,0,6));
            Prefab(scrap.transform,"Assets/Prefabs/env/truck_trailer_prefab.prefab",new Vector3(-8,0,5),3.5f,80);
            for(int i=0;i<3;i++)Car(scrap.transform,new Vector3(-11+i*5.2f,0,-7),i*28-20,i%3,rust);
            Fence(scrap.transform,new Vector3(-17,0,12),new Vector3(-17,0,-11));Fence(scrap.transform,new Vector3(-17,0,12),new Vector3(17,0,12));
            Site repair=SiteAt("07 - Taller de carretera en ruinas",new Vector2(129,-185),new Vector2(28,22));Warehouse(repair,19,12,5.6f);Car(repair.transform,new Vector3(-8,0,-8),78,2,ivory);
            Site apartments=SiteAt("08 - Residencias abandonadas",new Vector2(264,17),new Vector2(43,23));
            Block(apartments,14,12,3,new Vector3(-11,0,0));Block(apartments,13,11,4,new Vector3(11,0,1));Car(apartments.transform,new Vector3(1,0,-8),20,0,red);
            Site logistics=SiteAt("09 - Nave de mantenimiento",new Vector2(330,-17),new Vector2(38,24));Warehouse(logistics,29,15,7.5f);
            Prefab(logistics.transform,"Assets/Prefabs/env/truck_trailer_prefab.prefab",new Vector3(13,0,-8),3.2f,90);
            Site substation=SiteAt("10 - Edificio de control desocupado",new Vector2(373,25),new Vector2(25,22));Block(substation,14,12,2);Car(substation.transform,new Vector3(-9,0,-7),-20,1,blue);
            foreach(var lot in Sites)
            {
                Clutter(lot);Walkway(lot);
                foreach(var r in lot.transform.GetComponentsInChildren<Renderer>())r.renderingLayerMask=2;
            }
            int cleared=ClearVegetation(scene);
            UpgradeTerrain();UpgradeExisting(scene);ExteriorLight();
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            System.IO.File.WriteAllText("Temp/exterior-design-sites.json",Newtonsoft.Json.JsonConvert.SerializeObject(Sites.Select(s=>new{name=s.transform.name,center=new[]{s.center.x,s.y,s.center.y},size=new[]{s.size.x,s.size.y}}),Newtonsoft.Json.Formatting.Indented));
            return new{sites=Sites.Count,buildings=buildingCount,vehicles=vehicleCount,clearedVegetation=cleared,renderers=root.GetComponentsInChildren<Renderer>().Length,terrain=AssetDatabase.GetAssetPath(terrain.terrainData)};
        }
        finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
    }
    static readonly List<Site> Sites=new List<Site>();static int buildingCount,vehicleCount;
    class Site{public Transform transform;public Vector2 center,size;public float y;}
    static void Ensure(string p){if(AssetDatabase.IsValidFolder(p))return;string parent=System.IO.Path.GetDirectoryName(p).Replace('\\','/');Ensure(parent);AssetDatabase.CreateFolder(parent,System.IO.Path.GetFileName(p));}
    static float Height(float x,float z)=>terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y;
    static float Distance(Vector2 p,Vector2 a,Vector2 b){var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.01f,d.sqrMagnitude)));}
    static Vector2 NearestRoad(Vector2 p)
    {Vector2 best=p;float distance=float.MaxValue;foreach(var r in Roads){var d=r[1]-r[0];var q=r[0]+d*Mathf.Clamp01(Vector2.Dot(p-r[0],d)/d.sqrMagnitude);float v=(q-p).sqrMagnitude;if(v<distance){distance=v;best=q;}}return best;}
    static bool Free(Vector2 c,Vector2 size)
    {
        var b=new Bounds(new Vector3(c.x,0,c.y),new Vector3(size.x+7.5f,30,size.y+7.5f));
        if(c.x-size.x/2<-35||c.x+size.x/2>455||c.y-size.y/2<-225||c.y+size.y/2>165)return false;
        if(Lots.Any(l=>l.Intersects(b))||Reserved.Any(l=>l.Intersects(b)))return false;
        foreach(var r in Roads)for(float t=0;t<=1;t+=1f/Mathf.Max(2,Vector2.Distance(r[0],r[1])))
        {var p=Vector2.Lerp(r[0],r[1],t);if(b.Contains(new Vector3(p.x,0,p.y)))return false;}
        return true;
    }
    static Site SiteAt(string name,Vector2 desired,Vector2 size)
    {
        Vector2 chosen=desired;bool found=false;
        for(int ring=0;ring<=9&&!found;ring++)for(int k=0;k<(ring==0?1:16)&&!found;k++)
        {float angle=k*Mathf.PI/8;var p=desired+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*ring*5;if(Free(p,size)){chosen=p;found=true;}}
        if(!found)throw new InvalidOperationException("No clear site for "+name);
        float y=Height(chosen.x,chosen.y);
        var t=new GameObject(name).transform;t.SetParent(root,false);t.position=new Vector3(chosen.x,y,chosen.y);
        var s=new Site{transform=t,center=chosen,size=size,y=y};Sites.Add(s);Lots.Add(new Bounds(t.position,new Vector3(size.x+3,30,size.y+3)));
        Box(t,"Patio de asfalto agrietado",new Vector3(0,-.12f,0),new Vector3(size.x,.24f,size.y),asphalt,true);
        for(int side=-1;side<=1;side+=2)Box(t,"Bordillo deteriorado",new Vector3(side*(size.x/2+.1f),.05f,0),new Vector3(.24f,.24f,size.y),concrete,true);
        return s;
    }
    static Material Mat(string name,string tex,string normal,Color tint,float metallic=0,float smooth=.2f)
    {
        string p=Folder+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}
        m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smooth);
        if(tex!=null)m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
        if(normal!=null){m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.65f);}
        m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
    }
    static void Materials()
    {
        GenerateTexture("Brick",true);GenerateTexture("Asphalt",false);GenerateTexture("ForestGround",false);
        string cement="Assets/Textures/concrete/smeared_cement_wall/smeared_cement_wall",scratch="Assets/Textures/metal/painted_metal_scratched/painted_metal_scratched",chip="Assets/Textures/metal/painted_metal_chipped/painted_metal_chipped";
        concrete=Mat("Hormigon erosionado",cement+"_base.png",cement+"_normal.png",new Color(.7f,.69f,.61f));
        plaster=Mat("Enlucido abandonado","Assets/Textures/wall/smooth_plaster/smooth_plaster_base.png","Assets/Textures/wall/smooth_plaster/smooth_plaster_normal.png",new Color(.69f,.67f,.55f));
        brick=Mat("Ladrillo viejo",Folder+"/Textures/Brick_Albedo.png",Folder+"/Textures/Brick_Normal.png",Color.white);
        asphalt=Mat("Asfalto con fisuras",Folder+"/Textures/Asphalt_Albedo.png",Folder+"/Textures/Asphalt_Normal.png",Color.white);
        roof=Mat("Chapa de cubierta oxidada",chip+"_darkGrey_base.png",chip+"_normal.png",new Color(.6f,.48f,.34f),.15f,.23f);
        red=Mat("Pintura roja desvaida",scratch+"_beige_base.png",scratch+"_normal.png",new Color(.64f,.28f,.19f),.12f,.28f);
        blue=Mat("Pintura azul desvaida",chip+"_blue_base.png",chip+"_normal.png",new Color(.63f,.76f,.77f),.12f,.3f);
        ivory=Mat("Esmalte marfil viejo",scratch+"_beige_base.png",scratch+"_normal.png",new Color(.76f,.73f,.6f),.1f,.24f);
        glass=Mat("Cristales sucios",null,scratch+"_normal.png",new Color(.055f,.095f,.1f),.15f,.72f);
        steel=Mat("Acero galvanizado",chip+"_darkGrey_base.png",chip+"_normal.png",new Color(.5f,.54f,.51f),.25f,.38f);
        rust=Mat("Oxido y metal expuesto",scratch+"_beige_base.png",chip+"_normal.png",new Color(.39f,.17f,.075f),.12f,.12f);
        wood=Mat("Tablas humedas","Assets/Textures/wood/aged_maple_wood/aged_maple_wood_base.png","Assets/Textures/wood/aged_maple_wood/aged_maple_wood_normal.png",new Color(.62f,.54f,.38f));
        rubber=Mat("Neumatico envejecido",null,null,new Color(.025f,.029f,.027f),0,.13f);
        grass=Mat("Hierba de solar",null,null,new Color(.17f,.22f,.085f),0,.08f);
        ochre=Mat("Marca de patio gastada",scratch+"_beige_base.png",scratch+"_normal.png",new Color(.64f,.43f,.15f));
    }
    static void GenerateTexture(string name,bool brickPattern)
    {
        string file=Folder+"/Textures/"+name+"_Albedo.png";if(System.IO.File.Exists(file))return;
        const int n=512;var colors=new Color[n*n];var heights=new float[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float noise=Mathf.PerlinNoise(x*.055f,y*.055f),fine=(Hash(x,y)%1000)/1000f;
            if(brickPattern)
            {
                int row=y/24,xx=(x+(row%2)*32)%64,yy=y%24;
                float edge=Mathf.Min(Mathf.Min(xx,63-xx),Mathf.Min(yy,23-yy));float bevel=Mathf.Clamp01((edge-1)/3f);
                float tint=.73f+(Hash((x+(row%2)*32)/64,row)%100)/300f;
                var face=new Color(.35f,.18f,.115f)*tint*(.8f+.2f*noise+.12f*fine);
                colors[y*n+x]=Color.Lerp(new Color(.20f,.205f,.18f),face,bevel);heights[y*n+x]=bevel*.8f+noise*.1f;
            }
            else
            {
                float u=x/(float)n,v=y/(float)n;float first=10,second=10;
                for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++)
                {
                    int gx=Mathf.FloorToInt(u*7)+a,gy=Mathf.FloorToInt(v*7)+b;
                    float px=(gx+.2f+(Hash((gx+7)%7,(gy+7)%7)%600)/1000f)/7f;
                    float py=(gy+.2f+(Hash((gy+7)%7,(gx+7)%7)%600)/1000f)/7f;
                    float d=(new Vector2(u-px,v-py)).magnitude;if(d<first){second=first;first=d;}else if(d<second)second=d;
                }
                float crack=1-Mathf.SmoothStep(.001f,.008f,second-first);
                float value=(.14f+.07f*noise+.035f*fine)*(1-crack*.8f);
                colors[y*n+x]=name=="ForestGround"?new Color(.13f+.06f*noise,.16f+.065f*noise,.075f+.04f*noise)*(.85f+.15f*fine):new Color(value*.94f,value,value*.97f);
                heights[y*n+x]=name=="ForestGround"?.35f+noise*.15f+fine*.04f:.5f+fine*.05f-crack*.3f;
            }
        }
        SaveTexture(file,colors,false);
        var normals=new Color[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {float dx=heights[y*n+(x+1)%n]-heights[y*n+(x+n-1)%n],dy=heights[((y+1)%n)*n+x]-heights[((y+n-1)%n)*n+x];var v=new Vector3(-dx*2,-dy*2,1).normalized;normals[y*n+x]=new Color(v.x*.5f+.5f,v.y*.5f+.5f,v.z*.5f+.5f);}
        SaveTexture(Folder+"/Textures/"+name+"_Normal.png",normals,true);
    }
    static uint Hash(int x,int y){unchecked{uint h=(uint)(x*374761393+y*668265263);h=(h^(h>>13))*1274126177;return h^(h>>16);}}
    static void SaveTexture(string path,Color[] pixels,bool normal)
    {
        var t=new Texture2D(512,512,TextureFormat.RGB24,false,normal);t.SetPixels(pixels);t.Apply();System.IO.File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.wrapMode=TextureWrapMode.Repeat;
        importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=!normal;importer.SaveAndReimport();
    }
    static Transform Group(Transform parent,string name,Vector3 p=default,float yaw=0)
    {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=p;t.localRotation=Quaternion.Euler(0,yaw,0);return t;}
    static GameObject Box(Transform parent,string name,Vector3 p,Vector3 size,Material material,bool solid=false,Vector3 angles=default)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=size;g.transform.localRotation=Quaternion.Euler(angles);
        var r=g.GetComponent<Renderer>();r.sharedMaterial=material;r.renderingLayerMask=2;
        if(!solid)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());PhysicalUV(g.GetComponent<MeshFilter>());g.isStatic=true;return g;
    }
    static void PhysicalUV(MeshFilter mf)
    {
        if(AssetDatabase.GetAssetPath(mf.sharedMesh).StartsWith(Folder))return;
        var scale=mf.transform.lossyScale;string key=Hash128.Compute(mf.sharedMesh.name+scale.ToString("F2")).ToString();
        if(!MeshCache.TryGetValue(key,out var mesh))
        {
            string path=Folder+"/Meshes/UV_"+key+".asset";mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh)
            {
                mesh=UnityEngine.Object.Instantiate(mf.sharedMesh);mesh.name="ExteriorUV_"+mf.sharedMesh.name;
                var vertices=mesh.vertices;var normals=mesh.normals;var uv=new Vector2[vertices.Length];
                for(int i=0;i<uv.Length;i++){var p=Vector3.Scale(vertices[i],scale);var n=normals[i];uv[i]=(Mathf.Abs(n.y)>.7f?new Vector2(p.x,p.z):Mathf.Abs(n.x)>.7f?new Vector2(p.z,p.y):new Vector2(p.x,p.y))*.5f;}
                mesh.uv=uv;mesh.RecalculateTangents();AssetDatabase.CreateAsset(mesh,path);
            }
            MeshCache[key]=mesh;
        }
        mf.sharedMesh=mesh;
    }
    static void Beam(Transform parent,string name,Vector3 a,Vector3 b,float width,Material material)
    {
        var g=Box(parent,name,(a+b)/2,new Vector3(width,width,(b-a).magnitude),material);g.transform.localRotation=Quaternion.LookRotation(b-a);
    }
    static Mesh MeshAsset(string name,List<Vector3> vertices,List<int> triangles)
    {
        string path=Folder+"/Meshes/"+name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh)return mesh;
        mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
        var normals=mesh.normals;var uv=new Vector2[vertices.Count];for(int i=0;i<uv.Length;i++){var p=vertices[i];var n=normals[i];uv[i]=(Mathf.Abs(n.y)>.6f?new Vector2(p.x,p.z):Mathf.Abs(n.x)>.6f?new Vector2(p.z,p.y):new Vector2(p.x,p.y))*.5f;}
        mesh.uv=uv;mesh.RecalculateTangents();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    static void Face(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {int i=v.Count;v.AddRange(new[]{a,b,c,d});t.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});}
    static GameObject Geometry(Transform parent,string name,Mesh mesh,Material material)
    {var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.renderingLayerMask=2;g.isStatic=true;return g;}
    static void Window(Transform parent,Vector3 p,float width=1.6f,float height=1.4f,float yaw=0,bool boarded=false)
    {
        var t=Group(parent,"Ventana abandonada",p,yaw);
        Box(t,"Hueco oscuro",Vector3.zero,new Vector3(width+.17f,height+.17f,.13f),steel);
        Box(t,"Cristal sucio",new Vector3(0,0,-.09f),new Vector3(width,height,.04f),glass);
        Box(t,"Montante central",new Vector3(0,0,-.13f),new Vector3(.06f,height,.07f),ivory);
        Box(t,"Travesano",new Vector3(0,0,-.13f),new Vector3(width,.06f,.07f),ivory);
        Box(t,"Alfeizar",new Vector3(0,-height/2-.1f,-.1f),new Vector3(width+.35f,.14f,.35f),concrete);
        if(boarded)for(int i=-1;i<=1;i++)Box(t,"Tablon de cierre",new Vector3(0,i*.33f,-.21f),new Vector3(width+.22f,.18f,.09f),wood,false,new Vector3(0,0,i*7));
        else{Beam(t,"Grieta en cristal",new Vector3(-.3f,.45f,-.12f),new Vector3(.14f,-.05f,-.12f),.018f,rubber);Beam(t,"Grieta en cristal",new Vector3(.14f,-.05f,-.12f),new Vector3(.5f,-.25f,-.12f),.012f,rubber);}
    }
    static void Door(Transform t,Vector3 p)
    {
        Box(t,"Marco de puerta",p,new Vector3(1.4f,2.5f,.2f),steel);
        Box(t,"Puerta tapiada",p+new Vector3(0,-.05f,-.13f),new Vector3(1.15f,2.25f,.08f),wood);
        foreach(float a in new[]{-28f,28f})Box(t,"Travesano de cierre",p+new Vector3(0,.1f,-.21f),new Vector3(1.2f,.18f,.1f),wood,false,new Vector3(0,0,a));
        Box(t,"Escalon de acceso",p+new Vector3(0,-1.16f,-.5f),new Vector3(1.8f,.23f,1),concrete);
    }
    static void House(Site site,Vector3 offset,float width,float depth,float height,Material facade,bool damaged)
    {
        buildingCount++;var t=Group(site.transform,"Vivienda obrera abandonada",offset);
        Box(t,"Cuerpo de vivienda",new Vector3(0,height/2,0),new Vector3(width,height,depth),facade,true);
        Box(t,"Zocalo de cimentacion",new Vector3(0,.35f,0),new Vector3(width+.1f,.7f,depth+.1f),concrete);
        Door(t,new Vector3(0,1.25f,-depth/2-.12f));
        Window(t,new Vector3(-width*.3f,2,-depth/2-.1f),1.5f,1.35f,0,true);
        Window(t,new Vector3(width*.3f,2,-depth/2-.1f),1.5f,1.35f,0,false);
        Window(t,new Vector3(-width/2-.1f,2,1),1.5f,1.3f,90,true);
        Window(t,new Vector3(width/2+.1f,2,-1),1.5f,1.3f,-90,false);
        var v=new List<Vector3>();var tri=new List<int>();float w=width/2+.5f,d=depth/2+.45f,h=height+1.65f;
        Face(v,tri,new Vector3(-w,height,-d),new Vector3(-w,height,d),new Vector3(0,h,d),new Vector3(0,h,-d));
        if(!damaged)Face(v,tri,new Vector3(0,h,-d),new Vector3(0,h,d),new Vector3(w,height,d),new Vector3(w,height,-d));
        else{Face(v,tri,new Vector3(0,h,-d),new Vector3(0,h,d*.1f),new Vector3(w,height,d*.1f),new Vector3(w,height,-d));}
        int n=v.Count;v.AddRange(new[]{new Vector3(-width/2,height,-depth/2),new Vector3(0,h-.15f,-depth/2),new Vector3(width/2,height,-depth/2)});tri.AddRange(new[]{n,n+1,n+2});
        Geometry(t,"Cubierta de chapa con cumbrera",MeshAsset("Gable_"+width+"_"+depth+"_"+damaged,v,tri),roof);
        for(float z=-d;z<=d;z+=1.1f){Beam(t,"Costilla de tejado",new Vector3(-w,height+.04f,z),new Vector3(0,h+.04f,z),.06f,steel);Beam(t,"Costilla de tejado",new Vector3(0,h+.04f,z),new Vector3(w,height+.04f,z),.06f,damaged?wood:steel);}
        Box(t,"Chimenea de ladrillo",new Vector3(-width*.25f,height+1.2f,depth*.2f),new Vector3(.65f,2,.75f),brick);
        Box(t,"Bajante oxidada",new Vector3(width/2+.08f,height/2,-depth/2-.15f),new Vector3(.09f,height,.09f),rust);
        Stains(t,width,depth,height);
    }
    static void Block(Site site,float width,float depth,int floors,Vector3 offset=default)
    {
        buildingCount++;var t=Group(site.transform,"Edificio desocupado de "+floors+" plantas",offset);float height=floors*3.25f;
        Box(t,"Mamposteria de ladrillo",new Vector3(0,height/2,0),new Vector3(width,height,depth),brick,true);
        foreach(int s in new[]{-1,1})Box(t,"Esquina de enlucido erosionado",new Vector3(s*(width/2-.55f),height/2,-depth/2-.06f),new Vector3(1.1f,height,.08f),plaster);
        for(int floor=0;floor<floors;floor++)
        {
            Box(t,"Forjado exterior",new Vector3(0,(floor+1)*3.25f,0),new Vector3(width+.32f,.22f,depth+.32f),concrete);
            for(int i=0;i<4;i++)Window(t,new Vector3((i-1.5f)*width/4,floor*3.25f+1.85f,-depth/2-.1f),1.65f,1.65f,0,(i+floor)%3==0);
            for(int i=0;i<3;i++){Window(t,new Vector3(-width/2-.1f,floor*3.25f+1.85f,(i-1)*depth/3),1.5f,1.65f,90,(i+floor)%2==0);Window(t,new Vector3(width/2+.1f,floor*3.25f+1.85f,(i-1)*depth/3),1.5f,1.65f,-90,(i+floor)%3==0);}
        }
        Door(t,new Vector3(0,1.25f,-depth/2-.15f));
        Box(t,"Coronacion del edificio",new Vector3(0,height+.35f,depth/2),new Vector3(width+.4f,.6f,.4f),plaster);
        foreach(float x in new[]{-width/2,width/2})Box(t,"Pretil",new Vector3(x,height+.35f,0),new Vector3(.4f,.6f,depth+.3f),plaster);
        Box(t,"Caseta en azotea",new Vector3(-width*.2f,height+.9f,depth*.18f),new Vector3(3,1.8f,2.5f),steel);
        Box(t,"Conducto exterior",new Vector3(width*.44f,height/2,-depth/2-.22f),new Vector3(.15f,height,.15f),rust);
        Stains(t,width,depth,height);
    }
    static void Warehouse(Site site,float width,float depth,float height,Vector3 offset=default)
    {
        buildingCount++;var t=Group(site.transform,"Nave industrial clausurada",offset);
        Box(t,"Nave de hormigon",new Vector3(0,height/2,0),new Vector3(width,height,depth),concrete,true);
        Box(t,"Cubierta de nave",new Vector3(0,height+.12f,0),new Vector3(width+.7f,.24f,depth+.7f),roof);
        for(float x=-width/2+.4f;x<width/2;x+=2.4f)Box(t,"Nervio de chapa",new Vector3(x,height*.66f,-depth/2-.13f),new Vector3(.08f,height*.65f,.13f),steel);
        Box(t,"Porton oxidado",new Vector3(0,2.1f,-depth/2-.16f),new Vector3(4.7f,4.2f,.16f),blue);
        for(int i=0;i<14;i++)Box(t,"Lama de porton",new Vector3(0,.2f+i*.29f,-depth/2-.27f),new Vector3(4.65f,.045f,.08f),steel);
        foreach(float x in new[]{-width*.32f,width*.32f})Window(t,new Vector3(x,height*.7f,-depth/2-.16f),2.6f,1.4f,0,false);
        Box(t,"Muelle de descarga",new Vector3(width*.3f,.38f,-depth/2-1),new Vector3(6,.76f,2),concrete,true);
        for(float x=-width/2;x<=width/2;x+=3.5f)Box(t,"Junta de cubierta",new Vector3(x,height+.29f,0),new Vector3(.07f,.09f,depth+.8f),rust);
        Stains(t,width,depth,height);
    }
    static void Stains(Transform t,float width,float depth,float height)
    {
        for(int i=0;i<7;i++)
        {float x=(i/6f-.5f)*width*.88f;Box(t,"Mancha de humedad y desconchado",new Vector3(x,.3f+(i%3)*.27f,-depth/2-.016f),new Vector3(.5f+(i%2)*.45f,.55f+(i%3)*.3f,.02f),i%2==0?concrete:rust);}
        for(int i=0;i<3;i++)Box(t,"Ladrillo expuesto",new Vector3(-width/2+.7f+i*.34f,1.2f+i*.14f,-depth/2-.028f),new Vector3(.32f,.14f,.03f),brick);
    }
    static Mesh CarBody(int type)
    {
        var v=new List<Vector3>();var t=new List<int>();var rings=new List<Vector3[]>();
        float[] zs={-2.3f,-1.9f,-.8f,.8f,1.85f,2.22f};
        for(int k=0;k<zs.Length;k++)
        {
            float w=k==0||k==zs.Length-1?.79f:.96f,lo=.35f,hi=k==0||k==zs.Length-1?.81f:.97f,b=.1f;
            rings.Add(new[]{new Vector3(-w+b,lo,zs[k]),new Vector3(-w,lo+b,zs[k]),new Vector3(-w,hi-b,zs[k]),new Vector3(-w+b,hi,zs[k]),new Vector3(w-b,hi,zs[k]),new Vector3(w,hi-b,zs[k]),new Vector3(w,lo+b,zs[k]),new Vector3(w-b,lo,zs[k])});
        }
        for(int k=0;k<rings.Count-1;k++)for(int i=0;i<8;i++)Face(v,t,rings[k][i],rings[k+1][i],rings[k+1][(i+1)%8],rings[k][(i+1)%8]);
        for(int i=1;i<7;i++){int n=v.Count;v.AddRange(new[]{rings[0][0],rings[0][i],rings[0][i+1]});t.AddRange(new[]{n,n+1,n+2});n=v.Count;v.AddRange(new[]{rings[rings.Count-1][0],rings[rings.Count-1][i+1],rings[rings.Count-1][i]});t.AddRange(new[]{n,n+1,n+2});}
        return MeshAsset("AbandonedCarBody_"+type,v,t);
    }
    static void Quad(Transform parent,string name,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Material material)
    {var v=new List<Vector3>();var t=new List<int>();Face(v,t,a,b,c,d);Face(v,t,d,c,b,a);Geometry(parent,name,MeshAsset(name+"_"+Hash128.Compute(a.ToString()+b.ToString()+c.ToString()+d.ToString()).ToString().Substring(0,10),v,t),material);}
    static Mesh GlassQuad(string name,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {var v=new List<Vector3>();var t=new List<int>();Face(v,t,a,b,c,d);Face(v,t,d,c,b,a);return MeshAsset(name,v,t);}
    public static object RefreshVehicleGlazing()
    {
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/Exterior_Fabrica.unity");
        if(!scene.isLoaded||scene.isDirty)throw new InvalidOperationException("Open and save Exterior_Fabrica first.");
        var design=scene.GetRootGameObjects().Single(g=>g.name==RootName);int count=0;
        foreach(var car in design.GetComponentsInChildren<Transform>().Where(t=>t.name=="Automovil abandonado"||t.name=="Furgoneta de servicio abandonada"||t.name=="Pickup oxidada abandonada"))
        {
            int type=car.name.StartsWith("Furgoneta")?1:car.name.StartsWith("Pickup")?2:0;
            float top=type==1?2.1f:1.62f,back=type==2?.25f:1.15f,roofBack=type==2?-.1f:.65f;
            foreach(var mf in car.GetComponentsInChildren<MeshFilter>())
            {
                if(mf.name=="Parabrisas sucio")mf.sharedMesh=GlassQuad("WindshieldDepth_"+type,new Vector3(-.72f,1.02f,-1.05f+.62f*.07f/(top-.95f)-.02f),new Vector3(-.64f,top-.08f,-.43f-.62f*.08f/(top-.95f)-.02f),new Vector3(.64f,top-.08f,-.43f-.62f*.08f/(top-.95f)-.02f),new Vector3(.72f,1.02f,-1.05f+.62f*.07f/(top-.95f)-.02f));
                if(mf.name=="Cristal lateral")
                {float x=Mathf.Sign(mf.sharedMesh.bounds.center.x),upper=.71f+.12f*.1f/(top-.95f)+.018f;mf.sharedMesh=GlassQuad("SideGlassDepth_"+type+"_"+x,new Vector3(x*.846f,1.01f,-.92f),new Vector3(x*upper,top-.1f,-.35f),new Vector3(x*upper,top-.1f,roofBack-.08f),new Vector3(x*.846f,1.01f,back-.1f));}
            }
            count++;
        }
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return new{vehicles=count};
    }
    static void Car(Transform parent,Vector3 p,float yaw,int type,Material paint)
    {
        vehicleCount++;var car=Group(parent,type==1?"Furgoneta de servicio abandonada":type==2?"Pickup oxidada abandonada":"Automovil abandonado",p,yaw);
        Geometry(car,"Carroceria abollada",CarBody(type),paint);
        float top=type==1?2.1f:1.62f,back=type==2?.25f:1.15f,roofBack=type==2?-.1f:.65f;
        var v=new List<Vector3>();var tri=new List<int>();
        Face(v,tri,new Vector3(-.83f,.95f,-1.05f),new Vector3(-.71f,top,-.43f),new Vector3(.71f,top,-.43f),new Vector3(.83f,.95f,-1.05f));
        Face(v,tri,new Vector3(-.71f,top,-.43f),new Vector3(-.71f,top,roofBack),new Vector3(.71f,top,roofBack),new Vector3(.71f,top,-.43f));
        Face(v,tri,new Vector3(-.71f,top,roofBack),new Vector3(-.83f,.95f,back),new Vector3(.83f,.95f,back),new Vector3(.71f,top,roofBack));
        foreach(float x in new[]{-1f,1f})Face(v,tri,new Vector3(x*.83f,.95f,back),new Vector3(x*.71f,top,roofBack),new Vector3(x*.71f,top,-.43f),new Vector3(x*.83f,.95f,-1.05f));
        var cabin=Geometry(car,"Cabina y pilares",MeshAsset("CarCabin_"+type,v,tri),paint);
        Quad(car,"Parabrisas sucio",new Vector3(-.72f,1.02f,-1.05f+.62f*.07f/(top-.95f)-.02f),new Vector3(-.64f,top-.08f,-.43f-.62f*.08f/(top-.95f)-.02f),new Vector3(.64f,top-.08f,-.43f-.62f*.08f/(top-.95f)-.02f),new Vector3(.72f,1.02f,-1.05f+.62f*.07f/(top-.95f)-.02f),glass);
        foreach(float x in new[]{-1f,1f})
        {
            float upper=.71f+.12f*.1f/(top-.95f)+.018f;
            Quad(car,"Cristal lateral",new Vector3(x*.846f,1.01f,-.92f),new Vector3(x*upper,top-.1f,-.35f),new Vector3(x*upper,top-.1f,roofBack-.08f),new Vector3(x*.846f,1.01f,back-.1f),glass);
            Box(car,"Marco de puerta",new Vector3(x*.97f,.75f,-.2f),new Vector3(.028f,.3f,1.4f),paint);
            Box(car,"Tirador de puerta",new Vector3(x*.995f,.95f,.27f),new Vector3(.055f,.045f,.2f),steel);
            Box(car,"Retrovisor roto",new Vector3(x*1.08f,1.09f,-.8f),new Vector3(.18f,.13f,.22f),rubber);
            foreach(float z in new[]{-1.45f,1.43f})
            {
                var tire=GameObject.CreatePrimitive(PrimitiveType.Cylinder);tire.name="Neumatico desinflado";tire.transform.SetParent(car,false);tire.transform.localPosition=new Vector3(x*.98f,.33f,z);tire.transform.localRotation=Quaternion.Euler(0,0,90);tire.transform.localScale=new Vector3(.66f,.13f,.66f);
                UnityEngine.Object.DestroyImmediate(tire.GetComponent<Collider>());tire.GetComponent<Renderer>().sharedMaterial=rubber;tire.GetComponent<Renderer>().renderingLayerMask=2;
                var hub=GameObject.CreatePrimitive(PrimitiveType.Cylinder);hub.name="Llanta oxidada";hub.transform.SetParent(car,false);hub.transform.localPosition=new Vector3(x*1.12f,.33f,z);hub.transform.localRotation=Quaternion.Euler(0,0,90);hub.transform.localScale=new Vector3(.36f,.025f,.36f);UnityEngine.Object.DestroyImmediate(hub.GetComponent<Collider>());hub.GetComponent<Renderer>().sharedMaterial=rust;hub.GetComponent<Renderer>().renderingLayerMask=2;
            }
        }
        Box(car,"Parachoques delantero",new Vector3(0,.42f,-2.32f),new Vector3(1.8f,.16f,.15f),rust);
        Box(car,"Parachoques trasero",new Vector3(0,.42f,2.24f),new Vector3(1.8f,.15f,.15f),steel);
        foreach(float x in new[]{-.57f,.57f}){Box(car,"Faro apagado",new Vector3(x,.72f,-2.325f),new Vector3(.35f,.17f,.035f),ivory);Box(car,"Piloto trasero",new Vector3(x,.72f,2.24f),new Vector3(.29f,.15f,.035f),red);}
        for(int i=0;i<5;i++)Box(car,"Rejilla frontal",new Vector3((i-2)*.13f,.7f,-2.335f),new Vector3(.055f,.17f,.025f),rubber);
        Beam(car,"Rotura del parabrisas",new Vector3(-.43f,top-.2f,-.58f),new Vector3(.24f,1.1f,-.96f),.018f,ivory);
        if(type==2){Box(car,"Caja de pickup oxidada",new Vector3(0,1.05f,1.25f),new Vector3(1.7f,.16f,1.8f),rust);foreach(float x in new[]{-.9f,.9f})Box(car,"Lateral de caja",new Vector3(x,1.18f,1.25f),new Vector3(.12f,.5f,1.8f),paint);}
        if(vehicleCount%3==0)Box(car,"Capo levantado",new Vector3(0,1.2f,-1.7f),new Vector3(1.6f,.045f,1.05f),rust,false,new Vector3(-25,0,0));
        var collider=car.gameObject.AddComponent<BoxCollider>();collider.center=new Vector3(0,top/2,0);collider.size=new Vector3(2.25f,top,4.7f);
        foreach(var r in car.GetComponentsInChildren<Renderer>())r.gameObject.isStatic=true;
    }
    static void Fence(Transform t,Vector3 a,Vector3 b)
    {
        int n=Mathf.CeilToInt(Vector3.Distance(a,b)/2.4f);for(int i=0;i<=n;i++)
        {var p=Vector3.Lerp(a,b,i/(float)n);Box(t,"Poste de cerca oxidado",p+Vector3.up*1.05f,new Vector3(.1f,2.1f,.1f),rust);}
        for(int k=0;k<3;k++)Beam(t,"Travesano de cerca deteriorada",a+Vector3.up*(.45f+k*.65f),b+Vector3.up*(.45f+k*.65f),.045f,steel);
        for(int i=0;i<n;i++)if(i%4!=2){var p=Vector3.Lerp(a,b,i/(float)n);var q=Vector3.Lerp(a,b,(i+1)/(float)n);Beam(t,"Malla diagonal",p+Vector3.up*.4f,q+Vector3.up*1.8f,.018f,steel);Beam(t,"Malla diagonal",p+Vector3.up*1.8f,q+Vector3.up*.4f,.018f,steel);}
    }
    static void Prefab(Transform t,string path,Vector3 p,float height,float yaw)
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!asset)return;
        var go=(GameObject)PrefabUtility.InstantiatePrefab(asset);go.transform.SetParent(t,false);go.transform.localPosition=p;go.transform.localRotation=Quaternion.Euler(0,yaw,0);
        var rs=go.GetComponentsInChildren<Renderer>();if(rs.Length==0)return;var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
        go.transform.localScale*=height/Mathf.Max(.01f,bounds.size.y);bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);go.transform.position+=Vector3.up*(t.TransformPoint(p).y-bounds.min.y);
        foreach(var r in rs){r.renderingLayerMask=2;r.gameObject.isStatic=true;RecordInstance(r);}
        foreach(var light in go.GetComponentsInChildren<Light>(true))
        {light.enabled=false;RecordInstance(light);var data=light.GetComponent<UniversalAdditionalLightData>();if(data){data.renderingLayers=2;RecordInstance(data);}}
        if(path.Contains("truck_trailer"))WeatherTrailer(go);
    }
    public static object RefineTrailers()
    {
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/Exterior_Fabrica.unity");
        if(!scene.isLoaded||scene.isDirty)throw new InvalidOperationException("Open and save Exterior_Fabrica first.");
        ivory=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Materials/Esmalte marfil viejo.mat");
        steel=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Materials/Acero galvanizado.mat");
        rust=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Materials/Oxido y metal expuesto.mat");
        var design=scene.GetRootGameObjects().Single(g=>g.name==RootName);int count=0;
        foreach(var t in design.GetComponentsInChildren<Transform>().Where(t=>PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)).ToArray())
            if(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject).Contains("truck_trailer")){WeatherTrailer(t.gameObject);count++;}
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return new{weatheredTrailers=count};
    }
    static void WeatherTrailer(GameObject go)
    {
        bool alreadyDetailed=go.transform.Find("Chapa envejecida del remolque");
        bool first=true;Bounds bounds=new Bounds();
        foreach(var r in go.GetComponentsInChildren<MeshRenderer>())
        {
            var mf=r.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)continue;
            var b=mf.sharedMesh.bounds;
            for(int i=0;i<8;i++)
            {var p=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));p=go.transform.InverseTransformPoint(r.transform.TransformPoint(p));if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);}
            if(r.name.Contains("wall")||r.name.Contains("ceiling")){r.sharedMaterials=r.sharedMaterials.Select(m=>ivory).ToArray();RecordInstance(r);}
        }
        if(first||alreadyDetailed)return;
        var t=Group(go.transform,"Chapa envejecida del remolque");bool alongZ=bounds.size.z>bounds.size.x;
        float length=alongZ?bounds.size.z:bounds.size.x,width=alongZ?bounds.size.x:bounds.size.z;
        for(int side=-1;side<=1;side+=2)for(int i=0;i<8;i++)
        {
            float s=(i/7f-.5f)*length*.88f;var p=bounds.center+new Vector3(alongZ?side*width*.505f:s,-bounds.size.y*.15f,alongZ?s:side*width*.505f);
            var size=alongZ?new Vector3(width*.008f,bounds.size.y*(.25f+(i%3)*.12f),length*.018f):new Vector3(length*.018f,bounds.size.y*(.25f+(i%3)*.12f),width*.008f);
            Box(t,"Escurrimiento de oxido",p,size,rust);
        }
        for(int side=-1;side<=1;side+=2)
        {
            var p=bounds.center+new Vector3(alongZ?side*width*.507f:0,-bounds.size.y*.36f,alongZ?0:side*width*.507f);
            Box(t,"Perfil inferior oxidado",p,alongZ?new Vector3(width*.018f,bounds.size.y*.055f,length*.96f):new Vector3(length*.96f,bounds.size.y*.055f,width*.018f),rust);
        }
    }
    static void RecordInstance(Component component)
    {if(PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);EditorUtility.SetDirty(component);}
    static void Clutter(Site s)
    {
        for(int i=0;i<8;i++)
        {
            float side=i%2==0?-1:1;var p=new Vector3(side*(s.size.x/2-1.2f),0,(float)(random.NextDouble()-.5)*s.size.y*.85f);
            if(i%3==0)Prefab(s.transform,"Assets/Prefabs/env/barrel_prefab.prefab",p,1.0f+(float)random.NextDouble()*.2f,i*57);
            else if(i%3==1)Box(s.transform,"Escombro de hormigon",p+Vector3.up*.15f,new Vector3(.6f,.3f,.8f),concrete,false,new Vector3(0,i*31,13));
            else Box(s.transform,"Tablas abandonadas",p+Vector3.up*.12f,new Vector3(.22f,.12f,1.7f),wood,false,new Vector3(0,i*37,4));
            Weeds(s.transform,p+new Vector3(.5f,0,.3f));
        }
        var post=Group(s.transform,"Farola de patio deteriorada",new Vector3(-s.size.x/2+2,0,-s.size.y/2+2));
        Box(post,"Poste de farola",new Vector3(0,2.6f,0),new Vector3(.11f,5.2f,.11f),steel);
        Box(post,"Brazo",new Vector3(.6f,5.2f,0),new Vector3(1.3f,.1f,.1f),rust);
        Box(post,"Pantalla de farola",new Vector3(1.2f,5.1f,0),new Vector3(.55f,.16f,.4f),ivory);
        if(Sites.IndexOf(s)%2==0)
        {var g=new GameObject("Luz residual de patio");g.transform.SetParent(post,false);g.transform.localPosition=new Vector3(1.2f,4.95f,0);var l=g.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.65f,.32f);l.intensity=3;l.range=8;g.AddComponent<UniversalAdditionalLightData>().renderingLayers=2;}
    }
    static void Weeds(Transform parent,Vector3 p)
    {
        var v=new List<Vector3>();var tri=new List<int>();
        for(int i=0;i<7;i++){float a=i*Mathf.PI*.73f,h=.25f+(i%3)*.12f;var r=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.18f;int n=v.Count;v.AddRange(new[]{r-new Vector3(.055f,0,0),r+new Vector3(.055f,0,0),r+new Vector3(.08f,h,.05f)});tri.AddRange(new[]{n,n+1,n+2,n+2,n+1,n});}
        Geometry(parent,"Hierbas entre escombros",MeshAsset("WeedClump",v,tri),grass).transform.localPosition=p;
    }
    static void Walkway(Site s)
    {
        var q=NearestRoad(s.center);var d=(q-s.center).normalized;
        float edge=Mathf.Min(Mathf.Abs(d.x)<.01f?10000:s.size.x*.5f/Mathf.Abs(d.x),Mathf.Abs(d.y)<.01f?10000:s.size.y*.5f/Mathf.Abs(d.y));
        var at=s.center+d*edge;var a=new Vector3(q.x,.02f,q.y);var b=new Vector3(at.x,s.y+.02f,at.y);
        var g=Box(root,"Acceso inclinado al solar",(a+b)*.5f-Vector3.up*.09f,new Vector3(2.4f,.18f,(b-a).magnitude+.2f),concrete,true);g.transform.rotation=Quaternion.LookRotation(b-a);
    }
    static int ClearVegetation(Scene scene)
    {
        int count=0;foreach(var forest in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="03 - Bosques"))
        foreach(Transform tree in forest)
        {var p=tree.position;if(Lots.Any(l=>Mathf.Abs(p.x-l.center.x)<l.extents.x+2&&Mathf.Abs(p.z-l.center.z)<l.extents.z+2)){tree.gameObject.SetActive(false);count++;}}
        return count;
    }
    static void UpgradeTerrain()
    {
        var original=terrain.terrainData;var data=UnityEngine.Object.Instantiate(original);data.name="Exterior abandonado - terreno";AssetDatabase.CreateAsset(data,Folder+"/Terrain/AbandonedGround.asset");
        terrain.terrainData=data;var tc=terrain.GetComponent<TerrainCollider>();if(tc)tc.terrainData=data;terrain.renderingLayerMask=2;
        var baseLayer=UnityEngine.Object.Instantiate(original.terrainLayers[0]);baseLayer.name="Suelo forestal detallado";baseLayer.diffuseTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/ForestGround_Albedo.png");baseLayer.normalMapTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/ForestGround_Normal.png");baseLayer.normalScale=.45f;baseLayer.tileSize=new Vector2(5,5);AssetDatabase.CreateAsset(baseLayer,Folder+"/Terrain/ForestGround.terrainlayer");
        var gravel=new TerrainLayer{diffuseTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/Asphalt_Albedo.png"),normalMapTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/Asphalt_Normal.png"),tileSize=new Vector2(4,4),normalScale=.5f,smoothness=.1f};AssetDatabase.CreateAsset(gravel,Folder+"/Terrain/DisturbedGround.terrainlayer");data.terrainLayers=new[]{baseLayer,gravel};
        int n=data.heightmapResolution;var heights=data.GetHeights(0,0,n,n);var origin=terrain.transform.position;
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            var p=new Vector2(origin.x+x/(float)(n-1)*data.size.x,origin.z+y/(float)(n-1)*data.size.z);
            foreach(var s in Sites)
            {float dx=Mathf.Max(0,Mathf.Abs(p.x-s.center.x)-s.size.x/2),dz=Mathf.Max(0,Mathf.Abs(p.y-s.center.y)-s.size.y/2);float distance=Mathf.Sqrt(dx*dx+dz*dz);if(distance>3)continue;
             if(Roads.Any(r=>Distance(p,r[0],r[1])<3.3f))continue;
             float weight=1-Mathf.SmoothStep(0,3,distance);heights[y,x]=Mathf.Lerp(heights[y,x],(s.y-.14f-origin.y)/data.size.y,weight);}
        }
        data.SetHeights(0,0,heights);int a=data.alphamapResolution;var alpha=new float[a,a,2];
        for(int y=0;y<a;y++)for(int x=0;x<a;x++)
        {
            var p=new Vector2(origin.x+x/(float)(a-1)*data.size.x,origin.z+y/(float)(a-1)*data.size.z);float weight=0;
            foreach(var s in Sites){float dx=Mathf.Max(0,Mathf.Abs(p.x-s.center.x)-s.size.x/2),dz=Mathf.Max(0,Mathf.Abs(p.y-s.center.y)-s.size.y/2);weight=Mathf.Max(weight,1-Mathf.SmoothStep(0,4,Mathf.Sqrt(dx*dx+dz*dz)));}
            float road=Roads.Min(r=>Distance(p,r[0],r[1]));weight=Mathf.Max(weight,(1-Mathf.SmoothStep(2.4f,5,road))*.65f);alpha[y,x,1]=weight;alpha[y,x,0]=1-weight;
        }
        data.SetAlphamaps(0,0,alpha);EditorUtility.SetDirty(data);
    }
    static void UpgradeExisting(Scene scene)
    {
        foreach(var r in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)))
        {
            r.renderingLayerMask=2;
            if(r.name=="Camino de concreto"){r.sharedMaterial=concrete;PhysicalUV(r.GetComponent<MeshFilter>());}
            if(r.name=="Roca")r.sharedMaterial=concrete;
        }
    }
    static void ExteriorLight()
    {
        var g=new GameObject("Luz oblicua del exterior - capa 2");g.transform.SetParent(root,false);g.transform.rotation=Quaternion.Euler(28,-38,0);
        var light=g.AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(1,.82f,.63f);light.intensity=1.05f;light.shadows=LightShadows.Soft;light.shadowStrength=.75f;
        g.AddComponent<UniversalAdditionalLightData>().renderingLayers=2;
    }
}
