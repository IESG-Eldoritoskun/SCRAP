using System.Linq;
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
    public bool BlocksExit => Engaged && !Cleared;
    private ScrapFirstPersonPlayer player;
    private ScrapRobotIntegrity integrity;
    private NavMeshAgent agent;
    private bool completed, phaseTwo, warnedUnarmed;
    private float originalWindup, originalRecovery;
    private int originalBurst;

    private void Awake()
    {
        if (!brain || !boss || !gate) { enabled = false; return; }
        agent = brain.GetComponent<NavMeshAgent>();
        originalWindup = brain.windup; originalRecovery = brain.recovery; originalBurst = brain.burstShots;
        brain.enabled = false;
        gate.combatEncounter = this;
    }
    public Vector3 Constrain(Vector3 point)
    {
        point.x = Mathf.Clamp(point.x, arenaBounds.min.x + 1, arenaBounds.max.x - 1);
        point.z = Mathf.Clamp(point.z, arenaBounds.min.z + 1, arenaBounds.max.z - 1);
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
        // The trigger is inset from the physical walls. Do not unlock when the player merely approaches a doorway.
        var outer = arenaBounds; outer.Expand(new Vector3(12, 10, 12));
        if (Engaged && (integrity.IsDead || !outer.Contains(player.transform.position)))
        {
            brain.SuspendCombat(); brain.enabled = false; Engaged = false;
        }
        var modules = player.GetComponent<ScrapRobotModules>();
        bool armed = player.GetComponent<ScrapRobotProgression>().Equipped.Any(a => (int)a >= 5 && (int)a <= 8);
        if (!Engaged && inside && !integrity.IsDead && player.enabled && armed && !(modules && modules.BlocksGameplayInput))
        {
            Engaged = true; brain.enabled = true; brain.Alert(player.transform.position);
            modules?.ShowWorldNotice(title.ToUpperInvariant() + " · Neutraliza al custodio para liberar los portones");
        }
        else if (!Engaged && inside && !armed && !warnedUnarmed)
        {
            warnedUnarmed = true;
            modules?.ShowWorldNotice("EQUIPA UN ARMA ANTES DEL COMBATE · Los portones permanecen abiertos");
        }
        if (!inside) warnedUnarmed = false;
        if (Engaged)
        {
            if (!phaseTwo && boss.Current <= boss.maximum * .5f)
            {
                phaseTwo = true;
                brain.windup = Mathf.Max(.8f, originalWindup * .8f);
                brain.recovery = originalRecovery * 1.1f;
                brain.burstShots = originalBurst + (brain.role == ScrapHeavyRobotEnemy.Role.Gunner ? 2 : 0);
                modules?.ShowWorldNotice(title.ToUpperInvariant() + " · Modo de emergencia: busca cobertura y aprovecha la recuperación");
                ScrapCombatFeedback.Sound("impact", boss.transform.position, false, .18f);
            }
        }
        UpdateLabel(Engaged || inside || Vector3.Distance(player.transform.position, boss.transform.position) < 22);
    }
    private void UpdateLabel(bool visible)
    {
        if (!nameplate) return;
        nameplate.transform.parent.gameObject.SetActive(visible && boss.gameObject.activeInHierarchy);
        if (!visible) return;
        var root = nameplate.transform.parent;
        root.position = boss.transform.position + Vector3.up * labelHeight;
        var camera = player.GetComponentInChildren<Camera>();
        if (camera) root.rotation = Quaternion.LookRotation(root.position - camera.transform.position);
        float fraction = Mathf.Clamp01(boss.Current / Mathf.Max(1, boss.maximum));
        nameplate.text = title + "\n" + Mathf.CeilToInt(boss.Current) + " / " + boss.maximum.ToString("0") + (phaseTwo ? " · EMERGENCIA" : Engaged ? " · COMBATE" : " · EN ESPERA");
        if (healthFill)
        {
            healthFill.localScale = new Vector3(2.4f * fraction, .07f, .035f);
            healthFill.localPosition = new Vector3(-1.2f + 1.2f * fraction, -.4f, 0);
        }
    }
    private void OnDisable()
    {
        if (brain) { brain.SuspendCombat(); brain.enabled = false; }
    }
}
