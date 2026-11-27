using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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
    [SerializeField, Min(1f)] private float transitionSeconds = 8f;
    [SerializeField, Min(1f)] private float minutesPerPhase = 5f;
    [SerializeField] private bool startAtNight;

    private float nightAmount;
    private float targetNightAmount;
    private float phaseElapsed;
    private bool manualTransition;
    private const float TwilightSeconds = 30f;
    private float[] lampIntensities;
    private Material skyInstance;
    private Bloom bloom;
    private ColorAdjustments colorAdjustments;
    private Vignette vignette;

    // Full-moon baseline: the world remains nocturnal, but silhouettes, paths
    // and building edges stay readable even outside a lamp pool.
    private readonly Color nightAmbient = new Color(.23f, .27f, .34f);
    private readonly Color dayFog = new Color(117f / 255f, 134f / 255f, 158f / 255f);
    private readonly Color nightFog = new Color(0.045f, 0.055f, 0.085f);

    private void Awake()
    {
        lampIntensities = new float[lamps?.Length ?? 0];
        for (int i = 0; i < lampIntensities.Length; i++)
            if (lamps[i] != null) lampIntensities[i] = lamps[i].intensity;
        nightAmount = targetNightAmount = startAtNight ? 1f : 0f;
        if (RenderSettings.skybox != null)
        {
            skyInstance = new Material(RenderSettings.skybox);
            RenderSettings.skybox = skyInstance;
        }

        if (atmosphereVolume != null && atmosphereVolume.profile != null)
        {
            atmosphereVolume.profile.TryGet(out bloom);
            atmosphereVolume.profile.TryGet(out colorAdjustments);
            atmosphereVolume.profile.TryGet(out vignette);
        }
        if (daySun != null) daySun.SetActive(false);
        if (nightMoon != null) nightMoon.SetActive(false);
        ApplyLighting();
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
        float elapsed = manualTransition ? Time.unscaledDeltaTime : Time.deltaTime;
        float duration = manualTransition ? transitionSeconds : TwilightSeconds;
        float step = Mathf.Min(elapsed, .1f) / duration;
        nightAmount = Mathf.MoveTowards(nightAmount, targetNightAmount, step);
        ApplyLighting();
    }

    private void ApplyLighting()
    {
        float t = Mathf.SmoothStep(0f, 1f, nightAmount);
        // Keep the volume active so its discrete tonemapping mode never switches at nightfall.
        float twilight = 4f * t * (1f - t);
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
            keyLight.intensity = Mathf.Lerp(2.2f, .95f, t);
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = .72f;
            // Interpolate elevation directly so the key light stays above the horizon.
            keyLight.transform.rotation = Quaternion.Euler(
                Mathf.Lerp(40f, 21f, t), Mathf.Lerp(-30f, -52f, t), 0f);
            RenderSettings.sun = keyLight;
        }

        if (skyInstance != null)
        {
            var horizon = Color.Lerp(dayFog, new Color(.030f, .050f, .095f), t);
            SetSkyColor("_Horizon", Color.Lerp(horizon, new Color(.60f, .37f, .28f), twilight * .28f));
            SetSkyColor("_Zenith", Color.Lerp(new Color(.16f, .32f, .53f), new Color(.012f, .025f, .065f), t));
            SetSkyColor("_Ground", Color.Lerp(new Color(.31f, .35f, .39f), new Color(.012f, .022f, .045f), t));
            SetSkyColor("_CloudLight", Color.Lerp(new Color(.92f, .90f, .84f), new Color(.15f, .19f, .30f), t));
            SetSkyColor("_CloudShade", Color.Lerp(new Color(.35f, .41f, .49f), new Color(.022f, .035f, .075f), t));
            float sun = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .66f, t));
            float moon = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.35f, .90f, t));
            if (skyInstance.HasProperty("_SunVisibility")) skyInstance.SetFloat("_SunVisibility", sun);
            if (skyInstance.HasProperty("_MoonVisibility")) skyInstance.SetFloat("_MoonVisibility", moon);
            if (keyLight && skyInstance.HasProperty("_SunDirection"))
                skyInstance.SetVector("_SunDirection", -keyLight.transform.forward);
        }

        float lampFade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.17f, .88f, t));
        for (int i = 0; i < lampIntensities.Length; i++)
        {
            if (lamps[i] != null) lamps[i].intensity = lampIntensities[i] * lampFade;
        }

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
            colorAdjustments.postExposure.Override(Mathf.Lerp(.12f, .30f, t) + .10f * twilight);
            colorAdjustments.contrast.Override(Mathf.Lerp(5f, 3f, t));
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

}
