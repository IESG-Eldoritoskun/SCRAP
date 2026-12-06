using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public sealed class ScrapWetlandEscape : MonoBehaviour
{
    private enum Phase { Available, Carrying, Dropped, Delivered }

    private const string Area = "Desguace del Humedal";
    internal const float GateCost = 18f;
    private const float CoreDrainPerSecond = .55f;
    private static readonly Vector3 CoreSite = new(491, 0, -266);
    private static readonly Vector3 MainPass = new(506, 0, -212);
    private static readonly Vector3 GateSite = new(530, 0, -239);
    private static readonly Vector3 StationSite = new(543, 0, -171);
    private static readonly Vector3[] SpawnSites = { new(501, 0, -262), new(521, 0, -246), new(510, 0, -222) };
    private static readonly float[] DeploymentDelay = { 0f, 1.15f, 2.8f };

    private Phase phase;
    private bool bypassOpen, escaped;
    private int defeated;
    private Vector3 droppedAt;
    private float alarmAt, nextAlert;
    private Terrain terrain;
    private ScrapRobotModules player;
    private ScrapRobotProgression progression;
    private ScrapBattery battery;
    private Transform core, gate, gatePanel, delivery, exitMarker;
    private Vector3 mainExit, coreStart, yardExit;
    private readonly ScrapEnemyVitality[] enemies = new ScrapEnemyVitality[3];
    private readonly bool[] deployed = new bool[3];
    private bool reinforcementsReady;
    private Material steel, amber, teal;

    private bool Available => core && phase != Phase.Delivered && ScrapSaveSystem.Active &&
        ScrapSaveSystem.Active.IsReady && ScrapWorkshopStory.Active &&
        ScrapWorkshopStory.Active.CurrentStep >= ScrapWorkshopStory.Step.Complete;

    internal ScrapMissionStatus Status => phase == Phase.Delivered ? ScrapMissionStatus.Completed :
        !Available ? ScrapMissionStatus.Locked :
        phase == Phase.Available ? ScrapMissionStatus.Available : ScrapMissionStatus.InProgress;

    private void Start()
    {
        foreach (var candidate in Terrain.activeTerrains)
        {
            if (candidate.gameObject.scene != gameObject.scene) continue;
            terrain = candidate;
            break;
        }
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!terrain || !shader) return;

        var charger = FindStation();
        if (!charger) return;
        steel = MakeMaterial(shader, new Color(.15f, .20f, .23f));
        amber = MakeMaterial(shader, new Color(.96f, .49f, .13f), .19f);
        teal = MakeMaterial(shader, new Color(.19f, .75f, .62f), .35f);

        coreStart = Ground(CoreSite);
        yardExit = Ground(new Vector3(507, 0, -248));
        core = Place("Núcleo de la fuga", coreStart);
        Block(core, new Vector3(0, .25f, 0), new Vector3(.84f, .50f, .58f), steel);
        Block(core, new Vector3(0, .55f, 0), new Vector3(.56f, .24f, .43f), amber);
        Block(core, new Vector3(0, .69f, 0), new Vector3(.22f, .08f, .28f), teal);

        gate = Place("Compuerta del desguace", Ground(GateSite));
        foreach (float z in new[] { -1.85f, 1.85f })
            Block(gate, new Vector3(0, 1.55f, z), new Vector3(.34f, 3.1f, .34f), steel, true);
        foreach (float z in new[] { -3.48f, 3.48f })
            Block(gate, new Vector3(0, .85f, z), new Vector3(.27f, 1.7f, 2.95f), steel, true);
        gatePanel = new GameObject("Panel de compuerta").transform;
        gatePanel.SetParent(gate, false);
        Block(gatePanel, new Vector3(0, 1.13f, 0), new Vector3(.22f, 2.26f, 3.4f), steel, true);
        Block(gatePanel, new Vector3(-.13f, 1.28f, 0), new Vector3(.08f, .17f, 3.36f), amber);
        var gateLabel = Label(gate, $"ATAJO · {GateCost:0} DE BATERÍA", new Vector3(-.23f, 2.56f, 0), RouteTeal);
        gateLabel.localRotation = Quaternion.Euler(0, 90f, 0);

        mainExit = Ground(MainPass);
        exitMarker = Place("Salida vigilada", mainExit);
        Block(exitMarker, new Vector3(-2, .80f, 0), new Vector3(.18f, 1.6f, .18f), steel);
        Block(exitMarker, new Vector3(-2, 1.60f, 0), new Vector3(.40f, .26f, .40f), amber);

        var stationApproach = charger.transform.position + Vector3.left * 6f;
        delivery = Place("Puesto de entrega del núcleo", Ground(stationApproach));
        Block(delivery, new Vector3(0, .45f, 0), new Vector3(.47f, .9f, .43f), steel);
        Block(delivery, new Vector3(0, .97f, 0), new Vector3(.74f, .20f, .55f), teal);
        Label(delivery, "ENTREGA DEL NÚCLEO", new Vector3(0, 1.38f, -.30f), RouteTeal);

        // Low scrap cover stays outside the two passages.
        AddCover(523, -257);
        AddCover(517, -234);
        RefreshVisuals();
    }

    private void Update()
    {
        if (!Available) return;
        RefreshVisuals();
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
        var keyboard = Keyboard.current;
        if (Application.isFocused && keyboard != null)
        {
            if (keyboard.eKey.wasPressedThisFrame) Interact(position);
        }

        if (phase != Phase.Carrying) return;
        if (!escaped && (Near(position, mainExit, 5.5f) ||
            (bypassOpen && position.x > gate.position.x + 1.6f && Mathf.Abs(position.z - gate.position.z) < 5.5f)))
        {
            escaped = true;
            player.ShowWorldNotice("SALIDA CRUZADA · Lleva el núcleo al puesto de entrega.");
            ScrapSaveSystem.Active.SaveNow();
        }
        if (!escaped && Near(position, coreStart, 125f))
            battery.TrySpend(Mathf.Min(battery.Energy, CoreDrainPerSecond * Time.deltaTime));
        if (phase == Phase.Carrying) UpdatePursuit(position);
    }

    private void Interact(Vector3 position)
    {
        if ((phase == Phase.Available || phase == Phase.Dropped) && Near(position, core.position, 2.8f))
        {
            phase = Phase.Carrying;
            alarmAt = Time.time;
            nextAlert = 0f;
            player.ShowWorldNotice("¡ALARMA! · El núcleo consume batería hasta que cruces la salida.");
            ScrapCombatFeedback.Sound("shield", core.position + Vector3.up, true, .32f);
            RefreshVisuals();
            ScrapSaveSystem.Active.SaveNow();
        }
        else if (phase == Phase.Carrying && !escaped && !bypassOpen && Near(position, gate.position, 3.2f))
        {
            if (battery.Energy <= GateCost || !battery.TrySpend(GateCost))
            {
                player.ShowWorldNotice("BATERÍA INSUFICIENTE · Ve por la salida vigilada.");
                return;
            }
            bypassOpen = true;
            RefreshVisuals();
            ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Confirm);
            ScrapSaveSystem.Active.SaveNow();
        }
        else if (phase == Phase.Carrying && escaped && Near(position, delivery.position, 2.5f))
        {
            var reward = progression.Find(ScrapItemKind.AbilityCore, ScrapRarity.Rare);
            if (!reward) return;
            phase = Phase.Delivered;
            Disengage();
            progression.Add(reward);
            RefreshVisuals();
            player.ShowWorldNotice("FUGA COMPLETADA · Núcleo de habilidad raro en tu inventario.");
            ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Success);
            ScrapSaveSystem.Active.SaveNow();
        }
    }

    internal string Prompt(Vector3 position)
    {
        if (!Available) return "";
        if ((phase == Phase.Available || phase == Phase.Dropped) && Near(position, core.position, 2.8f))
            return phase == Phase.Dropped ? "E · Recuperar el núcleo caído" : "E · Tomar el núcleo y activar la fuga";
        if (phase != Phase.Carrying) return "";
        if (!escaped && !bypassOpen && Near(position, gate.position, 3.2f)) return $"E · Abrir compuerta ({GateCost:0} de batería)";
        if (Near(position, delivery.position, 2.5f))
            return escaped ? "E · Entregar el núcleo" : "Cruza una salida del desguace antes de entregar el núcleo.";
        return "";
    }

    internal ScrapObjectiveGuidance GetGuidance(Vector3 origin)
    {
        if (phase == Phase.Available || phase == Phase.Dropped)
            return Target(phase == Phase.Dropped ? "Recupera el núcleo caído" : "Fuga del desguace",
                "Acércate al núcleo y pulsa E.", core.position, origin);
        if (escaped)
            return Target("Entrega el núcleo", "Ve al puesto junto a la estación de recarga.\nE · Entregar", delivery.position, origin);
        if (bypassOpen)
            return Target("Cruza la compuerta", "Pasa por el atajo abierto.", gate.position + Vector3.right * 3.5f, origin);
        bool nearGate = Near(origin, gate.position, 14f);
        Vector3 exit = nearGate ? gate.position : origin.z < -250f && origin.x < 504f ? yardExit : mainExit;
        return Target("Escapa con el núcleo", $"El núcleo consume batería. Llega a la salida.\nCompuerta al este · {GateCost:0} de batería", exit, origin);
    }

    private static ScrapObjectiveGuidance Target(string title, string instructions, Vector3 point, Vector3 origin) =>
        new(title, instructions, Area + " · Opcional", point, true, origin);

    internal void DropCore(Vector3 position)
    {
        if (phase != Phase.Carrying) return;
        droppedAt = ScrapLootGlow.GroundPosition(position, player ? player.transform : null, out _);
        phase = Phase.Dropped;
        Disengage();
        RefreshVisuals();
    }

    internal ScrapSaveData.WetlandEscape Export()
    {
        RecordDefeats();
        return new ScrapSaveData.WetlandEscape
        {
            phase = (int)phase, escaped = escaped, bypassOpen = bypassOpen,
            droppedAt = droppedAt, defeated = defeated
        };
    }

    internal void Restore(ScrapSaveData.WetlandEscape saved)
    {
        phase = (Phase)Mathf.Clamp(saved?.phase ?? 0, 0, (int)Phase.Delivered);
        escaped = saved?.escaped ?? false;
        bypassOpen = saved?.bypassOpen ?? false;
        droppedAt = saved?.droppedAt ?? Vector3.zero;
        defeated = (saved?.defeated ?? 0) & 7;
        alarmAt = Time.time;
        nextAlert = 0f;
        RefreshVisuals();
    }

    private void UpdatePursuit(Vector3 position)
    {
        if (!Near(position, CoreSite, 125f))
        {
            Disengage();
            return;
        }
        if (Time.time < nextAlert) return;
        nextAlert = Time.time + .65f;
        if (!reinforcementsReady) PrepareReinforcements();
        RecordDefeats();
        for (int i = 0; i < enemies.Length; i++)
        {
            var enemy = enemies[i];
            if (!enemy || (defeated & (1 << i)) != 0 || Time.time - alarmAt < DeploymentDelay[i]) continue;
            if (!enemy.gameObject.activeSelf)
            {
                enemy.gameObject.SetActive(true);
                deployed[i] = true;
            }
            if (enemy.TryGetComponent<ScrapDroneEnemy>(out var drone)) drone.Alert(position);
            if (enemy.TryGetComponent<ScrapHeavyRobotEnemy>(out var heavy)) heavy.Alert(position);
        }
    }

    private void PrepareReinforcements()
    {
        reinforcementsReady = true;
        var zones = GetComponentsInChildren<ScrapRobotPopulationZone>(true);
        foreach (var zone in zones)
        {
            if (!zone.actors || !Near(zone.transform.position, new Vector3(475, 0, -230), 5f)) continue;
            var drones = zone.actors.GetComponentsInChildren<ScrapDroneEnemy>(true);
            var heavies = zone.actors.GetComponentsInChildren<ScrapHeavyRobotEnemy>(true);
            if (drones.Length > 0)
            {
                CloneEnemy(drones[0].gameObject, 0);
                CloneEnemy(drones[Mathf.Min(1, drones.Length - 1)].gameObject, 1);
            }
            foreach (var heavy in heavies)
            {
                if (heavy.lightVariant) continue;
                CloneEnemy(heavy.gameObject, 2);
                break;
            }
            break;
        }
    }

    private void CloneEnemy(GameObject template, int index)
    {
        var staging = new GameObject("Refuerzos de la fuga");
        staging.transform.SetParent(transform, false);
        staging.SetActive(false);
        var clone = Instantiate(template, staging.transform);
        clone.name = index == 2 ? "Custodio de la salida" : "Dron de respuesta";
        clone.SetActive(false);
        foreach (var id in clone.GetComponentsInChildren<ScrapPersistentId>(true)) id.id = "";
        var enemy = clone.GetComponent<ScrapEnemyVitality>();
        enemy.GrantsLoot = false;
        enemies[index] = enemy;
        var agent = clone.GetComponent<NavMeshAgent>();
        Vector3 spawn = Ground(SpawnSites[index]);
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (NavMesh.SamplePosition(spawn, out var hit, 5f, filter)) spawn = hit.position;
        clone.transform.position = spawn;
        if (clone.TryGetComponent<ScrapDroneEnemy>(out var drone))
        {
            drone.group = null;
            drone.patrolPoints = new[] { spawn };
            drone.detectionDistance = 19f;
            drone.loseDistance = 55f;
            drone.leashDistance = 100f;
            drone.chaseSpeed = 4.3f;
            drone.attackInterval = 1.05f;
            drone.windup = .68f;
            if (drone.melee) drone.melee.recovery = .55f;
        }
        if (clone.TryGetComponent<ScrapHeavyRobotEnemy>(out var heavy))
        {
            heavy.group = null;
            heavy.role = ScrapHeavyRobotEnemy.Role.Guardian;
            heavy.patrolPoints = new[] { spawn };
            heavy.territoryRadius = 30;
            heavy.attackRange = 5.5f;
            heavy.detectionDistance = 22f;
            heavy.chaseSpeed = 2.35f;
            heavy.windup = 1.1f;
            heavy.recovery = 1.6f;
        }
        staging.SetActive(true);
    }

    private void RecordDefeats()
    {
        for (int i = 0; i < enemies.Length; i++)
            if (deployed[i] && enemies[i] && enemies[i].IsDefeated) defeated |= 1 << i;
    }

    private void Disengage()
    {
        RecordDefeats();
        foreach (var enemy in enemies)
            if (enemy && enemy.gameObject.activeSelf) enemy.gameObject.SetActive(false);
    }

    private void RefreshVisuals()
    {
        if (!core) return;
        bool available = Available;
        Show(core, available && phase != Phase.Carrying);
        Show(gate, available);
        Show(delivery, available && phase == Phase.Carrying);
        Show(exitMarker, available && phase == Phase.Carrying && !escaped);
        var lift = bypassOpen ? Vector3.up * 2.75f : Vector3.zero;
        if (gatePanel.localPosition != lift) gatePanel.localPosition = lift;
        var corePosition = phase == Phase.Dropped ? droppedAt : coreStart;
        if (core.position != corePosition) core.position = corePosition;
    }

    private ScrapChargingStation FindStation()
    {
        foreach (var station in ScrapChargingStation.ActiveStations)
            if (station && Near(station.transform.position, Ground(StationSite), 6f)) return station;
        return null;
    }

    private void AddCover(float x, float z)
    {
        var cover = Place("Bloque de chatarra", Ground(new Vector3(x, 0, z)));
        Block(cover, Vector3.up * .61f, new Vector3(2.6f, 1.22f, 1.08f), steel);
        Block(cover, Vector3.up * 1.14f, new Vector3(2.4f, .12f, .95f), amber);
        var obstacle = cover.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = Vector3.up * .61f;
        obstacle.size = new Vector3(2.6f, 1.22f, 1.08f);
        obstacle.carving = true;
        var collider = cover.gameObject.AddComponent<BoxCollider>();
        collider.center = obstacle.center;
        collider.size = obstacle.size;
    }

    private Vector3 Ground(Vector3 point)
    {
        point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
        return point;
    }

    private static readonly Color RouteTeal = new(.25f, .95f, .77f);

    private Transform Place(string name, Vector3 position)
    {
        var prop = new GameObject(name).transform;
        prop.SetParent(transform, false);
        prop.position = position;
        return prop;
    }

    private static void Show(Transform prop, bool visible)
    {
        if (prop.gameObject.activeSelf != visible) prop.gameObject.SetActive(visible);
    }

    private static bool Near(Vector3 a, Vector3 b, float distance) => (a - b).sqrMagnitude <= distance * distance;

    private static Material MakeMaterial(Shader shader, Color color, float emission = 0)
    {
        var material = new Material(shader);
        material.SetColor("_BaseColor", color);
        if (emission > 0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
        }
        return material;
    }

    private static void Block(Transform parent, Vector3 position, Vector3 size, Material material, bool solid = false)
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.transform.SetParent(parent, false);
        block.transform.localPosition = position;
        block.transform.localScale = size;
        block.GetComponent<Collider>().enabled = solid;
        block.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static Transform Label(Transform parent, string value, Vector3 position, Color color)
    {
        var label = new GameObject("Rótulo", typeof(RectTransform)).AddComponent<TextMeshPro>();
        label.transform.SetParent(parent, false);
        label.transform.localPosition = position;
        label.rectTransform.sizeDelta = new Vector2(3.7f, .6f);
        if (ScrapUiTheme.Heading) label.font = ScrapUiTheme.Heading;
        label.fontSize = 2.8f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.text = value;
        return label.transform;
    }

    private void OnDestroy()
    {
        if (steel) Destroy(steel);
        if (amber) Destroy(amber);
        if (teal) Destroy(teal);
    }
}
