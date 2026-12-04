using UnityEngine;
using UnityEngine.AI;

/// <summary>Permanent loss of trust for service units; fleeing never turns them into free hostile loot.</summary>
[DisallowMultipleComponent]
public sealed class ScrapCivilianRobot : MonoBehaviour
{
    public bool Distrust { get; private set; }
    public bool Essential { get; private set; }
    public bool ServiceAvailable => Essential || !Distrust;
    private ScrapServiceRobot service;
    private ScrapEnemyVitality vitality;
    private float frightenedUntil, lastHit = float.NegativeInfinity, nextEscape, nextNotice;
    private bool initialized;
    public void Initialize()
    {
        if (initialized) return; initialized = true;
        service = GetComponent<ScrapServiceRobot>(); vitality = GetComponent<ScrapEnemyVitality>();
        var story = ScrapWorkshopStory.Active;
        Essential = name.StartsWith("LUMA", System.StringComparison.OrdinalIgnoreCase) ||
            story && story.brida && (story.brida.transform.IsChildOf(transform) || transform.IsChildOf(story.brida.transform));
    }
    public void RestoreTrust(bool lost) { Initialize(); Distrust = lost; frightenedUntil = 0; }
    public void Attacked()
    {
        Initialize(); Distrust = true; lastHit = Time.time; frightenedUntil = Time.time + 12;
        if (service && service.group && service.group.members != null)
            foreach (var member in service.group.members)
            {
                var other = member ? member.GetComponent<ScrapCivilianRobot>() : null;
                if (!other) continue; other.Distrust = true; other.frightenedUntil = frightenedUntil;
            }
        ScrapSaveSystem.Active?.MarkDirty();
        if (Time.unscaledTime < nextNotice) return; nextNotice = Time.unscaledTime+3;
        var player = ScrapSaveSystem.Active;
        player?.GetComponent<ScrapRobotModules>()?.ShowWorldNotice(Essential ?
            "LUMA · Protección de misión activada. Su autorreparación evita perder el enlace de la historia." :
            "UNIDAD NO HOSTIL ATACADA · Su grupo pierde la confianza. Sus servicios dejan de estar disponibles.");
    }
    public float LimitDamage(float amount, float current) => Essential ? Mathf.Min(amount, Mathf.Max(0,current-1)) : amount;
    public bool Respond(ScrapFirstPersonPlayer player)
    {
        if (!Distrust || Essential || !player) return false;
        bool frightened = Time.time < frightenedUntil || (player.transform.position-transform.position).sqrMagnitude < 14*14;
        if (!frightened) return false;
        var agent = GetComponent<NavMeshAgent>();
        if (!agent || !agent.enabled || !agent.isOnNavMesh) return true;
        if(vitality&&vitality.IsStunned){agent.isStopped=true;return true;}
        var modules = player.GetComponent<ScrapRobotModules>();
        if (!player.enabled || Time.timeScale <= 0 || modules && modules.BlocksGameplayInput)
        { agent.isStopped = true; return true; }
        if (Time.time < nextEscape) return true; nextEscape = Time.time+.5f;
        Vector3 away = transform.position-player.transform.position; away.y=0;
        if (away.sqrMagnitude < .01f) away=transform.forward;
        var filter = new NavMeshQueryFilter {agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
        for (int i=0;i<5;i++)
        {
            Vector3 direction = Quaternion.Euler(0, i==0?0:(i%2==1?-1:1)*((i+1)/2)*35,0)*away.normalized;
            if (!NavMesh.SamplePosition(transform.position+direction*12,out var hit,3,filter)) continue;
            var path = new NavMeshPath();
            if (!agent.CalculatePath(hit.position,path) || path.status!=NavMeshPathStatus.PathComplete) continue;
            agent.speed=Mathf.Max(service.patrolSpeed*1.6f,1.8f);agent.isStopped=false;agent.SetPath(path);return true;
        }
        agent.isStopped=true;return true;
    }
    private void Update()
    {
        if (Essential && vitality && !vitality.IsDefeated && Time.time-lastHit > 15)
            vitality.Repair(8*Time.deltaTime);
    }
}
