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
    [Min(.5f)] public float windup=.85f;
    public float patrolSpeed=1.2f;
    public float chaseSpeed=2.8f;
    public ScrapMeleeStrike melee;
    public Light statusLight;
    public ScrapRobotGroup group;
    private NavMeshAgent agent;
    private NavMeshPath path;
    private CharacterController playerCollider;
    private ScrapFirstPersonPlayer player;
    private ScrapRobotModules modules;
    private ScrapBattery battery;
    private Vector3 home,lastKnown;
    private int point;
    private float nextThink,lastSeen=-100,nextAttack;
    private bool preparing;
    private float attackAt;
    public bool IsPreparing => preparing;
    public float ChargeProgress => preparing ? Mathf.Clamp01(1-(attackAt-Time.time)/Mathf.Max(.5f,windup)) : 0;
    public string State {get;private set;}="PATRULLA";
    private int directHits;
    public int Hits=>directHits+(melee?melee.Hits:0);
    public void Alert(Vector3 position){lastKnown=position;lastSeen=Time.time;if(group)group.ReportContact(position);}
    public void ResetForRespawn(){preparing=false;lastSeen=-100;nextAttack=0;nextThink=0;State="PATRULLA";if(melee)melee.CancelStrike();}
    private void Start()
    {
        path = new NavMeshPath();
        agent=GetComponent<NavMeshAgent>();home=transform.position;
        chaseSpeed = Mathf.Clamp(chaseSpeed * 1.36f, 4.15f, 5.2f);
        patrolSpeed *= 1.18f;
        detectionDistance += 3f;
        loseDistance = Mathf.Max(loseDistance + 6f, detectionDistance + 3f);
        attackInterval = Mathf.Max(.65f, attackInterval * .70f);
        batteryDamage *= 1.45f;
        windup = Mathf.Max(.6f, windup * .85f);
        if (melee) melee.recovery = Mathf.Max(.4f, melee.recovery * .75f);
        agent.stoppingDistance=Mathf.Min(agent.stoppingDistance,Mathf.Max(.1f,attackDistance-.4f));
        if (!agent.isOnNavMesh && NavMesh.SamplePosition(home, out var hit, 3f, NavigationFilter)) agent.Warp(hit.position);
        if(patrolPoints==null||patrolPoints.Length==0)patrolPoints=new[]{home};
    }
    private bool ClearSight()
    {
        Vector3 start=transform.position+Vector3.up*.65f;
        if(ScrapFoliageStealth.HiddenFrom(start,player))return false;
        Vector3 end=playerCollider?playerCollider.bounds.center:player.transform.position+Vector3.up*.85f;
        var hits=Physics.RaycastAll(start,(end-start).normalized,(end-start).magnitude,~0,QueryTriggerInteraction.Ignore);
        foreach(var hit in hits)
        {
            if(hit.collider.GetComponent<ScrapBarrierPanel>())continue;
            if(hit.transform.IsChildOf(transform)||hit.transform.IsChildOf(player.transform))continue;
            return false;
        }
        return true;
    }
    private NavMeshQueryFilter NavigationFilter => new() { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };

    private bool Go(Vector3 destination)
    {
        if(!NavMesh.SamplePosition(destination,out var hit,2f,NavigationFilter))return false;
        if(!agent.CalculatePath(hit.position,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
        agent.isStopped=false;agent.SetPath(path);return true;
    }
    private void Update()
    {
        if(!agent||!agent.enabled)return;
        var vitality=GetComponent<ScrapEnemyVitality>();if(vitality&&vitality.IsStunned){preparing=false;if(melee)melee.CancelStrike();if(agent.isOnNavMesh)agent.isStopped=true;State="ATURDIDO";return;}
        if(!agent.isOnNavMesh)
        {
            if(Time.time<nextThink)return;
            nextThink=Time.time+1f;
            if(NavMesh.SamplePosition(transform.position,out var recovery,3f,NavigationFilter))agent.Warp(recovery.position);
            if(!agent.isOnNavMesh){State="SIN RUTA";return;}
        }
        if(!player)
        {
            player=FindAnyObjectByType<ScrapFirstPersonPlayer>();if(!player)return;
            modules=player.GetComponent<ScrapRobotModules>();battery=player.GetComponent<ScrapBattery>();
            playerCollider=player.GetComponent<CharacterController>();
        }
        if(!player.enabled||(modules&&modules.BlocksGameplayInput)){preparing=false;agent.isStopped=true;return;}
        if(preparing)
        {
            agent.isStopped=true;State="PREPARA DESCARGA";
            var abilities=player.GetComponent<ScrapCombatAbilities>();
            Vector3 gap=player.transform.position-transform.position;
            float vertical=Mathf.Abs(gap.y);gap.y=0;
            if(!battery||battery.Energy<=0 || vertical>1.4f || gap.magnitude>attackDistance ||
                (abilities&&abilities.IsCloaked)||!ClearSight())
            {preparing=false;nextAttack=Time.time+.5f;return;}
            if(Time.time<attackAt)return;
            preparing=false;nextAttack=Time.time+attackInterval;
            ScrapCombatFeedback.Sound("impact",transform.position+Vector3.up*.65f,false,.14f);
            if(ScrapDeployableBarrier.AbsorbBetween(transform.position+Vector3.up*.65f,playerCollider.bounds.center,batteryDamage))return;
            battery.TakeDamage(batteryDamage,transform.position);
            if(battery.LastDamageAmount>0){directHits++;modules?.ShowWorldNotice("DRON HOSTIL · −"+batteryDamage.ToString("0")+" de batería · Sal del alcance de descarga");}
            return;
        }
        if(melee&&melee.IsBusy){agent.isStopped=true;State=melee.State;return;}
        if(Time.time<nextThink)return;nextThink=Time.time+.2f;
        float distance=Vector3.Distance(transform.position,player.transform.position);
        bool inTerritory=group?group.InTerritory(player.transform.position):Vector3.Distance(home,player.transform.position)<leashDistance;
        var combat=player.GetComponent<ScrapCombatAbilities>();
        bool sight=(!combat||!combat.IsCloaked)&&inTerritory&&distance<loseDistance&&ClearSight();
        float detect=player.IsCrouched?detectionDistance*.6f:detectionDistance;
        if(sight&&(distance<detect||State=="PERSECUCIÓN"||State=="ATAQUE")){lastSeen=Time.time;lastKnown=player.transform.position;if(group)group.ReportContact(lastKnown);}
        if(group&&group.GetContact(out var shared)){lastKnown=shared;lastSeen=group.ContactTime;}
        bool pursue=inTerritory&&distance<loseDistance&&Time.time-lastSeen<ScrapRobotGroup.ContactMemorySeconds;
        var horizontal=player.transform.position-transform.position;horizontal.y=0;
        bool inAttackRange=horizontal.magnitude<=attackDistance&&Mathf.Abs(player.transform.position.y-transform.position.y)<=1.4f;
        if(pursue&&sight&&inAttackRange)
        {
            State="ATAQUE";agent.isStopped=true;
            if(Time.time>=nextAttack&&battery&&battery.Energy>0&&(!group||group.TryAttack()))
            {
                nextAttack=Time.time+attackInterval;
                if(melee){melee.BeginStrike(player,battery,modules,batteryDamage);return;}
                preparing=true;attackAt=Time.time+Mathf.Max(.5f,windup);State="PREPARA DESCARGA";
            }
        }
        else if(pursue)
        {
            State="PERSECUCIÓN";agent.speed=chaseSpeed;
            if (group)
            {
                if (!Go(group.PursuitDestination(agent, lastKnown))) Go(lastKnown);
            }
            else Go(lastKnown);
        }
        else
        {
            State=group&&group.Regrouping(agent)?"REAGRUPANDO":"PATRULLA";agent.speed=group?group.Speed(agent,patrolSpeed):patrolSpeed;
            if(group){Go(group.PatrolDestination(agent));}
            else{
            // The arrival threshold must include stoppingDistance, or patrol stalls forever.
            if(!agent.pathPending&&(!agent.hasPath||agent.remainingDistance<=agent.stoppingDistance+.2f))point=(point+1)%patrolPoints.Length;
            if(!Go(patrolPoints[point]))point=(point+1)%patrolPoints.Length;
            }
        }
        if(statusLight)statusLight.color=State=="PATRULLA"?new Color(1,.45f,.05f):new Color(1,.06f,.02f);
    }
    private void OnDisable(){preparing=false;if(melee)melee.CancelStrike();}
}
