using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

internal sealed class ScrapMaintenanceHud
{
    private const float Margin = 36f;
    private const float CardGap = 28f;
    private const float ObjectiveTextWidth = 410f;
    private enum DirectionHint { None, Exit, Enter }
    private const float RoadRouteDistance = 28f;
    private static readonly Color Ink = ScrapUiTheme.Alpha(ScrapUiTheme.Panel, .97f);
    private static readonly Color Metal = ScrapUiTheme.Border;
    private static readonly Color Warm = ScrapUiTheme.Text;
    private static readonly Color Muted = ScrapUiTheme.Muted;
    private static readonly Color Amber = ScrapUiTheme.Amber;
    private static readonly Color Teal = ScrapUiTheme.Teal;

    private readonly RectTransform root, objective, prompt, vitals, equipment;
    private readonly RectTransform direction, directionArrow;
    private readonly TMP_Text directionLabel;
    private readonly NavMeshPath route = new();
    private readonly Vector3[] corners = new Vector3[64];
    private readonly RaycastHit[] bearingHits = new RaycastHit[24];
    private ScrapObjectiveGuidance trackedObjective;
    private Vector3 routeOrigin, routeDestination, nextCorner;
    private float nextRouteCheck;
    private ScrapHybridWorld routeWorld;
    private ScrapRoadGuide.StepKind roadStep;
    private float finalApproachDistance;
    private int routeFrom, routeTo;
    private DirectionHint routeHint;
    private bool hasBearing;
    private float goalHeight, instructionsHeight;
    private RectTransform expandedControls;
    private readonly TMP_Text location, goal, destination, instructions, promptKey, promptText;
    private readonly RectTransform promptKeycap;
    private readonly TMP_Text energyValue, integrityValue, autonomy, status, equipmentName, equipmentSlots, controlsHint;
    private readonly ScrapHudGraphic energyBar, integrityBar;
    private readonly ScrapItemIcon weaponIcon;
    private readonly ScrapHudGraphic flashlightIcon;
    private readonly ScrapRobotProgression progression;
    private readonly ScrapCombatAbilities combat;
    private readonly ScrapRobotModules modules;
    private ScrapAbility? equipped;
    private bool equipmentInitialized;
    private string previousTitle, previousDestination, previousInstructions, previousFallback, previousPrompt;
    private float previousPromptWidth;

