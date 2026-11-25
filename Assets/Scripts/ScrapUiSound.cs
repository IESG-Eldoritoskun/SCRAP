using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ScrapUiSound : MonoBehaviour,IPointerEnterHandler,ISelectHandler
{
    private Selectable control;
    private Button button;
    private Slider slider;
    private Toggle toggle;
    private bool bound;
    private void OnEnable()
    {
        if(bound)return;control=GetComponent<Selectable>();button=control as Button;slider=control as Slider;toggle=control as Toggle;
        if(button)button.onClick.AddListener(Activated);
        if(slider)slider.onValueChanged.AddListener(SliderChanged);
        if(toggle)toggle.onValueChanged.AddListener(ToggleChanged);
        bound=true;
    }
    private void Activated()
    {
        string label=name.ToLowerInvariant();bool back=label.Contains("cerrar")||label.Contains("volver")||label.Contains("cancel")||label.Contains("atrás")||label.Contains("anterior");
        ScrapInterfaceAudio.Play(back?ScrapInterfaceAudio.Cue.Back:ScrapInterfaceAudio.Cue.Confirm);
    }
    private void SliderChanged(float value)=>ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Focus);
    private void ToggleChanged(bool value)=>ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Confirm);
    private void Focus(){if(control&&control.IsActive()&&control.IsInteractable())ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Focus);}
    public void OnPointerEnter(PointerEventData data)=>Focus();
    public void OnSelect(BaseEventData data)=>Focus();
    private void OnDestroy()
    {
        if(button)button.onClick.RemoveListener(Activated);
        if(slider)slider.onValueChanged.RemoveListener(SliderChanged);
        if(toggle)toggle.onValueChanged.RemoveListener(ToggleChanged);
    }
}
