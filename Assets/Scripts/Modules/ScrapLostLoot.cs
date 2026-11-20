using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class ScrapLostLoot : MonoBehaviour
{
    private static readonly List<ScrapLostLoot> active = new List<ScrapLostLoot>();
    public static IReadOnlyList<ScrapLostLoot> Active => active;
    [SerializeField] private Transform visual;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Light indicator;
    private readonly List<ScrapRobotProgression.Stack> contents = new List<ScrapRobotProgression.Stack>();
    private bool collected;
    private Vector3 rest;
    public int Quantity { get; private set; }
    public bool IsReward;
    public IReadOnlyList<ScrapRobotProgression.Stack> Contents => contents;

    private void Awake() { if (visual) rest = visual.localPosition; }
    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);
    public void Initialize(List<ScrapRobotProgression.Stack> loot)
    {
        contents.AddRange(loot);
        foreach (var entry in loot) Quantity += entry.count;
        if (label) label.text = IsReward?"PIEZAS RECUPERABLES":"BOTÍN PERDIDO";
    }

    public static ScrapLostLoot Nearby(Vector3 position)
    {
        ScrapLostLoot nearest = null;
        float best = 2.5f * 2.5f;
        foreach (var cache in active)
        {
            if (!cache || cache.collected || cache.Quantity <= 0) continue;
            float distance = (cache.transform.position - position).sqrMagnitude;
            if (distance >= best) continue;
            Vector3 start = position + Vector3.up * .7f;
            Vector3 delta = cache.transform.position + Vector3.up * .3f - start;
            bool blocked = false;
            foreach (var hit in Physics.RaycastAll(start, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.GetComponentInParent<ScrapFirstPersonPlayer>() && !hit.transform.IsChildOf(cache.transform)) { blocked = true; break; }
            if (!blocked) { best = distance; nearest = cache; }
        }
        return nearest;
    }

    public bool Recover(ScrapRobotProgression player)
    {
        if (!player || collected || Quantity <= 0 || Nearby(player.transform.position) != this) return false;
        var health = player.GetComponent<ScrapRobotIntegrity>();
        var modules = player.GetComponent<ScrapRobotModules>();
        if ((health && health.IsDead) || (modules && modules.BlocksGameplayInput)) return false;
        collected = true;
        player.RestoreLoot(contents);
        contents.Clear();
        if (modules) modules.ShowWorldNotice("BOTÍN RECUPERADO · " + Quantity + " objetos devueltos al inventario");
        Quantity = 0;
        gameObject.SetActive(false);
        ScrapSaveSystem.Active?.SaveNow();
        Destroy(gameObject);
        return true;
    }

    private void Update()
    {
        if (visual) visual.localPosition = rest + Vector3.up * (Mathf.Sin(Time.time * 1.8f) * .025f);
        if (indicator) indicator.intensity = .35f + Mathf.Sin(Time.time * 1.8f) * .1f;
        if (label && Camera.main)
        {
            label.transform.rotation = Quaternion.LookRotation(label.transform.position - Camera.main.transform.position);
            label.gameObject.SetActive(Vector3.Distance(Camera.main.transform.position, transform.position) < 9f);
        }
    }
}
