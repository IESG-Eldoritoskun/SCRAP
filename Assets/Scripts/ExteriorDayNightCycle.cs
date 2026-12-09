using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Automatic day, sunset, night and dawn cycle.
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
    [SerializeField, Range(10f, 80f)] private float maximumSunElevation = 60f;
    [SerializeField] private float sunPathHeading = -30f;

    private DayPhase phase;
    private float phasePosition;
    private float phaseElapsed;
    private float[] lampIntensities;
    private bool[] lampEnabled;
    private Material originalSky;
    private Material skyInstance;
    private int lightingPhase;
    private float lightingBlend;
    private ColorAdjustments colorAdjustments;
    private Vignette vignette;
    private readonly System.Collections.Generic.List<LampGlass> glassStates = new();

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    private readonly System.Collections.Generic.List<GlassMaterial> glassMaterials = new();
    private readonly System.Collections.Generic.List<GlassBinding> glassBindings = new();

    private sealed class GlassMaterial
    {
        public Material material;
        public Color color, emission;
        public bool hasEmission;
    }

    private sealed class GlassBinding
    {
        public Renderer renderer;
        public Material[] originals, replacements;
    }

    public DayPhase Phase => phase;
    public Vector3 SunDirection { get; private set; }
    public Vector3 MoonDirection => -SunDirection;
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
            if (atmosphereVolume.profile.TryGet(out Bloom bloom))
            {
                bloom.intensity.Override(0f);
                bloom.threshold.Override(3f);
                bloom.scatter.Override(.2f);
            }
            atmosphereVolume.profile.TryGet(out colorAdjustments);
            atmosphereVolume.profile.TryGet(out vignette);
        }
        if (daySun != null) daySun.SetActive(false);
        if (nightMoon != null) nightMoon.SetActive(false);
        ApplyLighting();
    }

    private void Update()
    {
        if (Time.deltaTime > 0f) Tick(Time.deltaTime);
    }

    private void Tick(float elapsed)
    {
        float previousPosition = phasePosition;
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
        if (!Mathf.Approximately(previousPosition, phasePosition)) ApplyLighting();
        else UpdateCelestialMotion();
    }

    private float PhaseDuration() => Mathf.Max(1f,
        (phase == DayPhase.Day || phase == DayPhase.Night ? minutesPerPhase : twilightMinutes) * 60f);

    private Color PhaseColor(Color day, Color sunset, Color night, Color dawn) => lightingPhase switch
    {
        0 => Color.Lerp(day, sunset, lightingBlend),
        1 => Color.Lerp(sunset, night, lightingBlend),
        2 => Color.Lerp(night, dawn, lightingBlend),
        _ => Color.Lerp(dawn, day, lightingBlend)
    };

    private float PhaseValue(float day, float sunset, float night, float dawn) => lightingPhase switch
    {
        0 => Mathf.Lerp(day, sunset, lightingBlend),
        1 => Mathf.Lerp(sunset, night, lightingBlend),
        2 => Mathf.Lerp(night, dawn, lightingBlend),
        _ => Mathf.Lerp(dawn, day, lightingBlend)
    };

    private void ApplyLighting()
    {
        float position = Mathf.Repeat(phasePosition, 4f);
        lightingPhase = (int)position;
        lightingBlend = Mathf.SmoothStep(0f, 1f, position - lightingPhase);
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
            RenderSettings.sun = keyLight;
        }

        if (skyInstance != null)
        {
            SetSkyColor("_Horizon", PhaseColor(dayFog, new Color(.78f, .39f, .24f),
                new Color(.045f, .065f, .11f), new Color(.76f, .56f, .48f)));
            SetSkyColor("_Zenith", PhaseColor(new Color(.21f, .42f, .66f), new Color(.23f, .22f, .39f),
                new Color(.022f, .040f, .09f), new Color(.28f, .37f, .55f)));
            SetSkyColor("_Ground", Color.Lerp(new Color(.31f, .35f, .39f), new Color(.012f, .022f, .045f), t));
            SetSkyColor("_CloudLight", PhaseColor(new Color(.92f, .90f, .84f), new Color(.98f, .64f, .40f),
                new Color(.15f, .19f, .30f), new Color(.98f, .81f, .67f)));
            SetSkyColor("_CloudShade", Color.Lerp(new Color(.35f, .41f, .49f), new Color(.022f, .035f, .075f), t));
        }

        float lampFade = PhaseValue(0f, .65f, 1f, .45f);
        LampBrightness = lampFade;
        for (int i = 0; i < lampIntensities.Length; i++)
        {
            if (lamps[i] == null) continue;
            lamps[i].intensity = lampIntensities[i] * lampFade;
            bool enabled = lampEnabled[i] && lampFade > .001f;
            if (lamps[i].enabled != enabled) lamps[i].enabled = enabled;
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
        UpdateCelestialMotion();
    }

    private void UpdateCelestialMotion()
    {
        // Each phase continues the same orbit. Dawn ends at 400 degrees,
        // exactly the next day's 40-degree start, including unequal phase lengths.
        float progress = Mathf.Clamp01(phaseElapsed / PhaseDuration());
        float angle = phase switch
        {
            DayPhase.Day => Mathf.Lerp(40f, 160f, progress),
            DayPhase.Sunset => Mathf.Lerp(160f, 190f, progress),
            DayPhase.Night => Mathf.Lerp(190f, 350f, progress),
            _ => Mathf.Lerp(350f, 400f, progress)
        };
        float radians=angle*Mathf.Deg2Rad;
        float tilt=maximumSunElevation*Mathf.Deg2Rad;
        SunDirection=Quaternion.Euler(0,sunPathHeading,0)*new Vector3(
            Mathf.Cos(radians),Mathf.Sin(radians)*Mathf.Sin(tilt),-Mathf.Sin(radians)*Mathf.Cos(tilt));
        if(keyLight)
        {
            // One shadow-casting light serves sun and moon. At the horizon its
            // contribution fades to zero before changing to the opposite body.
            var source=SunDirection.y>=0?SunDirection:MoonDirection;
            keyLight.transform.rotation=Quaternion.LookRotation(-source);
            float horizonFade=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Abs(SunDirection.y)/.18f));
            keyLight.intensity=PhaseValue(2.35f,1.35f,.95f,1.55f)*horizonFade;
        }
        if(!skyInstance)return;
        if(skyInstance.HasProperty("_SunDirection"))skyInstance.SetVector("_SunDirection",SunDirection);
        if(skyInstance.HasProperty("_MoonDirection"))skyInstance.SetVector("_MoonDirection",MoonDirection);
        if(skyInstance.HasProperty("_SunVisibility"))skyInstance.SetFloat("_SunVisibility",
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.015f,.05f,SunDirection.y)));
        if(skyInstance.HasProperty("_MoonVisibility"))skyInstance.SetFloat("_MoonVisibility",
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.015f,.05f,MoonDirection.y)));
    }

    private void SetSkyColor(string property, Color value)
    {
        if (skyInstance.HasProperty(property)) skyInstance.SetColor(property, value);
    }

    private void CacheLampGlasses()
    {
        if (lampGlasses == null) return;
        var shared = new System.Collections.Generic.Dictionary<Material, GlassMaterial>();
        var registered = new System.Collections.Generic.HashSet<Renderer>();
        foreach (var glass in lampGlasses)
        {
            if (!glass || !registered.Add(glass)) continue;
            var slots = glass.sharedMaterials;
            var originalSlots = (Material[])slots.Clone();
            bool replaced = false;
            for (int i = 0; i < slots.Length; i++)
            {
                var material = slots[i];
                if (!material || !material.HasProperty(BaseColor)) continue;
                var properties = new MaterialPropertyBlock();
                glass.GetPropertyBlock(properties, i);
                if (glass.HasPropertyBlock())
                {
                    // Keep pre-existing per-renderer overrides on custom glass.
                    glassStates.Add(new LampGlass { renderer = glass, materialIndex = i,
                        color = material.GetColor(BaseColor), hasEmission = material.HasProperty(EmissionColor),
                        emission = material.HasProperty(EmissionColor) ? material.GetColor(EmissionColor) : Color.black,
                        original = properties, working = new MaterialPropertyBlock() });
                    glass.GetPropertyBlock(glassStates[^1].working, i);
                    continue;
                }

                if (!shared.TryGetValue(material, out var state))
                {
                    state = new GlassMaterial { material = new Material(material), color = material.GetColor(BaseColor),
                        hasEmission = material.HasProperty(EmissionColor),
                        emission = material.HasProperty(EmissionColor) ? material.GetColor(EmissionColor) : Color.black };
                    shared.Add(material, state);
                    glassMaterials.Add(state);
                }
                slots[i] = state.material;
                replaced = true;
            }
            if (!replaced) continue;
            glass.sharedMaterials = slots;
            glassBindings.Add(new GlassBinding { renderer = glass, originals = originalSlots, replacements = slots });
        }
    }

    private static Color GlassColor(Color color, float brightness) =>
        Color.Lerp(new Color(.18f, .21f, .23f, color.a), color, brightness);

    private void ApplyLampGlasses(float brightness)
    {
        foreach (var glass in glassMaterials)
        {
            glass.material.SetColor(BaseColor, GlassColor(glass.color, brightness));
            if (glass.hasEmission) glass.material.SetColor(EmissionColor, glass.emission * brightness);
        }
        foreach (var glass in glassStates)
        {
            if (!glass.renderer) continue;
            glass.working.SetColor(BaseColor, GlassColor(glass.color, brightness));
            if (glass.hasEmission) glass.working.SetColor(EmissionColor, glass.emission * brightness);
            glass.renderer.SetPropertyBlock(glass.working, glass.materialIndex);
        }
    }

    private void OnDestroy()
    {
        if (RenderSettings.skybox == skyInstance) RenderSettings.skybox = originalSky;
        if (skyInstance) Destroy(skyInstance);
        foreach (var glass in glassStates)
            if (glass.renderer) glass.renderer.SetPropertyBlock(glass.original, glass.materialIndex);
        foreach (var binding in glassBindings)
        {
            if (!binding.renderer) continue;
            var slots = binding.renderer.sharedMaterials;
            for (int i = 0; i < slots.Length && i < binding.replacements.Length; i++)
                if (slots[i] == binding.replacements[i]) slots[i] = binding.originals[i];
            binding.renderer.sharedMaterials = slots;
        }
        foreach (var glass in glassMaterials)
            if (glass.material) Destroy(glass.material);
    }

}
