using UnityEngine;

public sealed class ScrapBarrierPanel : MonoBehaviour
{
    private float maximum, current, hitTime=-100;
    private Renderer surface;
    private MaterialPropertyBlock block;
    private Vector3 hitUV;
    public float Integrity=>current;
    public void Initialize(float hp){maximum=current=hp;surface=GetComponent<Renderer>();block=new MaterialPropertyBlock();Refresh();}
    public bool AllowsPlayerShot(Vector3 origin)=>Vector3.Dot(transform.forward,origin-transform.position)<0;
    public void Absorb(float damage,Vector3 point)
    {
        if(current<=0||damage<=0)return;
        current=Mathf.Max(0,current-damage);hitTime=Time.time;
        var local=transform.InverseTransformPoint(point);hitUV=new Vector3(local.x+.5f,local.y+.5f,0);
        ScrapCombatFeedback.Sound(current>0?"shieldhit":"shieldbreak",point,false,current>0?.18f:.22f);
        if(current<=0)gameObject.SetActive(false);else Refresh();
    }
    private void Refresh()
    {
        if(!surface)return;block.SetFloat("_Health",current/maximum);block.SetFloat("_HitTime",hitTime);
        block.SetVector("_HitPoint",hitUV);surface.SetPropertyBlock(block);
    }
}
