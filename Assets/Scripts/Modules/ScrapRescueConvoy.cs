using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

internal sealed class ScrapRescueConvoy : MonoBehaviour
{
    private enum Route { None, Avenue, Service }
    private const string Area = "Taller / Refugio del Pinar";
    internal const float GateCost = 14f;
    private const float EscortRange = 16f;
    private const float AmbushLength = 25f;
    private static readonly Vector3 Refuge = new(-114, 0, 93);

    private sealed class Raider
    {
        public ScrapEnemyVitality Body;
        public LineRenderer Beam;
        public float ReadyAt, FireAt;
        public Vector3 Aim;
    }

    private sealed class Course
    {
        public readonly Vector3[] Points;
        public readonly float[] Stops;
        public float Length => Stops[^1];
        public float Ambush => Length * .57f;
        public Course(List<Vector3> points)
        {
            Points = points.ToArray();
            Stops = new float[Points.Length];
            for (int i = 1; i < Points.Length; i++)
                Stops[i] = Stops[i - 1] + Vector3.Distance(Points[i - 1], Points[i]);
        }
        public Vector3 Point(float distance)
        {
            for (int i = 1; i < Stops.Length; i++)
                if (distance <= Stops[i])
                    return Vector3.Lerp(Points[i - 1], Points[i], Mathf.InverseLerp(Stops[i - 1], Stops[i], distance));
            return Points[^1];
        }
    }

    private readonly Course[] courses = new Course[2];
    private readonly Raider[] raiders = new Raider[2];
    private readonly RaycastHit[] hits = new RaycastHit[32];
    private readonly RaycastHit[] roadHits = new RaycastHit[12];
    private Terrain terrain;
    private Transform pickup, carrier, arrival, gate;
    private ScrapRobotVisualMotion carrierMotion, scoutTemplate;
    private ScrapRobotModules modules;
    private ScrapFirstPersonPlayer player;
    private CharacterController playerBody;
    private ScrapBattery battery;
    private ScrapRobotIntegrity integrity;
    private ScrapRobotProgression inventory;
    private ScrapCombatAbilities combat;
    private Material metal, amber, teal, trail, beam;
    private Mesh serviceTrack;
    private Route route;
    private float distance, condition = 100f;
    private float[] savedRaiderHealth;
    private bool complete, ambushActive, announcedAmbush;

    private bool Ready => carrier && ScrapSaveSystem.Active && ScrapSaveSystem.Active.IsReady &&
        ScrapWorkshopStory.Active && ScrapWorkshopStory.Active.CurrentStep >= ScrapWorkshopStory.Step.Complete;
    internal ScrapMissionStatus Status => complete ? ScrapMissionStatus.Completed : !Ready ? ScrapMissionStatus.Locked :
        route == Route.None ? ScrapMissionStatus.Available : ScrapMissionStatus.InProgress;
    private Course Current => courses[(int)route - 1];
    private bool AtRefuge => route != Route.None && distance >= Current.Length;
    private bool InAmbush => distance >= Current.Ambush && distance < Current.Ambush + AmbushLength;

    private void Start()
    {
        foreach (var candidate in Terrain.activeTerrains)
            if (candidate.gameObject.scene == gameObject.scene) { terrain = candidate; break; }
        var world = GetComponent<ScrapHybridWorld>();
        if (!terrain || world.RoutePoints.Length < 6 || world.RoutePoints[1].Length < 13) return;

        ScrapRobotVisualMotion transporter = null;
        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var model in root.GetComponentsInChildren<ScrapRobotVisualMotion>(true))
        {
            if (!transporter && model.kind == ScrapRobotVisualMotion.Kind.Transporter) transporter = model;
            if (!scoutTemplate && model.kind == ScrapRobotVisualMotion.Kind.Scout) scoutTemplate = model;
        }

        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (!transporter || !scoutTemplate || !lit || !unlit) return;
        metal = Material(lit, new Color(.17f, .21f, .23f));
        amber = Material(lit, new Color(.87f, .48f, .13f), .25f);
        teal = Material(lit, new Color(.14f, .75f, .64f), .45f);
        trail = Material(lit, new Color(.28f, .29f, .19f));
        beam = new Material(Shader.Find("Sprites/Default") ?? unlit);

