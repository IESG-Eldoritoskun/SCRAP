using UnityEngine;

public sealed class ScrapUpgradePickup : MonoBehaviour
{
    private static readonly System.Collections.Generic.List<ScrapUpgradePickup> active=new System.Collections.Generic.List<ScrapUpgradePickup>();
    public ScrapUpgradeItem item;
    public int quantity=1;
    private bool collected;
    private float startY;
    private void Awake()=>startY=transform.localPosition.y;
    private void Start()
    {
        if (!item) return;
        foreach(var text in GetComponentsInChildren<TMPro.TMP_Text>(true))
            if((text.text.Contains("E ·")||text.text.Contains("E  ·"))&&!text.GetComponent<ScrapInputHintText>())text.gameObject.AddComponent<ScrapInputHintText>();
        var glow = GetComponent<ScrapLootGlow>();
        if (!glow) glow = gameObject.AddComponent<ScrapLootGlow>();
        glow.Configure(item.rarity);
        foreach (var marker in GetComponentsInChildren<ScrapPickupIndicator>()) marker.SetTint(item.Tint);
    }
    private void OnEnable()=>active.Add(this);
    private void OnDisable()=>active.Remove(this);
    public static ScrapUpgradePickup Nearby(Vector3 position)
    {
        ScrapUpgradePickup nearest=null;float distance=2.5f*2.5f;
        foreach(var p in active){if(!p||p.collected)continue;float d=(p.transform.position-position).sqrMagnitude;if(d<distance){distance=d;nearest=p;}}
        return nearest;
    }
    public bool Collect(ScrapRobotProgression progression)
    {
        if(collected||!item||!progression)return false;
        if(item.kind==ScrapItemKind.Ability&&progression.Owns(item.ability))return false;
        collected=true;progression.Add(item,quantity);gameObject.SetActive(false);return true;
    }
    private void Update()
    {
        var p=transform.localPosition;p.y=startY+Mathf.Sin(Time.time*1.6f)*.035f;transform.localPosition=p;
        var label=transform.Find("Etiqueta");var camera=Camera.main;
        if(label&&camera)label.rotation=Quaternion.LookRotation(label.position-camera.transform.position);
    }
}