    public ScrapMaintenanceHud(RectTransform canvas, ScrapMinimap minimap, ScrapBattery battery)
    {
        progression = battery.GetComponent<ScrapRobotProgression>();
        combat = battery.GetComponent<ScrapCombatAbilities>();
        modules = battery.GetComponent<ScrapRobotModules>();

        root = Rect(canvas, "Panel de mantenimiento", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        root.anchorMax = Vector2.one;

        var map = Plate(root, "Minimapa", Vector2.up, Vector2.up, new Vector2(Margin, -Margin), new Vector2(258, 306));
        if (minimap.gameObject.activeSelf)
        {
            var mapRect = minimap.rectTransform;
            mapRect.SetParent(map, false);
            Place(mapRect, Vector2.up, Vector2.up, new Vector2(15, -15), new Vector2(228, 228));
        }
        else map.gameObject.SetActive(false);
        Rule(map, new Vector2(16, -253), 226);
        Label(map, "Norte", new Vector2(217, -16), new Vector2(24, 22), 17, Warm, true).text = "N";
        location = Label(map, "Zona", new Vector2(20, -261), new Vector2(175, 35), 24, Warm, true);
        Key(map, "M", new Vector2(207, -258));

        objective = Plate(root, "Objetivo", Vector2.one, Vector2.one, new Vector2(-Margin, -Margin), new Vector2(492, 108));
        Icon(objective, ScrapHudGraphic.Shape.Diamond, new Vector2(19, -24), new Vector2(22, 22), Amber);
        goal = Label(objective, "Objetivo actual", new Vector2(54, -19), new Vector2(ObjectiveTextWidth, 80), 35, Warm, true);
        destination = Label(objective, "Destino", new Vector2(54, -55), new Vector2(ObjectiveTextWidth, 68), 24, Muted);
        instructions = Label(objective, "Instrucciones", new Vector2(54, -90), new Vector2(ObjectiveTextWidth, 180), 25, Warm);
        instructions.lineSpacing = 7;

        var top = new Vector2(.5f, 1);
        direction = Plate(root, "Rumbo al objetivo", top, top, new Vector2(0, -Margin), new Vector2(350, 68));
        direction.gameObject.AddComponent<Canvas>();
        directionArrow = Icon(direction, ScrapHudGraphic.Shape.WaypointArrow,
            new Vector2(17, -12), new Vector2(44, 44), Amber).rectTransform;
        directionArrow.pivot = new Vector2(.5f, .5f);
        directionArrow.anchoredPosition = new Vector2(39, -34);
        directionLabel = Label(direction, "Indicación", new Vector2(71, -10), new Vector2(261, 48), 28, Warm, true);
        directionLabel.alignment = TextAlignmentOptions.MidlineLeft;
        direction.gameObject.SetActive(false);

        vitals = Plate(root, "Estado del robot", Vector2.zero, Vector2.zero, new Vector2(Margin, Margin), new Vector2(575, 206));
        integrityBar = Bar(vitals, "Integridad", ScrapHudGraphic.Shape.Shield, -20, Amber, out integrityValue);
        Rule(vitals, new Vector2(24, -71), 527);
        energyBar = Bar(vitals, "Energía", ScrapHudGraphic.Shape.Battery, -83, Teal, out energyValue);
        autonomy = Label(vitals, "Autonomía", new Vector2(80, -130), new Vector2(459, 32), 26, Warm);
        status = Label(vitals, "Estado", new Vector2(80, -168), new Vector2(459, 30), 23, Muted, true);

        equipment = Plate(root, "Equipo activo", Vector2.right, Vector2.right, new Vector2(-Margin, Margin), new Vector2(395, 86));
        weaponIcon = Rect(equipment, "Icono de arma", Vector2.up, Vector2.up, new Vector2(20, -11), new Vector2(64, 53))
            .gameObject.AddComponent<ScrapItemIcon>();
        weaponIcon.raycastTarget = false;
        flashlightIcon = Icon(equipment, ScrapHudGraphic.Shape.Flashlight, new Vector2(30, -17), new Vector2(44, 42), Warm);
        equipmentName = Label(equipment, "Equipo", new Vector2(104, -12), new Vector2(267, 52), 27, Warm, true);
        equipmentName.alignment = TextAlignmentOptions.MidlineLeft;
        equipmentSlots = Label(equipment, "Accesos a módulos", new Vector2(104, -48), new Vector2(267, 32), 21, Muted);
        controlsHint = Label(root, "Ayuda", Vector2.zero, new Vector2(395, 32), 23, Warm, true);
        Place(controlsHint.rectTransform, Vector2.right, Vector2.right, new Vector2(-Margin, 142), new Vector2(395, 32));
        controlsHint.alignment = TextAlignmentOptions.Right;
        controlsHint.text = "[L] Misiones   ·   [H] Controles";

        prompt = Plate(root, "Interacción contextual", new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 79), new Vector2(400, 60));
        promptKeycap = Key(prompt, "E", new Vector2(16, -13));
        promptKey = promptKeycap.GetComponentInChildren<TMP_Text>();
        promptText = Label(prompt, "Acción", new Vector2(66, -13), new Vector2(290, 40), 28, Warm, true);
        promptText.alignment = TextAlignmentOptions.MidlineLeft;
        prompt.gameObject.SetActive(false);
    }

    public void SetVisible(bool visible) => root.gameObject.SetActive(visible);
    public void AttachReticle(RectTransform reticle) => reticle.SetParent(root, false);
    public void AttachControls(ScrapCompactHud compactHud) =>
        expandedControls = compactHud.UseMaintenanceLayout(controlsHint, equipment.rect.width, CardGap);

