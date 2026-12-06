using TMPro;
using UnityEngine;
using UnityEngine.AI;

internal sealed class ScrapPineRefuge
{
    private static readonly Vector3 StationPoint = new(-109f, 0f, 82.5f);
    private static readonly Vector3 PatrolStart = new(-105f, 0f, 79f);
    private static readonly Vector3 PatrolEnd = new(-114f, 0f, 79f);
    private readonly Light[] lamps = new Light[2];
    private readonly MeshRenderer[] lenses = new MeshRenderer[2];
    private readonly ScrapChargingStation station;
    private readonly ScrapServiceRobot technician;
    private readonly TextMeshPro status;
    private readonly MeshRenderer terminal;
    private readonly Material metal, amber, teal;
    private readonly ExteriorDayNightCycle cycle;
    private bool powered;
    private float lampIntensity = -1f;

    internal ScrapPineRefuge(Transform parent, Terrain terrain, Material metal, Material amber, Material teal)
    {
        this.metal = metal;
        this.amber = amber;
        this.teal = teal;
        cycle = Object.FindAnyObjectByType<ExteriorDayNightCycle>();
        var refuge = new GameObject("Pinar · Puesto de servicio").transform;
        refuge.SetParent(parent, false);
        var charger = Place(refuge, terrain, StationPoint, "Estación central del Pinar");
        charger.gameObject.SetActive(false);
        station = charger.gameObject.AddComponent<ScrapChargingStation>();
        station.enabled = false;
        charger.gameObject.SetActive(true);
        Box(charger, "Zócalo", new(0, .07f, 0), new(1.15f, .16f, .82f), metal);
        Box(charger, "Carcasa", new(0, .68f, 0), new(.82f, 1.22f, .58f), metal);
        Box(charger, "Visera", new(0, 1.3f, -.05f), new(.95f, .16f, .69f), metal);
        terminal = Box(charger, "Indicador de carga", new(0, 1.02f, -.303f), new(.58f, .25f, .045f), metal);
        Box(charger, "Tallado lateral", new(.37f, .56f, -.3f), new(.075f, .52f, .035f), amber);
        status = Label(charger, "SIN ENERGÍA", new(0, 1.63f, -.36f), 2f);
        Label(charger, "RECARGA · PINAR", new(0, 1.94f, -.36f), 2.5f);

        BuildLamp(refuge, terrain, new(-115f, 0f, 83f), 0);
        BuildLamp(refuge, terrain, new(-103f, 0f, 83f), 1);
        technician = BuildTechnician(refuge, terrain);
    }

    internal void SetPowered(bool value)
    {
        if (powered == value) return;
        powered = value;
        station.enabled = value;
        terminal.sharedMaterial = value ? teal : metal;
        status.text = value ? "EN SERVICIO" : "SIN ENERGÍA";
        status.color = value ? ScrapUiTheme.Teal : ScrapUiTheme.Text;
        for (int i = 0; i < lamps.Length; i++)
        {
            lenses[i].sharedMaterial = value ? amber : metal;
            lamps[i].enabled = value;
        }
        if (technician) technician.gameObject.SetActive(value);
        UpdateLighting();
    }

    internal void UpdateLighting()
    {
        if (!powered) return;
        float intensity = Mathf.Lerp(.6f, 9f, cycle ? cycle.LampBrightness : 1f);
        if (Mathf.Approximately(lampIntensity, intensity)) return;
        lampIntensity = intensity;
        foreach (var lamp in lamps) lamp.intensity = intensity;
    }

