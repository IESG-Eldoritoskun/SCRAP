using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public sealed class ScrapInventoryView : MonoBehaviour
{
    [SerializeField] private ScrapRobotModules modules;
    [SerializeField] private GameObject window;
    [SerializeField] private GameObject itemIcon;
    [SerializeField] private TextMeshProUGUI title, count, description, stats, detailHeading, details, hint, notice, itemStatus, equipLabel;
    [SerializeField] private UnityEngine.UI.Button equipButton, modulesButton, closeButton;
    [SerializeField] private GameObject[] gameplayPanels;
    private bool[] visibility;
    private GameObject createdEventSystem;

    private void Awake()
    {
        foreach(var text in window.GetComponentsInChildren<TMPro.TMP_Text>(true))
            if(!text.GetComponent<ScrapInputHintText>())text.gameObject.AddComponent<ScrapInputHintText>();
        equipButton.onClick.AddListener(() => { modules.ToggleEquipped(); Refresh(); });
        modulesButton.onClick.AddListener(() => modules.SetPanelOpen(true));
        closeButton.onClick.AddListener(() => modules.SetInventoryOpen(false));
        window.SetActive(false);
    }

    public void Show(bool open)
    {
        if (open)
        {
            visibility = new bool[gameplayPanels.Length];
            for (int i=0; i<gameplayPanels.Length; i++) if (gameplayPanels[i])
            { visibility[i]=gameplayPanels[i].activeSelf; gameplayPanels[i].SetActive(false); }
            if (!EventSystem.current)
            {
                createdEventSystem = new GameObject("SCRAP · Entrada inventario", typeof(EventSystem), typeof(InputSystemUIInputModule));
                createdEventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
        }
        else
        {
            if (visibility != null) for (int i=0; i<gameplayPanels.Length; i++)
                if (gameplayPanels[i]) gameplayPanels[i].SetActive(visibility[i]);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }
        window.SetActive(open);
        if (open) { window.transform.SetAsLastSibling(); Refresh(); closeButton.Select(); }
    }

    private void Update() { if (modules.InventoryOpen) Refresh(); }

    private void Refresh()
    {
        bool owned=modules.Owned;
        title.text="OBJETOS RECUPERADOS";
        count.text=owned ? "1 OBJETO  /  MÓDULOS" : "INVENTARIO VACÍO";
        itemIcon.SetActive(owned);
        itemStatus.text=owned ? "LINTERNA\n<size=17>"+(modules.Equipped?"EQUIPADA":"DISPONIBLE")+"</size>" : "SIN OBJETOS";
        description.text=owned ? "Los módulos recuperados permanecen disponibles\naunque los retires del robot." : "Explora el Taller y recoge la linterna\ndel banco de herramientas para comenzar.";
        stats.text=owned ? "<color=#32DFC0>01</color>   MÓDULO DE ILUMINACIÓN" : "Los objetos que recojas aparecerán aquí.";
        detailHeading.text=owned ? "LINTERNA / NIVEL "+(modules.Level==2?"II":"I") : "DETALLES DEL OBJETO";
        details.text=owned ? "Ilumina zonas oscuras.\n\nAlcance   <b>"+modules.Range.ToString("0")+" m</b>\nConsumo   <b>"+modules.DrainPerSecond.ToString("0.00").Replace('.',',')+" / s</b>\n\n<size=19>F · Encender / apagar\nLas mejoras están en Módulos.</size>" : "Recoge un objeto para consultar\nsu función y sus características.";
        hint.text="I / ESC   Cerrar     ·     TAB   Módulos del robot";
        notice.text=modules.Notice;
        equipButton.interactable=owned;modulesButton.interactable=owned;
        equipLabel.text=modules.Equipped?"RETIRAR DEL ROBOT":"EQUIPAR EN EL ROBOT";
    }

    private void OnDestroy() { if (createdEventSystem) Destroy(createdEventSystem); }
}
