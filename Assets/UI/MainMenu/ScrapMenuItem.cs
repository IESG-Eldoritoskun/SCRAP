using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class ScrapMenuItem : MonoBehaviour, ISelectHandler, IDeselectHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private UnityEngine.UI.Image accent;
    [SerializeField] private UnityEngine.UI.Image background;
    [SerializeField] private ScrapHudGraphic frame;
    [SerializeField] private TextMeshProUGUI indexLabel;
    private bool selected;
    private bool hovered;

    public void OnSelect(BaseEventData eventData) { selected = true; Refresh(); }
    public void OnDeselect(BaseEventData eventData) { selected = false; Refresh(); }
    public void OnPointerEnter(PointerEventData eventData) { hovered = true; Refresh(); }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; Refresh(); }
    private void OnEnable()
    {
        selected = EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject;
        hovered = false;
        Refresh();
    }

    private void Refresh()
    {
        bool active = selected || hovered;
        if (label) label.color = active ? ScrapUiTheme.Leaf : ScrapUiTheme.Text;
        if (accent)
        {
            accent.enabled = active;
            accent.color = ScrapUiTheme.Leaf;
        }
        if (background) background.color = ScrapUiTheme.Alpha(ScrapUiTheme.Panel, active ? .94f : .78f);
        if (frame)
        {
            frame.color = ScrapUiTheme.Alpha(ScrapUiTheme.Panel, active ? .97f : .90f);
            frame.outline = active ? ScrapUiTheme.Leaf : new Color(.68f, .69f, .58f, .60f);
            frame.accent = active ? ScrapUiTheme.Leaf : new Color(.14f, .43f, .36f, .65f);
        }
        if (indexLabel) indexLabel.color = active ? ScrapUiTheme.Leaf : ScrapUiTheme.Muted;
    }
}
