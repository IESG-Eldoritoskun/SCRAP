using TMPro;
using UnityEngine;

public sealed class ScrapBatteryHud : MonoBehaviour
{
    [SerializeField] private ScrapBattery battery;
    [SerializeField] private UnityEngine.UI.Image fill;
    [SerializeField] private TextMeshProUGUI energyText;
    [SerializeField] private TextMeshProUGUI rangeText;
    [SerializeField] private TextMeshProUGUI promptText;
    private void Update()
    {
        if (!battery) return;
        fill.fillAmount = battery.Fraction;
        fill.rectTransform.localScale = new Vector3(battery.Fraction, 1, 1);
        fill.color = battery.Fraction <= .1f ? new Color(1,.3f,.2f) :
            battery.Fraction <= .25f ? new Color(1,.7f,.2f) : new Color(.2f,.85f,.8f);
        energyText.text = "BATERÍA   " + Mathf.CeilToInt(battery.Fraction * 100) + "%";
        rangeText.text = battery.Energy <= 0 ? "RESERVA · Marcha de emergencia" :
            "A pie: aprox. " + Mathf.FloorToInt(battery.WalkingRange) + " m";
        var gate = ScrapEnergyGate.Nearby(battery.transform.position);
        promptText.text = !battery.NearbyStation ? (gate ? gate.Prompt : "") : battery.IsCharging ? "RECARGANDO…  ·  Muévete para cancelar" :
            battery.Fraction >= .999f ? "BATERÍA COMPLETA" : "E  ·  Recargar batería";
    }
}
