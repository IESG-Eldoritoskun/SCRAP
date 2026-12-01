using System;
using UnityEngine;

/// <summary>Closes the assembly hall after entry. The future puzzle calls ResolvePuzzle.</summary>
public sealed class ScrapAssemblyLockdown : MonoBehaviour
{
    [SerializeField] private Bounds innerBounds = new Bounds(new Vector3(200, 3, 83), new Vector3(19, 14, 36));
    [SerializeField] private Transform[] shutters;
    [SerializeField, Min(.2f)] private float travelSeconds = 2.5f;
    private Vector3[] closedPositions, closedScales;
    private BoxCollider[] blockers;
    private Bounds[] doorwayBounds;
    private ScrapFirstPersonPlayer player;
    private float opening = 1f;
    private bool maintenanceRelease;
    private ScrapDoorAudio[] doorAudio;
    public bool Entered { get; private set; }
    public bool Resolved { get; private set; }
    public ScrapZoneBossEncounter combatEncounter;
    public bool IsSealed => (combatEncounter ? combatEncounter.BlocksExit : Entered && !Resolved) && opening <= .001f;
    public Bounds RoomBounds => innerBounds;

    private void Awake()
    {
        closedPositions = Array.ConvertAll(shutters, t => t.localPosition);
        closedScales = Array.ConvertAll(shutters, t => t.localScale);
        blockers = Array.ConvertAll(shutters, t => t.GetComponent<BoxCollider>());
        doorwayBounds = Array.ConvertAll(blockers, c => c.bounds);
        doorAudio = Array.ConvertAll(shutters, t => t.GetComponent<ScrapDoorAudio>() ?? t.gameObject.AddComponent<ScrapDoorAudio>());
        ApplyShutters();
    }

    private void Update()
    {
        if (!player) player = FindFirstObjectByType<ScrapFirstPersonPlayer>();
        if (!player || !player.isActiveAndEnabled || Time.deltaTime <= 0f) return;
        bool inside = innerBounds.Contains(player.transform.position);
        if (maintenanceRelease && !inside) { maintenanceRelease = false; Entered = false; }
        if (!maintenanceRelease && !Entered && inside) Entered = true;
        bool locked = combatEncounter ? combatEncounter.BlocksExit : Entered && !Resolved;
        float target = locked && (!maintenanceRelease || combatEncounter && combatEncounter.BlocksExit) ? 0f : 1f;
        if (target < opening && NearDoorway())
        {
            foreach (var audio in doorAudio) audio.SetMotion(opening, opening);
            return;
        }
        float previous = opening;
        opening = Mathf.MoveTowards(opening, target, Time.deltaTime / travelSeconds);
        foreach (var audio in doorAudio) audio.SetMotion(previous, opening);
        ApplyShutters();
    }

    private void OnDisable()
    {
        if (doorAudio != null) foreach (var audio in doorAudio) if (audio) audio.SetMotion(opening, opening);
    }

    private bool NearDoorway()
    {
        var controller = player.GetComponent<CharacterController>();
        foreach (var original in doorwayBounds)
        {
            var safety = original;
            safety.Expand(new Vector3(1.2f, .2f, 1.2f));
            if (safety.Intersects(controller.bounds)) return true;
        }
        return false;
    }

    private void ApplyShutters()
    {
        for (int i = 0; i < shutters.Length; i++)
        {
            float fraction = Mathf.Lerp(1f, .025f, opening);
            var scale = closedScales[i];
            scale.y *= fraction;
            shutters[i].localScale = scale;
            shutters[i].localPosition = closedPositions[i] + Vector3.up * (closedScales[i].y - scale.y) * .5f;
            blockers[i].enabled = opening <= .001f;
        }
    }

    // Public integration point for the zone 2 puzzle and an Inspector-only preview action.
    [ContextMenu("Resolver puzzle y abrir portones")]
    public void ResolvePuzzle()
    {
        if (!Application.isPlaying) return;
        Resolved = true;
    }

    // An unfinished puzzle must never prevent returning for missing story prerequisites.
    public bool ReleaseForMaintenance()
    {
        if (combatEncounter && combatEncounter.BlocksExit) return false;
        maintenanceRelease = true; return true;
    }

    // Reopening an unfinished encounter prevents a reboot outside from locking it out.
    public void ResetAfterPlayerReboot()
    {
        if (Resolved) return;
        maintenanceRelease = false;
        Entered = false;
        opening = 1f;
        ApplyShutters();
    }
}
