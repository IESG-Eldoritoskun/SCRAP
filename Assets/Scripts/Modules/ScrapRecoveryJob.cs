using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ScrapRecoveryJob : MonoBehaviour
{
    private enum Route { None, Patrol, Charging }

    private const string Title = "Recuperación en el depósito";
    private const string Choice = "1 · Atajo con patrulla    2 · Ruta con recarga";
    private static readonly Vector3 BoardSite = new(94, 0, 222);
    private static readonly Vector3 CargoSite = new(97, 0, 300);
    private static readonly Color Steel = new(.16f, .21f, .24f);
    private static readonly Color RouteAmber = new(.95f, .62f, .20f);
    private static readonly Color RouteTeal = new(.23f, .76f, .66f);

    private Route route;
    private int checkpoint;
    private bool completed, carrying;
    private ScrapBattery battery;
    private ScrapRobotGroup depotPatrol;
    private float nextAlert;
    private ScrapRobotModules player;
    private ScrapRobotProgression progression;
    private ScrapChargingStation charger;
    private Transform board, cargo, marker;
    private Material steel, amber, teal;
    private Vector3[] patrolPath, chargingPath;

    private bool Available => board && !completed && ScrapSaveSystem.Active && ScrapSaveSystem.Active.IsReady &&
        ScrapWorkshopStory.Active && ScrapWorkshopStory.Active.CurrentStep >= ScrapWorkshopStory.Step.Complete;

    internal ScrapMissionStatus Status => completed ? ScrapMissionStatus.Completed : !Available ? ScrapMissionStatus.Locked :
        route == Route.None ? ScrapMissionStatus.Available : ScrapMissionStatus.InProgress;

    private Vector3[] Path => route == Route.Patrol ? patrolPath : chargingPath;
    private bool AtCargo => route != Route.None && checkpoint == Path.Length;

    private void Start()
    {
        var terrain = GetComponentInChildren<Terrain>();
        if (!terrain)
        {
            foreach (var candidate in Terrain.activeTerrains)
            {
                if (candidate.gameObject.scene != gameObject.scene) continue;
                terrain = candidate;
                break;
            }
        }
        if (!terrain) return;

        Vector3 Ground(float x, float z)
        {
            var point = new Vector3(x, terrain.transform.position.y, z);
            point.y += terrain.SampleHeight(point);
            return point;
        }

        var chargingSite = Ground(82, 253);
        foreach (var station in ScrapChargingStation.ActiveStations)
        {
            if (station && (station.transform.position - chargingSite).sqrMagnitude < 25f)
            {
                charger = station;
                break;
            }
        }
        patrolPath = new[] { Ground(136, 241), Ground(133, 276) };
        float nearestPatrol = 42f * 42f;
        foreach (var group in GetComponentsInChildren<ScrapRobotGroup>(true))
        {
            float distance = (group.transform.position - patrolPath[0]).sqrMagnitude;
            if (!group.hostile || distance >= nearestPatrol) continue;
            depotPatrol = group;
            nearestPatrol = distance;
        }
        chargingPath = new[] { charger ? charger.transform.position : chargingSite, Ground(55, 280), Ground(62, 310) };

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) return;
        steel = Material(shader, Steel);
        amber = Material(shader, RouteAmber);
        teal = Material(shader, RouteTeal);
        teal.EnableKeyword("_EMISSION");
        teal.SetColor("_EmissionColor", RouteTeal * .45f);

        board = Prop("Tablero de recuperación", Ground(BoardSite.x, BoardSite.z));
        Box(board, "Soporte", new Vector3(0, .9f, .12f), new Vector3(.18f, 1.8f, .20f), steel);
        Box(board, "Panel", new Vector3(0, 1.68f, 0), new Vector3(2.85f, .84f, .15f), steel);
        Box(board, "Borde", new Vector3(0, 2.12f, 0), new Vector3(2.85f, .08f, .15f), amber);
        Sign(board, "DEPÓSITO DEL NORTE\nRECUPERACIÓN", new Vector3(0, 1.69f, -.08f), 2.4f);

        cargo = Prop("Caja de recuperación", Ground(CargoSite.x, CargoSite.z));
        Box(cargo, "Caja", new Vector3(0, .38f, 0), new Vector3(1.05f, .76f, .80f), steel);
        foreach (float x in new[] { -.36f, .36f })
            Box(cargo, "Refuerzo", new Vector3(x, .40f, 0), new Vector3(.11f, .80f, .84f), amber);
        Box(cargo, "Seguro", new Vector3(0, .50f, -.43f), new Vector3(.25f, .11f, .09f), teal);

        marker = Prop("Baliza de ruta", board.position);
        Box(marker, "Poste", new Vector3(0, .65f, 0), new Vector3(.13f, 1.3f, .13f), steel);
        Box(marker, "Baliza", new Vector3(0, 1.36f, 0), new Vector3(.34f, .34f, .34f), teal)
            .transform.localRotation = Quaternion.Euler(45, 45, 0);
        RefreshVisuals();
    }

    private void Update()
    {
        RefreshVisuals();
        if (!Available) return;

        if (!player)
        {
            var controller = FindAnyObjectByType<ScrapFirstPersonPlayer>();
            if (!controller) return;
            player = controller.GetComponent<ScrapRobotModules>();
            progression = controller.GetComponent<ScrapRobotProgression>();
            battery = controller.GetComponent<ScrapBattery>();
        }
        if (!player || !progression || !battery || player.MapOpen || player.BlocksGameplayInput) return;

        var position = player.transform.position;
        if (Application.isFocused && ScrapInput.Available)
        {
            if (Near(position, board.position, 4f))
            {
                if (carrying)
                {
                    if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.E)) Deliver();
                }
                else if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.Digit1) || ScrapInput.Pressed(UnityEngine.InputSystem.Key.Numpad1))
                    Choose(Route.Patrol);
                else if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.Digit2) || ScrapInput.Pressed(UnityEngine.InputSystem.Key.Numpad2))
                    Choose(Route.Charging);
            }

            if (!carrying && !completed && AtCargo && Near(position, cargo.position, 2.8f) && ScrapInput.Pressed(UnityEngine.InputSystem.Key.E))
                TakeCircuit();
        }

        if (carrying)
        {
            CarryCircuit(position, Time.deltaTime);
            return;
        }

        if (route != Route.None && !AtCargo && Near(position, Path[checkpoint], 4.5f))
        {
            if (route == Route.Charging && checkpoint == 0 && charger)
                player.ShowWorldNotice("ESTACIÓN DE RECARGA · Pulsa E si necesitas batería.");
            checkpoint++;
            RefreshVisuals();
        }
    }

    private void Choose(Route selected)
    {
        if (route != selected)
        {
            route = selected;
            checkpoint = 0;
        }
        player.ShowWorldNotice(route == Route.Patrol ? "ENCARGO INICIADO · Atajo con patrulla" : "ENCARGO INICIADO · Ruta con recarga");
        ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Confirm);
        ScrapSaveSystem.Active.SaveNow();
        RefreshVisuals();
    }

    private void TakeCircuit()
    {
        carrying = true;
        nextAlert = 0f;
        player.ShowWorldNotice("CIRCUITO INESTABLE · Consume batería. Vuelve al tablero para entregarlo.");
        ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Confirm);
        RefreshVisuals();
        ScrapSaveSystem.Active.SaveNow();
    }

    private void CarryCircuit(Vector3 position, float seconds)
    {
        if (!Near(position, cargo.position, 105f)) return;
        battery.TrySpend(Mathf.Min(battery.Energy, .40f * seconds));
        if (carrying && depotPatrol && Time.time >= nextAlert)
        {
            nextAlert = Time.time + .65f;
            depotPatrol.ReportContact(position);
        }
    }

    private void Deliver()
    {
        if (!carrying || completed) return;
        var reward = progression.Find(ScrapItemKind.Efficiency, ScrapRarity.Rare);
        if (!reward) return;
        completed = true;
        carrying = false;
        progression.Add(reward);
        ScrapSaveSystem.Active.SaveNow();
        player.ShowWorldNotice("ENCARGO COMPLETADO · " + reward.displayName + " en tu inventario");
        ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Success);
        RefreshVisuals();
    }

    internal void ReturnCircuitOnDeath()
    {
        if (!carrying) return;
        carrying = false;
        RefreshVisuals();
    }

    internal ScrapSaveData.Recovery Export() => new()
    {
        route = (int)route, checkpoint = checkpoint, completed = completed, carrying = carrying
    };

    internal void Restore(ScrapSaveData.Recovery saved)
    {
        route = (Route)Mathf.Clamp(saved?.route ?? 0, 0, (int)Route.Charging);
        int length = route == Route.Patrol ? 2 : route == Route.Charging ? 3 : 0;
        checkpoint = Mathf.Clamp(saved?.checkpoint ?? 0, 0, length);
        completed = saved?.completed ?? false;
        carrying = !completed && route != Route.None && checkpoint == length && (saved?.carrying ?? false);
        RefreshVisuals();
    }

    internal string Prompt(Vector3 origin)
    {
        if (!Available) return "";
        if (Near(origin, board.position, 4f)) return carrying ? "E · Entregar el circuito" : Choice;
        if (carrying) return "";
        if (AtCargo && Near(origin, cargo.position, 2.8f)) return "E · Recuperar el circuito";
        return "";
    }

    internal ScrapObjectiveGuidance GetGuidance(Vector3 origin)
    {
        const string area = "Depósito del Norte";
        if (route == Route.None)
        {
            string instructions = Near(origin, board.position, 4f) ? Choice :
                "Ve al tablero y elige una ruta.\nRecompensa · Circuito de eficiencia raro.";
            return new ScrapObjectiveGuidance(Title, instructions, area + " · Opcional", board.position, true, origin);
        }
        if (carrying)
            return new ScrapObjectiveGuidance("Entrega el circuito", "Consume batería cerca del depósito. Vuelve al tablero y pulsa E.",
                area + " · Opcional", board.position, true, origin);
        if (AtCargo)
            return new ScrapObjectiveGuidance("Recupera el circuito", "Abre la caja detrás del depósito.\nE · Recuperar",
                area + " · Opcional", cargo.position, true, origin);

        string routeName = route == Route.Patrol ? "Atajo con patrulla" : "Ruta con recarga";
        string instructionsByRoute = route == Route.Patrol ? "Cruza por el este. Evita o enfrenta a la patrulla." :
            checkpoint == 0 ? "Pasa por la estación del oeste. Pulsa E si necesitas recargar." :
            "Rodea el depósito por el oeste y sigue la baliza.";
        return new ScrapObjectiveGuidance(routeName, instructionsByRoute,
            area + " · Opcional", Path[checkpoint], true, origin);
    }

    private void RefreshVisuals()
    {
        if (!board) return;
        bool available = Available;
        bool moving = available && route != Route.None;
        bool showMarker = moving && !AtCargo && ScrapHybridWorld.Active &&
            ScrapHybridWorld.Active.Missions.Tracked == ScrapMissionId.DepotRecovery;
        SetVisible(board, available);
        SetVisible(cargo, moving && !carrying);
        SetVisible(marker, showMarker);
        if (showMarker && marker.position != Path[checkpoint]) marker.position = Path[checkpoint];
    }

    private static void SetVisible(Transform prop, bool visible)
    {
        if (prop.gameObject.activeSelf != visible) prop.gameObject.SetActive(visible);
    }

    private static bool Near(Vector3 a, Vector3 b, float range) => (a - b).sqrMagnitude <= range * range;

    private Transform Prop(string name, Vector3 position)
    {
        var prop = new GameObject(name).transform;
        prop.SetParent(transform, false);
        prop.position = position;
        return prop;
    }

    private static Material Material(Shader shader, Color color)
    {
        var material = new Material(shader);
        material.SetColor("_BaseColor", color);
        return material;
    }

    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = size;
        box.GetComponent<Collider>().enabled = false;
        box.GetComponent<Renderer>().sharedMaterial = material;
        return box;
    }

    private static void Sign(Transform parent, string value, Vector3 position, float size)
    {
        var label = new GameObject("Rótulo", typeof(RectTransform)).AddComponent<TextMeshPro>();
        label.transform.SetParent(parent, false);
        label.transform.localPosition = position;
        label.rectTransform.sizeDelta = new Vector2(2.75f, .72f);
        if (ScrapUiTheme.Heading) label.font = ScrapUiTheme.Heading;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = ScrapUiTheme.Text;
        label.text = value;
    }

    private void OnDestroy()
    {
        if (steel) Destroy(steel);
        if (amber) Destroy(amber);
        if (teal) Destroy(teal);
    }
}
