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
        if (indexLabel) indexLabel.gameObject.SetActive(false);
        Refresh();
    }

    private void Refresh()
    {
        bool active = selected || hovered;
        if (label) label.color = active ? ScrapUiTheme.Amber : ScrapUiTheme.Text;
        if (accent)
        {
            accent.enabled = active && !frame;
            accent.color = ScrapUiTheme.Amber;
        }
        if (background) background.color = ScrapUiTheme.Alpha(ScrapUiTheme.Panel, frame ? 0 : active ? .94f : .78f);
        if (frame)
        {
            frame.color = ScrapUiTheme.Alpha(ScrapUiTheme.Surface, .96f);
            frame.outline = ScrapUiTheme.Border;
            frame.accent = ScrapUiTheme.Amber;
            frame.details = false;
            frame.interaction = active ? 1 : 0;
            frame.SetVerticesDirty();
        }
    }
}
