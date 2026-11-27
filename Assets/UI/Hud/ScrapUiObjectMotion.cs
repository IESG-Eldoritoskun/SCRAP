using UnityEngine;

[DisallowMultipleComponent]
public sealed class ScrapUiObjectMotion : MonoBehaviour
{
    private RectTransform rect;
    private Vector2 rest;
    private Quaternion rotation;
    private float phase;
    private void Awake(){rect=(RectTransform)transform;rest=rect.anchoredPosition;rotation=rect.localRotation;phase=(transform.parent?transform.parent.GetSiblingIndex():transform.GetSiblingIndex())*.2f;}
    private void Update(){float t=Time.unscaledTime+phase;rect.anchoredPosition=rest+Vector2.up*(Mathf.Sin(t*1.5f)*3);rect.localRotation=rotation*Quaternion.Euler(0,0,Mathf.Sin(t*.8f)*1.5f);}
    private void OnDisable(){if(!rect)return;rect.anchoredPosition=rest;rect.localRotation=rotation;}
}
