using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Day, sunset, night and dawn. Press N to advance one phase while playing.
/// </summary>
public sealed class ExteriorDayNightCycle : MonoBehaviour
{
    public enum DayPhase { Day, Sunset, Night, Dawn }

    [SerializeField] private Light keyLight;
    [SerializeField] private Light[] lamps;
    [SerializeField] private Renderer[] lampGlasses;
    [SerializeField] private Volume atmosphereVolume;
    [SerializeField] private Material aeroFogMaterial;
    [SerializeField] private GameObject daySun;
    [SerializeField] private GameObject nightMoon;
    [SerializeField, Min(1f)] private float transitionSeconds = 8f;
    [SerializeField, Min(1f)] private float minutesPerPhase = 5f;
    [SerializeField, Min(.1f)] private float twilightMinutes = 1.25f;
    [SerializeField] private bool startAtNight;

    private DayPhase phase;
    private float phasePosition;
    private float phaseElapsed;
    private bool manualTransition;
    private float manualStart, manualTarget, manualElapsed;
    private float[] lampIntensities;
    private bool[] lampEnabled;
    private Material originalSky;
    private Material skyInstance;
    private Bloom bloom;
    private ColorAdjustments colorAdjustments;
    private Vignette vignette;
    private readonly System.Collections.Generic.List<LampGlass> glassStates = new();

    public DayPhase Phase => phase;
    public float LampBrightness { get; private set; }

    private sealed class LampGlass
    {
        public Renderer renderer;
        public int materialIndex;
        public Color color, emission;
        public bool hasEmission;
        public MaterialPropertyBlock original, working;
    }

    // Full-moon baseline: the world remains nocturnal, but silhouettes, paths
    // and building edges stay readable even outside a lamp pool.
    private readonly Color nightAmbient = new Color(.23f, .27f, .34f);
    private readonly Color dayFog = new Color(.60f, .69f, .78f);
    private readonly Color nightFog = new Color(0.045f, 0.055f, 0.085f);

    private void Awake()
    {
        lampIntensities = new float[lamps?.Length ?? 0];
        lampEnabled = new bool[lampIntensities.Length];
        for (int i = 0; i < lampIntensities.Length; i++)
            if (lamps[i] != null)
            {
                lampIntensities[i] = lamps[i].intensity;
                lampEnabled[i] = lamps[i].enabled;
            }
        CacheLampGlasses();
        phase = startAtNight ? DayPhase.Night : DayPhase.Day;
        phasePosition = (float)phase;
        originalSky = RenderSettings.skybox;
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
        // Menus pause the clock as well as the manual transition.
        if (Time.deltaTime <= 0f) return;
        bool skip = Application.isFocused && Cursor.lockState == CursorLockMode.Locked &&
            Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame;
        if (skip) AdvancePhase();
        Tick(Time.deltaTime);
    }

    public void AdvancePhase()
    {
        manualStart = phasePosition;
        phase = (DayPhase)(((int)phase + 1) % 4);
        manualTarget = (float)phase;
        while (manualTarget <= manualStart) manualTarget += 4f;
        manualElapsed = phaseElapsed = 0f;
        manualTransition = true;
    }

    private void Tick(float elapsed)
    {
        float previousPosition = phasePosition;
        if (manualTransition)
        {
            manualElapsed += elapsed;
            phasePosition = Mathf.Lerp(manualStart, manualTarget,
                Mathf.Clamp01(manualElapsed / Mathf.Max(1f, transitionSeconds)));
            if (manualElapsed >= transitionSeconds)
            {
                phasePosition = (float)phase;
                manualTransition = false;
            }
        }
        else
        {
            phaseElapsed += elapsed;
            float duration = PhaseDuration();
            while (phaseElapsed >= duration)
            {
                phaseElapsed -= duration;
                phase = (DayPhase)(((int)phase + 1) % 4);
                duration = PhaseDuration();
            }
            bool twilightPhase = phase == DayPhase.Sunset || phase == DayPhase.Dawn;
            float blendSeconds = twilightPhase ? duration : Mathf.Min(duration, transitionSeconds);
            phasePosition = (float)phase + Mathf.Clamp01(
                (phaseElapsed - (duration - blendSeconds)) / blendSeconds);
        }
        if (!Mathf.Approximately(previousPosition, phasePosition)) ApplyLighting();
    }

    private float PhaseDuration() => Mathf.Max(1f,
        (phase == DayPhase.Day || phase == DayPhase.Night ? minutesPerPhase : twilightMinutes) * 60f);

    private Color PhaseColor(Color day, Color sunset, Color night, Color dawn)
    {
        float position = Mathf.Repeat(phasePosition, 4f);
        float blend = Mathf.SmoothStep(0f, 1f, position % 1f);
        return (int)position switch
        {
            0 => Color.Lerp(day, sunset, blend),
            1 => Color.Lerp(sunset, night, blend),
            2 => Color.Lerp(night, dawn, blend),
            _ => Color.Lerp(dawn, day, blend)
        };
    }

    private float PhaseValue(float day, float sunset, float night, float dawn) =>
        PhaseColor(new Color(day, 0, 0), new Color(sunset, 0, 0),
            new Color(night, 0, 0), new Color(dawn, 0, 0)).r;