    public void UpdateVitals(ScrapBattery battery, ScrapRobotIntegrity integrity, string batteryStatus, Color statusColor)
    {
        float energy = battery.Fraction;
        var energyColor = battery.RecentlyDamaged || energy <= .1f ? ScrapUiTheme.Danger : energy <= .25f ? Amber : Teal;
        SetBar(energyBar, energyValue, energy, energyColor);

        float structure = integrity ? integrity.Fraction : 1;
        bool danger = integrity && (integrity.RecentlyDamaged || structure <= .25f);
        SetBar(integrityBar, integrityValue, structure, danger ? ScrapUiTheme.Danger : Amber);

        autonomy.text = battery.Energy <= 0 ? "Marcha de emergencia" :
            float.IsPositiveInfinity(battery.WalkingRange) ? "Autonomía · Sin consumo al caminar" :
            "Autonomía · " + Mathf.FloorToInt(battery.WalkingRange) + " m";
        if (battery.RecentlyDamaged || battery.IsCharging)
            status.text = battery.RecentlyDamaged ? "Batería dañada" : "Recargando batería";
        else if (danger)
        {
            status.text = structure <= .25f ? "Integridad crítica" : "Daño estructural";
            statusColor = ScrapUiTheme.Danger;
        }
        else if (integrity && integrity.IsProtected)
        {
            status.text = "Protección de reinicio";
            statusColor = Teal;
        }
        else if (energy <= .25f)
            status.text = energy <= .1f ? "Batería crítica" : "Batería baja";
        else
            status.text = batteryStatus == "SISTEMA ESTABLE" ? "" : SentenceCase(batteryStatus);
        if (battery.RecentlyDamaged || battery.IsCharging || (!danger && energy <= .25f && !(integrity && integrity.IsProtected)))
            statusColor = energyColor;
        status.color = statusColor;
    }

    public void UpdateNavigation(string zone, ScrapWorkshopStory story, string fallback, Vector3 origin)
    {
        int slash = zone.IndexOf('/');
        location.text = zone.StartsWith("EXTERIOR") || slash < 0 ? "Exterior" :
            zone.StartsWith("04") ? "Núcleo" : SentenceCase(zone.Substring(slash + 1).Trim());
        trackedObjective = ScrapMissionJournal.Guidance(story, origin);
        if (story)
        {
            var guidance = trackedObjective;
            SetObjective(guidance.Title, guidance.Destination, guidance.Instructions);
            previousFallback = null;
        }
        else if (previousFallback != fallback)
        {
            previousFallback = fallback;
            var lines = Regex.Replace(fallback, "<[^>]+>", "").Split(new[] { '\n' }, 2);
            SetObjective(lines[0], "", lines.Length > 1 ? lines[1] : "");
        }
    }

    public void UpdateDirection(Transform player)
    {
        if (!root.gameObject.activeInHierarchy || !trackedObjective.Track)
        {
            if (direction.gameObject.activeSelf) direction.gameObject.SetActive(false);
            nextRouteCheck = 0;
            roadStep = ScrapRoadGuide.StepKind.Unavailable;
            return;
        }

        if (!direction.gameObject.activeSelf) direction.gameObject.SetActive(true);
        var origin = player.position;
        var target = trackedObjective.Position;
        float distance = Mathf.Sqrt(ScrapDistrictNavigation.HorizontalSquared(origin, target));
        int from = ScrapDistrictNavigation.Find(origin);
        int to = ScrapDistrictNavigation.Find(target);
        if (from == to && distance <= 2f && Mathf.Abs(target.y - origin.y) <= 2.5f &&
            ClearBearing(player, origin, target))
        {
            directionArrow.gameObject.SetActive(false);
            SetDirectionLabel("Estás cerca");
            return;
        }

        var world = ScrapHybridWorld.Active;
        bool changed = world != routeWorld || from != routeFrom || to != routeTo ||
            (target - routeDestination).sqrMagnitude >= 2.25f;
        float now = Time.unscaledTime;
        bool onRoad = roadStep is ScrapRoadGuide.StepKind.Join or ScrapRoadGuide.StepKind.Follow;
        if (nextRouteCheck == 0 || changed || now >= nextRouteCheck &&
            (!hasBearing || routeHint == DirectionHint.Enter || routeHint == DirectionHint.Exit ||
             (origin - routeOrigin).sqrMagnitude >= (onRoad ? .64f : 1f)))
        {
            routeWorld = world;
            routeOrigin = origin;
            routeDestination = target;
            routeFrom = from;
            routeTo = to;
            PlanDirection(player, origin, target, from, to, world, changed);
            nextRouteCheck = now + .35f;
        }

        if (!hasBearing)
        {
            directionArrow.gameObject.SetActive(false);
            SetDirectionLabel(routeHint == DirectionHint.Enter || routeHint == DirectionHint.Exit
                ? "Busca el acceso" : Mathf.Abs(target.y - origin.y) > 2.5f ? "Busca otro nivel" : "Busca un paso libre");
            return;
        }

        var bearing = nextCorner - origin;
        bearing.y = 0;
        if (bearing.sqrMagnitude <= .3f)
        {
            nextRouteCheck = 0;
            directionArrow.gameObject.SetActive(false);
            SetDirectionLabel("Sigue la ruta");
            return;
        }

        Vector3 forward = player.forward;
        forward.y = 0f;
        float angle = Vector3.SignedAngle(forward, bearing, Vector3.up);
        directionArrow.gameObject.SetActive(true);
        directionArrow.localRotation = Quaternion.Euler(0, 0, -angle);
        SetDirectionLabel(Mathf.Abs(angle) >= 145f ? "Date la vuelta" :
            angle > 25f ? "Gira a la derecha" :
            angle < -25f ? "Gira a la izquierda" :
            routeHint == DirectionHint.Exit ? "Sal por la entrada" :
            routeHint == DirectionHint.Enter ? "Entra por el acceso" :
            roadStep == ScrapRoadGuide.StepKind.Join ? "Ve a la calle" :
            roadStep == ScrapRoadGuide.StepKind.Follow ? "Sigue por la calle" : "Sigue de frente");
    }

