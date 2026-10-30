using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Authoring only. Local volumes keep the exterior and menu out of this grade.
public static class DarkenZoneLighting
{
    const string Folder="Assets/EnvironmentUpgrade/Lighting";
    const string RootName="ILUMINACION - Interior oscuro y focos HDR";
    static readonly Dictionary<Material,Material> Emissive=new Dictionary<Material,Material>();
    public static object Main()
    {
        if(EditorApplication.isPlaying||EditorApplication.isCompiling)throw new InvalidOperationException("Stop Play first.");
        if(Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Save unsaved scene changes first.");
        var urp=UniversalRenderPipeline.asset;
        if(!urp)throw new InvalidOperationException("The active pipeline must be URP.");
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/EnvironmentUpgrade","Lighting");
        if(!AssetDatabase.IsValidFolder(Folder+"/Materials"))AssetDatabase.CreateFolder(Folder,"Materials");
        urp.supportsHDR=true;
        var pipelineSettings=new SerializedObject(urp);
        var softShadows=pipelineSettings.FindProperty("m_SoftShadowsSupported");
        if(softShadows==null)throw new InvalidOperationException("Missing URP soft-shadow setting.");
        softShadows.boolValue=true;pipelineSettings.ApplyModifiedProperties();EditorUtility.SetDirty(urp);
        Profile();AssetDatabase.SaveAssets();
        var setup=EditorSceneManager.GetSceneManagerSetup();var results=new List<object>();
        try
        {
            foreach(var entry in EditorBuildSettings.scenes.Where(e=>e.path.Contains("Zone0")))
            {
                var scene=EditorSceneManager.OpenScene(entry.path);
                var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Folder+"/DarkIndustrial.asset");
                if(!profile||profile.components.Count<4)throw new InvalidOperationException("Missing saved dark-lighting profile.");
                foreach(var old in scene.GetRootGameObjects().Where(g=>g.name==RootName).ToArray())UnityEngine.Object.DestroyImmediate(old);
                var roots=scene.GetRootGameObjects();
                RenderSettings.ambientMode=AmbientMode.Flat;
                RenderSettings.ambientLight=new Color(.12f,.145f,.18f);
                RenderSettings.ambientIntensity=1;
                var lights=roots.Where(r=>!r.name.StartsWith("EXTERIOR")).SelectMany(r=>r.GetComponentsInChildren<Light>(true)).ToArray();
                foreach(var l in lights)
                {
                    if(l.type==LightType.Directional){l.enabled=false;continue;}
                    if(l.name=="Workshop practical"){l.intensity=1;l.range=10;}
                    if(l.name=="Emergency hall light"){l.intensity=1.5f;l.range=11;}
                    if(l.name=="Window daylight"){l.intensity=1.5f;l.range=9;}
                }
                var shadowLights=lights.Where(l=>l.enabled&&l.type==LightType.Spot).OrderByDescending(l=>l.intensity).Take(2).ToArray();
                foreach(var l in shadowLights)
                {
                    l.shadows=LightShadows.Soft;l.shadowStrength=.85f;
                    l.shadowBias=.05f;l.shadowNormalBias=.3f;l.shadowCustomResolution=512;
                }
                foreach(var probe in roots.SelectMany(r=>r.GetComponentsInChildren<ReflectionProbe>(true)))probe.intensity=.25f;
                int emissiveRenderers=0;
                foreach(var r in roots.Where(g=>!g.name.StartsWith("EXTERIOR")).SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)))
                {
                    var mats=r.sharedMaterials;bool changed=false;
                    for(int i=0;i<mats.Length;i++)
                    {
                        var m=mats[i];if(!m||!m.HasProperty("_EmissionColor"))continue;
                        string path=AssetDatabase.GetAssetPath(m);
                        if(path.StartsWith(Folder))continue;
                        if(!path.StartsWith("Assets/Zone0"))continue;
                        var color=m.GetColor("_EmissionColor");if(color.maxColorComponent<.05f)continue;
                        if(!Emissive.TryGetValue(m,out var glow))
                        {
                            string target=Folder+"/Materials/"+m.name+"_"+AssetDatabase.AssetPathToGUID(path).Substring(0,8)+".mat";
                            glow=AssetDatabase.LoadAssetAtPath<Material>(target);
                            if(!glow){glow=new Material(m);AssetDatabase.CreateAsset(glow,target);}
                            glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(color.r*1.8f,color.g*1.8f,color.b*1.8f,1));
                            EditorUtility.SetDirty(glow);Emissive[m]=glow;
                        }
                        mats[i]=glow;changed=true;
                    }
                    if(changed){r.sharedMaterials=mats;emissiveRenderers++;}
                }
                var root=new GameObject(RootName);
                bool z1=entry.path.Contains("Zone01"),z2=entry.path.Contains("Zone02"),z3=entry.path.Contains("Zone03");
                Vector3 center=z1?new Vector3(13.4f,3.5f,0):z2?new Vector3(200,3.5f,90):z3?new Vector3(190,4,-150):new Vector3(420,3.5f,1.41250038f);
                Vector3 size=z1?new Vector3(28,10,24):z2?new Vector3(26,10,30):z3?new Vector3(26,11,36):new Vector3(26,10,30);
                root.transform.position=center;
                var volume=root.AddComponent<Volume>();volume.isGlobal=false;volume.priority=30;volume.weight=1;volume.blendDistance=1.5f;volume.sharedProfile=profile;
                var bounds=root.AddComponent<BoxCollider>();bounds.isTrigger=true;bounds.size=size;
                // Give the new service lamps a luminous underside matching the actual light.
                foreach(var l in lights.Where(l=>l.name=="Luz rasante de servicio"))
                {
                    var face=GameObject.CreatePrimitive(PrimitiveType.Cube);face.name="Difusor luminoso del foco";face.transform.SetParent(root.transform,true);
                    face.transform.position=l.transform.position+Vector3.up*.17f;face.transform.localScale=new Vector3(.82f,.025f,.15f);
                    UnityEngine.Object.DestroyImmediate(face.GetComponent<Collider>());
                    face.GetComponent<Renderer>().sharedMaterial=LampMaterial(l.color);
                }
                int cameras=0;
                foreach(var camera in roots.SelectMany(r=>r.GetComponentsInChildren<Camera>(true)))
                {
                    var data=camera.GetComponent<UniversalAdditionalCameraData>();if(!data)data=camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                    camera.allowHDR=true;data.renderPostProcessing=true;data.volumeLayerMask|=1;
                    data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;cameras++;
                }
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                results.Add(new{scene=entry.path,directionalFillsDisabled=lights.Count(l=>l.type==LightType.Directional),shadowSpots=shadowLights.Length,emissiveRenderers,cameras,localProfile=AssetDatabase.GetAssetPath(profile)});
            }
            AssetDatabase.SaveAssets();
        }
        finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        return results;
    }
    static VolumeProfile Profile()
    {
        string path=Folder+"/DarkIndustrial.asset";var p=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if(!p){p=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(p,path);}
        var bloom=Effect<Bloom>(p);bloom.threshold.Override(.7f);bloom.intensity.Override(1.1f);bloom.scatter.Override(.6f);bloom.highQualityFiltering.Override(true);
        var tone=Effect<Tonemapping>(p);tone.mode.Override(TonemappingMode.ACES);
        var color=Effect<ColorAdjustments>(p);color.postExposure.Override(.05f);color.contrast.Override(14);color.saturation.Override(-7);
        var vignette=Effect<Vignette>(p);vignette.intensity.Override(.2f);vignette.smoothness.Override(.65f);
        EditorUtility.SetDirty(p);return p;
    }
    static T Effect<T>(VolumeProfile p) where T:VolumeComponent
    {
        if(p.TryGet<T>(out var component))return component;
        component=p.Add<T>();AssetDatabase.AddObjectToAsset(component,p);return component;
    }
    static Material LampMaterial(Color c)
    {
        string name=c.b>c.r?"ColdLampHDR":"WarmLampHDR";string path=Folder+"/Materials/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.SetColor("_BaseColor",c);m.SetColor("_EmissionColor",c*4);m.EnableKeyword("_EMISSION");EditorUtility.SetDirty(m);return m;
    }
}
