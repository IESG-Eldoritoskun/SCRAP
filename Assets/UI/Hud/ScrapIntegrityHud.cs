using TMPro;
using UnityEngine;

public sealed class ScrapIntegrityHud : MonoBehaviour
{
    [SerializeField] private ScrapRobotIntegrity integrity;
    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI value;
    [SerializeField] private TextMeshProUGUI status;
    [SerializeField] private ScrapHudGraphic[] segments;
    [SerializeField] private ScrapHudGraphic icon;
    [SerializeField] private UnityEngine.UI.Image damageTint;
    [SerializeField] private TextMeshProUGUI rebootText;
    private ScrapRobotModules modules;
    private ScrapImpactDirector feedback;
    public bool MaintenanceLayout { get; set; }

    private void Start() { if (integrity) { modules = integrity.GetComponent<ScrapRobotModules>(); feedback = integrity.GetComponent<ScrapImpactDirector>(); } }

    private void Update()
    {
        if (!integrity) return;
        bool hidden = modules && (modules.PanelOpen || modules.HelpOpen);
        if (panel) panel.SetActive(!hidden && !MaintenanceLayout);
        var tint = integrity.RecentlyDamaged || integrity.Fraction <= .25f ? ScrapUiTheme.Danger : ScrapUiTheme.Teal;
        if (value) value.text = Mathf.CeilToInt(integrity.Fraction * 100f) + "%";
        if (icon) { icon.accent = tint; icon.SetVerticesDirty(); }
        if (segments != null)
            for (int i = 0; i < segments.Length; i++) if (segments[i])
                segments[i].color = integrity.Fraction > i / (float)segments.Length ? tint : ScrapUiTheme.Alpha(ScrapUiTheme.Raised,.8f);
        if (status)
        {
            status.text = integrity.IsDead ? "SISTEMA FUERA DE SERVICIO" : integrity.IsProtected ? "PROTECCIÓN DE REINICIO" :
                integrity.RecentlyDamaged ? "DAÑO ESTRUCTURAL" : integrity.Fraction <= .25f ? "ESTRUCTURA CRÍTICA" : "ESTRUCTURA OPERATIVA";
            status.color = tint;
        }
        if (damageTint)
        {
            var color = feedback ? feedback.DamageTint : new Color(.8f, .05f, .015f);
            color.a = hidden || integrity.IsDead ? 0 : feedback ? feedback.DamageFlash * .045f : integrity.RecentlyDamaged ? .06f : 0;
            damageTint.color = color;
        }
        if (rebootText)
        {
            rebootText.gameObject.SetActive(false);
        }
    }
}
