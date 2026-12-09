using TMPro;
using UnityEngine;

public sealed class ScrapBatteryHud : MonoBehaviour
{
    [SerializeField] private ScrapBattery battery;
    [SerializeField] private UnityEngine.UI.Image fill;
    [SerializeField] private TextMeshProUGUI energyText;
    [SerializeField] private TextMeshProUGUI rangeText;
    [SerializeField] private TextMeshProUGUI promptText;
    [SerializeField] private TextMeshProUGUI objectiveText;
    [SerializeField] private TextMeshProUGUI locationText;
    [SerializeField] private TextMeshProUGUI systemText;
    [SerializeField] private GameObject interactionPanel;
    [SerializeField] private ScrapHudGraphic[] segments;
    [SerializeField] private TextMeshProUGUI actionText;
    [SerializeField] private TextMeshProUGUI keyText;
    [SerializeField] private GameObject secondaryAction;
    [SerializeField] private GameObject movementKeys;
    private ScrapMaintenanceHud maintenance;
    private ScrapRobotModules modules;
    private ScrapRobotIntegrity integrity;
    private ScrapFoliageStealth foliage;
    private float nextMaintenanceRefresh;

    private void Start()
    {
        if (!battery) return;
        modules = battery.GetComponent<ScrapRobotModules>();
        integrity = battery.GetComponent<ScrapRobotIntegrity>();
        foliage = battery.GetComponent<ScrapFoliageStealth>();
        var map = GetComponentInChildren<ScrapMinimap>(true);
        if (!map || map.worldOverview || !energyText || !locationText || !objectiveText || !(transform is RectTransform canvas)) return;

        maintenance = new ScrapMaintenanceHud(canvas, map, battery);
        energyText.transform.parent.gameObject.SetActive(false);
        locationText.transform.parent.gameObject.SetActive(false);
        objectiveText.transform.parent.gameObject.SetActive(false);
        var moduleChip = transform.Find("ModuleChip");
        if (moduleChip) moduleChip.gameObject.SetActive(false);
        var aim = transform.Find("Aim");
        if (aim && aim.TryGetComponent<ScrapHudGraphic>(out var reticle))
        {
            maintenance.AttachReticle(reticle.rectTransform);
            reticle.shape = ScrapHudGraphic.Shape.AimDot;
            reticle.rectTransform.sizeDelta = new Vector2(34, 34);
            reticle.outline = ScrapUiTheme.Text;
            reticle.accent = ScrapUiTheme.Amber;
            reticle.raycastTarget = false;
            reticle.SetVerticesDirty();
        }
        if (TryGetComponent<ScrapIntegrityHud>(out var integrityHud)) integrityHud.MaintenanceLayout = true;
        if (TryGetComponent<ScrapCompactHud>(out var compactHud)) maintenance.AttachControls(compactHud);
    }

    private void LateUpdate()
    {
        if (battery) maintenance?.UpdateDirection(battery.transform);
    }

