#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Lower-detail undergrowth built from the actual artist meshes, preserving colors and full-size bounds.</summary>
public static class ScrapVegetationLodBuilder
{
    const string Folder="Assets/World/MapExpansion/Forest";
    public static Mesh Generate(int kind)
    {
        var source=AssetDatabase.LoadAssetAtPath<Mesh>($"{Folder}/Forest_{kind}_Near.asset");
        if(!source)throw new InvalidOperationException("Missing near vegetation mesh "+kind);
        float ratio=kind==5?.22f:kind==6?.18f:.1f;
        var points=source.vertices;var colors=source.colors;var normals=source.normals;var indices=source.triangles;var bounds=source.bounds;
        var size=Vector3.Max(bounds.size*ratio,Vector3.one*.001f);var clusters=new Dictionary<(int,int,int,bool),int>();var weld=new int[points.Length];
        for(int i=0;i<points.Length;i++)
        {
            var p=points[i]-bounds.min;var key=(Mathf.FloorToInt(p.x/size.x),Mathf.FloorToInt(p.y/size.y),Mathf.FloorToInt(p.z/size.z),colors[i].a>.5f);
            if(!clusters.TryGetValue(key,out int representative)){representative=i;clusters.Add(key,i);}weld[i]=representative;
        }
        var output=new List<Vector3>();var shades=new List<Color>();var directions=new List<Vector3>();var faces=new HashSet<(int,int,int)>();
        for(int i=0;i<indices.Length;i+=3)
        {
            int a=weld[indices[i]],b=weld[indices[i+1]],c=weld[indices[i+2]];if(a==b||a==c||b==c)continue;
            int min=Mathf.Min(a,Mathf.Min(b,c)),max=Mathf.Max(a,Mathf.Max(b,c));if(!faces.Add((min,a+b+c-min-max,max)))continue;
            if(Vector3.Cross(points[b]-points[a],points[c]-points[a]).sqrMagnitude<1e-12f)continue;
            output.Add(points[a]);output.Add(points[b]);output.Add(points[c]);
            for(int j=0;j<3;j++){shades.Add(colors[indices[i+j]]);directions.Add(normals[indices[i+j]]);}
        }
        if(output.Count<9)throw new InvalidOperationException("LOD too small: "+kind);
        var compact=new Bounds(output[0],Vector3.zero);foreach(var p in output)compact.Encapsulate(p);
        if(compact.size.x<bounds.size.x*.65f||compact.size.y<bounds.size.y*.65f||compact.size.z<bounds.size.z*.65f)
            throw new InvalidOperationException("LOD lost its silhouette: "+kind);
        // Keep root placement, height and overall silhouette consistent at a LOD transition.
        var stretch=new Vector3(bounds.size.x/compact.size.x,bounds.size.y/compact.size.y,bounds.size.z/compact.size.z);
        for(int i=0;i<output.Count;i++)output[i]=bounds.min+Vector3.Scale(output[i]-compact.min,stretch);
        string path=$"{Folder}/Forest_{kind}_Far.asset";var result=AssetDatabase.LoadAssetAtPath<Mesh>(path);bool existed=result;if(!result)result=new Mesh{name=$"Forest_{kind}_Far"};
        result.Clear();result.indexFormat=IndexFormat.UInt32;result.SetVertices(output);result.SetNormals(directions);result.SetColors(shades);
        var triangles=new int[output.Count];for(int i=0;i<triangles.Length;i++)triangles[i]=i;result.SetTriangles(triangles,0);result.RecalculateBounds();result.UploadMeshData(false);
        if(existed)EditorUtility.SetDirty(result);else AssetDatabase.CreateAsset(result,path);return result;
    }
    [MenuItem("SCRAP/Mapa/Actualizar detalle lejano del sotobosque")]
    public static void Refresh()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");
        var lods=new[]{Generate(5),Generate(6),Generate(7)};
        var affected=new HashSet<UnityEngine.SceneManagement.Scene>();
        foreach(var forest in UnityEngine.Object.FindObjectsByType<ScrapInstancedForest>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(forest.distantMeshes==null||forest.distantMeshes.Length<8)continue;
            var meshes=(Mesh[])forest.distantMeshes.Clone();for(int i=0;i<3;i++)meshes[i+5]=lods[i];forest.distantMeshes=meshes;
            EditorUtility.SetDirty(forest);EditorSceneManager.MarkSceneDirty(forest.gameObject.scene);
            affected.Add(forest.gameObject.scene);
        }
        AssetDatabase.SaveAssets();
        foreach(var scene in affected)EditorSceneManager.SaveScene(scene);
    }
}
#endif
