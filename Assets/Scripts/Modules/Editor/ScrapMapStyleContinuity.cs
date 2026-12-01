#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Reuses the established exterior art; only edits expansion-owned assets.</summary>
public static class ScrapMapStyleContinuity
{
    const string Folder="Assets/World/MapExpansion/Style";
    const string Nature="Assets/ExteriorUpgrade/VegetacionLowPoly/";
    const string Status="Library/SCRAP_QA/style-continuity-status.txt";
    static ScrapHybridWorld world;
    static Terrain terrain;
    static int stage;
    [MenuItem("SCRAP/Mapa/Unificar arte de la ampliación")]
    public static void Queue()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Salir de Play antes de editar el mapa.");
        world=Object.FindAnyObjectByType<ScrapHybridWorld>();
        if(!world)throw new InvalidOperationException("Abrir Exterior_Fabrica.");
        terrain=world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Terrain>()).Single();
        Directory.CreateDirectory(Folder);Directory.CreateDirectory("Library/SCRAP_QA");
        EditorApplication.update-=Tick;stage=0;EditorApplication.update+=Tick;
        File.WriteAllText(Status,"En cola");
    }
    static void Tick()
    {
        try
        {
            switch(stage++)
            {
                case 0: TerrainFinish();File.WriteAllText(Status,"Suelo facetado y transiciones listos");break;
                case 1: Trees();File.WriteAllText(Status,"Árboles del estilo principal aplicados");break;
                case 2: RoadsAndRocks();File.WriteAllText(Status,"Acabados y rocas unificados");break;
                default:
                    EditorApplication.update-=Tick;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(world.gameObject.scene);
                    EditorSceneManager.SaveScene(world.gameObject.scene);File.WriteAllText(Status,"COMPLETO");break;
            }
        }
        catch(Exception ex){EditorApplication.update-=Tick;File.WriteAllText(Status,"ERROR: "+ex);Debug.LogException(ex);}
    }
    static T Save<T>(T asset,string name) where T:Object
    {
        var path=Folder+"/"+name;var existing=AssetDatabase.LoadAssetAtPath<T>(path);
        if(existing){EditorUtility.CopySerialized(asset,existing);Object.DestroyImmediate(asset);return existing;}
        AssetDatabase.CreateAsset(asset,path);return asset;
    }
    static float Smooth(float a,float b,float value)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,value));
    static void TerrainFinish()
    {
        var data=terrain.terrainData;var reference=data.terrainLayers[0];
        bool alreadyStyled=data.terrainLayers.Skip(2).All(l=>l.tileSize==reference.tileSize&&l.diffuseTexture&&l.diffuseTexture.name.EndsWith("facetado"));
        var image=new Texture2D(2,2,TextureFormat.RGB24,true);
        ImageConversion.LoadImage(image,File.ReadAllBytes(AssetDatabase.GetAssetPath(reference.diffuseTexture)));
        var pixels=image.GetPixels();Color average=Color.black;foreach(var p in pixels)average+=p;average/=pixels.Length;
        var targets=new[]{average*new Color(.96f,1,.96f),average*new Color(1.025f,1.02f,1),Color.Lerp(average,new Color(.52f,.54f,.56f),.55f),Color.Lerp(average,new Color(.255f,.392f,.278f),.35f),Color.Lerp(average,new Color(.576f,.573f,.659f),.62f)};
        string[] names={"Pinar","Pradera","Cantera","Humedal","Tierra de sendero"};
        for(int i=0;i<5;i++)
        {
            var modified=new Color[pixels.Length];var target=targets[i];
            var tint=new Color(target.r/average.r,target.g/average.g,target.b/average.b);
            for(int j=0;j<pixels.Length;j++)modified[j]=pixels[j]*tint;
            var t=new Texture2D(image.width,image.height,TextureFormat.RGB24,true){name=names[i]+" facetado",filterMode=reference.diffuseTexture.filterMode,wrapMode=TextureWrapMode.Repeat};
            t.SetPixels(modified);t.Apply();string texturePath=Folder+"/"+names[i]+" facetado.png";
            File.WriteAllBytes(texturePath,t.EncodeToPNG());Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(texturePath,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.sRGBTexture=true;importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=reference.diffuseTexture.filterMode;importer.maxTextureSize=1024;importer.textureCompression=TextureImporterCompression.Compressed;importer.SaveAndReimport();
            var layer=data.terrainLayers[i+2];layer.diffuseTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);layer.tileSize=reference.tileSize;layer.tileOffset=reference.tileOffset;layer.smoothness=reference.smoothness;layer.normalMapTexture=null;EditorUtility.SetDirty(layer);
        }
        Object.DestroyImmediate(image);
        AssetDatabase.SaveAssets();
        foreach(string name in names)if(AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/"+name+" facetado.asset"))AssetDatabase.DeleteAsset(Folder+"/"+name+" facetado.asset");
        if(alreadyStyled)return;
        var alpha=data.GetAlphamaps(0,0,data.alphamapWidth,data.alphamapHeight);int ar=data.alphamapResolution;
        for(int z=0;z<ar;z++)for(int x=0;x<ar;x++)
        {
            float wx=terrain.transform.position.x+x*data.size.x/(ar-1),wz=terrain.transform.position.z+z*data.size.z/(ar-1);
            if(wx>=-40&&wx<=460&&wz>=-230&&wz<=170)continue;
            float edge=Mathf.Max(Mathf.Max(-40-wx,wx-460),Mathf.Max(-230-wz,wz-170));
            // The first sixty metres continue the original ground exactly, then introduce close palette variants.
            float influence=Smooth(0,60,edge);
            float siteDistance=world.sites.Min(s=>Mathf.Max(Mathf.Abs(s.position.x-wx)-24,Mathf.Abs(s.position.z-wz)-22));
            float soil=alpha[z,x,6]*(siteDistance<0?.8f:.35f);
            float quarry=Smooth(260,330,wx)*Smooth(140,210,wz);
            float wet=Smooth(300,380,wx)*(1-Smooth(-270,-195,wz));
            float forest=1-Smooth(-50,30,wx);
            float remainder=(1-quarry)*(1-wet);
            for(int k=0;k<7;k++)alpha[z,x,k]=0;
            alpha[z,x,0]=(1-soil)*(1-influence);
            alpha[z,x,2]=(1-soil)*influence*remainder*forest;
            alpha[z,x,3]=(1-soil)*influence*remainder*(1-forest);
            alpha[z,x,4]=(1-soil)*influence*quarry;
            alpha[z,x,5]=(1-soil)*influence*(1-quarry)*wet;
            alpha[z,x,6]=soil;
        }
        data.SetAlphamaps(0,0,alpha);terrain.Flush();EditorUtility.SetDirty(data);
    }
    static (Mesh,Material[]) CombinedTree(GameObject source,Bounds target,string name)
    {
        var combine=new List<CombineInstance>();var materials=new List<Material>();
        foreach(var f in source.GetComponentsInChildren<MeshFilter>(true))
        {
            var r=f.GetComponent<MeshRenderer>();if(!r||!f.sharedMesh)continue;
            for(int s=0;s<f.sharedMesh.subMeshCount;s++)
            {
                combine.Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=s,transform=source.transform.worldToLocalMatrix*f.transform.localToWorldMatrix});
                materials.Add(r.sharedMaterials[Mathf.Min(s,r.sharedMaterials.Length-1)]);
            }
        }
        var mesh=new Mesh{name=name};mesh.CombineMeshes(combine.ToArray(),false,true);mesh.RecalculateBounds();
        var b=mesh.bounds;float scale=target.size.y/b.size.y;var v=mesh.vertices;
        for(int j=0;j<v.Length;j++)v[j]=new Vector3((v[j].x-b.center.x)*scale+target.center.x,(v[j].y-b.min.y)*scale+target.min.y,(v[j].z-b.center.z)*scale+target.center.z);
        mesh.vertices=v;mesh.RecalculateBounds();return(Save(mesh,name+".asset"),materials.ToArray());
    }
    static void Trees()
    {
        var replacements=new Dictionary<Mesh,(Mesh mesh,Material[] materials)>();
        for(int i=1;i<=12;i++)
        {
            string path="Assets/World/MapExpansion/Arbol_"+i.ToString("00")+".prefab";
            var prefab=PrefabUtility.LoadPrefabContents(path);var f=prefab.GetComponentInChildren<MeshFilter>();
            Mesh original=f.sharedMesh;var target=original.bounds;
            bool pine=i==7||i==10||i==11;
            GameObject source;
            if(pine)source=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Nature+"Árbol joven.prefab"));
            else
            {
                string kind=i%2==0?"Árbol joven":"Árbol de copa ancha";
                source=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Nature+kind+".prefab"));
            }
            // Keep authored trunk/crown pairs together; variations affect width, never their vertical joint.
            foreach(var part in source.GetComponentsInChildren<MeshFilter>())if(part.name=="Copa")
            {var scale=part.transform.localScale;float width=.88f+(i%4)*.08f;part.transform.localScale=new Vector3(scale.x*width,scale.y,scale.z*(1.12f-(i%4)*.06f));}
            var replacement=CombinedTree(source,target,"Arbol principal "+i.ToString("00"));
            f.sharedMesh=replacement.Item1;f.GetComponent<MeshRenderer>().sharedMaterials=replacement.Item2;
            f.GetComponent<MeshRenderer>().renderingLayerMask=terrain.renderingLayerMask;
            replacements[original]=(replacement.Item1,replacement.Item2);
            PrefabUtility.SaveAsPrefabAsset(prefab,path);PrefabUtility.UnloadPrefabContents(prefab);Object.DestroyImmediate(source);
        }
        // Covers scene overrides as well as prefab-linked instances without changing wind targets or colliders.
        foreach(var f in world.GetComponentsInChildren<MeshFilter>(true))
            if(f.sharedMesh&&replacements.TryGetValue(f.sharedMesh,out var replacement))
            {f.sharedMesh=replacement.mesh;f.GetComponent<MeshRenderer>().sharedMaterials=replacement.materials;}
    }
    static void RoadsAndRocks()
    {
        Material Load(string path)=>AssetDatabase.LoadAssetAtPath<Material>(path);
        var shoulder=Load("Assets/World/RoadFinish/Arcen de grava.mat");var yellow=Load("Assets/World/RoadFinish/Ocre gastado.mat");
        var concrete=Load("Assets/ExteriorUpgrade/Materials/Hormigon erosionado.mat");
        var rock=Load("Assets/ExteriorUpgrade/NaturalRelief/Roca mate erosionada.mat");
        var leaves=Load("Assets/ExteriorUpgrade/NaturalRelief/Hoja olivo.mat");
        int stoneIndex=0;
        foreach(var r in world.GetComponentsInChildren<MeshRenderer>(true))
        {
            r.renderingLayerMask=terrain.renderingLayerMask;
            if(r.name=="Arcén de grava")r.sharedMaterial=shoulder;
            else if(r.name=="Marcas centrales gastadas")r.sharedMaterial=yellow;
            else if(r.name=="Explanada recuperada")r.sharedMaterial=concrete;
            else if(r.name=="Helechos y sotobosque")r.sharedMaterial=leaves;
            else if(r.name=="Afloramiento de cantera")
            {
                var f=r.GetComponent<MeshFilter>();var old=f.sharedMesh;
                var source=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/ExteriorUpgrade/NaturalRelief/Bloque rocoso irregular "+(stoneIndex++%5)+".asset");
                string name="Roca principal "+((stoneIndex-1)%5);
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/"+name+".asset");
                if(!mesh)
                {
                    mesh=Object.Instantiate(source);var b=mesh.bounds;var v=mesh.vertices;var target=old.bounds;
                    for(int k=0;k<v.Length;k++)v[k]=new Vector3((v[k].x-b.center.x)/b.size.x*target.size.x+target.center.x,(v[k].y-b.min.y)/b.size.y*target.size.y+target.min.y,(v[k].z-b.center.z)/b.size.z*target.size.z+target.center.z);
                    mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();mesh=Save(mesh,name+".asset");
                }
                f.sharedMesh=mesh;r.sharedMaterial=rock;var col=r.GetComponent<MeshCollider>();if(col){col.sharedMesh=null;col.sharedMesh=mesh;}
            }
        }
    }
}
#endif
