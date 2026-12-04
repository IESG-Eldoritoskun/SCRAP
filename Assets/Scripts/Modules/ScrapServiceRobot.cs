using UnityEngine;
using UnityEngine.AI;

public sealed class ScrapServiceRobot : MonoBehaviour
{
    public Transform visual;
    public Transform label;
    public bool hover;
    public bool patrol;
    public Vector3[] patrolPoints;
    public float patrolSpeed = .65f;
    public ScrapRobotGroup group;
    private NavMeshAgent agent;
    private int patrolIndex;
    private float nextRouteCheck;
    private Vector3 rest;
    private Quaternion rotation;
    private ScrapFirstPersonPlayer player;
    private bool animatedVisual;
    private ScrapCivilianRobot civilian;
    private void Start()
    {
        ScrapRobotWorld.Active?.RegisterService(this);
        civilian=GetComponent<ScrapCivilianRobot>();
        if(visual){rest=visual.localPosition;rotation=visual.localRotation;animatedVisual=visual.GetComponent<ScrapRobotVisualMotion>();}
        player=FindAnyObjectByType<ScrapFirstPersonPlayer>();
        agent=GetComponent<NavMeshAgent>();
    }
    private void Update()
    {
        if(!player)player=FindAnyObjectByType<ScrapFirstPersonPlayer>();
        if(!civilian)civilian=GetComponent<ScrapCivilianRobot>();
        if(!civilian||!civilian.Respond(player))UpdatePatrol();
        if(visual&&!animatedVisual){visual.localPosition=rest+Vector3.up*(hover?Mathf.Sin(Time.time*1.2f)*.045f:0);visual.localRotation=rotation*Quaternion.Euler(0,Mathf.Sin(Time.time*.35f)*8,0);}
        if(label && GetComponent<ScrapRobotCombatReadout>()) label.gameObject.SetActive(false);
        else if(label&&Camera.main)
        {
            label.rotation=Quaternion.LookRotation(label.position-Camera.main.transform.position);
            label.gameObject.SetActive(!player||Vector3.Distance(player.transform.position,transform.position)<10);
        }
    }

    private void UpdatePatrol()
    {
        if(!patrol || !agent || !agent.enabled || patrolPoints==null || patrolPoints.Length<2)return;
        if(!agent.isOnNavMesh)
        {
            if(Time.time<nextRouteCheck)return;
            nextRouteCheck=Time.time+1f;
            if(NavMesh.SamplePosition(transform.position,out var hit,2f,agent.areaMask))agent.Warp(hit.position);
            if(!agent.isOnNavMesh)return;
        }
        if(!player)player=FindAnyObjectByType<ScrapFirstPersonPlayer>();
        var modules=player?player.GetComponent<ScrapRobotModules>():null;
        // Service units wait for the player so talking and charging remain accessible.
        bool wait=player&&(!player.enabled||(modules&&modules.BlocksGameplayInput)||(group?group.WaitForPlayer(player.transform.position):Vector3.Distance(player.transform.position,transform.position)<3.5f));
        agent.isStopped=wait;
        if(wait)return;
        agent.speed=group?group.Speed(agent,patrolSpeed):patrolSpeed;
        if(Time.time<nextRouteCheck||agent.pathPending)return;
        nextRouteCheck=Time.time+.3f;
        if(group)
        {
            var destination=group.PatrolDestination(agent);var groupPath=new NavMeshPath();
            if(NavMesh.SamplePosition(destination,out var sample,2f,agent.areaMask)&&agent.CalculatePath(sample.position,groupPath)&&groupPath.status==NavMeshPathStatus.PathComplete)agent.SetPath(groupPath);
            return;
        }
        if(agent.hasPath&&agent.remainingDistance>agent.stoppingDistance+.15f)return;
        var path=new NavMeshPath();
        if(NavMesh.SamplePosition(patrolPoints[patrolIndex],out var target,2f,agent.areaMask)
            &&agent.CalculatePath(target.position,path)&&path.status==NavMeshPathStatus.PathComplete)
            agent.SetPath(path);
        patrolIndex=(patrolIndex+1)%patrolPoints.Length;
    }
}
