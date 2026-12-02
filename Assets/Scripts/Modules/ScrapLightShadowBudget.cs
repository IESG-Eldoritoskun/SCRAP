using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Keep nearby point-light shadows; illumination, sun and spotlights remain authored.</summary>
public sealed class ScrapLightShadowBudget : MonoBehaviour
{
    private sealed class Entry
    {
        public Light light;public LightShadows shadows;public float strength;public bool selected;
        public UniversalAdditionalLightData data;public int tier;public bool addedData;
    }
    private readonly List<Entry> entries=new List<Entry>();
    private readonly HashSet<Light> registered=new HashSet<Light>();
    private readonly List<Entry> candidates=new List<Entry>();
    private static readonly ProfilerMarker marker=new ProfilerMarker("SCRAP.ShadowsBudget");
    private float nextCheck;
    private void OnEnable()
    {
        for(int i=0;i<SceneManager.sceneCount;i++)RegisterScene(SceneManager.GetSceneAt(i),LoadSceneMode.Additive);
        SceneManager.sceneLoaded+=RegisterScene;
    }
    private void RegisterScene(Scene scene,LoadSceneMode mode)
    {
        if(!scene.isLoaded)return;
        foreach(var root in scene.GetRootGameObjects())foreach(var light in root.GetComponentsInChildren<Light>(true))
        {
            if(light.type!=LightType.Point||light.shadows==LightShadows.None||!registered.Add(light))continue;
            var data=light.GetComponent<UniversalAdditionalLightData>();bool added=!data;
            if(added){int layers=light.renderingLayerMask;data=light.gameObject.AddComponent<UniversalAdditionalLightData>();data.renderingLayers=(RenderingLayerMask)layers;}
            entries.Add(new Entry{light=light,shadows=light.shadows,strength=light.shadowStrength,data=data,tier=data.additionalLightsShadowResolutionTier,addedData=added});
            if(data)data.additionalLightsShadowResolutionTier=UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
        }
    }
    private void Update()
    {
        using(marker.Auto())
        {
            if(Time.unscaledTime>=nextCheck)
            {
                nextCheck=Time.unscaledTime+.35f;candidates.Clear();
                foreach(var entry in entries)
                {
                    entry.selected=false;var light=entry.light;
                    if(light&&light.isActiveAndEnabled&&light.intensity>.01f&&(light.transform.position-transform.position).sqrMagnitude<40*40)candidates.Add(entry);
                }
                candidates.Sort(CompareDistance);
                for(int i=0;i<Mathf.Min(4,candidates.Count);i++)candidates[i].selected=true;
            }
            foreach(var entry in entries)
            {
                if(!entry.light)continue;var light=entry.light;
                float target=entry.selected?entry.strength:0;
                light.shadowStrength=Mathf.MoveTowards(light.shadowStrength,target,Time.deltaTime*Mathf.Max(.1f,entry.strength)/.3f);
                light.shadows=light.shadowStrength>.001f?entry.shadows:LightShadows.None;
            }
        }
    }
    private int CompareDistance(Entry a,Entry b)
    {
        float Score(Entry e)=>(e.light.transform.position-transform.position).sqrMagnitude*(e.light.shadows!=LightShadows.None?.8f:1);
        return Score(a).CompareTo(Score(b));
    }
    private void OnDisable()
    {
        SceneManager.sceneLoaded-=RegisterScene;
        foreach(var entry in entries)if(entry.light)
        {entry.light.shadows=entry.shadows;entry.light.shadowStrength=entry.strength;if(entry.data&&Application.isPlaying){entry.data.additionalLightsShadowResolutionTier=entry.tier;if(entry.addedData)Destroy(entry.data);}}
        entries.Clear();registered.Clear();
    }
}
