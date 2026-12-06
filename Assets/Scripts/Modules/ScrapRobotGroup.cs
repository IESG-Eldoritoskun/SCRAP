using UnityEngine;
using UnityEngine.AI;

public sealed class ScrapRobotGroup : MonoBehaviour
{
    internal const float ContactMemorySeconds = 4.25f;
    public NavMeshAgent[] members;
    public Vector3[] route;
    public bool hostile;
    public float spacing=1.5f;
    public float regroupDistance=6f;
    public float territoryRadius=22f;
    public float sharedAttackInterval=1.5f;
    [Tooltip("Follow the leader's reachable position if a formation offset falls outside the local NavMesh.")]
    public bool reachableFormation;
    private Vector3 origin,contact;
    private float lastContact=-100,nextAttack;
    private int waypoint;
    private int advancedFrame=-1;
    public Vector3 Origin=>origin;
    public int Waypoint=>waypoint;
    public bool HasContact=>Time.time-lastContact<(hostile ? ContactMemorySeconds : 3f);
    public float ContactTime=>lastContact;
    private void Awake()
    {
        origin=transform.position;
        if (hostile)
        {
            territoryRadius *= 1.18f;
            sharedAttackInterval = Mathf.Max(.75f, sharedAttackInterval * .66f);
        }
        for(int i=0;i<members.Length;i++)if(members[i])
        {
            members[i].avoidancePriority=35+i*10;
            members[i].obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        }
    }
    private int Index(NavMeshAgent agent)=>System.Array.IndexOf(members,agent);
    public bool InTerritory(Vector3 position)=>Vector3.Distance(origin,position)<territoryRadius;
    public void ReportContact(Vector3 position){if(!InTerritory(position))return;contact=position;lastContact=Time.time;}
    public bool GetContact(out Vector3 position){position=contact;return HasContact;}
    public bool TryAttack()
    {
        if(Time.time<nextAttack)return false;
        nextAttack=Time.time+sharedAttackInterval;return true;
    }
    public bool WaitForPlayer(Vector3 position)
    {
        if(hostile)return false;
        foreach(var member in members)if(member&&member.isActiveAndEnabled&&Vector3.Distance(position,member.transform.position)<3.5f)return true;
        return false;
    }
    private NavMeshAgent Leader=>members==null?null:System.Array.Find(members,m=>m&&m.isActiveAndEnabled);
    public bool Regrouping(NavMeshAgent agent)
    {
        if(agent!=Leader)return false;
        foreach(var member in members)if(member&&member.isActiveAndEnabled&&Vector3.Distance(member.transform.position,agent.transform.position)>regroupDistance)return true;
        return false;
    }
    public float Speed(NavMeshAgent agent,float speed)
    {
        if(agent!=Leader&&Leader&&Vector3.Distance(agent.transform.position,Leader.transform.position)>spacing*1.8f)return speed*1.25f;
        return speed;
    }
    private Vector3 Offset(NavMeshAgent agent,Vector3 forward,float distance)
    {
        int index=Index(agent);if(index<=0)return Vector3.zero;
        forward.y=0;if(forward.sqrMagnitude<.01f)forward=Vector3.forward;forward.Normalize();
        Vector3 right=new Vector3(forward.z,0,-forward.x);
        return right*(index%2==1?-distance:distance)-forward*(distance*.8f*((index+1)/2));
    }
    public Vector3 PatrolDestination(NavMeshAgent agent)
    {
        if(!Leader||route==null||route.Length==0)return agent.transform.position;
        if(advancedFrame!=Time.frameCount&&Vector3.Distance(Leader.transform.position,route[waypoint])<=Leader.stoppingDistance+.5f&&!Regrouping(Leader))
        {waypoint=(waypoint+1)%route.Length;advancedFrame=Time.frameCount;}
        if(agent==Leader)return Regrouping(agent)?agent.transform.position:route[waypoint];
        Vector3 forward=route[waypoint]-Leader.transform.position;
        if(forward.sqrMagnitude<1)forward=Leader.transform.forward;
        Vector3 destination=Leader.transform.position+Offset(agent,forward,spacing);
        if(reachableFormation&&agent.enabled&&agent.isOnNavMesh)
        {
            var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
            var path=new NavMeshPath();
            if(NavMesh.SamplePosition(destination,out var hit,2,filter)&&agent.CalculatePath(hit.position,path)&&path.status==NavMeshPathStatus.PathComplete)return hit.position;
            return Leader.transform.position;
        }
        return destination;
    }
    public Vector3 PursuitDestination(NavMeshAgent agent,Vector3 target)
    {
        if(agent==Leader)return target;
        return target+Offset(agent,target-origin,1.05f);
    }
}
