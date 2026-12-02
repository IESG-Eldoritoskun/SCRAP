using UnityEngine;

/// <summary>Low vegetation breaks distant ground-level vision, not bullets or enemy memory.</summary>
[DisallowMultipleComponent]
public sealed class ScrapFoliageStealth : MonoBehaviour
{
    private ScrapFirstPersonPlayer player;
    private CharacterController body;
    private float nextCheck, revealedUntil;
    public bool HasCover { get; private set; }
    public bool IsRevealed => Time.time < revealedUntil;
    public bool IsConcealed => HasCover && player && player.IsCrouched && !IsRevealed &&
        (!body || new Vector2(body.velocity.x,body.velocity.z).sqrMagnitude<16);
    private void Awake() { player=GetComponent<ScrapFirstPersonPlayer>();body=GetComponent<CharacterController>(); }
    private void Update()
    {
        if(Time.time<nextCheck)return;nextCheck=Time.time+.1f;
        HasCover=ScrapFoliageCover.Contains(transform.position);
    }
    public void Reveal(float seconds=3) => revealedUntil=Mathf.Max(revealedUntil,Time.time+seconds);
    public static bool HiddenFrom(Vector3 observer,ScrapFirstPersonPlayer target)
    {
        if(!target)return false;
        var cover=target.GetComponent<ScrapFoliageStealth>();
        if(!cover || !cover.IsConcealed)return false;
        Vector3 delta=observer-target.transform.position;
        // Close robots and observers above the canopy can still see the crouched player.
        if(delta.y>4.3f || new Vector2(delta.x,delta.z).sqrMagnitude<25)return false;
        return true;
    }
}