    private void PlanDirection(Transform player, Vector3 origin, Vector3 objectiveTarget, int from, int to,
        ScrapHybridWorld world, bool changed)
    {
        routeHint = DirectionHint.None;
        if (from >= 0)
        {
            roadStep = ScrapRoadGuide.StepKind.Unavailable;
            if (from == to)
            {
                hasBearing = FindLocalDirection(player, origin, objectiveTarget, out nextCorner);
                return;
            }

            routeHint = DirectionHint.Exit;
            var entrance = ScrapDistrictNavigation.Get(from);
            if (ClearBearing(player, origin, entrance.Outside))
                hasBearing = FindLocalDirection(player, origin, entrance.Outside, out nextCorner);
            else
                hasBearing = FindLocalDirection(player, origin, entrance.Inside, out nextCorner) &&
                    ScrapDistrictNavigation.HorizontalSquared(origin, nextCorner) > .3f;
            return;
        }

        var target = objectiveTarget;
        if (to >= 0)
        {
            var entrance = ScrapDistrictNavigation.Get(to);
            target = entrance.Outside;
            float approach = ScrapDistrictNavigation.HorizontalSquared(origin, entrance.Outside);
            if (approach < 64f)
            {
                roadStep = ScrapRoadGuide.StepKind.Unavailable;
                routeHint = DirectionHint.Enter;
                target = approach <= 6.25f || ClearBearing(player, origin, entrance.Inside)
                    ? entrance.Inside : entrance.Outside;
                hasBearing = FindLocalDirection(player, origin, target, out nextCorner);
                return;
            }
        }

        float distance = Mathf.Sqrt(ScrapDistrictNavigation.HorizontalSquared(origin, target));
        bool onRoad = roadStep is ScrapRoadGuide.StepKind.Join or ScrapRoadGuide.StepKind.Follow;
        bool finalApproach = !changed && roadStep == ScrapRoadGuide.StepKind.Arrive && distance < finalApproachDistance + 18f;
        var step = target;
        if (!finalApproach)
        {
            bool useRoads = world && (distance >= RoadRouteDistance || onRoad && !changed);
            roadStep = useRoads ? world.RoadGuide.GetStep(origin, target, out step) : ScrapRoadGuide.StepKind.Unavailable;
            if (roadStep == ScrapRoadGuide.StepKind.Arrive) finalApproachDistance = distance;
        }
        if (world && roadStep is ScrapRoadGuide.StepKind.Join or ScrapRoadGuide.StepKind.Follow)
            step = world.RoadGuide.SurfacePoint(step);
        if (roadStep == ScrapRoadGuide.StepKind.Follow && ClearBearing(player, origin, step))
        {
            nextCorner = step;
            hasBearing = true;
        }
        else hasBearing = FindLocalDirection(player, origin, step, out nextCorner);
    }

