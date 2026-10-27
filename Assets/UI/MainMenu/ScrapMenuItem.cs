using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class ScrapMenuItem : MonoBehaviour, ISelectHandler, IDeselectHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private UnityEngine.UI.Image accent;
    [SerializeField] private UnityEngine.UI.Image background;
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
        if (label) label.color = active ? new Color(1f, .76f, .34f) : new Color(.91f, .88f, .81f);
        if (accent) accent.enabled = active;
        if (background) background.color = new Color(.035f, .055f, .06f, active ? .84f : .56f);
    }
}
