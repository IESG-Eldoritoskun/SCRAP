using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.AI;

internal sealed class ScrapFieldJobs : MonoBehaviour
{
    internal const float RelayCost = 12f;
    internal const float RelayWindow = 26f;
    internal const float ScanDuration = 35f;
    private const float ScanRadius = 11.5f;
    private const float QuarryRadius = 55f;
    private const float BackupAt = 8f;
    private static readonly Vector3 PineWest = new(-129, 0, 86);
    private static readonly Vector3 PineEast = new(-94, 0, 87);
    private static readonly Vector3 QuarryConsole = new(378, 0, 236);
    private static readonly Vector3 QuarryHandoff = new(320, 0, 232);

    private readonly Transform[] relays = new Transform[2];
    private readonly MeshRenderer[] indicators = new MeshRenderer[2];
    private Transform scanner, receiver;
    private ScrapRobotGroup quarryPatrol;
    private ScrapRobotModules player;
    private ScrapBattery battery;
    private ScrapRobotProgression inventory;
    private Material metal, amber, teal;
    private ScrapPineRefuge pineRefuge;
    private int relayMask, scanStage;
    private float scannedSeconds, relaySeconds, nextAlert;
    private ScrapDroneEnemy scanBackup;
    private ScrapEnemyVitality scanBackupVitality;
    private bool scanBackupCalled, scanBackupDefeated;
    private bool RelaysPending => relayMask == 1 || relayMask == 2;

    private bool Unlocked => ScrapSaveSystem.Active && ScrapSaveSystem.Active.IsReady &&
        ScrapWorkshopStory.Active && ScrapWorkshopStory.Active.CurrentStep >= ScrapWorkshopStory.Step.Complete;

    private void Start()
    {
        Terrain terrain = null;
        foreach (var candidate in Terrain.activeTerrains)
            if (candidate.gameObject.scene == gameObject.scene) { terrain = candidate; break; }
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!terrain || !shader) return;

