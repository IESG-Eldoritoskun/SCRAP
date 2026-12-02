#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.AI.Navigation;
using Object=UnityEngine.Object;

/// <summary>Explicit, deterministic scenery pass; never duplicates gameplay objects.</summary>
public static class ScrapDenseForestBuilder
{
    const string Folder="Assets/World/MapExpansion/Forest";
    const string NatureFolder="Assets/ExteriorUpgrade/VegetacionLowPoly";
    const int PinePrototype = 0;
    static readonly string[] ModelNames =
    {
        "Pino", "Árbol de copa ancha", "Árbol joven", "Árbol de copa ancha",
        "Árbol joven", "Arbusto silvestre", "Pasto verde", "Helecho"
    };
    static readonly float[] PlantHeights = { 10.3f, 8.54f, 8.54f, 9.09f, 8f, 1.58f, .69f, .42f };
    static readonly float[] TreeWidths = { 1f, 1f, .76f, 1.08f, 1f };
    static readonly System.Random rng=new System.Random(620311);
    static readonly List<Vector3> vertices=new List<Vector3>();
    static readonly List<int> triangles=new List<int>();
    static readonly List<Color> colors=new List<Color>();
    static Mesh[] high,low;static Material material;static Terrain terrain;static ScrapHybridWorld world;
    static readonly List<Vector3> trunks=new List<Vector3>();
    static Bounds[] protectedPads;static Vector3[] stations;
    static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    static float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
    static void Clear(){vertices.Clear();triangles.Clear();colors.Clear();}
    static void Triangle(Vector3 a,Vector3 b,Vector3 c,Color color)
    {int n=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);colors.Add(color);colors.Add(color);colors.Add(color);}
    static void Cone(Vector3 p,float radius,float height,Color color,int sides=7,float top=0)
    {for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides;var x=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var y=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
      Triangle(p+x*radius,p+Vector3.up*height+y*top,p+y*radius,color);if(top>0)Triangle(p+x*radius,p+Vector3.up*height+x*top,p+Vector3.up*height+y*top,color);
      Triangle(p,p+y*radius,p+x*radius,color);}}
    static Mesh SaveMesh(string name)
    {
        string path = $"{Folder}/{name}.asset";
        var previous = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        var mesh = previous ? previous : new Mesh { name = name };
        mesh.Clear();
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.SetColors(colors);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.UploadMeshData(false); // Update native GPU buffers as well as the saved geometry.
        if (previous) EditorUtility.SetDirty(mesh);
        else AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
    static Mesh Prototype(int kind, bool distant)
    {
        if (kind >= 5 && distant) return ScrapVegetationLodBuilder.Generate(kind);
        if (kind == PinePrototype) return Pine(distant);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{NatureFolder}/{ModelNames[kind]}.prefab");
        if (!prefab) throw new InvalidOperationException($"No existe el prefab {ModelNames[kind]}.");

        // The dry tree uses the same trunk as the living young tree.
        var parts = prefab.GetComponentsInChildren<MeshFilter>(true)
            .Where(part => part.sharedMesh && (kind != 4 || part.name == "Tronco")).ToArray();
        if (parts.Length == 0) throw new InvalidOperationException($"El prefab {prefab.name} no tiene mallas.");
        var positions = parts.Select(part =>
        {
            var matrix = prefab.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
            return part.sharedMesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
        }).ToArray();
        var bounds = new Bounds(positions[0][0], Vector3.zero);
        foreach (var point in positions.SelectMany(points => points)) bounds.Encapsulate(point);
        float scale = PlantHeights[kind] / bounds.size.y;
        float width = kind < 5 ? TreeWidths[kind] : kind == 5 ? 3f / (Mathf.Max(bounds.size.x, bounds.size.z) * scale) : 1f;
        var pivot = kind < 5 ? new Vector3(0, bounds.min.y, 0) : new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

        Clear();
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            var mesh = part.sharedMesh;
            var materials = part.GetComponent<MeshRenderer>().sharedMaterials;
            var points = positions[i];
            for (int j = 0; j < points.Length; j++)
            {
                var position = (points[j] - pivot) * scale;
                points[j] = new Vector3(position.x * width, position.y, position.z * width);
            }
            bool trunk = part.name == "Tronco";
            var weld = distant ? ClusterVertices(points, trunk ? new Vector3(.34f, .75f, .34f) : Vector3.one * 1.12f) : null;
            var uvs = mesh.uv;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var surface = materials[Mathf.Min(sub, materials.Length - 1)];
                var albedo = surface.GetColor("_BaseColor");
                var palette = surface.GetTexture("_BaseMap") as Texture2D;
                if (palette && (!palette.isReadable || uvs.Length != points.Length))
                    throw new InvalidOperationException($"No se puede leer la paleta de {surface.name}.");
                bool bark = trunk || surface.name == "Corteza de arbusto";
                var indices = mesh.GetTriangles(sub);
                var faces = distant ? new HashSet<(int, int, int)>() : null;
                for (int j = 0; j < indices.Length; j += 3)
                {
                    int a = indices[j], b = indices[j+1], c = indices[j+2];
                    var color = albedo;
                    if (palette)
                    {
                        var uv = (uvs[a] + uvs[b] + uvs[c]) / 3f;
                        color *= palette.GetPixel(Mathf.Clamp((int)(uv.x * palette.width), 0, palette.width-1),
                            Mathf.Clamp((int)(uv.y * palette.height), 0, palette.height-1));
                    }
                    color.a = bark ? 0f : 1f;
                    if (distant)
                    {
                        a = weld[a]; b = weld[b]; c = weld[c];
                        if (a == b || b == c || a == c) continue;
                        int min = Mathf.Min(a, Mathf.Min(b, c)), max = Mathf.Max(a, Mathf.Max(b, c));
                        if (!faces.Add((min, a + b + c - min - max, max))) continue;
                    }
                    if (Vector3.Cross(points[b] - points[a], points[c] - points[a]).sqrMagnitude < 1e-10f) continue;
                    Triangle(points[a], points[b], points[c], color);
                }
            }
        }
        if (triangles.Count == 0) throw new InvalidOperationException($"Malla vacía: {prefab.name}.");
        return SaveMesh($"Forest_{kind}_{(distant ? "Far" : "Near")}");
    }

    static Mesh Pine(bool distant)
    {
        Clear();
        var bark = C("624732");
        bark.a = 0f;
        Cone(Vector3.zero, .29f, 7.4f, bark, distant ? 5 : 7, .09f);
        if (!distant)
            for (int root = 0; root < 5; root++)
            {
                float angle = root * 2f * Mathf.PI / 5f;
                var length = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * .52f;
                var side = Vector3.Cross(Vector3.up, length).normalized * .11f;
                Triangle(-side, Vector3.up * .37f, length, bark);
                Triangle(length, Vector3.up * .37f, side, bark);
            }

        var shadow = C("305436");
        var tipColor = C("749950");
        const int tiers = 5;
        int sides = distant ? 6 : 10;
        for (int tier = 0; tier < tiers; tier++)
        {
            float y = 1.9f + tier * 1.53f;
            float radius = 2.40f - tier * .37f;
            float height = tier == tiers - 1 ? PlantHeights[PinePrototype] - y : 3.35f - tier * .23f;
            var center = new Vector3(Mathf.Sin(tier * 1.5f) * .13f, y, Mathf.Cos(tier * 1.8f) * .10f);
            var point = center + new Vector3(.09f, height, -.08f);
            var ring = new Vector3[sides];
            var shoulder = new Vector3[sides];
            for (int side = 0; side < sides; side++)
            {
                float angle = side * 2f * Mathf.PI / sides + tier * .39f;
                float skirt = distant ? 1f : side % 2 == 0 ? 1f : .83f;
                skirt *= 1f + .07f * Mathf.Sin(side * 2.3f + tier);
                var reach = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (radius * skirt);
                ring[side] = center + reach + Vector3.up * (.13f * Mathf.Sin(side * 3f + tier));
                shoulder[side] = center + reach * .68f + Vector3.up * (height * .34f);
            }
            for (int side = 0; side < sides; side++)
            {
                int next = (side + 1) % sides;
                var foliage = Color.Lerp(shadow, tipColor, .29f + tier * .075f + .12f * Mathf.Sin(side * 2.17f + tier));
                Triangle(center + Vector3.down * .24f, ring[side], ring[next], shadow);
                if (distant) Triangle(ring[side], point, ring[next], foliage);
                else
                {
                    Triangle(ring[side], shoulder[next], ring[next], foliage);
                    Triangle(ring[side], shoulder[side], shoulder[next], foliage);
                    Triangle(shoulder[side], point, shoulder[next], Color.Lerp(foliage, tipColor, .20f));
                }
            }
        }
        return SaveMesh($"Forest_{PinePrototype}_{(distant ? "Far" : "Near")}");
    }

    static int[] ClusterVertices(Vector3[] points, Vector3 size)
    {
        // Pick a source vertex in each cell so distant meshes share the original forms and base.
        var clusters = new Dictionary<Vector3Int, int>();
        var indices = new int[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            var p = points[i];
            var key = new Vector3Int(Mathf.RoundToInt(p.x / size.x), Mathf.FloorToInt(p.y / size.y), Mathf.RoundToInt(p.z / size.z));
            if (!clusters.TryGetValue(key, out int index)) clusters.Add(key, index = i);
            else if (points[i].y < points[index].y) clusters[key] = i;
        }
        for (int i = 0; i < points.Length; i++)
        {
            var p = points[i];
            indices[i] = clusters[new Vector3Int(Mathf.RoundToInt(p.x / size.x), Mathf.FloorToInt(p.y / size.y), Mathf.RoundToInt(p.z / size.z))];
        }
        return indices;
    }
    static float Ground(Vector3 p)=>terrain.SampleHeight(p)+terrain.transform.position.y;
    static bool Free(Vector3 p,float road)
    {if(p.x< -228||p.x>648||p.z< -448||p.z>378)return false;
      if(p.x> -45&&p.x<465&&p.z> -235&&p.z<175)return false;
      if(world.sites.Any(s=>new Vector2(p.x-s.position.x,p.z-s.position.z).sqrMagnitude<40*40))return false;
      if(stations.Any(s=>new Vector2(p.x-s.x,p.z-s.z).sqrMagnitude<49))return false;
      foreach(var b in protectedPads)if(p.x>b.min.x-5&&p.x<b.max.x+5&&p.z>b.min.z-5&&p.z<b.max.z+5)return false;
      foreach(var route in world.routes)for(int i=1;i<route.points.Length;i++){var a=new Vector2(route.points[i-1].x,route.points[i-1].z);var d=new Vector2(route.points[i].x,route.points[i].z)-a;var q=new Vector2(p.x,p.z)-a;float t=Mathf.Clamp01(Vector2.Dot(q,d)/Mathf.Max(.001f,d.sqrMagnitude));if((q-d*t).sqrMagnitude<road*road)return false;}
      var uv=p-terrain.transform.position;return terrain.terrainData.GetSteepness(uv.x/900,uv.z/850)<32;}
    [MenuItem("SCRAP/Mapa/Densificar bosque y cerrar horizonte")]
    public static void Build()
    {if(EditorApplication.isPlaying)throw new InvalidOperationException("Salir de Play.");world=Object.FindAnyObjectByType<ScrapHybridWorld>();if(!world)throw new InvalidOperationException("Abrir Exterior_Fabrica.");
      if(world.GetComponentsInChildren<ScrapInstancedForest>(true).Length>0)throw new InvalidOperationException("Bosque ya generado; no se duplicará.");
      terrain=world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Terrain>()).Single();System.IO.Directory.CreateDirectory(Folder);
      material=new Material(Shader.Find("SCRAP/LowPolyForest")){name="Bosque vivo low-poly",enableInstancing=true};AssetDatabase.CreateAsset(material,Folder+"/Forest.mat");
      high=Enumerable.Range(0,8).Select(i=>Prototype(i,false)).ToArray();low=Enumerable.Range(0,8).Select(i=>Prototype(i,true)).ToArray();
      protectedPads=world.GetComponentsInChildren<Renderer>(true).Where(r=>r.name=="Solar de concreto erosionado").Select(r=>r.bounds).ToArray();stations=Object.FindObjectsByType<ScrapChargingStation>(FindObjectsInactive.Include,FindObjectsSortMode.None).Select(s=>s.transform.position).ToArray();
      trunks.Clear();foreach(var c in world.vegetation)foreach(var col in c.root.GetComponentsInChildren<Collider>(true))if(!col.isTrigger)trunks.Add(col.bounds.center);
      int trees=0,bushes=0,grass=0;
      foreach(var cell in world.vegetation){var list=new List<ScrapInstancedForest.Plant>();var cover=new List<ScrapFoliageCover.Patch>();Clear();
        for(int i=0;i<95;i++){var p=cell.center+new Vector3(R(-39,39),0,R(-39,39));if(!Free(p,9)||trunks.Any(t=>new Vector2(p.x-t.x,p.z-t.z).sqrMagnitude<24))continue;p.y=Ground(p);trunks.Add(p);int kind=rng.NextDouble()<.045?4:rng.Next(4);float scale=R(.95f,1.65f);list.Add(new ScrapInstancedForest.Plant{position=p,yaw=R(0,360),scale=scale,prototype=kind});Cone(p,.22f*scale,4*scale,Color.white,6,.15f*scale);trees++;}
        var trunkMesh=SaveMesh("Trunks_"+Array.IndexOf(world.vegetation,cell));
        for(int i=0;i<720;i++){var p=cell.center+new Vector3(R(-39,39),0,R(-39,39));int kind=i<90?5:i<150?7:6;if(!Free(p,kind==5?5.8f:4.2f))continue;p.y=Ground(p);float scale=kind==5?R(.85f,1.45f):R(.8f,1.5f);list.Add(new ScrapInstancedForest.Plant{position=p,yaw=R(0,360),scale=scale,prototype=kind});if(kind==5){bushes++;cover.Add(new ScrapFoliageCover.Patch{center=p,radius=1.5f*scale,height=1.65f*scale});}else grass++;}
        var go=new GameObject("Bosque denso · instancias y cobertura");go.transform.SetParent(cell.root.transform,false);go.transform.position=Vector3.zero;go.isStatic=true;
        var f=go.AddComponent<ScrapInstancedForest>();f.meshes=high;f.distantMeshes=low;f.material=material;f.plants=list.ToArray();f.bounds=new Bounds(cell.center+Vector3.up*10,new Vector3(120,60,120));
        go.AddComponent<MeshCollider>().sharedMesh=trunkMesh;var cv=go.AddComponent<ScrapFoliageCover>();cv.bounds=f.bounds;cv.patches=cover.ToArray();}
      Horizon();ConfigureBoundary();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(world.gameObject.scene);EditorSceneManager.SaveScene(world.gameObject.scene);
      System.IO.File.WriteAllText("Library/SCRAP_QA/DenseForest/build.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{trees,bushes,grass,cells=world.vegetation.Length}));
    }
    [MenuItem("SCRAP/Mapa/Actualizar modelos del bosque")]
    public static void RefreshPrototypes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Salir de Play.");
        for (int i = 0; i < ModelNames.Length; i++)
        {
            Prototype(i, false);
            Prototype(i, true);
        }
        AssetDatabase.SaveAssets();
    }
    public static void RefitHorizon()
    {
      if(EditorApplication.isPlaying)throw new InvalidOperationException("Salir de Play.");
      world=Object.FindAnyObjectByType<ScrapHybridWorld>();terrain=world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Terrain>()).Single();
      var previous=world.transform.Find("09 · Laderas y bosque del horizonte");if(previous)Object.DestroyImmediate(previous.gameObject);
      material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Forest.mat");high=Enumerable.Range(0,8).Select(i=>AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/Forest_"+i+"_Near.asset")).ToArray();low=Enumerable.Range(0,8).Select(i=>AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/Forest_"+i+"_Far.asset")??high[i]).ToArray();
      Horizon();ConfigureBoundary();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(world.gameObject.scene);EditorSceneManager.SaveScene(world.gameObject.scene);
    }
    static void ConfigureBoundary()
    {var boundary=world.GetComponent<ScrapWorldBoundary>();if(!boundary)boundary=world.gameObject.AddComponent<ScrapWorldBoundary>();boundary.terrain=terrain;boundary.world=world;EditorUtility.SetDirty(boundary);}
    static Vector3 Ring(int i,int count,float expansion)
    {float a=i*Mathf.PI*2/count;float x=Mathf.Cos(a),z=Mathf.Sin(a);float k=1/Mathf.Max(Mathf.Abs(x),Mathf.Abs(z));return new Vector3(210+x*k*(450+expansion),0,-35+z*k*(425+expansion));}
    static void Horizon()
    {var go=new GameObject("09 · Laderas y bosque del horizonte");go.transform.SetParent(world.transform,false);go.isStatic=true;Clear();const int n=256;float[] bands={-7,0,25,95,280,650,1100};var points=new Vector3[bands.Length,n];
      for(int b=0;b<bands.Length;b++)for(int i=0;i<n;i++){var p=Ring(i,n,bands[b]);float detail=Mathf.PerlinNoise(p.x*.006f+40,p.z*.006f+40)-.5f;
        // Sample the exact Terrain edge. The skirt continues its height instead of forming a raised rim.
        p.y=b==0?Ground(p)-.08f:Ground(Ring(i,n,0))-.02f+(b>2?detail*.5f:0);points[b,i]=p;}
      for(int b=0;b<bands.Length-1;b++)for(int i=0;i<n;i++){int j=(i+1)%n;float variation=Mathf.PerlinNoise(i*.27f,b+15);var color=Color.Lerp(C("70A84F"),C("79AC56"),variation*.3f);color.a=0;
        int start=colors.Count;Triangle(points[b,i],points[b,j],points[b+1,i],color);Triangle(points[b,j],points[b+1,j],points[b+1,i],color);
        if(b==0){var foot=C("70A84F");foot.a=0;colors[start]=foot;colors[start+1]=foot;colors[start+3]=foot;}}
      var mesh=SaveMesh("HorizonteContinuo");go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;var collider=go.AddComponent<MeshCollider>();collider.sharedMesh=mesh;Physics.SyncTransforms();
      for(int chunk=0;chunk<16;chunk++){var plants=new List<ScrapInstancedForest.Plant>();for(int j=0;j<64;j++){int ix=(chunk*16+j%16)%n;float t=j<48?R(.02f,.18f):R(.2f,.55f);var p=Vector3.Lerp(points[0,ix],points[2,ix],t);p+=new Vector3(R(-3,3),0,R(-3,3));
        if(!collider.Raycast(new Ray(p+Vector3.up*250,Vector3.down),out var hit,500))continue;p.y=hit.point.y;
        var origin=terrain.transform.position;var size=terrain.terrainData.size;if(p.x>=origin.x&&p.x<=origin.x+size.x&&p.z>=origin.z&&p.z<=origin.z+size.z)p.y=Mathf.Max(p.y,Ground(p));
        plants.Add(new ScrapInstancedForest.Plant{position=p,scale=R(1.15f,1.85f),yaw=R(0,360),prototype=rng.Next(4)});}
        var child=new GameObject("Bosque de fondo "+chunk);child.transform.SetParent(go.transform,false);var f=child.AddComponent<ScrapInstancedForest>();f.meshes=high;f.distantMeshes=low;f.material=material;f.plants=plants.ToArray();f.horizon=true;f.treeDistance=900;var b=new Bounds(plants[0].position,Vector3.one*40);foreach(var p in plants)b.Encapsulate(p.position+Vector3.up*25);f.bounds=b;}
      DecorateBackdrop(go.transform,collider);
    }
    static void DecorateBackdrop(Transform parent,MeshCollider ground)
    {
      var random=new System.Random(891504);float Rand(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
      float Outside(Vector3 p){var origin=terrain.transform.position;var size=terrain.terrainData.size;return Mathf.Max(origin.x-p.x,p.x-origin.x-size.x,origin.z-p.z,p.z-origin.z-size.z);}
      var scenery=new GameObject("Paisaje no explorable · bosque y macizos");scenery.transform.SetParent(parent,false);Clear();
      // Detached mountain groups start hundreds of metres beyond the edge; the nearby ground stays flat.
      for(int group=0;group<14;group++)
      {
        var center=Ring(Mathf.RoundToInt((group+.35f)*256/14),256,450+(group%3)*110);
        ground.Raycast(new Ray(center+Vector3.up*250,Vector3.down),out var floor,500);center.y=floor.point.y;
        for(int peak=0;peak<3;peak++)
        {
          var p=center+new Vector3(Rand(-55,55),0,Rand(-45,45));float width=Rand(65,110),depth=Rand(55,100),height=Rand(58,115);const int sides=18;
          var outer=new Vector3[sides];var inner=new Vector3[sides];
          for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;float variation=Rand(.85f,1.16f);var radius=new Vector3(Mathf.Cos(a)*width,0,Mathf.Sin(a)*depth);outer[i]=p+radius*variation;
            if(ground.Raycast(new Ray(outer[i]+Vector3.up*250,Vector3.down),out var foot,500))outer[i].y=foot.point.y-.25f;
            inner[i]=p+radius*Rand(.37f,.54f)+Vector3.up*(height*Rand(.4f,.63f));}
          var top=p+new Vector3(Rand(-22,22),height,Rand(-18,18));
          for(int i=0;i<sides;i++){int j=(i+1)%sides;var baseColor=Color.Lerp(C("5B8757"),C("71836A"),Rand(0,1));var rock=Color.Lerp(C("788376"),C("9392A8"),Rand(.1f,.7f));baseColor.a=rock.a=0;
            Triangle(outer[i],inner[i],outer[j],baseColor);Triangle(outer[j],inner[i],inner[j],baseColor);Triangle(inner[i],top,inner[j],rock);}
        }
      }
      var mountainObject=new GameObject("Macizos low-poly lejanos");mountainObject.transform.SetParent(scenery.transform,false);mountainObject.isStatic=true;
      var mountainMesh=SaveMesh("MacizosDelFondo");mountainObject.AddComponent<MeshFilter>().sharedMesh=mountainMesh;var renderer=mountainObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
      // Authoring-only collider: root foliage on slopes, then remove it from the playable scene.
      var mountains=mountainObject.AddComponent<MeshCollider>();mountains.sharedMesh=mountainMesh;Physics.SyncTransforms();
      int trees=0,bushes=0,plants=0,cells=0;
      var origin=terrain.transform.position;var size=terrain.terrainData.size;
      for(float x=origin.x-448;x<origin.x+size.x+448;x+=128)for(float z=origin.z-448;z<origin.z+size.z+448;z+=128)
      {
        var center=new Vector3(x+64,10,z+64);if(Outside(center)<-85||Outside(center)>510)continue;
        var list=new List<ScrapInstancedForest.Plant>();
        for(int i=0;i<250;i++)
        {
          var p=center+new Vector3(Rand(-64,64),0,Rand(-64,64));float distance=Outside(p);bool tree=i<100;
          if(distance<2||distance>440||(!tree&&distance>170))continue;
          float density=.6f+Mathf.PerlinNoise(p.x*.013f+30,p.z*.013f+30)*.35f;
          if(random.NextDouble()>density || (tree&&distance>230&&random.NextDouble()>.65))continue;
          if(!ground.Raycast(new Ray(p+Vector3.up*250,Vector3.down),out var hit,500))continue;
          if(mountains.Raycast(new Ray(p+Vector3.up*250,Vector3.down),out var rockHit,500)&&rockHit.point.y>hit.point.y)hit=rockHit;
          if(hit.normal.y<(tree?.65f:.55f))continue;p.y=hit.point.y;
          int kind=tree?(random.NextDouble()<.025?4:random.Next(4)):i<210?5:i<232?7:6;
          float scale=tree?Rand(1.15f,1.95f):kind==5?Rand(1,1.9f):Rand(1,1.5f);
          list.Add(new ScrapInstancedForest.Plant{position=p,yaw=Rand(0,360),scale=scale,prototype=kind});if(tree)trees++;else if(kind==5)bushes++;else plants++;
        }
        if(list.Count==0)continue;var cell=new GameObject("Fondo forestal "+cells++);cell.transform.SetParent(scenery.transform,false);var f=cell.AddComponent<ScrapInstancedForest>();
        f.meshes=high;f.distantMeshes=low;f.material=material;f.plants=list.ToArray();f.horizon=true;f.treeDistance=850;f.plantDistance=210;
        var bounds=new Bounds(list[0].position,Vector3.one*40);foreach(var p in list){bounds.Encapsulate(p.position-Vector3.one*12);bounds.Encapsulate(p.position+new Vector3(12,30,12));}f.bounds=bounds;
      }
      Object.DestroyImmediate(mountains);
      System.IO.Directory.CreateDirectory("Library/SCRAP_QA/Backdrop");System.IO.File.WriteAllText("Library/SCRAP_QA/Backdrop/build.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{trees,bushes,plants,cells,mountainGroups=14,nearestMountainBase=mountainMesh.vertices.Min(v=>Outside(v))}));
    }
    [MenuItem("SCRAP/Mapa/Actualizar navegación del bosque ampliado")]
    public static void Bake()
    {world=Object.FindAnyObjectByType<ScrapHybridWorld>();var surfaces=world.GetComponentsInChildren<NavMeshSurface>(true).Where(s=>s.agentTypeID==0).ToArray();
      var cells=world.vegetation.Select(c=>c.root).ToArray();var enabled=cells.Select(c=>c.activeSelf).ToArray();foreach(var c in cells)c.SetActive(true);
      try{foreach(var s in surfaces){var original=s.navMeshData;s.BuildNavMesh();var generated=s.navMeshData;
        if(original&&generated!=original){s.RemoveData();EditorUtility.CopySerialized(generated,original);s.navMeshData=original;s.AddData();Object.DestroyImmediate(generated);EditorUtility.SetDirty(original);}EditorUtility.SetDirty(s);}}
      finally{for(int i=0;i<cells.Length;i++)cells[i].SetActive(enabled[i]);}
      AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(world.gameObject.scene);EditorSceneManager.SaveScene(world.gameObject.scene);System.IO.File.WriteAllText("Library/SCRAP_QA/DenseForest/nav.txt",surfaces.Length.ToString());}
}
#endif
