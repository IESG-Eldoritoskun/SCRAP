using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Physical load, recovery and presentation. Persistent progress belongs to the story.</summary>
public sealed class ScrapCorePuzzle : MonoBehaviour
{
    public static ScrapCorePuzzle Active { get; private set; }
    public ScrapPushCrate crate;
    public BoxCollider plate;
    public Renderer plateIndicator;
    public TMPro.TMP_Text protocolText, sequenceText, restartText, reserveText;
    public TMPro.TMP_Text[] relayLabels = System.Array.Empty<TMPro.TMP_Text>();
    public Renderer[] reactorRings = System.Array.Empty<Renderer>();
    public Light reactorLight;
    public bool LoadReady => weightTime >= .4f;
    private BoxCollider crateBox;
    private float weightTime, resetHold, restoration, lightIntensity;
    private bool resetConsumed, presentationReady;
    private Color lightColor;
    private Color[] ringEmission;
    private MaterialPropertyBlock properties;
    private ScrapFirstPersonPlayer player;

    private void OnEnable() => Active = this;
    private void OnDisable() { if (Active == this) Active = null; }
    private void Awake()
    {
        if (crate) crateBox = crate.GetComponent<BoxCollider>();
        ringEmission = new Color[reactorRings.Length];
        for (int i = 0; i < reactorRings.Length; i++)
            if (reactorRings[i] && reactorRings[i].sharedMaterial.HasProperty("_EmissionColor"))
                ringEmission[i] = reactorRings[i].sharedMaterial.GetColor("_EmissionColor");
        if (reactorLight) { lightIntensity = reactorLight.intensity; lightColor = reactorLight.color; }
    }
    private void FixedUpdate()
    {
        if (!crateBox || !plate) { weightTime = 0; return; }
        var load = crateBox.bounds; var target = plate.bounds;
        bool aligned = Mathf.Abs(load.center.x - target.center.x) < .55f && Mathf.Abs(load.center.z - target.center.z) < .55f
            && Mathf.Abs(load.min.y - target.max.y) < .25f;
        weightTime = aligned ? weightTime + Time.fixedDeltaTime : 0;
    }
    private void Update()
    {
        var story = ScrapWorkshopStory.Active;
        if (!story || !ScrapSaveSystem.Active || !ScrapSaveSystem.Active.IsReady) return;
        if (!player) player = FindAnyObjectByType<ScrapFirstPersonPlayer>();
        var modules = player ? player.GetComponent<ScrapRobotModules>() : null;
        bool reset = player && crate && Application.isFocused && ScrapInput.Available && !(modules && modules.BlocksGameplayInput)
            && Vector3.Distance(player.transform.position, crate.transform.position) < 3 && ScrapInput.Held(UnityEngine.InputSystem.Key.R);
        if (!reset) { resetHold = 0; resetConsumed = false; }
        else if (!resetConsumed)
        {
            resetHold += Time.deltaTime;
            if (resetHold >= 1) { crate.ResetCrate(); resetConsumed = true; }
        }
        if (properties == null) properties = new MaterialPropertyBlock();
        if (plateIndicator)
        {
            bool on = story.CoreCoolingLatched || LoadReady;
            var color = on ? new Color(.2f, .88f, .75f) : new Color(.65f, .4f, .12f);
            plateIndicator.GetPropertyBlock(properties);
            properties.SetColor("_BaseColor", color); properties.SetColor("_EmissionColor", color * (on ? 1.3f : .15f));
            plateIndicator.SetPropertyBlock(properties);
        }
        SetText(protocolText, story.CoreIsolated ? "MEMORIAS AISLADAS\nMANTENIMIENTO LOCAL ACTIVO" : "PROTEGE LAS MEMORIAS\nE · AISLAR ENLACE GLOBAL");
        SetText(sequenceText, "A > C > B\nSINCRONIZACIÓN: " + story.CoreSequenceProgress + "/3");
        int ready = (story.CoreIsolated ? 1 : 0) + (story.CoreCoolingLatched ? 1 : 0) + (story.CoreSequenceProgress == 3 ? 1 : 0);
        SetText(restartText, story.CoreRestored ? "RED LOCAL RESTAURADA\nE · LEER T-08" : "REINICIO SEGURO\nCONDICIONES: " + ready + "/3");
        SetText(reserveText, story.CoreRestored ? "RED LOCAL ACTIVA" : "SISTEMA EN RESERVA");
        for (int i = 0; i < relayLabels.Length; i++) SetText(relayLabels[i], "RELÉ " + (char)('A' + i) + (story.CoreRelayActive(i) ? " / LISTO" : " / PENDIENTE"));
        float targetRestoration = story.CoreRestored ? 1 : 0;
        if (!presentationReady) { restoration = targetRestoration; presentationReady = true; }
        restoration = Mathf.MoveTowards(restoration, targetRestoration, Time.deltaTime / 5);
        float blend = Mathf.SmoothStep(0, 1, restoration);
        if (reactorLight)
        {
            reactorLight.intensity = lightIntensity * Mathf.Lerp(1, 1.15f, blend);
            reactorLight.color = Color.Lerp(lightColor, new Color(.3f, .95f, .76f), blend);
        }
        for (int i = 0; i < reactorRings.Length; i++) if (reactorRings[i] && ringEmission != null && i < ringEmission.Length)
        {
            reactorRings[i].GetPropertyBlock(properties);
            properties.SetColor("_EmissionColor", Color.Lerp(ringEmission[i], new Color(.2f, .88f, .65f) * 2, blend));
            reactorRings[i].SetPropertyBlock(properties);
        }
    }
    private static void SetText(TMPro.TMP_Text label, string text) { if (label && label.text != text) label.text = text; }
}
