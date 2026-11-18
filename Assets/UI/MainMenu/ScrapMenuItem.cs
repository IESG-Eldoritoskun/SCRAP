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
        if (label) label.color = active ? new Color(.20f, .87f, .75f) : new Color(.88f, .85f, .74f);
        if (accent)
        {
            accent.enabled = active;
            accent.color = new Color(.20f, .87f, .75f);
        }
        if (background) background.color = new Color(.015f, .045f, .04f, active ? .94f : .78f);
        if (frame)
        {
            frame.color = new Color(.015f, .045f, .04f, active ? .97f : .90f);
            frame.outline = active ? new Color(.20f, .87f, .75f) : new Color(.68f, .69f, .58f, .60f);
            frame.accent = active ? new Color(.20f, .87f, .75f) : new Color(.14f, .43f, .36f, .65f);
        }
        if (indexLabel) indexLabel.color = active ? new Color(.20f, .87f, .75f) : new Color(.54f, .66f, .64f);
    }
}
