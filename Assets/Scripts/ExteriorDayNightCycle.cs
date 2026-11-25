using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System;
using System.Linq;

/// <summary>
/// Cycles between overcast day and lamp-lit night. Press N to skip ahead.
/// </summary>
public sealed class ExteriorDayNightCycle : MonoBehaviour
{
    [SerializeField] private Light keyLight;
    [SerializeField] private Light[] lamps;
    [SerializeField] private Volume atmosphereVolume;
    [SerializeField] private Material aeroFogMaterial;
    [SerializeField] private GameObject daySun;
    [SerializeField] private GameObject nightMoon;
    [SerializeField, Min(0.2f)] private float transitionSeconds = 1.6f;
    [SerializeField, Min(1f)] private float minutesPerPhase = 5f;
    [SerializeField] private bool startAtNight;

    private float nightAmount;
    private float targetNightAmount;
    private float phaseElapsed;
    private bool manualTransition;
    private const float TwilightSeconds = 30f;
    private float dayVolumeWeight;
    private Material skyInstance;
    private Bloom bloom;
    private ColorAdjustments colorAdjustments;
    private Vignette vignette;
    private Renderer[] lampPools;
    private MaterialPropertyBlock poolProperties;

    // Full-moon baseline: the world remains nocturnal, but silhouettes, paths
    // and building edges stay readable even outside a lamp pool.
    private readonly Color nightAmbient = new Color(.23f, .27f, .34f);
    private readonly Color dayFog = new Color(117f / 255f, 134f / 255f, 158f / 255f);
    private readonly Color nightFog = new Color(0.045f, 0.055f, 0.085f);

    private void Awake()
    {
        CollectExteriorLamps();
        lampPools = FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(renderer => renderer.gameObject.scene == gameObject.scene)
            .Where(renderer => renderer.name.IndexOf("Pool de luz", StringComparison.OrdinalIgnoreCase) >= 0)
            .ToArray();
        nightAmount = targetNightAmount = startAtNight ? 1f : 0f;
        if (RenderSettings.skybox != null)
        {
            skyInstance = new Material(RenderSettings.skybox);
            RenderSettings.skybox = skyInstance;
        }

        if (atmosphereVolume != null && atmosphereVolume.profile != null)
        {
            dayVolumeWeight = atmosphereVolume.weight;
            atmosphereVolume.profile.TryGet(out bloom);
            atmosphereVolume.profile.TryGet(out colorAdjustments);
            atmosphereVolume.profile.TryGet(out vignette);
        }
        ApplyLighting();
    }

    private void CollectExteriorLamps()
    {
        var discovered = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(light => light.gameObject.scene == gameObject.scene)
            .Where(light => light.type != LightType.Directional)
            .Where(light => light.name.IndexOf("luz", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            light.name.IndexOf("downlight", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            light.name.IndexOf("lamp", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            (light.transform.parent != null && light.transform.parent.name.StartsWith("Farol de emergencia")))
            .ToArray();
        lamps = (lamps ?? Array.Empty<Light>()).Concat(discovered)
            .Where(light => light != null && light.gameObject.scene == gameObject.scene).Distinct().ToArray();
        foreach (var lamp in lamps)
        {
            lamp.enabled = true;
            bool downlight = IsDownlight(lamp);
            lamp.type = downlight ? LightType.Spot : LightType.Point;
            lamp.range = downlight ? 12f : GetCoverageRange(lamp);
            // Point lights inside a lamp housing can self-occlude; the fixture stays
            // dark while the light is reserved for the readable ground pool.
            lamp.shadows = LightShadows.None;
            lamp.shadowStrength = 0f;
            lamp.renderingLayerMask = 3;
            if (downlight)
            {
                lamp.spotAngle = 108f;
                lamp.innerSpotAngle = 78f;
                lamp.transform.rotation = Quaternion.LookRotation(Vector3.down, lamp.transform.parent != null ? lamp.transform.parent.forward : Vector3.forward);
            }
            // Exterior fixtures share a restrained sodium-amber palette.  It reads
            // clearly against the blue night without the cold lamps disappearing.
            lamp.color = new Color(1f, 191f / 255f, 71f / 255f);
        }
    }

    private void Update()
    {
        float phaseSeconds = minutesPerPhase * 60f;
        phaseElapsed += Time.deltaTime;
        bool skip = Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame;
        if (skip || phaseElapsed >= phaseSeconds)
        {
            targetNightAmount = targetNightAmount < .5f ? 1f : 0f;
            phaseElapsed = skip ? 0f : phaseElapsed - phaseSeconds;
            manualTransition = skip;
        }

        if (Mathf.Approximately(nightAmount, targetNightAmount)) return;
        float step = manualTransition ? Time.unscaledDeltaTime / transitionSeconds : Time.deltaTime / TwilightSeconds;
        nightAmount = Mathf.MoveTowards(nightAmount, targetNightAmount, step);
        ApplyLighting();
    }

    private void ApplyLighting()
    {
        float t = Mathf.SmoothStep(0f, 1f, nightAmount);
        // Fade out the daytime grade so the amber spill stays visible in the Game cameras.
        if (atmosphereVolume != null)
            atmosphereVolume.weight = Mathf.Lerp(dayVolumeWeight, 0f, t);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(.40f, .48f, .60f), nightAmbient, t);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.30f, .34f, .39f), nightAmbient * .72f, t);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(.16f, .18f, .16f), nightAmbient * .38f, t);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Color.Lerp(dayFog, nightFog, t);
        RenderSettings.fogDensity = Mathf.Lerp(.0024f, .0028f, t);

