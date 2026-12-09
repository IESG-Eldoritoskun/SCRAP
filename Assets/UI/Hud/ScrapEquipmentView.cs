using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public sealed class ScrapEquipmentView : MonoBehaviour
{
    [SerializeField] private ScrapRobotModules modules;
    [SerializeField] private GameObject window;
    [SerializeField] private TextMeshProUGUI status;
    [SerializeField] private TextMeshProUGUI stats;
    [SerializeField] private TextMeshProUGUI nextStats;
    [SerializeField] private TextMeshProUGUI upgradeHeading;
    [SerializeField] private TextMeshProUGUI steps;
    [SerializeField] private TextMeshProUGUI feedback;
    [SerializeField] private TextMeshProUGUI energy;
    [SerializeField] private TextMeshProUGUI hudChip;
    [SerializeField] private TextMeshProUGUI equipLabel;
    [SerializeField] private TextMeshProUGUI upgradeLabel;
    [SerializeField] private UnityEngine.UI.Button equipButton;
    [SerializeField] private UnityEngine.UI.Button upgradeButton;
    [SerializeField] private UnityEngine.UI.Button closeButton;
    [SerializeField] private GameObject[] gameplayPanels;
    private bool[] previousVisibility;
    private GameObject createdEventSystem;
    private void Awake()
    {
        foreach(var text in window.GetComponentsInChildren<TMPro.TMP_Text>(true))
            if(!text.GetComponent<ScrapInputHintText>())text.gameObject.AddComponent<ScrapInputHintText>();
        equipButton.onClick.AddListener(() => modules.ToggleEquipped());
        upgradeButton.onClick.AddListener(() => modules.TryUpgrade());
        closeButton.onClick.AddListener(() => modules.SetPanelOpen(false));
        window.SetActive(false);
    }
    public void Show(bool open)
    {
        if (open)
        {
            previousVisibility = new bool[gameplayPanels.Length];
            for (int i=0;i<gameplayPanels.Length;i++) if(gameplayPanels[i])
            { previousVisibility[i] = gameplayPanels[i].activeSelf; gameplayPanels[i].SetActive(false); }
        }
        else if (previousVisibility != null)
        {
            for(int i=0;i<gameplayPanels.Length;i++) if(gameplayPanels[i]) gameplayPanels[i].SetActive(previousVisibility[i]);
            if(EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }
        if (open && !EventSystem.current)
        {
            createdEventSystem = new GameObject("SCRAP · Entrada de módulos", typeof(EventSystem), typeof(InputSystemUIInputModule));
            createdEventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        window.SetActive(open);
        if (open) { window.transform.SetAsLastSibling(); Refresh(); if(modules.Owned) equipButton.Select(); else closeButton.Select(); }
    }
    private void Update()
    {
        hudChip.text = !modules.Owned ? "TAB  /  MÓDULOS DEL ROBOT" : !modules.Equipped ? "TAB  /  LINTERNA SIN EQUIPAR" :
            "F  /  LUZ " + (modules.IsOn ? "ENCENDIDA" : "APAGADA") + "   ·   " + (modules.Level == 2 ? "II" : "I") + "\n<size=15>TAB  /  EQUIPAMIENTO</size>";
        var combat=modules.GetComponent<ScrapCombatAbilities>();if(combat)hudChip.text=combat.SlotText(0)+"\n"+combat.SlotText(1);
        if (modules.PanelOpen) Refresh();
    }
    private void Refresh()
    {
        bool owned = modules.Owned;
        status.text = !owned ? "NO RECUPERADA" : (modules.Equipped ? "EQUIPADA" : "SIN EQUIPAR") + "  /  NIVEL " + (modules.Level == 2 ? "II" : "I");
        status.color = modules.Equipped ? new Color(.12f,.9f,.74f) : new Color(.7f,.76f,.72f);
        stats.text = "ALCANCE  <b>" + modules.Range.ToString("0") + " m</b>      CONSUMO  <b>" + modules.DrainPerSecond.ToString("0.00").Replace('.',',') + " / s</b>";
        if (upgradeHeading) upgradeHeading.text = modules.Level >= 2 ? "MEJORA INSTALADA" : "MEJORA / NIVEL II";
        nextStats.text = modules.Level >= 2 ? "Alcance ampliado.\n\nHaz de luz más amplio.\n\nMenor consumo de batería." :
            "Alcance     14  →  <color=#32DFC0>24 m</color>\n\nConsumo   0,08  →  <color=#32DFC0>0,06 / s</color>\n\nHaz de luz más amplio.";
        string next = !owned ? "Recoge la linterna del banco del Taller." : !modules.Equipped && !modules.TutorialComplete ? "Equipa la linterna para usarla." : !modules.Tested ? "Cierra este panel y pulsa F para probarla." : modules.Level < 2 ? "Puedes mejorarla invirtiendo 5 de batería." : "Continúa con la placa de carga pesada.";
        steps.text = "<color=#8AA9A3>SIGUIENTE PASO</color>   ·   " + next;
        energy.text = "BATERÍA  <b>" + Mathf.FloorToInt(modules.Energy) + "</b>";
        feedback.text = modules.Notice;
        equipButton.interactable = owned;
        equipLabel.text = modules.Equipped ? "RETIRAR" : "EQUIPAR";
        upgradeButton.interactable = owned && modules.Equipped && modules.Level < 2 && modules.Energy >= ScrapRobotModules.UpgradeCost;
        upgradeLabel.text = modules.Level >= 2 ? "MEJORA INSTALADA" : modules.Energy < ScrapRobotModules.UpgradeCost ? "NECESITAS 5 DE BATERÍA" : "MEJORAR · 5 BATERÍA";
    }
    private void OnDestroy() { if (createdEventSystem) Destroy(createdEventSystem); }
}
