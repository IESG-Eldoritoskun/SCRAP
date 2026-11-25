using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// Attached only to the standalone development scene. Uses the real gameplay systems.
public sealed class ScrapDevelopmentArena : MonoBehaviour
{
    public ScrapFirstPersonPlayer player;
    public ScrapEnemyVitality[] enemies;
    public Vector3[] enemyPositions;
    public Quaternion[] enemyRotations;
    public TextMeshProUGUI objective, location;
    private Vector3 spawn;
    private Quaternion facing;
    private bool maxLevel;
    private bool showHelp = true;

    private IEnumerator Start()
    {
        spawn = player.transform.position; facing = player.transform.rotation;
        // Let the normal player/module Awake and Start methods finish first.
        yield return null;
        SupplyInventory();
        var robot = player.GetComponent<ScrapRobotProgression>();
        foreach (var equipped in new System.Collections.Generic.List<ScrapAbility>(robot.Equipped)) robot.ToggleAbility(equipped);
        robot.ToggleAbility(ScrapAbility.Flashlight); robot.ToggleAbility(ScrapAbility.EnergyGun);
        player.GetComponent<ScrapRobotModules>().RestoreTutorial(true, true);
        Refill();
    }

    private void Update()
    {
        var keys = Keyboard.current;
        if (!Application.isFocused || keys == null || !player) return;
        if (keys.f6Key.wasPressedThisFrame) Refill();
        if (keys.f7Key.wasPressedThisFrame) ResetEnemies();
        if (keys.f8Key.wasPressedThisFrame) ToggleLevels();
        if (keys.f9Key.wasPressedThisFrame) ReturnToSpawn();
        if (keys.f10Key.wasPressedThisFrame) showHelp = !showHelp;
    }

    private void SupplyInventory()
    {
        var robot = player.GetComponent<ScrapRobotProgression>();
        foreach (var item in robot.Catalog)
        {
            if (!item) continue;
            int target = item.kind == ScrapItemKind.Ability ? 1 : 30;
            int missing = target - robot.Count(item);
            if (missing > 0) robot.Add(item, missing);
        }
    }

    public void Refill()
    {
        var health = player.GetComponent<ScrapRobotIntegrity>();
        if (health.IsDead) health.RespawnAtWorkshop();
        health.RestoreIntegrity(health.Maximum);
        player.GetComponent<ScrapBattery>().RestoreFull();
        SupplyInventory();
        player.GetComponent<ScrapRobotModules>().ShowWorldNotice("LAB · Integridad, batería y piezas restauradas");
    }

    public void ResetEnemies()
    {
        for (int i = 0; i < enemies.Length; i++)
        {
            var enemy = enemies[i]; if (!enemy) continue;
            enemy.Restore(enemy.maximum, true);
            enemy.transform.SetPositionAndRotation(enemyPositions[i], enemyRotations[i]);
            var agent = enemy.GetComponent<NavMeshAgent>();
            if (agent && agent.enabled) { agent.Warp(enemyPositions[i]); if (agent.isOnNavMesh) { agent.ResetPath(); agent.isStopped = false; } }
        }
        foreach (var crate in FindObjectsByType<ScrapPushCrate>()) crate.ResetCrate();
        foreach (var loot in FindObjectsByType<ScrapLostLoot>()) Destroy(loot.gameObject);
        player.GetComponent<ScrapRobotModules>().ShowWorldNotice("LAB · Enemigos y cajas restablecidos");
    }

    public void ToggleLevels()
    {
        maxLevel = !maxLevel;
        var robot = player.GetComponent<ScrapRobotProgression>();
        var state = robot.ExportProgress();
        for (int i = 0; i < state.levels.Length; i++) state.levels[i] = maxLevel ? 5 : 1;
        robot.ImportProgress(state);
        player.GetComponent<ScrapRobotModules>().ShowWorldNotice("LAB · Habilidades en nivel " + (maxLevel ? 5 : 1));
    }

    public void ReturnToSpawn()
    {
        if (player.GetComponent<ScrapRobotIntegrity>().IsDead) Refill();
        player.ResetAfterReboot(spawn, facing);
    }

    private void LateUpdate()
    {
        if (objective) objective.text = "<b>LABORATORIO DE DESARROLLO</b>\n<size=22>Armas y habilidades en I / Tab.\nDos módulos equipados a la vez.</size>";
        if (location) location.text = "DEV / CAMPO DE PRUEBAS";
    }

    private void OnGUI()
    {
        if (!showHelp) return;
        var style = new GUIStyle(GUI.skin.box) { fontSize = Mathf.Max(12, Screen.height / 65), alignment = TextAnchor.MiddleCenter, wordWrap = true };
        GUI.Box(new Rect(Screen.width * .23f, 10, Screen.width * .54f, 62),
            "SOLO DESARROLLO · SIN GUARDADO\nF6 Recursos / reparar   |   F7 Reiniciar enemigos   |   F8 Nivel 1 / 5\nF9 Volver al inicio   |   F10 Ocultar ayuda   |   I / Tab Equipamiento", style);
    }
}
