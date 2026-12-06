using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Locks a district from a confirmed entry until its encounter or puzzle is cleared.</summary>
public sealed class ScrapAssemblyLockdown : MonoBehaviour
{
    [SerializeField] private Bounds innerBounds = new(new Vector3(200, 3, 83), new Vector3(19, 14, 36));
    [SerializeField] private Transform[] shutters;
    [SerializeField, Min(.2f)] private float travelSeconds = 2.5f;
    public ScrapZoneBossEncounter combatEncounter;

    private sealed class Doorway
    {
        public Vector3 Position, Inward, Side;
        public float HalfWidth, HalfHeight;
        public BoxCollider Seal;
    }

    private static readonly List<ScrapAssemblyLockdown> active = new();
    private Vector3[] closedPositions, closedScales;
    private Doorway[] doors;
    private ScrapDoorAudio[] doorAudio;
    private Bounds perimeter;
    private float opening = 1f;
    private Vector3 safePosition;

    public bool Entered { get; private set; }
    public bool Resolved { get; private set; }
    public bool IsSealed => Entered && !Resolved;
    public Bounds RoomBounds => innerBounds;
    internal static ScrapAssemblyLockdown ActiveSeal { get; private set; }

    private void Awake()
    {
        closedPositions = Array.ConvertAll(shutters, t => t.localPosition);
        closedScales = Array.ConvertAll(shutters, t => t.localScale);
        doors = Array.ConvertAll(shutters, CreateSeal);
        doorAudio = Array.ConvertAll(shutters, t => t.GetComponent<ScrapDoorAudio>() ?? t.gameObject.AddComponent<ScrapDoorAudio>());
        perimeter = innerBounds;
        perimeter.Expand(new Vector3(14f, 16f, 14f));
        ApplyShutters();
    }

    private Doorway CreateSeal(Transform shutter)
    {
        var original = shutter.GetComponent<BoxCollider>();
        Vector3 position = shutter.TransformPoint(original.center);
        Vector3 scale = shutter.lossyScale;
        var size = Vector3.Scale(original.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        Vector3 inward = Vector3.ProjectOnPlane(shutter.forward, Vector3.up).normalized;
        if (Vector3.Dot(innerBounds.center - position, inward) < 0f) inward = -inward;

        var barrier = new GameObject("Bloqueo físico · " + shutter.name);
        barrier.layer = shutter.gameObject.layer;
        barrier.transform.SetPositionAndRotation(position, shutter.rotation);
        barrier.transform.SetParent(transform, true);
        var seal = barrier.AddComponent<BoxCollider>();
        seal.size = new Vector3(size.x + .16f, size.y + .18f, Mathf.Max(.18f, size.z));
        seal.enabled = false;
        original.enabled = false;
        return new Doorway { Position = position, Inward = inward, Side = shutter.right,
            HalfWidth = size.x * .5f, HalfHeight = size.y * .5f, Seal = seal };
    }

    private void OnEnable() => active.Add(this);

    private void OnDisable()
    {
        active.Remove(this);
        if (ActiveSeal == this) ActiveSeal = null;
        if (doorAudio != null) foreach (var audio in doorAudio) if (audio) audio.SetMotion(opening, opening);
    }

    private void Update() => AdvanceShutters(Time.deltaTime);

    private void AdvanceShutters(float seconds)
    {
        float previous = opening;
        opening = Mathf.MoveTowards(opening, IsSealed ? 0f : 1f, seconds / travelSeconds);
        foreach (var audio in doorAudio) audio.SetMotion(previous, opening);
        if (previous != opening) ApplyShutters();
        // Keep the collision solid during travel. Release it once the raised shutter actually clears the entrance.
        SetBarriers(IsSealed || opening < .88f);
    }

    private void ApplyShutters()
    {
        for (int i = 0; i < shutters.Length; i++)
        {
            var scale = closedScales[i];
            scale.y *= Mathf.Lerp(1f, .025f, opening);
            shutters[i].localScale = scale;
            shutters[i].localPosition = closedPositions[i] + Vector3.up * (closedScales[i].y - scale.y) * .5f;
        }
    }

    private void SetBarriers(bool solid)
    {
        foreach (var door in doors)
            if (door.Seal.enabled != solid) door.Seal.enabled = solid;
    }

    internal static void FollowPlayerMovement(ScrapFirstPersonPlayer player, Vector3 before, float radius)
    {
        if (!ScrapSaveSystem.Active || !ScrapSaveSystem.Active.IsReady || player.GetComponent<ScrapRobotIntegrity>().IsDead) return;
        var position = player.transform.position;
        if (ActiveSeal)
        {
            if (ActiveSeal.InsidePerimeter(position)) ActiveSeal.safePosition = position;
            else player.StopAtLockdown(ActiveSeal.safePosition);
            return;
        }

        foreach (var gate in active)
        {
            if (gate.Resolved || !gate.InsidePerimeter(position) ||
                (!gate.innerBounds.Contains(position) && !gate.EnteredThroughDoor(before, position, radius))) continue;
            gate.Seal(position);
            break;
        }
    }

    private bool InsidePerimeter(Vector3 point)
    {
        if (!perimeter.Contains(point)) return false;
        foreach (var door in doors)
            if (Vector3.Dot(point - door.Position, door.Inward) < -.06f) return false;
        return true;
    }

    private bool EnteredThroughDoor(Vector3 from, Vector3 to, float radius)
    {
        foreach (var door in doors)
        {
            float depth = Vector3.Dot(to - door.Position, door.Inward);
            float safeDepth = radius + .18f;
            if (depth < safeDepth) continue;
            float previousDepth = Vector3.Dot(from - door.Position, door.Inward);
            Vector3 crossing = depth <= 2.25f ? to : Vector3.Lerp(from, to, Mathf.InverseLerp(previousDepth, depth, safeDepth));
            if (depth > 2.25f && previousDepth > safeDepth) continue;
            var offset = crossing - door.Position;
            if (Mathf.Abs(Vector3.Dot(offset, door.Side)) <= door.HalfWidth + .25f &&
                Mathf.Abs(offset.y + .65f) <= door.HalfHeight + .4f)
                return true;
        }
        return false;
    }

    private void Seal(Vector3 position)
    {
        Entered = true;
        safePosition = position;
        ActiveSeal = this;
        SetBarriers(true);
    }

    internal static void RestoreAfterLoad(string savedScene, Vector3 position)
    {
        foreach (var gate in active)
        {
            if (gate.Resolved || gate.combatEncounter && gate.combatEncounter.Cleared || !gate.InsidePerimeter(position)) continue;
            if (gate.gameObject.scene.name == savedScene || gate.innerBounds.Contains(position))
            {
                gate.Seal(position);
                break;
            }
        }
    }

    [ContextMenu("Resolver puzzle y abrir portones")]
    public void ResolvePuzzle()
    {
        if (!Application.isPlaying) return;
        Resolved = true;
        if (ActiveSeal == this) ActiveSeal = null;
    }

    internal static void ReleaseAfterPlayerDeath()
    {
        if (ActiveSeal) ActiveSeal.ResetAfterPlayerReboot();
    }

    public void ResetAfterPlayerReboot()
    {
        if (ActiveSeal == this) ActiveSeal = null;
        Entered = false;
        opening = 1f;
        ApplyShutters();
        SetBarriers(false);
        if (combatEncounter) combatEncounter.StopCombat();
    }
}