        var road = world.RoutePoints[1];
        // The original road crosses the expanded workshop. Join it past the loading yard.
        var departure = new Vector3(31, 0, 32);
        var avenue = new List<Vector3> { departure, new(9, 0, 32), new(-9, 0, 25) };
        for (int i = road.Length - 13; i >= 0; i--) avenue.Add(road[i]);
        var service = new List<Vector3> { departure, new(10, 0, 36), new(-18, 0, 43),
            new(-34, 0, 47.3f), new(-44, 0, 46), new(-68, 0, 57), new(-91, 0, 64), road[0] };
        int serviceTrailEnd = service.Count - 1;
        avenue.AddRange(world.RoutePoints[5]);
        service.AddRange(world.RoutePoints[5]);
        avenue.Add(Refuge);
        service.Add(Refuge);
        courses[0] = new Course(avenue);
        courses[1] = new Course(service);
        BuildTrail(service, serviceTrailEnd);

        var start = avenue[0];
        pickup = Place("Puesto del convoy", start + new Vector3(2, 0, -4.2f));
        Post(pickup, "CONVOY DE RESCATE", amber);
        arrival = Place("Recepción del Pinar", Refuge + new Vector3(-2, 0, 1.8f));
        Post(arrival, "ENTREGA DEL CONVOY", teal);
        var gateDirection = (service[2] - service[1]).normalized;
        var gatePoint = Vector3.Lerp(service[1], service[2], .28f);
        var frame = Place("Acceso de mantenimiento", gatePoint);
        frame.rotation = Quaternion.LookRotation(gateDirection);
        foreach (float x in new[] { -1.85f, 1.85f })
            Box(frame, new Vector3(x, 1.15f, 0), new Vector3(.22f, 2.3f, .28f), metal);
        gate = new GameObject("Compuerta del convoy").transform;
        gate.SetParent(frame, false);
        Box(gate, new Vector3(0, 1.05f, 0), new Vector3(3.5f, 1.8f, .22f), metal, true);
        Box(gate, new Vector3(0, 1.69f, -.14f), new Vector3(3.5f, .14f, .08f), amber);

        carrier = Place("Transportador de rescate", start);
        carrier.gameObject.SetActive(false);
        carrierMotion = CloneModel(transporter, carrier);
        Box(carrier, new Vector3(0, 1.13f, -.20f), new Vector3(.73f, .37f, .63f), metal);
        Box(carrier, new Vector3(0, 1.34f, -.20f), new Vector3(.67f, .09f, .55f), teal);

