using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ValidateZoneInteriors
{
    public static object Main()
    {
        var report=new List<object>();
        foreach(var entry in EditorBuildSettings.scenes.Where(e=>e.path.Contains("Zone0")))
        {
            var scene=EditorSceneManager.OpenPreviewScene(entry.path);
            try
            {
                var roots=scene.GetRootGameObjects();
                var colliders=roots.SelectMany(r=>r.GetComponentsInChildren<Collider>()).Where(c=>c.enabled&&!c.isTrigger).ToArray();
                int tested=0; var leaks=new List<string>();
                Action<Vector3,Vector3,string> check=(p,d,label)=>
                {
                    tested++;
                    if(!colliders.Any(c=>c.Raycast(new Ray(p-d*.7f,d),out var hit,1.6f)))
                        leaks.Add(label+" "+p.ToString("F2"));
                };
                Action<float,float,float,float,float[]> rectangle=(cx,cz,hx,hz,heights)=>
                {
                    foreach(float y in heights)
                    {
                        for(float x=-hx+.35f;x<hx;x+=.7f)
                        {
                            bool entryGap=entry.path.Contains("Zone02")&&x>4&&x<8&&y<4.5f;
                            if(!entryGap)check(new Vector3(cx+x,y,cz+hz),Vector3.forward,"north");
                            check(new Vector3(cx+x,y,cz-hz),Vector3.back,"south");
                        }
                        for(float z=-hz+.35f;z<hz;z+=.7f)
                        {
                            check(new Vector3(cx+hx,y,cz+z),Vector3.right,"east");
                            bool entryGap=entry.path.Contains("Zone03")&&z>-15&&z<-12&&y<3.2f;
                            if(!entryGap)check(new Vector3(cx-hx,y,cz+z),Vector3.left,"west");
                        }
                    }
                };
                Action<float,float,float,float,float> roof=(cx,cz,hx,hz,h)=>
                {
                    for(float x=-hx+.3f;x<hx;x+=1.4f)
                    for(float z=-hz+.3f;z<hz;z+=1.4f)
                        check(new Vector3(cx+x,h,cz+z),Vector3.up,"roof");
                };
                if(entry.path.Contains("Zone01"))
                {
                    foreach(float y in new[]{.8f,2.4f,4.7f,7.4f})
                    {
                        for(float x=10.6f;x<26.4f;x+=.7f)
                        {check(new Vector3(x,y,11.2f),Vector3.forward,"north");check(new Vector3(x,y,-11.2f),Vector3.back,"south");}
                        for(float z=-10.8f;z<11;z+=.7f)
                        {
                            check(new Vector3(26.6f,y,z),Vector3.right,"east");
                            if(Mathf.Abs(z)>6.25f)check(new Vector3(10.2f,y,z),Vector3.left,"west shoulders");
                        }
                        for(float x=.6f;x<10;x+=.7f)
                        {check(new Vector3(x,y,6.2f),Vector3.forward,"bay north");check(new Vector3(x,y,-6.2f),Vector3.back,"bay south");}
                        for(float z=-5.8f;z<6;z+=.7f)check(new Vector3(.2f,y,z),Vector3.left,"bay west");
                    }
                    roof(18.4f,0,8.1f,11.1f,7.6f);roof(5.4f,0,5.1f,6.1f,7.6f);
                }
                if(entry.path.Contains("Zone02"))
                {rectangle(200,90,12.2f,14.2f,new[]{.8f,2.4f,4.25f,5.5f,7.6f});roof(200,90,12.1f,14.1f,7.9f);}
                if(entry.path.Contains("Zone03"))
                {rectangle(190,-150,12.2f,17.2f,new[]{1f,3f,5.5f,7.5f,8.85f});roof(190,-150,12.1f,17.1f,9f);}
                if(entry.path.Contains("Zone04"))
                {
                    Vector3 center=new Vector3(420,0,1.41250038f);
                    Vector3[] p={new Vector3(-5,0,-12),new Vector3(5,0,-12),new Vector3(12,0,-5),new Vector3(12,0,5),new Vector3(5,0,12),new Vector3(-5,0,12),new Vector3(-12,0,5),new Vector3(-12,0,-5)};
                    for(int i=0;i<8;i++)for(int k=0;k<14;k++)foreach(float y in new[]{.8f,3f,5.5f,7.05f})
                    {
                        var q=Vector3.Lerp(p[i],p[(i+1)%8],(k+.5f)/14f);
                        if(i==0&&Mathf.Abs(q.x)<1.85f&&y<3.9f)continue;
                        var dir=Vector3.Cross(Vector3.up,p[(i+1)%8]-p[i]).normalized;
                        check(center+q+Vector3.up*y,dir,"octagonal wall");
                    }
                    for(float x=-11.6f;x<12;x+=1.4f)for(float z=-11.6f;z<12;z+=1.4f)
                    {if(Mathf.Abs(x)+Mathf.Abs(z)<16.7f)check(center+new Vector3(x,7.25f,z),Vector3.up,"octagonal roof");}
                }
                var all=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var missingScripts=all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                var missingPrefabs=all.Count(t=>PrefabUtility.IsPrefabAssetMissing(t.gameObject));
                var pink=roots.SelectMany(r=>r.GetComponentsInChildren<Renderer>(true)).SelectMany(r=>r.sharedMaterials).Where(m=>m&&(!m.shader||!m.shader.isSupported||m.shader.name.Contains("InternalError"))).Select(m=>m.name).Distinct().ToArray();
                report.Add(new{entry.path,tested,leaks,missingScripts,missingPrefabs,invalidShaders=pink});
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        System.IO.File.WriteAllText("Temp/interior-validation.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
        return report;
    }
}
