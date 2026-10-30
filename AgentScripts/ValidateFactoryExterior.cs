using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ValidateFactoryExterior
{
    public static object Main()
    {
        var scene=EditorSceneManager.OpenPreviewScene("Assets/Scenes/Exterior_Fabrica.unity");
        GameObject capsuleObject=null;
        try
        {
            var roots=scene.GetRootGameObjects();var design=roots.Single(r=>r.name=="DISENO - Colonia industrial abandonada");
            var renderers=roots.SelectMany(r=>r.GetComponentsInChildren<Renderer>(true)).ToArray();
            var transforms=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            int missingScripts=transforms.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            int missingPrefabs=transforms.Count(t=>PrefabUtility.IsPrefabAssetMissing(t.gameObject));
            var invalidMaterials=renderers.SelectMany(r=>r.sharedMaterials).Where(m=>!m||!m.shader||!m.shader.isSupported||m.shader.name.Contains("InternalError")).Select(m=>m?m.name:"null").Distinct().ToArray();
            var obstacles=design.GetComponentsInChildren<Collider>().Where(c=>c.enabled&&!c.isTrigger).ToArray();
            capsuleObject=new GameObject("Temporary route clearance capsule");var capsule=capsuleObject.AddComponent<CapsuleCollider>();capsule.radius=.3f;capsule.height=1.8f;capsule.center=Vector3.up*.9f;
            var blocked=new List<string>();int samples=0,roads=0;
            foreach(var road in roots.SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>(true)).Where(r=>r.name=="Camino de concreto"))
            {
                roads++;var a=road.transform.TransformPoint(new Vector3(0,.5f,-.48f));var b=road.transform.TransformPoint(new Vector3(0,.5f,.48f));int steps=Mathf.CeilToInt(Vector3.Distance(a,b));
                for(int i=0;i<=steps;i++)
                {
                    var p=Vector3.Lerp(a,b,i/(float)steps)+Vector3.up*.055f;samples++;
                    var region=new Bounds(p+Vector3.up*.9f,new Vector3(.6f,1.8f,.6f));
                    foreach(var obstacle in obstacles)
                    {
                        if(!region.Intersects(obstacle.bounds))continue;
                        if(Physics.ComputePenetration(capsule,p,Quaternion.identity,obstacle,obstacle.transform.position,obstacle.transform.rotation,out var direction,out var distance)&&distance>.035f)
                        {blocked.Add(obstacle.name+" at "+p.ToString("F2"));break;}
                    }
                }
            }
            var terrain=roots.SelectMany(r=>r.GetComponentsInChildren<Terrain>(true)).Single();
            var result=new{roads,routeSamples=samples,blockedSamples=blocked,missingScripts,missingPrefabs,invalidMaterials,
                terrainColliderMatches=terrain.GetComponent<TerrainCollider>().terrainData==terrain.terrainData,
                terrainLayers=terrain.terrainData.terrainLayers.Length,
                exteriorRenderersWithWrongLightLayer=renderers.Count(r=>r.renderingLayerMask!=2),
                scopedLights=roots.SelectMany(r=>r.GetComponentsInChildren<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>(true)).Select(l=>new{l.name,mask=(uint)l.renderingLayers}).ToArray()};
            System.IO.File.WriteAllText("Temp/exterior-validation.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
        }
        finally{if(capsuleObject)UnityEngine.Object.DestroyImmediate(capsuleObject);EditorSceneManager.ClosePreviewScene(scene);}
    }
}
