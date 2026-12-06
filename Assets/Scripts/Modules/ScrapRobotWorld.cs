using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Registers the fleet and advances respawn only during active gameplay.</summary>
[DisallowMultipleComponent, DefaultExecutionOrder(510)]
public sealed class ScrapRobotWorld : MonoBehaviour
{
    public const float RespawnSeconds = 600;
    public static ScrapRobotWorld Active { get; private set; }
    private readonly List<ScrapRobotLifecycle> units = new List<ScrapRobotLifecycle>();
    private readonly HashSet<ScrapRobotLifecycle> registered = new HashSet<ScrapRobotLifecycle>();
    private ScrapFirstPersonPlayer player;
    private ScrapRobotIntegrity health;
    private ScrapBattery battery;
    private ScrapRobotModules modules;
    private float elapsed, lastCombat = float.NegativeInfinity;
    public IReadOnlyList<ScrapRobotLifecycle> Units => units;
    internal Camera PlayerView { get; private set; }
    private void Awake()
    {
        Active = this; player = GetComponent<ScrapFirstPersonPlayer>();
        PlayerView = GetComponentInChildren<Camera>();
        health = GetComponent<ScrapRobotIntegrity>(); battery = GetComponent<ScrapBattery>(); modules = GetComponent<ScrapRobotModules>();
        health.Damaged += PlayerDamaged; battery.Damaged += PlayerDamaged;
        SceneManager.sceneLoaded += SceneLoaded; RegisterAll();
    }
    private void SceneLoaded(Scene scene, LoadSceneMode mode) => RegisterAll();
    public void RegisterAll()
    {
        foreach (var service in FindObjectsByType<ScrapServiceRobot>(FindObjectsInactive.Include)) RegisterService(service);
        foreach (var vitality in FindObjectsByType<ScrapEnemyVitality>(FindObjectsInactive.Include)) Register(vitality);
    }
    public void RegisterService(ScrapServiceRobot service)
    {
        if (!service) return;
        var civilian = service.GetComponent<ScrapCivilianRobot>();
        if (!civilian) civilian = service.gameObject.AddComponent<ScrapCivilianRobot>();
        var vitality = service.GetComponent<ScrapEnemyVitality>();
        if (!vitality)
        {
            vitality = service.gameObject.AddComponent<ScrapEnemyVitality>();
            vitality.maximum = 60; vitality.Restore(60, service.gameObject.activeSelf);
        }
        civilian.Initialize(); Register(vitality);
    }
    public void Register(ScrapEnemyVitality vitality)
    {
        // Temporary reinforcements are owned by their missions and use mission-specific save state.
        if (!vitality || !vitality.GrantsLoot || !vitality.gameObject.scene.IsValid()) return;
        var id = vitality.GetComponent<ScrapPersistentId>();
        if (!id) id = vitality.gameObject.AddComponent<ScrapPersistentId>();
        if (string.IsNullOrEmpty(id.id))
        {
            var p = vitality.transform.position;
            string key = vitality.gameObject.scene.path + "|" + Hierarchy(vitality.transform) + "|" +
                p.x.ToString("R", CultureInfo.InvariantCulture) + "," + p.y.ToString("R", CultureInfo.InvariantCulture) + "," + p.z.ToString("R", CultureInfo.InvariantCulture);
            id.id = "robot." + Hash128.Compute(key);
        }
        var life = vitality.GetComponent<ScrapRobotLifecycle>();
        if (!life) life = vitality.gameObject.AddComponent<ScrapRobotLifecycle>();
        life.Initialize(); if (registered.Add(life)) units.Add(life);
    }
    private static string Hierarchy(Transform t) => t.parent ? Hierarchy(t.parent) + "/" + t.name + "[" + t.GetSiblingIndex() + "]" : t.name;
    private void PlayerDamaged(float amount, Vector3 source) => NoteCombat();
    public void NoteCombat() => lastCombat = Time.time;
    private void Update()
    {
        if (!ScrapSaveSystem.Active || !ScrapSaveSystem.Active.IsReady || !player || !player.enabled ||
            health.IsDead || Time.timeScale <= 0 || modules.BlocksGameplayInput || modules.MapOpen) return;
        elapsed += Time.deltaTime; if (elapsed < .5f) return;
        float step = elapsed; elapsed = 0;
        bool clear = Time.time-lastCombat >= 10;
        if (clear) foreach (var life in units)
        {
            if (!life || !life.gameObject.activeInHierarchy || (life.transform.position-player.transform.position).sqrMagnitude > 35*35) continue;
            var heavy = life.GetComponent<ScrapHeavyRobotEnemy>(); var drone = life.GetComponent<ScrapDroneEnemy>();
            var sentinel = life.GetComponent<ScrapSentinelRobot>();
            if (heavy && heavy.IsAttacking || drone && (drone.State.Contains("PERSECU") || drone.State.Contains("ATAQUE") || drone.IsPreparing) || sentinel && sentinel.Tracking)
            { clear = false; break; }
        }
        bool changed = false;
        foreach (var life in units) if (life && life.Tick(step, player.transform.position, clear)) changed = true;
        if (changed) ScrapSaveSystem.Active.SaveNow();
    }
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        if (health) health.Damaged -= PlayerDamaged; if (battery) battery.Damaged -= PlayerDamaged;
        if (Active == this) Active = null;
    }
}
