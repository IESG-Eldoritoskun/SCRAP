using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ScrapUiButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
{
    private Button button;
    private ScrapHudGraphic frame;
    private CanvasGroup group;
    private Vector3 rest;
    private bool hovered, selected, pressed, initialized;
    private float emphasis;
    private void Awake()
    {
        button = GetComponent<Button>();
        frame = button ? button.targetGraphic as ScrapHudGraphic : null;
        if (!frame) frame = GetComponent<ScrapHudGraphic>();
        rest = transform.localScale;
        group = GetComponent<CanvasGroup>(); if (!group) group = gameObject.AddComponent<CanvasGroup>();
        initialized = true;
    }
    private void OnEnable() { hovered = pressed = false; selected = EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject; }
    private void Update()
    {
        bool enabled = button && button.IsInteractable();
        float target = enabled && (hovered || selected) ? 1 : 0;
        float next = Mathf.MoveTowards(emphasis, target, Time.unscaledDeltaTime * 8);
        if (frame && !Mathf.Approximately(next, emphasis)) { frame.interaction = next; frame.SetVerticesDirty(); }
        emphasis = next;
        var scale = rest * (enabled && pressed ? .985f : 1 + emphasis * .008f);
        transform.localScale = Vector3.Lerp(transform.localScale, scale, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
        if (group) group.alpha = enabled ? 1 : .68f;
    }
    private void OnDisable() { if(!initialized)return; transform.localScale = rest; pressed = hovered = false; emphasis = 0; if (frame) { frame.interaction = 0; frame.SetVerticesDirty(); } }
    public void OnPointerEnter(PointerEventData e) => hovered = true;
    public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
    public void OnSelect(BaseEventData e) => selected = true;
    public void OnDeselect(BaseEventData e) { selected = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) => pressed = true;
    public void OnPointerUp(PointerEventData e) => pressed = false;
}