    private void Update()
    {
        if (!battery) return;
        bool hidden = (modules && (modules.PanelOpen || modules.HelpOpen || modules.MapOpen)) ||
            (integrity && integrity.IsDead) || ScrapWorkshopStory.BlocksInput || ScrapPauseView.BlocksInput;
        maintenance?.SetVisible(!hidden);
        if (hidden)
        {
            nextMaintenanceRefresh = 0;
            if (interactionPanel) interactionPanel.SetActive(false);
            return;
        }
        if (maintenance != null)
        {
            if (Time.unscaledTime < nextMaintenanceRefresh) return;
            nextMaintenanceRefresh = Time.unscaledTime + .08f;
        }
        var batteryColor = battery.Fraction <= .1f ? ScrapUiTheme.Danger :
            battery.Fraction <= .25f ? ScrapUiTheme.Amber : ScrapUiTheme.Leaf;
        if (battery.RecentlyDamaged) batteryColor = ScrapUiTheme.Danger;
        if (maintenance == null)
        {
            fill.fillAmount = battery.Fraction;
            fill.rectTransform.localScale = new Vector3(battery.Fraction, 1, 1);
            fill.color = batteryColor;
            energyText.text = Mathf.CeilToInt(battery.Fraction * 100) + "%";
            rangeText.text = battery.Energy <= 0 ? "RESERVA · Marcha de emergencia" :
                "AUTONOMÍA · " + Mathf.FloorToInt(battery.WalkingRange) + " m";
            if (segments != null) for (int i=0;i<segments.Length;i++) if(segments[i])
                segments[i].color = battery.Fraction > i/(float)segments.Length ? fill.color : ScrapUiTheme.Alpha(ScrapUiTheme.Raised,.8f);
        }
        var gate = ScrapEnergyGate.Nearby(battery.transform.position);
        promptText.text = !battery.NearbyStation ? (gate ? gate.Prompt : "") : battery.IsCharging ? "RECARGANDO…  ·  Muévete para cancelar" :
            battery.Fraction >= .999f ? "BATERÍA COMPLETA" : "E  ·  Recargar batería";
        if (modules && modules.PickupNearby) promptText.text = "E · Recoger módulo de linterna";
        else if (modules && !string.IsNullOrEmpty(modules.Notice)) promptText.text = modules.Notice;
        if (string.IsNullOrEmpty(promptText.text) && ScrapWorkshopTutorial.Active)
            promptText.text = ScrapWorkshopTutorial.Active.Prompt(battery.transform.position);
        var pickup=ScrapUpgradePickup.Nearby(battery.transform.position);
        if(pickup && pickup.item)promptText.text="E · Recuperar "+pickup.item.displayName;
        var lostLoot=ScrapLostLoot.Nearby(battery.transform.position);
        if(lostLoot)promptText.text="E · Recuperar "+(lostLoot.IsReward?"piezas del robot (":"botín perdido (")+lostLoot.Quantity+(lostLoot.Quantity==1?" objeto)":" objetos)");
        var storyPoint=ScrapStoryInteractable.Nearby(battery.transform.position);
        if(storyPoint)promptText.text=storyPoint.Prompt;
        if (!storyPoint && ScrapHybridWorld.Active && ScrapHybridWorld.Active.RecoveryJob)
        {
            string recoveryPrompt = ScrapHybridWorld.Active.RecoveryJob.Prompt(battery.transform.position);
            if (!string.IsNullOrEmpty(recoveryPrompt)) promptText.text = recoveryPrompt;
        }
        if (!storyPoint && ScrapHybridWorld.Active && ScrapHybridWorld.Active.WetlandEscape)
        {
            string escapePrompt = ScrapHybridWorld.Active.WetlandEscape.Prompt(battery.transform.position);
            if (!string.IsNullOrEmpty(escapePrompt)) promptText.text = escapePrompt;
        }
        if (!storyPoint && ScrapHybridWorld.Active && ScrapHybridWorld.Active.FieldJobs)
        {
            string fieldPrompt = ScrapHybridWorld.Active.FieldJobs.Prompt(battery.transform.position);
            if (!string.IsNullOrEmpty(fieldPrompt)) promptText.text = fieldPrompt;
        }
        if (!storyPoint && ScrapHybridWorld.Active && ScrapHybridWorld.Active.RescueConvoy)
        {
            string convoyPrompt = ScrapHybridWorld.Active.RescueConvoy.Prompt(battery.transform.position);
            if (!string.IsNullOrEmpty(convoyPrompt)) promptText.text = convoyPrompt;
        }
        if(ScrapWorkshopStory.BlocksInput)promptText.text="";
        if(battery.RecentlyDamaged)promptText.text="IMPACTO HOSTIL · −"+battery.LastDamageAmount.ToString("0.#")+" de batería · Aléjate o busca cobertura";
        if(integrity&&integrity.RecentlyDamaged)promptText.text="IMPACTO PESADO · −"+integrity.LastDamageAmount.ToString("0.#")+" de integridad · Esquiva o busca cobertura";
        bool useLegacyPrompt = maintenance == null;
        if (interactionPanel) interactionPanel.SetActive(useLegacyPrompt && !string.IsNullOrEmpty(promptText.text));
        if (useLegacyPrompt && actionText && keyText)
        {
            string prompt=promptText.text;
            bool pushing=prompt.StartsWith("WASD");
            if(secondaryAction) secondaryAction.SetActive(pushing);
            if(movementKeys) movementKeys.SetActive(pushing);
            keyText.transform.parent.gameObject.SetActive(!pushing);
            bool interact=prompt.StartsWith("E ·")||prompt.StartsWith("E  ·")||prompt.StartsWith("Y ·")||prompt.StartsWith("Y  ·");
            keyText.text=interact?(ScrapInput.UsingGamepad?"Y":"E"):"!";
            actionText.text=ScrapInput.Hint(pushing?"Empujar caja":interact?prompt.Substring(1).TrimStart(' ','·'):prompt);
            var strip=(RectTransform)interactionPanel.transform;
            bool longMessage=!pushing&&actionText.text.Length>34;
            strip.sizeDelta=new Vector2(longMessage?930:630,62);
            actionText.rectTransform.anchoredPosition=new Vector2(pushing?163:82,-17);
            actionText.rectTransform.sizeDelta=new Vector2(pushing?250:longMessage?815:520,36);
        }
        string status = battery.IsCharging ? "RECARGANDO" : battery.Fraction <= .1f ? "ENERGÍA CRÍTICA" : battery.Fraction <= .25f ? "RESERVA BAJA" : "SISTEMA ESTABLE";
        if(battery.RecentlyDamaged) status = "BATERÍA DAÑADA";
        if(foliage&&foliage.HasCover&&!battery.IsCharging&&battery.Fraction>.25f&&!battery.RecentlyDamaged&&!(integrity&&integrity.RecentlyDamaged))
        {
            status = foliage.IsConcealed ? "OCULTO EN VEGETACIÓN" : foliage.IsRevealed ? "POSICIÓN REVELADA" : "Cobertura · Ctrl";
            batteryColor = foliage.IsConcealed ? ScrapUiTheme.Teal : ScrapUiTheme.Amber;
        }
        var position = battery.transform.position;
        string location = "EXTERIOR / BOSQUE";
        if (position.x > -2f && position.x < 29f && position.z > -13f && position.z < 25f) location = "01 / EL TALLER";
        else if (position.x > 186f && position.x < 214f && position.z > 60f && position.z < 106f) location = "02 / ENSAMBLAJE";
        else if (position.x > 176f && position.x < 216f && position.z > -169f && position.z < -131f) location = "03 / RECICLAJE";
        else if (Vector3.Distance(position, new Vector3(420,0,0)) < 24f) location = "04 / NÚCLEO ENERGÉTICO";
        string objective = ScrapWorkshopTutorial.Active && !ScrapWorkshopTutorial.Active.Unlocked
            ? "<b>ACTIVA LA SALIDA</b>\n<size=22><color=#E0D9BE>Empuja la caja hasta la placa\nde carga pesada.</color></size>"
            : "<b>EXPLORA LA FÁBRICA</b>\n<size=22><color=#E0D9BE>Elige tu ruta y controla la batería para regresar.</color></size>";
        if (modules && !modules.TutorialComplete && !ScrapWorkshopStory.Active) objective = modules.TutorialObjective;
        if (maintenance != null)
        {
            maintenance.UpdateVitals(battery, integrity, status, batteryColor);
            maintenance.UpdateNavigation(location, ScrapWorkshopStory.Active, objective, position);
            maintenance.UpdateEquipment();
            maintenance.UpdatePrompt(promptText.text);
        }
        else
        {
            if (systemText) { systemText.text = status; systemText.color = batteryColor; }
            if (locationText) locationText.text = location;
            if (objectiveText) objectiveText.text = ScrapWorkshopStory.Active
                ? ScrapMissionJournal.Guidance(ScrapWorkshopStory.Active, position).HudText : objective;
        }
    }
}
