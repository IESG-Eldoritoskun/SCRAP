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
    private void Update()
    {
        if (!battery) return;
        var modules = battery.GetComponent<ScrapRobotModules>();
        var integrity = battery.GetComponent<ScrapRobotIntegrity>();
        if ((modules && modules.PanelOpen) || (integrity && integrity.IsDead)) { interactionPanel.SetActive(false); return; }
        fill.fillAmount = battery.Fraction;
        fill.rectTransform.localScale = new Vector3(battery.Fraction, 1, 1);
        fill.color = battery.Fraction <= .1f ? ScrapUiTheme.Danger :
            battery.Fraction <= .25f ? ScrapUiTheme.Amber : ScrapUiTheme.Leaf;
        if(battery.RecentlyDamaged)fill.color=ScrapUiTheme.Danger;
        energyText.text = Mathf.CeilToInt(battery.Fraction * 100) + "%";
        rangeText.text = battery.Energy <= 0 ? "RESERVA · Marcha de emergencia" :
            "AUTONOMÍA · " + Mathf.FloorToInt(battery.WalkingRange) + " m";
        if (segments != null) for (int i=0;i<segments.Length;i++) if(segments[i])
            segments[i].color = battery.Fraction > i/(float)segments.Length ? fill.color : ScrapUiTheme.Alpha(ScrapUiTheme.Raised,.8f);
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
        if(ScrapWorkshopStory.BlocksInput)promptText.text="";
        if(battery.RecentlyDamaged)promptText.text="IMPACTO HOSTIL · −"+battery.LastDamageAmount.ToString("0.#")+" de batería · Aléjate o busca cobertura";
        if(integrity&&integrity.RecentlyDamaged)promptText.text="IMPACTO PESADO · −"+integrity.LastDamageAmount.ToString("0.#")+" de integridad · Esquiva o busca cobertura";
        if (interactionPanel) interactionPanel.SetActive(!string.IsNullOrEmpty(promptText.text));
        if (actionText && keyText)
        {
            string prompt=promptText.text;
            bool pushing=prompt.StartsWith("WASD");
            if(secondaryAction) secondaryAction.SetActive(pushing);
            if(movementKeys) movementKeys.SetActive(pushing);
            keyText.transform.parent.gameObject.SetActive(!pushing);
            bool interact=prompt.StartsWith("E ·")||prompt.StartsWith("E  ·");
            keyText.text=interact?"E":"!";
            actionText.text=pushing?"Empujar caja":interact?prompt.Substring(1).TrimStart(' ','·'):prompt;
            var strip=(RectTransform)interactionPanel.transform;
            bool longMessage=!pushing&&actionText.text.Length>34;
            strip.sizeDelta=new Vector2(longMessage?930:630,62);
            actionText.rectTransform.anchoredPosition=new Vector2(pushing?163:82,-17);
            actionText.rectTransform.sizeDelta=new Vector2(pushing?250:longMessage?815:520,36);
        }
        if (systemText) systemText.text = battery.IsCharging ? "RECARGANDO" : battery.Fraction <= .1f ? "ENERGÍA CRÍTICA" : battery.Fraction <= .25f ? "RESERVA BAJA" : "SISTEMA ESTABLE";
        if (systemText) systemText.color = fill.color;
        if(systemText&&battery.RecentlyDamaged)systemText.text="BATERÍA DAÑADA";
        var foliage=battery.GetComponent<ScrapFoliageStealth>();
        if(systemText&&foliage&&foliage.HasCover&&!battery.IsCharging&&battery.Fraction>.25f&&!battery.RecentlyDamaged&&!(integrity&&integrity.RecentlyDamaged))
        {
            systemText.text=foliage.IsConcealed?"OCULTO EN VEGETACIÓN":foliage.IsRevealed?"POSICIÓN REVELADA":"COBERTURA · CTRL";
            systemText.color=foliage.IsConcealed?ScrapUiTheme.Teal:ScrapUiTheme.Amber;
        }
        var position = battery.transform.position;
        string location = "EXTERIOR / BOSQUE";
        if (position.x > -2f && position.x < 29f && position.z > -13f && position.z < 25f) location = "01 / EL TALLER";
        else if (position.x > 186f && position.x < 214f && position.z > 60f && position.z < 106f) location = "02 / ENSAMBLAJE";
        else if (position.x > 176f && position.x < 216f && position.z > -169f && position.z < -131f) location = "03 / RECICLAJE";
        else if (Vector3.Distance(position, new Vector3(420,0,0)) < 24f) location = "04 / NÚCLEO ENERGÉTICO";
        if (locationText) locationText.text = location;
        if (objectiveText) objectiveText.text = ScrapWorkshopTutorial.Active && !ScrapWorkshopTutorial.Active.Unlocked
            ? "<b>ACTIVA LA SALIDA</b>\n<size=22><color=#E0D9BE>Empuja la caja hasta la placa\nde carga pesada.</color></size>"
            : "<b>EXPLORA LA FÁBRICA</b>\n<size=22><color=#E0D9BE>Elige tu ruta y controla la batería para regresar.</color></size>";
        if (modules && !modules.TutorialComplete && objectiveText) objectiveText.text = modules.TutorialObjective;
        if (ScrapWorkshopStory.Active && objectiveText) objectiveText.text = ScrapWorkshopStory.Active.Objective;
    }
}
