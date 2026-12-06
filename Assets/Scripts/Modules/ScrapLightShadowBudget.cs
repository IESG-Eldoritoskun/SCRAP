using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Keep nearby point-light shadows and fade only the lights whose selection changed.</summary>
public sealed class ScrapLightShadowBudget : MonoBehaviour
{
    private sealed class Entry
    {
        public Light Light;
        public LightShadows Shadows;
        public float AuthoredStrength, Strength, Target, Score;
        public UniversalAdditionalLightData Data;
        public int Tier;
        public bool AddedData, Selected, Fading;
    }

    private readonly List<Entry> entries = new();
    private readonly HashSet<Light> registered = new();
    private readonly List<Entry> nearest = new(5);
    private readonly List<Entry> fading = new();
    private static readonly ProfilerMarker marker = new("SCRAP.ShadowsBudget");
    private float nextCheck;

    private void OnEnable()
    {
        nextCheck = 0f;
        for (int i = 0; i < SceneManager.sceneCount; i++) RegisterScene(SceneManager.GetSceneAt(i), LoadSceneMode.Additive);
        SceneManager.sceneLoaded += RegisterScene;
    }

    private void RegisterScene(Scene scene, LoadSceneMode mode)
    {
        if (!scene.isLoaded) return;
        foreach (var root in scene.GetRootGameObjects())
        foreach (var light in root.GetComponentsInChildren<Light>(true))
        {
            if (light.type != LightType.Point || light.shadows == LightShadows.None || !registered.Add(light)) continue;
            var data = light.GetComponent<UniversalAdditionalLightData>();
            bool added = !data;
            if (added)
            {
                var layers = light.renderingLayerMask;
                data = light.gameObject.AddComponent<UniversalAdditionalLightData>();
                data.renderingLayers = (RenderingLayerMask)layers;
            }
            float strength = light.shadowStrength;
            var shadows = light.shadows;
            if (strength <= .001f) light.shadows = LightShadows.None;
            entries.Add(new Entry { Light = light, Shadows = shadows, AuthoredStrength = strength,
                Strength = strength, Target = strength, Data = data, Tier = data.additionalLightsShadowResolutionTier, AddedData = added });
            data.additionalLightsShadowResolutionTier = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
        }
        nextCheck = 0f;
    }

    private void Update()
    {
        using (marker.Auto())
        {
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + .35f;
                SelectLights();
            }
            AdvanceFades(Time.deltaTime);
        }
    }

    private void SelectLights()
    {
        nearest.Clear();
        Vector3 origin = transform.position;
        foreach (var entry in entries)
        {
            entry.Selected = false;
            var light = entry.Light;
            if (!light || !light.isActiveAndEnabled || light.intensity <= .01f) continue;
            float distance = (light.transform.position - origin).sqrMagnitude;
            if (distance >= 40f * 40f) continue;
            entry.Score = distance * (entry.Strength > .001f ? .8f : 1f);
            int index = 0;
            while (index < nearest.Count && nearest[index].Score <= entry.Score) index++;
            if (index == 4) continue;
            nearest.Insert(index, entry);
            if (nearest.Count > 4) nearest.RemoveAt(4);
        }
        foreach (var entry in nearest) entry.Selected = true;
        foreach (var entry in entries)
        {
            entry.Target = entry.Selected ? entry.AuthoredStrength : 0f;
            if (!entry.Light || entry.Fading || entry.Strength == entry.Target) continue;
            entry.Fading = true;
            fading.Add(entry);
        }
    }

    private void AdvanceFades(float seconds)
    {
        for (int i = fading.Count - 1; i >= 0; i--)
        {
            var entry = fading[i];
            var light = entry.Light;
            if (light)
            {
                float strength = Mathf.MoveTowards(entry.Strength, entry.Target, seconds * Mathf.Max(.1f, entry.AuthoredStrength) / .3f);
                if (strength != entry.Strength)
                {
                    light.shadowStrength = strength;
                    if ((strength > .001f) != (entry.Strength > .001f))
                        light.shadows = strength > .001f ? entry.Shadows : LightShadows.None;
                    entry.Strength = strength;
                }
                if (strength != entry.Target) continue;
            }
            entry.Fading = false;
            fading.RemoveAt(i);
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= RegisterScene;
        foreach (var entry in entries)
        {
            if (!entry.Light) continue;
            entry.Light.shadows = entry.Shadows;
            entry.Light.shadowStrength = entry.AuthoredStrength;
            if (!entry.Data || !Application.isPlaying) continue;
            entry.Data.additionalLightsShadowResolutionTier = entry.Tier;
            if (entry.AddedData) Destroy(entry.Data);
        }
        entries.Clear();
        registered.Clear();
        nearest.Clear();
        fading.Clear();
    }
}
