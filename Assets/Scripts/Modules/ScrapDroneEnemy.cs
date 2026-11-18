using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class ScrapDroneEnemy : MonoBehaviour
{
    public Vector3[] patrolPoints;
    public float detectionDistance=13f;
    public float loseDistance=19f;
    public float leashDistance=32f;
    public float attackDistance=1.8f;
    public float batteryDamage=5f;
    public float attackInterval=1.5f;
    public Light statusLight;
    private NavMeshAgent agent;
    private ScrapFirstPersonPlayer player;
    private ScrapRobotModules modules;
    private ScrapBattery battery;
    private Vector3 home,lastKnown;
    private int point;
    private float nextThink,lastSeen=-100,nextAttack;
    public string State {get;private set;}="PATRULLA";
    public int Hits {get;private set;}
    private void Start()
    {
        agent=GetComponent<NavMeshAgent>();home=transform.position;
        if(NavMesh.SamplePosition(home,out var hit,3,agent.areaMask))agent.Warp(hit.position);
        if(patrolPoints==null||patrolPoints.Length==0)patrolPoints=new[]{home};
    }
    private bool ClearSight()
    {
        Vector3 start=transform.position+Vector3.up*.65f;
        Vector3 end=player.transform.position+Vector3.up*.85f;
        var hits=Physics.RaycastAll(start,(end-start).normalized,(end-start).magnitude,~0,QueryTriggerInteraction.Ignore);
        foreach(var hit in hits)
        {
            if(hit.transform.IsChildOf(transform)||hit.transform.IsChildOf(player.transform))continue;
            return false;
        }
        return true;
    }
    private bool Go(Vector3 destination)
    {
        if(!NavMesh.SamplePosition(destination,out var hit,2,agent.areaMask))return false;
        var path=new NavMeshPath();
        if(!agent.CalculatePath(hit.position,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
        agent.isStopped=false;agent.SetPath(path);return true;
    }
    private void Update()
    {
        if(!agent||!agent.enabled||!agent.isOnNavMesh)return;
        if(!player)
        {
            player=FindAnyObjectByType<ScrapFirstPersonPlayer>();if(!player)return;
            modules=player.GetComponent<ScrapRobotModules>();battery=player.GetComponent<ScrapBattery>();
        }
        if(!player.enabled||(modules&&modules.BlocksGameplayInput)){agent.isStopped=true;return;}
        if(Time.time<nextThink)return;nextThink=Time.time+.2f;
        float distance=Vector3.Distance(transform.position,player.transform.position);
        bool inTerritory=Vector3.Distance(home,player.transform.position)<leashDistance;
        bool sight=inTerritory&&distance<loseDistance&&ClearSight();
        float detect=player.IsCrouched?detectionDistance*.6f:detectionDistance;
        if(sight&&(distance<detect||State=="PERSECUCIÓN"||State=="ATAQUE")){lastSeen=Time.time;lastKnown=player.transform.position;}
        bool pursue=inTerritory&&distance<loseDistance&&Time.time-lastSeen<3f;
        if(pursue&&sight&&distance<=attackDistance)
        {
            State="ATAQUE";agent.isStopped=true;
            if(Time.time>=nextAttack&&battery&&battery.Energy>0)
            {
                nextAttack=Time.time+attackInterval;battery.TakeDamage(batteryDamage);Hits++;
                modules.ShowWorldNotice("DRON HOSTIL · −"+batteryDamage.ToString("0")+" de batería · Aléjate o rompe su visión");
            }
        }
        else if(pursue)
        {
            State="PERSECUCIÓN";agent.speed=2.8f;
            if(!Go(lastKnown))lastSeen=-100;
        }
        else
        {
            State="PATRULLA";agent.speed=1.2f;
            if(!agent.pathPending&&(!agent.hasPath||agent.remainingDistance<1))point=(point+1)%patrolPoints.Length;
            if(!Go(patrolPoints[point]))point=(point+1)%patrolPoints.Length;
        }
        if(statusLight)statusLight.color=State=="PATRULLA"?new Color(1,.45f,.05f):new Color(1,.06f,.02f);
    }
}
