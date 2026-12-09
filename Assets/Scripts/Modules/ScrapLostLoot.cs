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
    public string SourceId;
    public static event System.Action<ScrapLostLoot> Recovered;
    public IReadOnlyList<ScrapRobotProgression.Stack> Contents => contents;

    private void Awake() { if (visual) rest = visual.localPosition; }
    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);
    public void Initialize(List<ScrapRobotProgression.Stack> loot)
    {
        contents.Clear(); Quantity = 0; collected = false;
        foreach (var entry in loot)
        {
            if (entry.item && entry.count > 0) { contents.Add(entry); Quantity += entry.count; }
        }
        if (label) label.text = IsReward ? "PIEZAS RECUPERABLES\nE · RECOGER" : "BOTÍN PERDIDO\nE · RECUPERAR";
        if(label && !label.GetComponent<ScrapInputHintText>())label.gameObject.AddComponent<ScrapInputHintText>();
        if (IsReward) PrepareReward();
    }

    private void PrepareReward()
    {
        ScrapUpgradeItem item = null;
        foreach (var entry in contents) if (!item || entry.item.rarity > item.rarity) item = entry.item;
        if (!item) return;
        if (indicator) { indicator.color = item.Tint; indicator.intensity = .2f; indicator.range = .65f; indicator.shadows = LightShadows.None; }
        if (label)
        {
            label.text = (contents.Count == 1 ? item.displayName : "COMPONENTES") + "\n" + item.RarityName + " · E RECOGER";
            label.color = item.Tint;
            label.fontSize = 1.3f;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.transform.localPosition = Vector3.up * .64f;
        }
        if (item.inventoryModel)
        {
            if (visual) visual.gameObject.SetActive(false);
            var holder = new GameObject("Material recuperable").transform;
            holder.SetParent(transform, false);
            var model = Instantiate(item.inventoryModel, holder);
            // Inventory models are visual templates; keep their gameplay and physics inactive.
            foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in model.GetComponentsInChildren<Rigidbody>(true)) { body.isKinematic = true; body.useGravity = false; }
            foreach (var light in model.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (var camera in model.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
            foreach (var audio in model.GetComponentsInChildren<AudioSource>(true)) { audio.Stop(); audio.enabled = false; }
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                float size = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                holder.localScale = Vector3.one * (.38f / Mathf.Max(.001f, size));
                // Recompute after scaling so the visible mesh rests just above the ground.
                bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                model.transform.position += new Vector3(transform.position.x - bounds.center.x,
                    transform.position.y + .045f - bounds.min.y, transform.position.z - bounds.center.z);
                foreach (var renderer in renderers) renderer.renderingLayerMask = uint.MaxValue;
            }
            visual = holder;
            rest = holder.localPosition;
        }
        var box = GetComponent<BoxCollider>();
        if (box) { box.isTrigger = true; box.size = new Vector3(.45f, .5f, .45f); box.center = Vector3.up * .25f; }
        var glow = GetComponent<ScrapLootGlow>();
        if (!glow) glow = gameObject.AddComponent<ScrapLootGlow>();
        glow.Configure(item.rarity, .32f);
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
        if (IsReward) foreach (var entry in contents) player.Add(entry.item, entry.count);
        else player.RestoreLoot(contents);
        contents.Clear();
        if (modules) modules.ShowWorldNotice(IsReward ? "MATERIALES RECUPERADOS · " + Quantity + " al inventario" : "BOTÍN RECUPERADO · " + Quantity + " objetos devueltos al inventario");
        ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Success);
        Quantity = 0;
        gameObject.SetActive(false);
        Recovered?.Invoke(this);
        ScrapSaveSystem.Active?.SaveNow();
        Destroy(gameObject);
        return true;
    }

    private void Update()
    {
        if (visual) visual.localPosition = rest + Vector3.up * (Mathf.Sin(Time.time * 1.8f) * .025f);
        if (indicator) indicator.intensity = IsReward ? .18f + Mathf.Sin(Time.time * 1.8f) * .04f : .35f + Mathf.Sin(Time.time * 1.8f) * .1f;
        if (label && Camera.main)
        {
            label.transform.rotation = Quaternion.LookRotation(label.transform.position - Camera.main.transform.position);
            label.gameObject.SetActive(Vector3.Distance(Camera.main.transform.position, transform.position) < 9f);
        }
    }
}