        metal = CreateMaterial(shader, new Color(.16f, .21f, .24f));
        amber = CreateMaterial(shader, new Color(.95f, .55f, .15f), .30f);
        teal = CreateMaterial(shader, new Color(.15f, .83f, .65f), .45f);
        relays[0] = Place(terrain, PineWest, "RELÉ OESTE", out indicators[0]);
        relays[1] = Place(terrain, PineEast, "RELÉ ESTE", out indicators[1]);
        scanner = Place(terrain, QuarryConsole, "ESCÁNER DE LA CANTERA", out _);
        receiver = Place(terrain, QuarryHandoff, "ENTREGA DE DATOS", out _);
        pineRefuge = new ScrapPineRefuge(transform, terrain, metal, amber, teal);
        foreach (var group in GetComponentsInChildren<ScrapRobotGroup>(true))
            if (group.hostile && Near(group.transform.position, scanner.position, 25f))
            {
                quarryPatrol = group;
                break;
            }
        RefreshVisuals();
    }

    private void Update()
    {
        if (!scanner) return;
        RefreshVisuals();
        pineRefuge.UpdateLighting();
        if (!Unlocked) return;
        if (!player)
        {
            var save = ScrapSaveSystem.Active;
            player = save.GetComponent<ScrapRobotModules>();
            battery = save.GetComponent<ScrapBattery>();
            inventory = save.GetComponent<ScrapRobotProgression>();
        }
        if (!player || !battery || !inventory || player.BlocksGameplayInput) return;

        var position = player.transform.position;
        if (Application.isFocused && ScrapInput.Available && ScrapInput.Pressed(UnityEngine.InputSystem.Key.E))
            Interact(position);

        UpdateRelayTimer(position, Time.deltaTime);
        UpdateQuarry(position, Time.deltaTime);
    }

    private void UpdateRelayTimer(Vector3 position, float seconds)
    {
        if (!RelaysPending || (!Near(position, relays[0].position, 60f) && !Near(position, relays[1].position, 60f))) return;
        relaySeconds = Mathf.Max(0f, relaySeconds - seconds);
        if (relaySeconds > 0f) return;
        relayMask = 0;
        player.ShowWorldNotice("SINCRONIZACIÓN PERDIDA · Vuelve a activar los dos relés.");
        RefreshVisuals();
        ScrapSaveSystem.Active.SaveNow();
    }

    private void UpdateQuarry(Vector3 position, float seconds)
    {
        bool active = scanStage == 1 && Near(position, scanner.position, QuarryRadius);
        if (!active)
        {
            if (scanBackup && scanBackup.gameObject.activeSelf) scanBackup.gameObject.SetActive(false);
            return;
        }
        if (Near(position, scanner.position, ScanRadius)) AdvanceScan(position, seconds);
        else scannedSeconds = Mathf.Max(0f, scannedSeconds - .75f * seconds);
        if (scanStage != 1) return;

        if (!scanBackupCalled && scannedSeconds >= BackupAt)
        {
            scanBackupCalled = true;
            player.ShowWorldNotice("REFUERZO EN CAMINO · Busca cobertura cerca del escáner.");
        }
        if (Time.time >= nextAlert)
        {
            if (scanBackupCalled && !scanBackupDefeated && !scanBackup) PrepareScanBackup();
            if (quarryPatrol) quarryPatrol.ReportContact(position);
            if (!scanBackupDefeated && scanBackup && !scanBackupVitality.IsDefeated)
            {
                if (!scanBackup.gameObject.activeSelf) scanBackup.gameObject.SetActive(true);
                scanBackup.Alert(position);
            }
            nextAlert = Time.time + .65f;
        }
    }

    private void PrepareScanBackup()
    {
        if (!quarryPatrol) return;
        var template = quarryPatrol.GetComponentInChildren<ScrapDroneEnemy>(true);
        if (!template) return;
        var agent = template.GetComponent<NavMeshAgent>();
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        var approach = scanner.position + new Vector3(12f, 0f, -10f);
        if (!NavMesh.SamplePosition(approach, out var spawn, 8f, filter)) return;

        var staging = new GameObject("Refuerzo de la cantera");
        staging.SetActive(false);
        staging.transform.SetParent(transform, false);
        scanBackup = Instantiate(template, spawn.position, Quaternion.identity, staging.transform);
        scanBackup.gameObject.SetActive(false);
        scanBackup.group = null;
        scanBackup.patrolPoints = new[] { spawn.position };
        scanBackup.chaseSpeed = 3.7f;
        scanBackup.batteryDamage = 6f;
        scanBackup.attackInterval = 1.05f;
        scanBackup.leashDistance = QuarryRadius + 15f;
        scanBackup.loseDistance = QuarryRadius + 15f;
        foreach (var id in scanBackup.GetComponentsInChildren<ScrapPersistentId>(true)) id.id = "";
        scanBackupVitality = scanBackup.GetComponent<ScrapEnemyVitality>();
        scanBackupVitality.GrantsLoot = false;
        staging.SetActive(true);
        scanBackup.gameObject.SetActive(true);
    }

    private void AdvanceScan(Vector3 position, float seconds)
    {
        scannedSeconds = Mathf.Min(scannedSeconds + seconds, ScanDuration);
        if (scannedSeconds < ScanDuration) return;
        scanStage = 2;
        if (scanBackup && scanBackup.gameObject.activeSelf) scanBackup.gameObject.SetActive(false);
        player.ShowWorldNotice("DESCARGA LISTA · Entrega los datos en la baliza del oeste.");
        ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Confirm);
        ScrapSaveSystem.Active.SaveNow();
    }

    private void Interact(Vector3 position)
    {
        int relay = FindRelay(position);
        if (relay >= 0)
        {
            if (battery.Energy <= RelayCost || !battery.TrySpend(RelayCost))
            {
                player.ShowWorldNotice("BATERÍA INSUFICIENTE · La estación del Pinar está cerca.");
                return;
            }
            relayMask |= 1 << relay;
            if (relayMask == 3)
            {
                inventory.Add(inventory.Find(ScrapItemKind.Capacity, ScrapRarity.Rare));
                player.ShowWorldNotice("PINAR REACTIVADO · Luces y recarga en servicio. Recibiste una celda rara.");
                ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Success);
            }
            else
            {
                relaySeconds = RelayWindow;
                player.ShowWorldNotice($"PRIMER RELÉ ACTIVO · Tienes {RelayWindow:0} s para activar el otro.");
            }
            if (!RelaysPending) relaySeconds = 0f;
            RefreshVisuals();
            ScrapSaveSystem.Active.SaveNow();
        }
        else if (scanStage == 0 && Near(position, scanner.position, 2.8f))
        {
            scanStage = 1;
            player.ShowWorldNotice("DESCARGA INICIADA · Al alejarte, pierdes progreso. Busca cobertura cerca del escáner.");
            ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Confirm);
            ScrapSaveSystem.Active.SaveNow();
        }
        else if (scanStage == 2 && Near(position, receiver.position, 2.8f))
        {
            scanStage = 3;
            inventory.Add(inventory.Find(ScrapItemKind.AbilityCore, ScrapRarity.Rare));
            player.ShowWorldNotice("DATOS ENTREGADOS · Núcleo de habilidad raro en tu inventario.");
            ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Success);
            RefreshVisuals();
            ScrapSaveSystem.Active.SaveNow();
        }
    }

    internal string Prompt(Vector3 position)
    {
        if (!scanner || !Unlocked) return "";
        if (FindRelay(position) >= 0) return $"E · Reactivar relé ({RelayCost:0} de batería)";
        if (scanStage == 0 && Near(position, scanner.position, 2.8f)) return "E · Iniciar descarga de datos";
        if (scanStage == 2 && Near(position, receiver.position, 2.8f)) return "E · Entregar datos";
        return "";
    }

    internal ScrapMissionStatus Status(ScrapMissionId id)
    {
        bool pine = id == ScrapMissionId.PineRelay;
        if (pine ? relayMask == 3 : scanStage == 3) return ScrapMissionStatus.Completed;
        if (!scanner || !Unlocked) return ScrapMissionStatus.Locked;
        return (pine ? relayMask == 0 : scanStage == 0) ? ScrapMissionStatus.Available : ScrapMissionStatus.InProgress;
    }

    internal ScrapObjectiveGuidance Objective(ScrapMissionId id, Vector3 origin)
    {
        if (id == ScrapMissionId.PineRelay)
        {
            int relay = (relayMask & 1) != 0 ||
                relayMask == 0 && (origin - relays[1].position).sqrMagnitude < (origin - relays[0].position).sqrMagnitude ? 1 : 0;
            string details = RelaysPending
                ? $"{Mathf.CeilToInt(relaySeconds)} s para activar el otro. E · {RelayCost:0} de batería."
                : $"Activa los dos en {RelayWindow:0} s. E · {RelayCost:0} de batería por relé.";
            return new ScrapObjectiveGuidance("Sincroniza los relés", details,
                "Refugio del Pinar", relays[relay].position, true, origin);
        }
        if (scanStage == 2)
            return new ScrapObjectiveGuidance("Entrega los datos", "Lleva los datos a la baliza junto a la recarga del oeste. Pulsa E al llegar.",
                "Cantera Olvidada", receiver.position, true, origin);
        int remaining = Mathf.Max(1, Mathf.CeilToInt(ScanDuration - scannedSeconds));
        string instruction = scanStage == 0 ? "Pulsa E en el escáner." :
            Near(origin, scanner.position, ScanRadius)
                ? remaining + " s restantes. Quédate cerca del escáner y esquiva a la patrulla."
                : Near(origin, scanner.position, QuarryRadius)
                    ? "Perdiendo progreso. Vuelve al escáner. Quedan " + remaining + " s."
                    : "Descarga en pausa. Vuelve al escáner para continuar.";
        return new ScrapObjectiveGuidance(scanStage == 0 ? "Activa el escáner" : "Defiende la descarga", instruction,
            "Cantera Olvidada", scanner.position, true, origin);
    }

    internal ScrapSaveData.FieldJobs Export() =>
        new()
        {
            relayMask = relayMask, relaySeconds = relaySeconds, scanStage = scanStage, scannedSeconds = scannedSeconds,
            scanBackupCalled = scanBackupCalled, scanBackupDefeated = scanBackupDefeated || (scanBackupVitality && scanBackupVitality.IsDefeated)
        };

    internal void Restore(ScrapSaveData.FieldJobs state)
    {
        relayMask = (state?.relayMask ?? 0) & 3;
        float savedRelaySeconds = state?.relaySeconds ?? 0f;
        relaySeconds = !RelaysPending ? 0f : savedRelaySeconds > 0f ? Mathf.Min(savedRelaySeconds, RelayWindow) : RelayWindow;
        scanStage = Mathf.Clamp(state?.scanStage ?? 0, 0, 3);
        scanBackupCalled = state?.scanBackupCalled ?? false;
        scanBackupDefeated = state?.scanBackupDefeated ?? false;
        if (scanBackup)
        {
            scanBackup.gameObject.SetActive(false);
            Destroy(scanBackup.transform.parent.gameObject);
            scanBackup = null;
            scanBackupVitality = null;
        }
        scannedSeconds = Mathf.Clamp(state?.scannedSeconds ?? 0, 0, ScanDuration);
        if (scanner) RefreshVisuals();
    }

    private int FindRelay(Vector3 position)
    {
        for (int i = 0; i < relays.Length; i++)
            if ((relayMask & (1 << i)) == 0 && Near(position, relays[i].position, 2.8f)) return i;
        return -1;
    }

    private void RefreshVisuals()
    {
        pineRefuge.SetPowered(relayMask == 3);
        bool visible = Unlocked;
        for (int i = 0; i < relays.Length; i++)
        {
            SetVisible(relays[i], visible);
            var color = (relayMask & (1 << i)) == 0 ? amber : teal;
            if (indicators[i].sharedMaterial != color) indicators[i].sharedMaterial = color;
        }
        SetVisible(scanner, visible && scanStage < 3);
        SetVisible(receiver, visible && scanStage >= 2);
    }

    private static void SetVisible(Transform prop, bool visible)
    {
        if (prop.gameObject.activeSelf != visible) prop.gameObject.SetActive(visible);
    }

    private static bool Near(Vector3 a, Vector3 b, float range) => (a - b).sqrMagnitude <= range * range;

    private Transform Place(Terrain terrain, Vector3 point, string title, out MeshRenderer indicator)
    {
        point.y = terrain.transform.position.y + terrain.SampleHeight(point);
        var post = new GameObject(title).transform;
        post.SetParent(transform, false);
        post.position = point;
        Cube(post, new Vector3(0, .55f, 0), new Vector3(.48f, 1.1f, .48f), metal);
        indicator = Cube(post, new Vector3(0, 1.13f, 0), new Vector3(.66f, .18f, .56f), amber);
        var label = new GameObject("Rótulo", typeof(RectTransform)).AddComponent<TextMeshPro>();
        label.transform.SetParent(post, false);
        label.transform.localPosition = new Vector3(0, 1.48f, -.32f);
        label.rectTransform.sizeDelta = new Vector2(3.4f, .48f);
        if (ScrapUiTheme.Heading) label.font = ScrapUiTheme.Heading;
        label.fontSize = 2.5f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = ScrapUiTheme.Text;
        label.text = title;
        return post;
    }

    internal static MeshRenderer Cube(Transform parent, Vector3 position, Vector3 size, Material material)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = size;
        cube.GetComponent<Collider>().enabled = false;
        var renderer = cube.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    private static Material CreateMaterial(Shader shader, Color color, float emission = 0f)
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

    private void OnDestroy()
    {
        if (metal) Destroy(metal);
        if (amber) Destroy(amber);
        if (teal) Destroy(teal);
    }
}