    private bool FindLocalDirection(Transform player, Vector3 origin, Vector3 target, out Vector3 step)
    {
        var filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
        if (NavMesh.SamplePosition(origin, out var start, 2f, filter) &&
            NavMesh.SamplePosition(target, out var end, 2.5f, filter) &&
            NavMesh.CalculatePath(start.position, end.position, filter, route))
        {
            int count = route.GetCornersNonAlloc(corners);
            for (int i = 1; i < count; i++)
            {
                var corner = corners[i];
                if (ScrapDistrictNavigation.HorizontalSquared(origin, corner) <= 1.2f) continue;
                if (ClearBearing(player, origin, corner))
                {
                    step = corner;
                    return true;
                }
                break;
            }
        }

        step = target;
        return ClearBearing(player, origin, target);
    }

    private bool ClearBearing(Transform player, Vector3 origin, Vector3 target)
    {
        var start = origin + Vector3.up * .8f;
        var end = new Vector3(target.x, Mathf.Max(target.y, origin.y - 1.2f) + .8f, target.z);
        var delta = end - start;
        float length = delta.magnitude;
        if (length <= .65f) return true;
        int count = Physics.RaycastNonAlloc(start, delta / length, bearingHits,
            length - .48f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = bearingHits[i].transform;
            if (hit.IsChildOf(player) || hit.GetComponentInParent<NavMeshAgent>()) continue;
            return false;
        }
        return true;
    }

    private void SetDirectionLabel(string label)
    {
        if (directionLabel.text != label) directionLabel.text = label;
    }

    private void SetObjective(string title, string area, string description)
    {
        description=ScrapInput.Hint(description);
        if (previousTitle == title && previousDestination == area && previousInstructions == description) return;
        if (previousTitle != title)
        {
            goal.text = SentenceCase(title);
            goalHeight = MeasureObjectiveText(goal);
        }
        if (previousInstructions != description)
        {
            instructions.text = ScrapInput.Hint(description);
            instructionsHeight = MeasureObjectiveText(instructions);
        }
        previousTitle = title;
        previousDestination = area;
        previousInstructions = description;
        const string workshop = "01 / TALLER";
        destination.text = area.StartsWith(workshop, System.StringComparison.Ordinal)
            ? "En el Taller" + area.Substring(workshop.Length)
            : SentenceCase(area);
        float y = PlaceObjectiveText(goal, 19, goalHeight);
        if (!string.IsNullOrEmpty(area)) y = PlaceObjectiveText(destination, y + 5, MeasureObjectiveText(destination));
        if (!string.IsNullOrEmpty(description)) y = PlaceObjectiveText(instructions, y + 11, instructionsHeight);
        objective.sizeDelta = new Vector2(492, Mathf.Max(94, y + 23));
    }

    private static float MeasureObjectiveText(TMP_Text text) => Mathf.Ceil(text.GetPreferredValues(text.text, ObjectiveTextWidth, 0).y);

    private static float PlaceObjectiveText(TMP_Text text, float top, float height)
    {
        text.rectTransform.sizeDelta = new Vector2(ObjectiveTextWidth, height);
        text.rectTransform.anchoredPosition = new Vector2(54, -top);
        return top + height;
    }