    private void BuildLamp(Transform refuge, Terrain terrain, Vector3 point, int index)
    {
        var post = Place(refuge, terrain, point, "Farol de servicio " + (index + 1));
        Box(post, "Base", new(0, .11f, 0), new(.56f, .24f, .56f), metal);
        Box(post, "Poste", new(0, 1.65f, 0), new(.18f, 3.3f, .18f), metal);
        Box(post, "Franja de seguridad", new(0, .65f, 0), new(.205f, .23f, .205f), amber);
        Box(post, "Brazo", new(0, 3.29f, -.31f), new(.18f, .16f, .8f), metal);
        Box(post, "Cabezal", new(0, 3.23f, -.73f), new(.52f, .18f, .44f), metal);
        lenses[index] = Box(post, "Difusor", new(0, 3.12f, -.73f), new(.42f, .08f, .32f), metal);
        var lamp = new GameObject("Luz del difusor").AddComponent<Light>();
        lamp.transform.SetParent(post, false);
        lamp.transform.SetLocalPositionAndRotation(new Vector3(0, 3.06f, -.73f), Quaternion.Euler(75f, 180f, 0f));
        lamp.type = LightType.Spot;
        lamp.spotAngle = 108f;
        lamp.innerSpotAngle = 52f;
        lamp.range = 8f;
        lamp.color = new Color(1f, .76f, .43f);
        lamp.shadows = LightShadows.None;
        lamp.enabled = false;
        lamps[index] = lamp;
    }

    private static ScrapServiceRobot BuildTechnician(Transform refuge, Terrain terrain)
    {
        ScrapServiceRobot template = null;
        float nearest = float.PositiveInfinity;
        foreach (var candidate in Object.FindObjectsByType<ScrapServiceRobot>(FindObjectsInactive.Include))
        {
            if (candidate.gameObject.scene != refuge.gameObject.scene || !candidate.visual ||
                !candidate.visual.TryGetComponent<ScrapRobotVisualMotion>(out var motion) ||
                motion.kind != ScrapRobotVisualMotion.Kind.Maintenance ||
                candidate.GetComponentInChildren<ScrapChargingStation>(true)) continue;
            float distance = (candidate.transform.position - StationPoint).sqrMagnitude;
            if (distance >= nearest) continue;
            nearest = distance;
            template = candidate;
        }
        if (!template) return null;

        var staging = new GameObject("Patrulla del puesto");
        staging.SetActive(false);
        staging.transform.SetParent(refuge, false);
        Vector3 start = Ground(terrain, PatrolStart);
        var robot = Object.Instantiate(template, start, Quaternion.Euler(0, -75f, 0), staging.transform);
        robot.name = "Técnico del Pinar";
        robot.gameObject.SetActive(false);
        robot.group = null;
        robot.patrol = false;
        robot.patrolPoints = System.Array.Empty<Vector3>();
        foreach (var id in robot.GetComponentsInChildren<ScrapPersistentId>(true)) id.id = "";
        if (robot.TryGetComponent<NavMeshAgent>(out var agent))
        {
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            var path = new NavMeshPath();
            if (NavMesh.SamplePosition(start, out var spawn, 2f, filter) &&
                NavMesh.SamplePosition(Ground(terrain, PatrolEnd), out var end, 2f, filter) &&
                NavMesh.CalculatePath(spawn.position, end.position, filter, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                robot.transform.position = spawn.position;
                robot.patrol = true;
                robot.patrolPoints = new[] { end.position, spawn.position };
                robot.patrolSpeed = 1.5f;
            }
            agent.enabled = robot.patrol;
        }
        staging.SetActive(true);
        return robot;
    }

    private static Transform Place(Transform parent, Terrain terrain, Vector3 point, string name)
    {
        var prop = new GameObject(name).transform;
        prop.SetParent(parent, false);
        prop.position = Ground(terrain, point);
        return prop;
    }

    private static Vector3 Ground(Terrain terrain, Vector3 point)
    {
        point.y = terrain.transform.position.y + terrain.SampleHeight(point);
        return point;
    }

    private static MeshRenderer Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var renderer = ScrapFieldJobs.Cube(parent, position, size, material);
        renderer.name = name;
        return renderer;
    }

    private static TextMeshPro Label(Transform parent, string text, Vector3 position, float size)
    {
        var label = new GameObject(text, typeof(RectTransform)).AddComponent<TextMeshPro>();
        label.transform.SetParent(parent, false);
        label.transform.localPosition = position;
        label.rectTransform.sizeDelta = new Vector2(2.8f, .32f);
        if (ScrapUiTheme.Heading) label.font = ScrapUiTheme.Heading;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = ScrapUiTheme.Text;
        label.text = text;
        return label;
    }
}
