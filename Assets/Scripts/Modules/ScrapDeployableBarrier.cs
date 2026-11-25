using UnityEngine;
using UnityEngine.AI;

public sealed class ScrapDeployableBarrier : MonoBehaviour
{
    private float expires;
    public ScrapBarrierPanel[] Panels {get;private set;}
    public float Remaining=>Mathf.Max(0,expires-Time.time);
    public static bool FindPlacement(Transform player,out Vector3 position,out Quaternion rotation)
    {
        Vector3 forward=Vector3.ProjectOnPlane(player.forward,Vector3.up).normalized;
        rotation=Quaternion.LookRotation(forward);position=player.position+forward*3.5f;
        var hits=Physics.RaycastAll(position+Vector3.up*2.5f,Vector3.down,5,~0,QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));bool floor=false;
        foreach(var hit in hits)
        {
            if(hit.transform.IsChildOf(player)||hit.normal.y<.8f||hit.collider.GetComponentInParent<NavMeshAgent>())continue;
            position=hit.point+Vector3.up*.03f;floor=true;break;
        }
        return floor&&!Physics.CheckBox(position+Vector3.up*1.35f,new Vector3(3.3f,1.25f,.18f),rotation,~0,QueryTriggerInteraction.Ignore);
    }
    public static ScrapDeployableBarrier Create(Vector3 position,Quaternion rotation,int level,GameObject owner)
    {
        var root=new GameObject("SCRAP · Barrera desplegable");root.transform.SetPositionAndRotation(position,rotation);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,owner.scene);
        var barrier=root.AddComponent<ScrapDeployableBarrier>();barrier.expires=Time.time+14+(level-1)*2;
        barrier.Panels=new ScrapBarrierPanel[6];
        var material=Resources.Load<Material>("ScrapDefenses/Barrier");
        var projector=Resources.Load<GameObject>("ScrapDefenses/Projector");
        for(int column=0;column<3;column++)
        {
            if(projector){var unit=Instantiate(projector,root.transform);unit.transform.localPosition=new Vector3((column-1)*2.2f,0,0);}
            for(int row=0;row<2;row++)
            {
                var panel=GameObject.CreatePrimitive(PrimitiveType.Quad);panel.name="Panel "+column+" / "+row;Destroy(panel.GetComponent<Collider>());
                panel.transform.SetParent(root.transform,false);panel.transform.localPosition=new Vector3((column-1)*2.2f,.68f+row*1.3f,0);
                panel.transform.localScale=new Vector3(2.15f,1.25f,1);
                var renderer=panel.GetComponent<Renderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.renderingLayerMask=3;
                var box=panel.AddComponent<BoxCollider>();box.size=new Vector3(1,1,.12f);
                var obstacle=panel.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.size=box.size;obstacle.carving=true;obstacle.carveOnlyStationary=false;
                var hp=panel.AddComponent<ScrapBarrierPanel>();hp.Initialize(45+(level-1)*10);barrier.Panels[column*2+row]=hp;
            }
        }
        ScrapCombatFeedback.Sound("shield",position,false,.3f);return barrier;
    }
    // Sight can pass through the transparent panels; damage rays cannot.
    public static bool AbsorbBetween(Vector3 origin,Vector3 target,float damage)
    {
        var delta=target-origin;var hits=Physics.RaycastAll(origin,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var hit in hits){var panel=hit.collider.GetComponent<ScrapBarrierPanel>();if(!panel)continue;panel.Absorb(damage,hit.point);return true;}
        return false;
    }
    private void Update()
    {
        bool any=false;foreach(var panel in Panels)if(panel&&panel.gameObject.activeSelf){any=true;break;}
        if(Time.time>=expires||!any)Destroy(gameObject);
    }
}
