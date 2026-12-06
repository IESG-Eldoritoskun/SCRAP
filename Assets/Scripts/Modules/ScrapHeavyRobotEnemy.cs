using UnityEngine;
using UnityEngine.AI;

/// <summary>Territorial enemies with visible, avoidable attacks.</summary>
[RequireComponent(typeof(NavMeshAgent))]
public sealed class ScrapHeavyRobotEnemy : MonoBehaviour
{
    public enum Role { Guardian, Gunner }
    public Role role;
    public bool lightVariant;
    public ScrapRobotGroup group;
    public Material shotMaterial;
    public Vector3[] patrolPoints;
    public Animator animator;
    public Transform muzzle;
    public LineRenderer warning;
    public Light statusLight;
    public float territoryRadius = 18f;
    public float detectionDistance = 14f;
    public float patrolSpeed = .65f;
    public float chaseSpeed = 1.65f;
    public float attackRange = 3.2f;
    public float damage = 18f;
    public float windup = 1.3f;
    public float recovery = 2.6f;
    public int burstShots = 3;
    public float shotInterval = .18f;
    public float recoveryStrafeSpeed;

    private NavMeshAgent agent;
    private ScrapZoneBossEncounter arena;
    private ScrapCombatAbilities playerCombat;
    private NavMeshPath path;
    private ScrapFirstPersonPlayer player;
    private ScrapRobotModules modules;
    private ScrapRobotIntegrity integrity;
    private CharacterController playerCollider;
    private Vector3 home, lastKnown, aim;
    private float lastSeen = -100f, nextThink, attackAt, recoverUntil, beamUntil, nextShot;
    private int waypoint, shots;
    private bool charging, followUpPulse, followUpSalvo;
    private float chargeDuration, nextAimUpdate;
    internal bool SplitBurst { get; set; }
    internal float ImpactRadius => followUpPulse ? attackRange + .9f : attackRange;
    internal bool DoublePulse { get; set; }
    public string State { get; private set; } = "PATRULLA";
    public int Hits { get; private set; }
    public bool IsAttacking => charging || shots > 0 || Time.time < recoverUntil;
    public float ChargeProgress => charging ? Mathf.Clamp01(1f-(attackAt-Time.time)/Mathf.Max(.01f,chargeDuration)) : shots > 0 || Time.time < beamUntil ? 1f : 0f;
    public Vector3 AimPoint => aim;
    internal int WarningSequence { get; private set; }
    public bool IsPreparing => charging;
    public void Alert(Vector3 position){lastKnown=position;lastSeen=Time.time;if(group)group.ReportContact(position);}
    public void SuspendCombat()
    {
        CancelAttack(); recoverUntil = 0; lastSeen = -100; State = "PATRULLA";
        if (agent && agent.enabled && agent.isOnNavMesh) { agent.isStopped = true; agent.ResetPath(); }
    }

    private void Start()
    {
        path = new NavMeshPath();
        agent = GetComponent<NavMeshAgent>();
        home = transform.position;
        arena = GetComponentInParent<ScrapZoneBossEncounter>();
        if (!arena)
        {
            chaseSpeed *= 1.28f;
            detectionDistance += 3f;
            recovery = Mathf.Max(1.2f, recovery * .72f);
            SplitBurst = role == Role.Gunner && burstShots >= 3;
        }
        if (patrolPoints == null || patrolPoints.Length == 0) patrolPoints = new[] { home };
        RecoverNavigation();
        if (warning) warning.enabled = false;
    }

    private bool RecoverNavigation()
    {
        if (agent.isOnNavMesh) return true;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (NavMesh.SamplePosition(transform.position, out var hit, 3f, filter)) agent.Warp(hit.position);
        return agent.isOnNavMesh;
    }

    private Vector3 PlayerCenter => playerCollider ? playerCollider.bounds.center : player.transform.position + Vector3.up;
    private Vector3 Muzzle => muzzle ? muzzle.position : transform.position + Vector3.up * 2f;