        if (keyLight != null)
        {
            keyLight.color = Color.Lerp(new Color(1f, .97f, .90f), new Color(.42f, .50f, .68f), t);
            keyLight.intensity = Mathf.Lerp(2.2f, .84f, t);
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = .72f;
            keyLight.transform.rotation = Quaternion.Slerp(
                Quaternion.Euler(40f, -30f, 0f), Quaternion.Euler(14f, 142f, 0f), t);
            RenderSettings.sun = keyLight;
        }

        if (skyInstance != null)
        {
            SetSkyColor("_Horizon", Color.Lerp(dayFog, new Color(.030f, .050f, .095f), t));
            SetSkyColor("_Zenith", Color.Lerp(new Color(.16f, .32f, .53f), new Color(.012f, .025f, .065f), t));
            SetSkyColor("_Ground", Color.Lerp(new Color(.31f, .35f, .39f), new Color(.012f, .022f, .045f), t));
            SetSkyColor("_CloudLight", Color.Lerp(new Color(.92f, .90f, .84f), new Color(.15f, .19f, .30f), t));
            SetSkyColor("_CloudShade", Color.Lerp(new Color(.35f, .41f, .49f), new Color(.022f, .035f, .075f), t));
            if (skyInstance.HasProperty("_SunVisibility")) skyInstance.SetFloat("_SunVisibility", 1f - t);
            if (keyLight && skyInstance.HasProperty("_SunDirection"))
                skyInstance.SetVector("_SunDirection", -keyLight.transform.forward);
        }

        if (lamps != null)
        {
            for (int i = 0; i < lamps.Length; i++)
            {
                if (lamps[i] == null) continue;
                float flicker = .95f + Mathf.PerlinNoise(i * 2.17f, Time.unscaledTime * 1.2f) * .05f;
                bool downlight = IsDownlight(lamps[i]);
                lamps[i].color = new Color(1f, 191f / 255f, 71f / 255f);
                float coverageRange = downlight ? 12f : GetCoverageRange(lamps[i]);
                // Match the patio fixture's lateral spill onto nearby walls and props.
                float coverageIntensity = downlight ? 750f : GetCoverageIntensity(lamps[i]);
                lamps[i].intensity = Mathf.Lerp(0f, coverageIntensity * flicker, t);
                lamps[i].range = Mathf.Lerp(2f, coverageRange, t);
            }
        }

        if (lampPools != null)
        {
            poolProperties ??= new MaterialPropertyBlock();
            foreach (var pool in lampPools)
            {
                if (pool == null) continue;
                pool.GetPropertyBlock(poolProperties);
                poolProperties.SetColor("_Color", new Color(1f, .65f, .18f, Mathf.Lerp(0f, .28f, t)));
                pool.SetPropertyBlock(poolProperties);
            }
        }

        // The sky shader draws the sun at infinity, aligned with the directional light.
        if (daySun != null) daySun.SetActive(false);
        if (nightMoon != null) nightMoon.SetActive(t >= .5f);

        if (aeroFogMaterial != null)
        {
            // The volumetric layer provides distant depth; keep scattering restrained
            // so lamps illuminate their surroundings instead of the player's view.
            aeroFogMaterial.SetFloat("_Density", Mathf.Lerp(.10f, .20f, t));
            aeroFogMaterial.SetFloat("_Ambient_Light", Mathf.Lerp(.62f, .34f, t));
            aeroFogMaterial.SetFloat("_Ambient_Light_Scale", Mathf.Lerp(.34f, .22f, t));
            aeroFogMaterial.SetFloat("_Scattering_Blend", Mathf.Lerp(.06f, .13f, t));
            aeroFogMaterial.SetFloat("_Anisotropy", Mathf.Lerp(.03f, .11f, t));
            aeroFogMaterial.SetColor("_Colour", Color.Lerp(
                new Color(.46f, .525f, .62f), new Color(.12f, .20f, .19f), t));
        }

        if (bloom != null)
        {
            // Exterior lights use physical pools of light, not camera bloom.
            bloom.intensity.Override(0f);
            bloom.threshold.Override(3f);
            bloom.scatter.Override(.2f);
        }
        if (colorAdjustments != null)
        {
            colorAdjustments.postExposure.Override(Mathf.Lerp(.12f, .16f, t));
            colorAdjustments.contrast.Override(Mathf.Lerp(5f, 7f, t));
            colorAdjustments.saturation.Override(Mathf.Lerp(5f, 1f, t));
            colorAdjustments.colorFilter.Override(Color.Lerp(Color.white, new Color(.94f, .97f, 1f), t));
        }
        if (vignette != null)
        {
            vignette.intensity.Override(Mathf.Lerp(.10f, .16f, t));
            vignette.smoothness.Override(Mathf.Lerp(.48f, .55f, t));
        }
    }

    private void SetSkyColor(string property, Color value)
    {
        if (skyInstance.HasProperty(property)) skyInstance.SetColor(property, value);
    }

    private static float GetCoverageRange(Light lamp)
    {
        // The two reference fixtures that read correctly both use this coverage.
        // Terrain-based scaling made some lamps fall to an unreadable 8 m radius.
        return 11f;
    }

    private static float GetCoverageIntensity(Light lamp)
    {
        return 180f;
    }

    private static bool IsDownlight(Light lamp)
    {
        return lamp != null && lamp.name.IndexOf("Downlight", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static float GetHeightAboveGround(Light lamp)
    {
        Vector3 position = lamp.transform.position;
        // Do not raycast here: several legacy fixtures still have colliders on
        // their pole/arm and the ray then hits the fixture itself.  Sampling the
        // exterior terrain gives each lamp its true distance to the pavement.
        Terrain terrain = Terrain.activeTerrain;
        float ground = terrain != null
            ? terrain.transform.position.y + terrain.SampleHeight(position)
            : 0f;
        return Mathf.Max(2f, position.y - ground);
    }
}