    public void UpdateEquipment()
    {
        var ability = combat ? combat.EquippedWeapon : null;
        if (!equipmentInitialized || equipped != ability)
        {
            equipped = ability;
            equipmentInitialized = true;
            ScrapUpgradeItem item = null;
            if (ability.HasValue && progression)
            {
                foreach (var stack in progression.Inventory)
                {
                    if (!stack.item || stack.count <= 0 || stack.item.kind != ScrapItemKind.Ability || stack.item.ability != ability.Value)
                        continue;
                    item = stack.item;
                    break;
                }
            }
            weaponIcon.item = item;
            weaponIcon.SetAllDirty();
        }

        bool hasLight = modules && modules.Equipped;
        flashlightIcon.gameObject.SetActive(!ability.HasValue && hasLight);
        equipmentName.text = ability.HasValue ? ScrapRobotProgression.AbilityName(ability.Value)+(ScrapInput.UsingGamepad?" · RT":" · Clic izq.") :
            hasLight ? ScrapInput.Hint("Linterna · F") : (ScrapInput.UsingGamepad?"Equipo · View":"Equipo · Tab");
        string otherSlot = "";
        if (combat && progression)
        {
            for (int slot = 0; slot < progression.Equipped.Count; slot++)
            {
                var module = progression.Equipped[slot];
                if (module == ability || (!ability.HasValue && module == ScrapAbility.Flashlight)) continue;
                var description = combat.SlotText(slot);
                int separator = description.IndexOf(" / ", System.StringComparison.Ordinal);
                if (separator >= 0)
                    otherSlot = description.Substring(0, separator) + " · " + SentenceCase(description.Substring(separator + 3));
                break;
            }
        }
        if (equipmentSlots.text == otherSlot) return;
        equipmentSlots.text = otherSlot;
        bool hasSecondLine = !string.IsNullOrEmpty(otherSlot);
        float width = equipmentSlots.rectTransform.rect.width;
        float slotHeight = hasSecondLine ? Mathf.Ceil(equipmentSlots.GetPreferredValues(otherSlot, width, 0).y) : 0;
        equipmentSlots.rectTransform.sizeDelta = new Vector2(width, slotHeight);
        equipmentName.rectTransform.sizeDelta = new Vector2(width, hasSecondLine ? 32 : 52);
        float height = Mathf.Max(86, 48 + slotHeight + 13);
        equipment.sizeDelta = new Vector2(equipment.rect.width, height);
        controlsHint.rectTransform.anchoredPosition = new Vector2(-Margin, Margin + height + 20);
    }

    public void UpdatePrompt(string message)
    {
        message=ScrapInput.Hint(message);
        prompt.gameObject.SetActive(!string.IsNullOrEmpty(message));
        if (string.IsNullOrEmpty(message)) return;

        // Size the prompt against the free space between the bottom HUD cards.
        float canvasWidth = root.rect.width;
        if (canvasWidth <= 0) return;
        float left = Margin + vitals.rect.width + CardGap;
        float right = canvasWidth - Margin - equipment.rect.width - CardGap;
        float bottom = 79;
        if (right - left < 410)
        {
            left = Margin;
            right = canvasWidth - Margin;
            float rightTop = controlsHint.rectTransform.anchoredPosition.y + controlsHint.rectTransform.rect.height;
            if (expandedControls && expandedControls.gameObject.activeSelf)
                rightTop += expandedControls.anchoredPosition.y + expandedControls.rect.height;
            bottom = Mathf.Max(Margin + vitals.rect.height, rightTop) + CardGap;
        }
        prompt.anchoredPosition = new Vector2((left + right - canvasWidth) * .5f, bottom);
        float availableWidth = Mathf.Min(760, right - left);
        if (message == previousPrompt && Mathf.Approximately(previousPromptWidth, availableWidth)) return;
        previousPrompt = message;
        previousPromptWidth = availableWidth;

        bool interact = message.StartsWith("E ·") || message.StartsWith("E  ·") || message.StartsWith("Y ·") || message.StartsWith("Y  ·");
        bool push = message.StartsWith("WASD ·") || message.StartsWith("Stick izquierdo ·");
        float keyWidth = push ? 74 : 35;
        float textLeft = keyWidth + 31;
        promptKeycap.sizeDelta = promptKey.rectTransform.sizeDelta = new Vector2(keyWidth, 35);
        promptKey.text = push ? (ScrapInput.UsingGamepad?"LS":"WASD") : interact ? (ScrapInput.UsingGamepad?"Y":"E") : "!";
        promptText.text = push ? ScrapInput.Hint("Empuja la caja hasta la placa.\nMantén R para recolocarla.") :
            interact ? message.Substring(1).TrimStart(' ', '·') : message;
        float textLimit = Mathf.Max(1, availableWidth - textLeft - 20);
        float width = Mathf.Clamp(Mathf.Ceil(promptText.GetPreferredValues(promptText.text).x) + 6, Mathf.Min(160, textLimit), textLimit);
        float height = Mathf.Max(38, Mathf.Ceil(promptText.GetPreferredValues(promptText.text, width, 0).y));
        prompt.sizeDelta = new Vector2(width + textLeft + 20, height + 26);
        promptText.rectTransform.anchoredPosition = new Vector2(textLeft, -13);
        promptText.rectTransform.sizeDelta = new Vector2(width, height);
    }