    private bool ClearLine(Vector3 end)
    {
        if(ScrapFoliageStealth.HiddenFrom(Muzzle,player))return false;
        Vector3 delta = end - Muzzle;
        foreach (var hit in Physics.RaycastAll(Muzzle, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(player.transform) && !hit.collider.GetComponent<ScrapBarrierPanel>()) return false;
        return true;
    }

    private bool Go(Vector3 destination, float speed)
    {
        if (arena) destination = arena.Constrain(destination);
        if (lightVariant && agent.agentTypeID != 0) destination.y = transform.position.y;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (!NavMesh.SamplePosition(destination, out var hit, 2f, filter)) return false;
        if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
        agent.speed = speed;
        agent.isStopped = false;
        agent.SetPath(path);
        return true;
    }

    private void Hurt(float amount)
    {
        if(ScrapDeployableBarrier.AbsorbBetween(Muzzle,PlayerCenter,amount))return;
        if(lightVariant)
        {
            var battery=player.GetComponent<ScrapBattery>();if(!battery)return;
            battery.TakeDamage(amount,transform.position);if(battery.LastDamageAmount<=0)return;
        }
        else if (!integrity || !integrity.TakeDamage(amount,transform.position)) return;
        Hits++;
        if (modules) modules.ShowWorldNotice((role == Role.Guardian ? "GUARDIÁN" : "ARTILLERO") + " · −" + amount.ToString("0") + (lightVariant?" de batería":" de integridad"));
    }

    private void DrawWarning()
    {
        if (!warning) return;
        if (GetComponent<ScrapRobotCombatReadout>()) { warning.enabled = false; return; }
        warning.enabled = charging || Time.time < beamUntil;
        if (!warning.enabled) return;
        if (role == Role.Gunner)
        {
            warning.positionCount = 2;
            warning.SetPosition(0, Muzzle);
            warning.SetPosition(1, aim);
            warning.startWidth = warning.endWidth = charging ? .025f : .09f;
        }
        else
        {
            warning.positionCount = 49;
            for (int i = 0; i < 49; i++)
            {
                float angle = i * Mathf.PI * 2f / 48f;
                var point = transform.position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * ImpactRadius;
                if (Physics.Raycast(point + Vector3.up * 2f, Vector3.down, out var ground, 5f, ~0, QueryTriggerInteraction.Ignore)) point.y = ground.point.y;
                warning.SetPosition(i, point + Vector3.up * .07f);
            }
        }
    }

    private void CancelAttack()
    {
        charging = false;
        followUpPulse = false;
        followUpSalvo = false;
        shots = 0;
        beamUntil = 0;
        if (warning) warning.enabled = false;
    }

    private void BeginWarning(float duration, string state)
    {
        aim = PlayerCenter;
        chargeDuration = duration;
        WarningSequence++;
        attackAt = Time.time + duration;
        nextAimUpdate = Time.time;
        charging = true;
        State = state;
    }

    private void Update()
    {
        if (!agent || !agent.enabled) return;
        var vitality=GetComponent<ScrapEnemyVitality>();if(vitality&&vitality.IsStunned){if(agent.isOnNavMesh)agent.isStopped=true;CancelAttack();State="ATURDIDO";return;}
        if (!agent.isOnNavMesh)
        {
            if (Time.time < nextThink) return;
            nextThink = Time.time + 1f;
            if (!RecoverNavigation()) { State = "SIN RUTA"; return; }
        }
        if (!player)
        {
            player = FindAnyObjectByType<ScrapFirstPersonPlayer>();
            if (!player) return;
            modules = player.GetComponent<ScrapRobotModules>();
            integrity = player.GetComponent<ScrapRobotIntegrity>();
            playerCombat = player.GetComponent<ScrapCombatAbilities>();
            playerCollider = player.GetComponent<CharacterController>();
        }
        if (!player.enabled || (modules && modules.BlocksGameplayInput))
        {
            agent.isStopped = true;
            if (charging || shots > 0) { CancelAttack(); recoverUntil = Time.time + recovery; }
            if (animator) animator.SetFloat("Speed", 0);
            return;
        }
        if (animator) animator.SetFloat("Speed", agent.velocity.magnitude);
        if (statusLight) statusLight.color = charging ? Color.red : new Color(1f, .35f, .06f);
        bool inTerritory = group ? group.InTerritory(player.transform.position) : Vector3.Distance(home, player.transform.position) < territoryRadius;
        if (!inTerritory && (charging || shots > 0)) { CancelAttack(); recoverUntil = Time.time + recovery; }
        bool canTrack = !playerCombat || !playerCombat.IsCloaked;
        if (charging && role == Role.Gunner && canTrack && attackAt - Time.time > .45f && Time.time >= nextAimUpdate)
        {
            nextAimUpdate = Time.time + .12f;
            if (ClearLine(PlayerCenter)) aim = PlayerCenter;
        }
        if (charging && Time.time >= attackAt)
        {
            charging = false;
            State = role == Role.Guardian ? "RECUPERANDO" : "DISPARANDO";
            if (animator) animator.SetTrigger("Fire");
            if (role == Role.Guardian)
            {
                ScrapCombatFeedback.Sound("impact",Muzzle,false,.24f);
                beamUntil = Time.time + .2f;
                var delta = player.transform.position - transform.position;
                float vertical = Mathf.Abs(delta.y); delta.y = 0;
                recoverUntil = Time.time + recovery;
                if (delta.magnitude <= ImpactRadius && vertical < 2f && ClearLine(PlayerCenter)) Hurt(damage);
                if (DoublePulse && !followUpPulse && integrity && !integrity.IsDead)
                {
                    followUpPulse = true;
                    BeginWarning(Mathf.Max(.9f, windup), "SEGUNDO IMPACTO");
                    modules?.ShowWorldNotice("SEGUNDO IMPACTO · Mantente fuera del círculo.");
                }
                else followUpPulse = false;
            }
            else
            {
                shots = !SplitBurst ? Mathf.Max(1, burstShots) : followUpSalvo ? Mathf.Max(1, burstShots / 2) : (burstShots + 1) / 2;
                nextShot = Time.time;
            }
        }
        if (shots > 0 && Time.time >= nextShot)
        {
            shots--; nextShot = Time.time + Mathf.Max(.08f, shotInterval); beamUntil = Time.time + .09f;
            Vector3 delta = aim - Muzzle;
            ScrapCombatFeedback.Sound("rifle",Muzzle,false,lightVariant?.12f:.19f);
            if(shotMaterial)ScrapCombatFeedback.Flash(shotMaterial,Muzzle,delta.normalized,new Color(1f,.65f,.25f),!lightVariant);
            var hits = Physics.RaycastAll(Muzzle, delta.normalized, delta.magnitude + .3f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.transform.IsChildOf(transform)) continue;
                var panel=hit.collider.GetComponent<ScrapBarrierPanel>();if(panel){panel.Absorb(damage,hit.point);break;}
                if (hit.transform.IsChildOf(player.transform)) Hurt(damage);
                break;
            }
            if (shots == 0)
            {
                if (SplitBurst && !followUpSalvo && inTerritory && canTrack && integrity && !integrity.IsDead && ClearLine(PlayerCenter))
                {
                    followUpSalvo = true;
                    BeginWarning(Mathf.Max(.8f, windup * .75f), "SEGUNDA RÁFAGA");
                    modules?.ShowWorldNotice("SEGUNDA RÁFAGA · Cambia de cobertura");
                }
                else
                {
                    followUpSalvo = false;
                    recoverUntil = Time.time + recovery;
                    State = "RECUPERANDO";
                }
            }
        }
        DrawWarning();
        if (charging || shots > 0 || Time.time < recoverUntil)
        {
            if (!charging && shots == 0 && recoveryStrafeSpeed > 0 && patrolPoints.Length > 1)
            {
                if (!agent.pathPending && (!agent.hasPath || agent.remainingDistance < .4f)) waypoint = (waypoint + 1) % patrolPoints.Length;
                if (Time.time >= nextThink) { nextThink = Time.time + .25f; Go(patrolPoints[waypoint], recoveryStrafeSpeed); }
                return;
            }
            agent.isStopped = true;
            return;
        }
        if (Time.time < nextThink) return;
        nextThink = Time.time + .25f;
        float distance = Vector3.Distance(transform.position, player.transform.position);
        float detect = detectionDistance * (player.IsCrouched ? .6f : 1f);
        bool visible = canTrack && inTerritory && distance < detectionDistance + 5f && ClearLine(PlayerCenter);
        if(group&&group.GetContact(out var shared)){lastKnown=shared;lastSeen=group.ContactTime;}
        if (visible && (distance < detect || State == "PERSECUCIÓN" || Time.time - lastSeen < ScrapRobotGroup.ContactMemorySeconds))
        { lastSeen = Time.time; lastKnown = player.transform.position;if(group)group.ReportContact(lastKnown); }
        if (inTerritory && Time.time - lastSeen < ScrapRobotGroup.ContactMemorySeconds)
        {
            if (visible && distance <= attackRange)
            {
                agent.isStopped = true;
                if(group&&!group.TryAttack())return;
                Vector3 direction = player.transform.position - transform.position; direction.y = 0;
                if (direction.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(direction);
                BeginWarning(Mathf.Max(.9f, windup), "CARGANDO");
                if (modules) modules.ShowWorldNotice(role == Role.Guardian ? "GUARDIÁN · Sal del círculo de impacto" : "ARTILLERO · Apártate de la línea de tiro");
            }
            else { State = "PERSECUCIÓN"; Go(group?group.PursuitDestination(agent,lastKnown):lastKnown, chaseSpeed); }
        }
        else
        {
            State = "PATRULLA";
            if (!agent.pathPending && (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + .25f)) waypoint = (waypoint + 1) % patrolPoints.Length;
            Go(group?group.PatrolDestination(agent):patrolPoints[waypoint], patrolSpeed);
        }
    }

    private void OnDisable() { CancelAttack(); }
}