    private void ApplyLighting()
    {
        float t = PhaseValue(0f, .55f, 1f, .45f);
        // Keep the volume active so its discrete tonemapping mode never switches at nightfall.
        float twilight = PhaseValue(0f, 1f, 0f, 1f);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        // Soft sky and ground bounce keeps matte low-poly surfaces readable in shade.
        RenderSettings.ambientSkyColor = PhaseColor(new Color(.50f, .60f, .72f),
            new Color(.48f, .36f, .40f), nightAmbient, new Color(.48f, .46f, .56f));
        RenderSettings.ambientEquatorColor = PhaseColor(new Color(.40f, .45f, .49f),
            new Color(.38f, .29f, .27f), nightAmbient * .72f, new Color(.36f, .34f, .37f));
        RenderSettings.ambientGroundColor = PhaseColor(new Color(.24f, .27f, .23f),
            new Color(.23f, .19f, .17f), nightAmbient * .38f, new Color(.21f, .22f, .22f));
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = PhaseColor(dayFog, new Color(.56f, .34f, .28f),
            nightFog, new Color(.55f, .48f, .53f));
        RenderSettings.fogDensity = Mathf.Lerp(.0017f, .0028f, t);

        if (keyLight != null)
        {
            keyLight.color = PhaseColor(new Color(1f, .97f, .90f), new Color(1f, .64f, .39f),
                new Color(.42f, .50f, .68f), new Color(1f, .80f, .62f));
            keyLight.intensity = PhaseValue(2.35f, 1.35f, .95f, 1.55f);
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = Mathf.Lerp(.62f, .72f, t);
            // Interpolate elevation directly so the key light stays above the horizon.
            keyLight.transform.rotation = Quaternion.Euler(
                PhaseValue(40f, 12f, 21f, 14f), PhaseValue(-30f, 25f, -52f, -110f), 0f);
            RenderSettings.sun = keyLight;
        }

        if (skyInstance != null)
        {
            SetSkyColor("_Horizon", PhaseColor(dayFog, new Color(.78f, .39f, .24f),
                new Color(.030f, .050f, .095f), new Color(.76f, .56f, .48f)));
            SetSkyColor("_Zenith", PhaseColor(new Color(.21f, .42f, .66f), new Color(.23f, .22f, .39f),
                new Color(.012f, .025f, .065f), new Color(.28f, .37f, .55f)));
            SetSkyColor("_Ground", Color.Lerp(new Color(.31f, .35f, .39f), new Color(.012f, .022f, .045f), t));
            SetSkyColor("_CloudLight", PhaseColor(new Color(.92f, .90f, .84f), new Color(.98f, .64f, .40f),
                new Color(.15f, .19f, .30f), new Color(.98f, .81f, .67f)));
            SetSkyColor("_CloudShade", Color.Lerp(new Color(.35f, .41f, .49f), new Color(.022f, .035f, .075f), t));
            float sun = PhaseValue(1f, .65f, 0f, .55f);
            float moon = PhaseValue(0f, .20f, 1f, .15f);
            if (skyInstance.HasProperty("_SunVisibility")) skyInstance.SetFloat("_SunVisibility", sun);
            if (skyInstance.HasProperty("_MoonVisibility")) skyInstance.SetFloat("_MoonVisibility", moon);
            if (keyLight && skyInstance.HasProperty("_SunDirection"))
                skyInstance.SetVector("_SunDirection", -keyLight.transform.forward);
        }

        float lampFade = PhaseValue(0f, .65f, 1f, .45f);
        LampBrightness = lampFade;
        for (int i = 0; i < lampIntensities.Length; i++)
        {
            if (lamps[i] == null) continue;
            lamps[i].intensity = lampIntensities[i] * lampFade;
            lamps[i].enabled = lampEnabled[i] && lampFade > .001f;
        }
        ApplyLampGlasses(lampFade);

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
            colorAdjustments.postExposure.Override(Mathf.Lerp(.24f, .30f, t) + .10f * twilight);
            colorAdjustments.contrast.Override(Mathf.Lerp(6f, 3f, t));
            colorAdjustments.saturation.Override(Mathf.Lerp(10f, 1f, t));
            colorAdjustments.colorFilter.Override(Color.Lerp(Color.white, new Color(.94f, .97f, 1f), t));
        }
        if (vignette != null)
        {
            vignette.intensity.Override(Mathf.Lerp(.065f, .16f, t));
            vignette.smoothness.Override(Mathf.Lerp(.48f, .55f, t));
        }
    }

    private void SetSkyColor(string property, Color value)
    {
        if (skyInstance.HasProperty(property)) skyInstance.SetColor(property, value);
    }

    private void CacheLampGlasses()
    {
        glassStates.Clear();
        if (lampGlasses == null) return;
        foreach (var glass in lampGlasses)
        {
            if (!glass) continue;
            var materials = glass.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                if (!material || !material.HasProperty("_BaseColor")) continue;
                var state = new LampGlass { renderer = glass, materialIndex = i,
                    color = material.GetColor("_BaseColor"), hasEmission = material.HasProperty("_EmissionColor"),
                    original = new MaterialPropertyBlock(), working = new MaterialPropertyBlock() };
                if (state.hasEmission) state.emission = material.GetColor("_EmissionColor");
                glass.GetPropertyBlock(state.original, i);
                glass.GetPropertyBlock(state.working, i);
                glassStates.Add(state);
            }
        }
    }

    private void ApplyLampGlasses(float brightness)
    {
        foreach (var glass in glassStates)
        {
            if (!glass.renderer) continue;
            glass.working.SetColor("_BaseColor", Color.Lerp(
                new Color(.18f, .21f, .23f, glass.color.a), glass.color, brightness));
            if (glass.hasEmission) glass.working.SetColor("_EmissionColor", glass.emission * brightness);
            glass.renderer.SetPropertyBlock(glass.working, glass.materialIndex);
        }
    }

    private void OnDestroy()
    {
        if (RenderSettings.skybox == skyInstance) RenderSettings.skybox = originalSky;
        if (skyInstance) Destroy(skyInstance);
        foreach (var glass in glassStates)
            if (glass.renderer) glass.renderer.SetPropertyBlock(glass.original, glass.materialIndex);
    }

}
