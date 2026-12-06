using TMPro;
using UnityEngine;
using UnityEngine.AI;

/// <summary>A persistent, one-time arena encounter. The enemy ID carries defeat through saves.</summary>
[DefaultExecutionOrder(-70)]
public sealed class ScrapZoneBossEncounter : MonoBehaviour
{
    public string title;
    public ScrapAssemblyLockdown gate;
    public ScrapEnemyVitality boss;
    public ScrapHeavyRobotEnemy brain;
    public Bounds arenaBounds;
    public TextMeshPro nameplate;
    public Transform healthFill;
    public float labelHeight = 3.6f;
    public bool Engaged { get; private set; }
    public bool Cleared => boss && boss.IsDefeated;
    public bool BlocksExit => gate && gate.IsSealed && !Cleared;
    private ScrapFirstPersonPlayer player;
    private ScrapRobotIntegrity integrity;
    private NavMeshAgent agent;
    private bool completed, phaseTwo;
    private float openingWindup, openingRecovery;
    private int openingBurst;

    private void Awake()
    {
        if (!brain || !boss || !gate) { enabled = false; return; }
        agent = brain.GetComponent<NavMeshAgent>();
        ConfigureOpeningPressure();
        brain.enabled = false;
        if (nameplate) nameplate.transform.parent.gameObject.SetActive(false);
        gate.combatEncounter = this;
        boss.Encounter = this;
    }
    private void ConfigureOpeningPressure()
    {
        bool guardian = brain.role == ScrapHeavyRobotEnemy.Role.Guardian;
        openingWindup = guardian ? 1.25f : brain.lightVariant ? 1.15f : 1.35f;
        openingRecovery = guardian ? 1.65f : brain.lightVariant ? 1.25f : 1.55f;
        openingBurst = guardian ? brain.burstShots : brain.lightVariant ? 6 : 8;
        brain.windup = openingWindup;
        brain.recovery = openingRecovery;
        brain.burstShots = openingBurst;
        brain.chaseSpeed = guardian ? 3.25f : brain.lightVariant ? 3.45f : 2.4f;
        if (guardian) brain.attackRange = Mathf.Max(3.65f, brain.attackRange);
        else
        {
            brain.SplitBurst = true;
            brain.shotInterval = brain.lightVariant ? .14f : .12f;
            brain.recoveryStrafeSpeed = brain.lightVariant ? 3.1f : 2f;
        }
    }

    private void EnterEmergencyPhase()
    {
        phaseTwo = true;
        bool guardian = brain.role == ScrapHeavyRobotEnemy.Role.Guardian;
        brain.windup = Mathf.Max(.9f, openingWindup - .2f);
        brain.recovery = guardian ? 1.25f : Mathf.Max(.95f, openingRecovery - .3f);
        brain.burstShots = openingBurst + (guardian ? 0 : 2);
        brain.chaseSpeed += .4f;
        brain.DoublePulse = guardian;
    }

    public Vector3 Constrain(Vector3 point)
    {
        // The entry volume is inset from the walls; navigation is baked two metres beyond it.
        // Using the entry volume as a pursuit boundary leaves an untouchable strip along the room.
        var pursuit = arenaBounds;
        pursuit.Expand(new Vector3(4, 0, 4));
        float margin = agent ? Mathf.Max(.6f, agent.radius) : .6f;
        point.x = Mathf.Clamp(point.x, pursuit.min.x + margin, pursuit.max.x - margin);
        point.z = Mathf.Clamp(point.z, pursuit.min.z + margin, pursuit.max.z - margin);
        return point;
    }
    private void Update()
    {
        if (!ScrapSaveSystem.Active || !ScrapSaveSystem.Active.IsReady) return;
        if (!player)
        {
            player = FindAnyObjectByType<ScrapFirstPersonPlayer>();
            if (player) integrity = player.GetComponent<ScrapRobotIntegrity>();
        }
        if (!player || !integrity) return;
        if (Cleared)
        {
            Engaged = false;
            if (!completed)
            {
                completed = true; gate.ResolvePuzzle();
                // No reward replay on load: loot is owned by ScrapEnemyVitality, not this controller.
            }
            return;
        }
        bool inside = arenaBounds.Contains(player.transform.position);
        var outer = arenaBounds;
        outer.Expand(new Vector3(14f, 16f, 14f));
        if (Engaged && (integrity.IsDead || !gate.IsSealed && !outer.Contains(player.transform.position))) StopCombat();
        var modules = player.GetComponent<ScrapRobotModules>();
        if (!Engaged && (gate.IsSealed || inside) && !integrity.IsDead && player.enabled && !(modules && modules.BlocksGameplayInput))
        {
            Engaged = true;
            brain.enabled = true;
            brain.Alert(player.transform.position);
            if (gate.IsSealed)
                modules?.ShowWorldNotice("PORTONES CERRADOS · Derrota al custodio o resuelve el puzzle de la zona.");
        }
        if (Engaged)
        {
            if (!phaseTwo && boss.Current <= boss.maximum * .5f)
            {
                EnterEmergencyPhase();
                modules?.ShowWorldNotice(title.ToUpperInvariant() + " · Modo de emergencia: busca cobertura y aprovecha la recuperación");
                ScrapCombatFeedback.Sound("impact", boss.transform.position, false, .18f);
            }
        }
        // The shared robot readout owns proximity visibility, including during arena combat.
    }
    internal void StopCombat()
    {
        Engaged = false;
        if (brain) { brain.SuspendCombat(); brain.enabled = false; }
    }

    private void OnDisable() => StopCombat();
}
