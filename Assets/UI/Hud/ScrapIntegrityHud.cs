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

    private void Start() { if (integrity) modules = integrity.GetComponent<ScrapRobotModules>(); }

    private void Update()
    {
        if (!integrity) return;
        bool hidden = modules && (modules.PanelOpen || modules.HelpOpen);
        if (panel) panel.SetActive(!hidden);
        var tint = integrity.RecentlyDamaged || integrity.Fraction <= .25f ? new Color(1f, .24f, .14f) : new Color(.95f, .68f, .25f);
        if (value) value.text = Mathf.CeilToInt(integrity.Fraction * 100f) + "%";
        if (icon) { icon.accent = tint; icon.SetVerticesDirty(); }
        if (segments != null)
            for (int i = 0; i < segments.Length; i++) if (segments[i])
                segments[i].color = integrity.Fraction > i / (float)segments.Length ? tint : new Color(.26f, .29f, .27f, .8f);
        if (status)
        {
            status.text = integrity.IsDead ? "SISTEMA FUERA DE SERVICIO" : integrity.IsProtected ? "PROTECCIÓN DE REINICIO" :
                integrity.RecentlyDamaged ? "DAÑO ESTRUCTURAL" : integrity.Fraction <= .25f ? "ESTRUCTURA CRÍTICA" : "ESTRUCTURA OPERATIVA";
            status.color = tint;
        }
        if (damageTint) damageTint.color = integrity.IsDead ? Color.clear :
            new Color(.8f, .05f, .015f, !hidden && integrity.RecentlyDamaged ? .09f : 0f);
        if (rebootText)
        {
            rebootText.gameObject.SetActive(false);
        }
    }
}