    internal static string SentenceCase(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        string lower = text.ToLowerInvariant().Replace("brida", "BRIDA").Replace("scrap", "SCRAP").Replace("· ctrl", "· Ctrl");
        return char.ToUpperInvariant(lower[0]) + lower.Substring(1);
    }

    private static ScrapHudGraphic Bar(RectTransform parent, string label, ScrapHudGraphic.Shape symbol, float y, Color tint, out TMP_Text value)
    {
        Icon(parent, symbol, new Vector2(27, y), new Vector2(40, 38), tint);
        Label(parent, label, new Vector2(80, y), new Vector2(151, 36), 28, Warm, true).text = label;
        var track = Icon(parent, ScrapHudGraphic.Shape.Meter, new Vector2(234, y - 8), new Vector2(217, 22),
            ScrapUiTheme.Hex(0x494A45));
        var fill = Icon(track.rectTransform, ScrapHudGraphic.Shape.Meter, Vector2.zero, Vector2.zero, tint);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        value = Label(parent, label + " %", new Vector2(462, y), new Vector2(83, 36), 29, Warm, true);
        value.alignment = TextAlignmentOptions.Right;
        return fill;
    }

    private static void SetBar(ScrapHudGraphic fill, TMP_Text value, float fraction, Color tint)
    {
        fraction = Mathf.Clamp01(fraction);
        var anchor = new Vector2(fraction, 1);
        if (fill.rectTransform.anchorMax != anchor) fill.rectTransform.anchorMax = anchor;
        fill.color = tint;
        value.text = Mathf.CeilToInt(fraction * 100) + "%";
    }

    private static RectTransform Plate(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var rect = Rect(parent, name, anchor, pivot, position, size);
        var graphic = rect.gameObject.AddComponent<ScrapHudGraphic>();
        graphic.shape = ScrapHudGraphic.Shape.MaintenancePlate;
        graphic.color = Ink;
        graphic.outline = Metal;
        graphic.accent = Amber;
        graphic.raycastTarget = false;
        return rect;
    }

    private static RectTransform Key(RectTransform parent, string text, Vector2 position)
    {
        var key = Icon(parent, ScrapHudGraphic.Shape.Key, position, new Vector2(35, 35), Ink);
        key.outline = Muted;
        var label = Label(key.rectTransform, "Tecla", Vector2.zero, new Vector2(35, 33), 22, Warm, true);
        label.alignment = TextAlignmentOptions.Center;
        label.text = text;
        return key.rectTransform;
    }

    private static void Rule(RectTransform parent, Vector2 position, float width)
    {
        var rule = Rect(parent, "División", Vector2.up, Vector2.up, position, new Vector2(width, 1.5f)).gameObject.AddComponent<Image>();
        rule.color = Metal;
        rule.raycastTarget = false;
    }

    private static ScrapHudGraphic Icon(RectTransform parent, ScrapHudGraphic.Shape shape, Vector2 position, Vector2 size, Color tint)
    {
        var graphic = Rect(parent, shape.ToString(), Vector2.up, Vector2.up, position, size).gameObject.AddComponent<ScrapHudGraphic>();
        graphic.shape = shape;
        graphic.color = graphic.outline = graphic.accent = tint;
        graphic.raycastTarget = false;
        return graphic;
    }

    private static TMP_Text Label(RectTransform parent, string name, Vector2 position, Vector2 size, float fontSize, Color tint, bool strong = false)
    {
        var label = Rect(parent, name, Vector2.up, Vector2.up, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        var font = strong ? ScrapUiTheme.Heading : ScrapUiTheme.Body;
        if (font) label.font = font;
        label.fontSize = fontSize;
        label.color = tint;
        label.alignment = TextAlignmentOptions.TopLeft;
        label.raycastTarget = false;
        label.richText = false;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Overflow;
        return label;
    }

    private static RectTransform Rect(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        Place(rect, anchor, pivot, position, size);
        return rect;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
