using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Fixed roads and story districts, seeded optional industrial outposts.</summary>
public sealed class ScrapHybridWorld : MonoBehaviour
{
    [Serializable] public sealed class Site
    {
        public string id, label;
        public Vector3 position;
        public GameObject[] variants;
        [NonSerialized] public int selected;
    }
    [Serializable] public sealed class VegetationCell
    {
        public GameObject root;
        public Vector3 center;
        public float radius = 60;
    }
    public static ScrapHybridWorld Active { get; private set; }
    internal ScrapRecoveryJob RecoveryJob { get; private set; }
    internal ScrapWetlandEscape WetlandEscape { get; private set; }
    internal ScrapMissionJournal Missions { get; private set; }
    internal ScrapFieldJobs FieldJobs { get; private set; }
    internal ScrapRescueConvoy RescueConvoy { get; private set; }
    public static readonly Vector3 MapCenter = new Vector3(210, 0, -35);
    public const float MapSpan = 1000;
    public Site[] sites = Array.Empty<Site>();
    public VegetationCell[] vegetation = Array.Empty<VegetationCell>();
    public Vector3[][] RoutePoints => routePoints;
    internal ScrapRoadGuide RoadGuide => roadGuide ??= new ScrapRoadGuide(routePoints, gameObject.scene);
    private ScrapRoadGuide roadGuide;
    // Unity serializes one-dimensional wrappers rather than jagged arrays.
    [Serializable] public sealed class Route { public Vector3[] points; }
    public Route[] routes = Array.Empty<Route>();
    private Vector3[][] routePoints = Array.Empty<Vector3[]>();
    public int Seed { get; private set; }
    public int Revision { get; private set; }
    private readonly HashSet<string> discovered = new HashSet<string>();
    private Transform player;
    private float nextUpdate;
    private void Awake()
    {
        Active = this;
        routePoints = Array.ConvertAll(routes, r => r.points);
        Initialize(68317, null);
        RecoveryJob = gameObject.AddComponent<ScrapRecoveryJob>();
        WetlandEscape = gameObject.AddComponent<ScrapWetlandEscape>();
        FieldJobs = gameObject.AddComponent<ScrapFieldJobs>();
        RescueConvoy = gameObject.AddComponent<ScrapRescueConvoy>();
        Missions = new ScrapMissionJournal(this);
    }
    private void Start() => ScrapServiceDeployment.SpreadWorkshopFleet(this);

    public void Initialize(int seed, List<string> visited)
    {
        Seed = seed > 0 ? seed : 68317;
        discovered.Clear();
        if (visited != null) foreach (var id in visited) discovered.Add(id);
        for (int i = 0; i < sites.Length; i++)
        {
            var site = sites[i];
            site.selected = new System.Random(unchecked(Seed + i * 73471)).Next(site.variants.Length);
            for (int v = 0; v < site.variants.Length; v++)
                if (site.variants[v]) site.variants[v].SetActive(v == site.selected);
        }
        Revision++;
    }
    public bool IsDiscovered(string id) => discovered.Contains(id);
    public List<string> ExportDiscovery() => new List<string>(discovered);
    public bool IsSelected(ScrapHybridVariant variant) => variant.site >= 0 && variant.site < sites.Length && sites[variant.site].selected == variant.variant;
    private void Update()
    {
        if (Time.unscaledTime < nextUpdate) return;
        nextUpdate = Time.unscaledTime + .5f;
        if (!player) { var p = FindAnyObjectByType<ScrapFirstPersonPlayer>(); if (p) { player = p.transform; if(!p.GetComponent<ScrapFoliageStealth>())p.gameObject.AddComponent<ScrapFoliageStealth>(); } }
        if (!player) return;
        foreach (var cell in vegetation)
        {
            if (!cell.root) continue;
            float distance = 240 + cell.radius + (cell.root.activeSelf ? 30 : 0);
            bool show = (player.position - cell.center).sqrMagnitude < distance * distance;
            if (cell.root.activeSelf != show) cell.root.SetActive(show);
        }
        bool changed = false;
        foreach (var site in sites)
        {
            // Buildings stay active: their colliders and persistent pickups must never disappear.
            if (ScrapSaveSystem.Active && ScrapSaveSystem.Active.IsReady &&
                (player.position - site.position).sqrMagnitude < 36 * 36)
                changed |= discovered.Add(site.id);
        }
        if (changed) { Revision++; ScrapSaveSystem.Active.SaveNow(); }
    }
    private void OnDestroy() { if (Active == this) Active = null; }
}
