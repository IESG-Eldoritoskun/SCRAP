using UnityEngine;
using UnityEngine.AI;

/// <summary>Per-unit persistent death state. The world controller ticks even inactive units.</summary>
[DisallowMultipleComponent]
public sealed class ScrapRobotLifecycle : MonoBehaviour
{
    private ScrapEnemyVitality vitality;
    private Vector3 home;
    private Quaternion rotation;
    private bool initialized;
    public bool Pending { get; private set; }
    public float Remaining { get; private set; }
    public Vector3 Home => home;
    public bool CanRespawn
    {
        get
        {
            if (GetComponent<ScrapServiceRobot>() || GetComponentInParent<ScrapZoneBossEncounter>(true)) return false;
            var id = GetComponent<ScrapPersistentId>();
            var story = ScrapWorkshopStory.Active;
            return !story || !id || id.id != story.missionEnemyId;
        }
    }
    internal void Initialize()
    {
        if (initialized) return;
        initialized = true; vitality = GetComponent<ScrapEnemyVitality>();
        home = transform.position; rotation = transform.rotation;
    }
    public void Defeated()
    {
        Initialize(); Pending = CanRespawn;
        Remaining = Pending ? ScrapRobotWorld.RespawnSeconds : 0;
    }
    internal void Write(ScrapSaveData.Entity entry)
    {
        entry.robotStateKnown = true; entry.respawnPending = Pending; entry.respawnRemaining = Remaining;
        var civilian = GetComponent<ScrapCivilianRobot>();
        entry.civilianDistrust = civilian && civilian.Distrust;
    }
    internal void Read(ScrapSaveData.Entity entry)
    {
        Initialize();
        var civilian = GetComponent<ScrapCivilianRobot>();
        if (civilian) civilian.RestoreTrust(entry.civilianDistrust);
        // Old service units had no health component, so their saved hp was always zero.
        float hp = civilian && !entry.robotStateKnown ? vitality.maximum : entry.hp;
        if (civilian && civilian.Essential && hp <= 0) hp = 1;
        vitality.Restore(hp, civilian && civilian.Essential || entry.active);
        Pending = CanRespawn && vitality.IsDefeated && (!entry.robotStateKnown || entry.respawnPending);
        Remaining = Pending ? entry.robotStateKnown ? Mathf.Clamp(entry.respawnRemaining, 0, ScrapRobotWorld.RespawnSeconds) : ScrapRobotWorld.RespawnSeconds : 0;
    }
    internal bool Tick(float seconds, Vector3 playerPosition, bool combatClear)
    {
        if (!Pending || !vitality || !vitality.IsDefeated) return false;
        Remaining = Mathf.Max(0, Remaining - seconds);
        if (Remaining > 0 || !combatClear || (home-playerPosition).sqrMagnitude < 80*80 ||
            (transform.position-playerPosition).sqrMagnitude < 80*80) return false;
        if (!CanRespawn) { Pending = false; return false; }
        var agent = GetComponent<NavMeshAgent>();
        if (!agent) return false;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (!NavMesh.SamplePosition(home, out var hit, 3, filter)) return false;
        var view = ScrapRobotWorld.Active ? ScrapRobotWorld.Active.PlayerView : null;
        if (view && view.isActiveAndEnabled)
        {
            Vector3 center = hit.position+Vector3.up*Mathf.Max(.5f,agent.height*.5f);
            Vector3 screen = view.WorldToViewportPoint(center);
            if (screen.z>0 && screen.z<view.farClipPlane && screen.x>=0 && screen.x<=1 && screen.y>=0 && screen.y<=1 &&
                !Physics.Linecast(view.transform.position,center,~0,QueryTriggerInteraction.Ignore)) return false;
        }
        float radius = Mathf.Max(.1f, agent.radius);
        Vector3 bottom = hit.position + Vector3.up * (radius + .08f);
        Vector3 top = hit.position + Vector3.up * Mathf.Max(radius + .08f, agent.height-radius);
        if (Physics.CheckCapsule(bottom, top, radius*.9f, ~0, QueryTriggerInteraction.Ignore)) return false;
        GetComponent<ScrapHeavyRobotEnemy>()?.SuspendCombat();
        GetComponent<ScrapDroneEnemy>()?.ResetForRespawn();
        GetComponent<ScrapMeleeStrike>()?.CancelStrike();
        transform.SetPositionAndRotation(hit.position, rotation);
        vitality.Restore(vitality.maximum, true);
        if (agent.enabled && gameObject.activeInHierarchy && !agent.Warp(hit.position))
        { vitality.Restore(0, false); return false; }
        Pending = false; Remaining = 0; return true;
    }
}
