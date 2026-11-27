using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ScrapUiPanelMotion : MonoBehaviour
{
    private CanvasGroup group;
    private RectTransform panel;
    private Vector2 rest;
    private float elapsed;
    private bool initialized;
    private void Awake()
    {
        group=GetComponent<CanvasGroup>();if(!group)group=gameObject.AddComponent<CanvasGroup>();
        foreach(var frame in GetComponentsInChildren<ScrapHudGraphic>(true))
            if(frame.transform.parent==transform&&frame.shape==ScrapHudGraphic.Shape.Frame){panel=frame.rectTransform;break;}
        if(panel)rest=panel.anchoredPosition;
        initialized=true;
    }
    private void OnEnable(){elapsed=0;if(group)group.alpha=0;}
    private void Update()
    {
        if(elapsed>=.22f)return;
        elapsed+=Time.unscaledDeltaTime;
        float t=Mathf.Clamp01(elapsed/.22f);float ease=1-Mathf.Pow(1-t,3);
        group.alpha=ease;
        if(panel)panel.anchoredPosition=rest+Vector2.down*(16*(1-ease));
    }
    private void OnDisable(){if(!initialized)return;group.alpha=1;if(panel)panel.anchoredPosition=rest;}
}