        var coverCourse = courses[0];
        for (int i = 0; i < 2; i++)
        {
            float mark = coverCourse.Ambush + 4f + i * 10f;
            var point = coverCourse.Point(mark);
            var direction = (coverCourse.Point(mark + 1f) - point).normalized;
            var cover = Place("Cobertura del convoy", point + Vector3.Cross(Vector3.up, direction) * (i == 0 ? 4.9f : -4.9f));
            cover.rotation = Quaternion.LookRotation(direction);
            Box(cover, new Vector3(0, .59f, 0), new Vector3(1.35f, 1.18f, 2.4f), metal, true);
        }
        RefreshWorld();
    }

    private void Update()
    {
        if (!carrier) return;
        RefreshWorld();
        if (!Ready || complete) return;
        if (!player)
        {
            var save = ScrapSaveSystem.Active;
            player = save.GetComponent<ScrapFirstPersonPlayer>();
            modules = save.GetComponent<ScrapRobotModules>();
            playerBody = save.GetComponent<CharacterController>();
            battery = save.GetComponent<ScrapBattery>();
            integrity = save.GetComponent<ScrapRobotIntegrity>();
            inventory = save.GetComponent<ScrapRobotProgression>();
            combat = save.GetComponent<ScrapCombatAbilities>();
        }
        if (!player || !player.enabled || modules.BlocksGameplayInput || integrity.IsDead) { PauseEscort(); return; }

        if (Application.isFocused && ScrapInput.Available)
        {
            if (route == Route.None && Near(player.transform.position, pickup.position, 4f))
            {
                if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.Digit1) || ScrapInput.Pressed(UnityEngine.InputSystem.Key.Numpad1)) Depart(Route.Avenue);
                else if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.Digit2) || ScrapInput.Pressed(UnityEngine.InputSystem.Key.Numpad2)) Depart(Route.Service);
            }
            else if (AtRefuge && Near(player.transform.position, arrival.position, 3.2f) && ScrapInput.Pressed(UnityEngine.InputSystem.Key.E))
                Deliver();
        }

        Advance(player.transform.position, Time.deltaTime);
    }

    private void Depart(Route selected)
    {
        if (route != Route.None || complete) return;
        if (selected == Route.Service && (battery.Energy <= GateCost || !battery.TrySpend(GateCost)))
        {
            modules.ShowWorldNotice("BATERÍA INSUFICIENTE · Puedes tomar la avenida con 1.");
            return;
        }

        route = selected;
        distance = 0f;
        PlaceCarrier(Current);
        condition = 100f;
        announcedAmbush = false;
        savedRaiderHealth = null;
        RefreshWorld();
        modules.ShowWorldNotice("CONVOY EN MARCHA · Acompaña al transportador. Si te alejas, esperará.");
        ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Confirm);
        var missions = GetComponent<ScrapHybridWorld>().Missions;
        if (missions.Tracked == ScrapMissionId.RescueConvoy) ScrapSaveSystem.Active.SaveNow();
        else missions.Follow(ScrapMissionId.RescueConvoy);
    }

    private void Advance(Vector3 position, float seconds)
    {
        if (route == Route.None || complete || AtRefuge || !Near(position, carrier.position, EscortRange))
        {
            PauseEscort();
            return;
        }

        bool threatened = InAmbush;
        if (threatened)
        {
            if (!ambushActive) BeginAmbush();
            foreach (var raider in raiders)
            {
                if (route == Route.None) return;
                if (raider != null) UpdateRaider(raider, Time.time);
            }
        }

        if (route == Route.None) return;
        bool incoming = threatened && Array.Exists(raiders, r => r != null && !r.Body.IsDefeated);
        float speed = incoming ? 1.8f : route == Route.Service ? 3.7f : 2.7f;
        var previous = carrier.position;
        distance = Mathf.Min(Current.Length, distance + speed * seconds);
        PlaceCarrier(Current);
        carrierMotion.ManualVelocity = seconds > 0f ? (carrier.position - previous) / seconds : Vector3.zero;

        if (ambushActive && !InAmbush)
        {
            ClearAmbush();
            modules.ShowWorldNotice("EMBOSCADA SUPERADA · Sigue hasta el Refugio del Pinar.");
            ScrapSaveSystem.Active.SaveNow();
        }
        if (AtRefuge)
        {
            PauseEscort();
            RefreshWorld();
            modules.ShowWorldNotice("CONVOY A SALVO · Pulsa E en el puesto para entregar la batería.");
            ScrapSaveSystem.Active.SaveNow();
        }
    }

    private void BeginAmbush()
    {
        ambushActive = true;
        var course = Current;
        int count = route == Route.Avenue ? 2 : 1;
        for (int i = 0; i < count; i++)
        {
            var body = Place("Vigía de la emboscada", course.Point(course.Ambush));
            body.position = RaiderPosition(course, i);
            body.gameObject.SetActive(false);
            var vitality = body.gameObject.AddComponent<ScrapEnemyVitality>();
            vitality.maximum = 48f;
            vitality.GrantsLoot = false;
            var collider = body.gameObject.AddComponent<SphereCollider>();
            collider.center = Vector3.up * 1.05f;
            collider.radius = .73f;
            CloneModel(scoutTemplate, body);
            var line = body.gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = beam;
            line.positionCount = 2;
            line.enabled = false;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            raiders[i] = new Raider { Body = vitality, Beam = line, ReadyAt = Time.time + .65f + i * 1.2f };
            body.gameObject.SetActive(true);
            if (savedRaiderHealth != null && i < savedRaiderHealth.Length)
                vitality.Restore(savedRaiderHealth[i], savedRaiderHealth[i] > 0f);
        }
        savedRaiderHealth = null;
        if (announcedAmbush) return;
        announcedAmbush = true;
        modules.ShowWorldNotice("¡EMBOSCADA! · Protege el transportador. Instala una barrera o atrae el fuego.");
        ScrapCombatFeedback.Sound("shield", carrier.position, false, .34f);
        ScrapSaveSystem.Active.SaveNow();
    }

    private Vector3 RaiderPosition(Course course, int index)
    {
        float mark = course.Ambush + 8f + index * 6f;
        var center = course.Point(mark);
        var forward = (course.Point(mark + 1f) - center).normalized;
        var side = Vector3.Cross(Vector3.up, forward) * (index == 0 ? 1f : -1f);
        var fallback = Ground(center + side * 7.5f, .6f);
        var beginning = CarrierGround(course.Point(course.Ambush)) + Vector3.up * .95f;
        var middle = CarrierGround(course.Point(course.Ambush + 12f)) + Vector3.up * .95f;
        foreach (float lift in new[] { .15f, .65f, 1.1f })
        foreach (float setback in new[] { 7.5f, 5.5f, 10f, 3.8f })
        {
            var position = Ground(center + side * setback, lift);
            var muzzle = position + Vector3.up * 1.15f;
            if (!Trace(muzzle, beginning, null, out _) && !Trace(muzzle, middle, null, out _))
                return position;
        }
        return fallback;
    }

    private void UpdateRaider(Raider raider, float now)
    {
        if (raider.Body.IsDefeated) return;
        if (raider.Body.IsStunned)
        {
            raider.FireAt = 0f;
            raider.Beam.enabled = false;
            raider.ReadyAt = now + .5f;
            return;
        }
        var body = raider.Body.transform;
        var muzzle = body.position + Vector3.up * 1.15f;
        var cargo = carrier.position + Vector3.up * .95f;
        var targetPlayer = playerBody.bounds.center;


        if (raider.FireAt > 0f)
        {
            if (now < raider.FireAt) return;
            var collider = Trace(muzzle, raider.Aim, body, out Vector3 impact);
            DrawBeam(raider.Beam, muzzle, impact, new Color(1f, .25f, .10f), .095f);
            ScrapCombatFeedback.Sound("rifle", muzzle, false, .19f);
            raider.FireAt = 0f;
            raider.ReadyAt = now + 1.35f;
            var shield = collider ? collider.GetComponent<ScrapBarrierPanel>() : null;
            if (shield) shield.Absorb(16f, impact);
            else if (collider && collider.transform.IsChildOf(player.transform))
                integrity.TakeDamage(12f, muzzle);
            else if (!collider && Near(raider.Aim, cargo, 3.1f))
                DamageCarrier(16f);
            return;
        }

        if (now < raider.ReadyAt)
        {
            if (now > raider.ReadyAt - 1.19f) raider.Beam.enabled = false;
            return;
        }

        bool lure = (!combat || !combat.IsCloaked) && Near(muzzle, targetPlayer, 12f) &&
            (targetPlayer - muzzle).sqrMagnitude < (cargo - muzzle).sqrMagnitude &&
            Trace(muzzle, targetPlayer, body, out var _) == playerBody;
        raider.Aim = lure ? targetPlayer : cargo;
        raider.FireAt = now + 1.1f;
        var facing = raider.Aim - muzzle;
        facing.y = 0f;
        if (facing.sqrMagnitude > .001f) body.rotation = Quaternion.LookRotation(facing);
        Trace(muzzle, raider.Aim, body, out Vector3 warningEnd);
        DrawBeam(raider.Beam, muzzle, warningEnd, new Color(1f, .64f, .18f), .035f);
        ScrapCombatFeedback.Sound("moduleon", muzzle, false, .15f);
    }

    private Collider Trace(Vector3 origin, Vector3 target, Transform source, out Vector3 impact)
    {
        var delta = target - origin;
        float nearest = delta.magnitude + .3f;
        int count = Physics.RaycastNonAlloc(origin, delta.normalized, hits, nearest, ~0, QueryTriggerInteraction.Ignore);
        Collider closest = null;
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (hit.collider == null || hit.distance >= nearest || (source && hit.transform.IsChildOf(source))) continue;
            closest = hit.collider;
            nearest = hit.distance;
        }
        impact = closest ? origin + delta.normalized * nearest : target;
        return closest;
    }

    private static void DrawBeam(LineRenderer line, Vector3 from, Vector3 to, Color tint, float width)
    {
        line.startColor = line.endColor = tint;
        line.startWidth = line.endWidth = width;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.enabled = true;
    }

    private void DamageCarrier(float amount)
    {
        condition = Mathf.Max(0, condition - amount);
        if (condition > 0f)
        {
            if (condition <= 36f) modules.ShowWorldNotice($"TRANSPORTADOR EN RIESGO · Integridad {condition:0}%.");
            return;
        }
        ClearAmbush();
        route = Route.None;
        distance = 0f;
        PlaceCarrier(courses[0]);
        PauseEscort();
        condition = 100f;
        announcedAmbush = false;
        savedRaiderHealth = null;
        RefreshWorld();
        modules.ShowWorldNotice("CONVOY PERDIDO · Vuelve al puesto del Taller para intentarlo de nuevo.");
        ScrapSaveSystem.Active.SaveNow();
    }

    private void Deliver()
    {
        if (!AtRefuge || complete) return;
        var reward = inventory.Find(ScrapItemKind.AbilityCore, ScrapRarity.Rare);
        if (!reward) return;
        complete = true;
        inventory.Add(reward);
        RefreshWorld();
        modules.ShowWorldNotice("RESCATE COMPLETADO · Núcleo de habilidad raro recibido.");
        ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Success);
        ScrapSaveSystem.Active.SaveNow();
    }

    internal string Prompt(Vector3 position)
    {
        if (!Ready || complete) return "";
        if (route == Route.None && Near(position, pickup.position, 4f)) return $"1 · Avenida   2 · Servicio ({GateCost:0} batería)";
        if (AtRefuge && Near(position, arrival.position, 3.2f)) return "E · Entregar la batería del convoy";
        return "";
    }

    internal ScrapObjectiveGuidance Guidance(Vector3 origin)
    {
        if (!carrier || complete) return default;
        if (route == Route.None)
            return Target("Inicia el convoy de rescate", $"Elige 1 para la avenida o 2 para la ruta rápida ({GateCost:0} de batería).", pickup.position, origin);
        if (AtRefuge) return Target("Entrega la batería", "Pulsa E en el puesto del Pinar.", arrival.position, origin);
        string health = $"Integridad del convoy {condition:0}%. ";
        string instruction = !Near(origin, carrier.position, EscortRange) ? "Acércate para que el transportador siga." :
            InAmbush ? "Protege el transportador y avanza." : "Mantente cerca hasta llegar al Pinar.";
        return Target(InAmbush ? "Protege el convoy" : "Escolta el transportador", health + instruction, carrier.position, origin);
    }

    private static ScrapObjectiveGuidance Target(string title, string instructions, Vector3 target, Vector3 origin) =>
        new(title, instructions, Area, target, true, origin);

    internal ScrapSaveData.RescueConvoy Export()
    {
        var raiderHealth = savedRaiderHealth;
        if (ambushActive)
        {
            raiderHealth = new float[raiders.Length];
            for (int i = 0; i < raiders.Length; i++)
                if (raiders[i] != null) raiderHealth[i] = raiders[i].Body.Current;
        }
        return new ScrapSaveData.RescueConvoy
        {
            route = (int)route, distance = distance, integrity = condition, completed = complete,
            announcedAmbush = announcedAmbush, raiderHealth = raiderHealth
        };
    }

    internal void Restore(ScrapSaveData.RescueConvoy state)
    {
        ClearAmbush();
        complete = state?.completed ?? false;
        route = (Route)Mathf.Clamp(state?.route ?? 0, 0, 2);
        distance = Mathf.Max(0f, state?.distance ?? 0f);
        condition = Mathf.Clamp(state?.integrity ?? 100f, 1f, 100f);
        announcedAmbush = state?.announcedAmbush ?? false;
        savedRaiderHealth = state?.raiderHealth;
        if (carrier) PlaceCarrier(route == Route.None ? courses[0] : Current);
        RefreshWorld();
    }

    private void PauseEscort()
    {
        if (carrierMotion) carrierMotion.ManualVelocity = Vector3.zero;
        foreach (var raider in raiders)
        {
            if (raider == null || !raider.Beam.enabled && raider.FireAt == 0f) continue;
            raider.FireAt = 0f;
            raider.Beam.enabled = false;
            raider.ReadyAt = Time.time + .75f;
        }
    }

    private void ClearAmbush()
    {
        ambushActive = false;
        for (int i = 0; i < raiders.Length; i++)
        {
            if (raiders[i] == null) continue;
            raiders[i].Body.gameObject.SetActive(false);
            Destroy(raiders[i].Body.gameObject);
            raiders[i] = null;
        }
    }

    private void RefreshWorld()
    {
        if (!carrier) return;
        bool visible = Ready && !complete;
        Show(pickup, visible && route == Route.None);
        Show(arrival, visible && AtRefuge);
        Show(gate, visible && route != Route.Service);
        if (visible && !carrier.gameObject.activeSelf)
        {
            PlaceCarrier(route == Route.None ? courses[0] : Current);
            carrierMotion.ManualVelocity = Vector3.zero;
        }
        Show(carrier, visible);
    }

    private static void Show(Transform part, bool visible)
    {
        if (part.gameObject.activeSelf != visible) part.gameObject.SetActive(visible);
    }

    private void PlaceCarrier(Course course)
    {
        var point = course.Point(distance);
        var heading = course.Point(Mathf.Min(course.Length, distance + 1.5f)) -
            course.Point(Mathf.Max(0f, distance - 1.5f));
        if (heading.sqrMagnitude < .01f) return;
        carrier.SetPositionAndRotation(CarrierGround(point), Quaternion.LookRotation(heading));
    }

    private Vector3 CarrierGround(Vector3 point)
    {
        point = Ground(point);
        int count = Physics.RaycastNonAlloc(point + Vector3.up * 1.5f, Vector3.down, roadHits, 1.7f,
            ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = roadHits[i];
            if (hit.normal.y < .55f || hit.point.y <= point.y ||
                hit.collider.name is not ("Asfalto continuo" or "Calzada continua" or "Camino de concreto")) continue;
            point.y = hit.point.y;
        }
        return point + Vector3.up * .13f;
    }

    private static bool Near(Vector3 a, Vector3 b, float range) => (a - b).sqrMagnitude <= range * range;

    private static ScrapRobotVisualMotion CloneModel(ScrapRobotVisualMotion template, Transform owner)
    {
        var model = Instantiate(template, owner, false);
        model.transform.localPosition = template.transform.localPosition;
        model.transform.localRotation = template.transform.localRotation;
        model.transform.localScale = template.transform.localScale;
        foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        return model;
    }

    private Vector3 Ground(Vector3 point, float offset = 0f)
    {
        point.y = terrain.transform.position.y + terrain.SampleHeight(point) + offset;
        return point;
    }

    private Transform Place(string label, Vector3 point)
    {
        var prop = new GameObject(label).transform;
        prop.SetParent(transform, false);
        prop.position = Ground(point);
        return prop;
    }

    private void Post(Transform prop, string title, Material color)
    {
        Box(prop, new Vector3(0, .65f, 0), new Vector3(.18f, 1.3f, .18f), metal);
        Box(prop, new Vector3(0, 1.48f, 0), new Vector3(2.7f, .56f, .13f), metal);
        Box(prop, new Vector3(0, 1.79f, 0), new Vector3(2.7f, .06f, .13f), color);
        var label = new GameObject("Rótulo", typeof(RectTransform)).AddComponent<TextMeshPro>();
        label.transform.SetParent(prop, false);
        label.transform.localPosition = new Vector3(0, 1.48f, -.075f);
        label.rectTransform.sizeDelta = new Vector2(2.55f, .5f);
        if (ScrapUiTheme.Heading) label.font = ScrapUiTheme.Heading;
        label.fontSize = 2.35f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = ScrapUiTheme.Text;
        label.text = title;
    }

    private static void Box(Transform parent, Vector3 center, Vector3 size, Material material, bool solid = false)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.transform.SetParent(parent, false);
        box.transform.localPosition = center;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        box.GetComponent<Collider>().enabled = solid;
    }

    private void BuildTrail(List<Vector3> routePoints, int end)
    {
        var verts = new List<Vector3>();
        var triangles = new List<int>();
        for (int i = 2; i <= end; i++)
        {
            var a = routePoints[i - 1];
            var b = routePoints[i];
            var edge = Vector3.Cross(Vector3.up, (b - a).normalized) * 1.5f;
            int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / 2f);
            for (int j = 0; j <= steps; j++)
            {
                var point = Vector3.Lerp(a, b, (float)j / steps);
                int index = verts.Count;
                verts.Add(transform.InverseTransformPoint(Ground(point - edge, .065f)));
                verts.Add(transform.InverseTransformPoint(Ground(point + edge, .065f)));
                if (j == 0) continue;
                triangles.AddRange(new[] { index - 2, index, index - 1, index - 1, index, index + 1 });
            }
        }
        var mesh = new GameObject("Senda de servicio del convoy", typeof(MeshFilter), typeof(MeshRenderer));
        mesh.transform.SetParent(transform, false);
        serviceTrack = new Mesh { name = "Senda de servicio del convoy" };
        serviceTrack.SetVertices(verts);
        serviceTrack.SetTriangles(triangles, 0);
        serviceTrack.RecalculateNormals();
        mesh.GetComponent<MeshFilter>().sharedMesh = serviceTrack;
        mesh.GetComponent<MeshRenderer>().sharedMaterial = trail;
    }

    private static Material Material(Shader shader, Color color, float emission = 0f)
    {
        var material = new Material(shader);
        material.SetColor("_BaseColor", color);
        if (emission > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
        }
        return material;
    }

    private void OnDestroy()
    {
        if (serviceTrack) Destroy(serviceTrack);
        foreach (var material in new[] { metal, amber, teal, trail, beam })
            if (material) Destroy(material);
    }
}

