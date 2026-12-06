using UnityEngine;

internal enum ScrapMissionId { Story, DepotRecovery, WetlandEscape, PineRelay, QuarryScan, RescueConvoy }
internal enum ScrapMissionStatus { Locked, Available, InProgress, Completed }

internal sealed class ScrapMissionJournal
{
    internal readonly struct Entry
    {
        public readonly ScrapMissionId Id;
        public readonly string SaveId, Title, Area, Summary, Reward;

        public Entry(ScrapMissionId id, string saveId, string title, string area, string summary, string reward)
        {
            Id = id;
            SaveId = saveId;
            Title = title;
            Area = area;
            Summary = summary;
            Reward = reward;
        }
    }

    internal static readonly Entry[] Entries =
    {
        new(ScrapMissionId.Story, "story", "Historia principal", "Complejo industrial",
            "Sigue el objetivo actual de la historia.", ""),
        new(ScrapMissionId.DepotRecovery, "depot_recovery", "Recuperación en el depósito", "Depósito del Norte",
            "Recoge el circuito y vuelve al tablero. Consume batería durante el regreso. Puedes rodear a la patrulla por la ruta con recarga.",
            "Circuito de eficiencia raro"),
        new(ScrapMissionId.WetlandEscape, "wetland_escape", "Fuga del desguace", "Desguace del Humedal",
            $"El núcleo consume batería hasta cruzar la salida. Huye del custodio o abre la compuerta lateral por {ScrapWetlandEscape.GateCost:0} de batería.",
            "Núcleo de habilidad raro"),
        new(ScrapMissionId.PineRelay, "pine_relay", "Red de emergencia", "Refugio del Pinar",
            $"Sincroniza los dos relés en {ScrapFieldJobs.RelayWindow:0} segundos. Cada uno consume {ScrapFieldJobs.RelayCost:0} de batería. Restablece las luces y la recarga del refugio.",
            "Celda de expansión rara"),
        new(ScrapMissionId.QuarryScan, "quarry_scan", "Datos bajo vigilancia", "Cantera Olvidada",
            $"Defiende el escáner durante {ScrapFieldJobs.ScanDuration:0} segundos. Si te alejas, pierdes progreso. Entrega los datos en la baliza del oeste.",
            "Núcleo de habilidad raro"),
        new(ScrapMissionId.RescueConvoy, "rescue_convoy", "Convoy de rescate", "Taller / Refugio del Pinar",
            $"Escolta una batería de repuesto al Pinar. Elige la avenida con cobertura o abre la ruta rápida por {ScrapRescueConvoy.GateCost:0} de batería.",
            "Núcleo de habilidad raro")
    };

    private readonly ScrapHybridWorld world;
    private ScrapMissionId tracked;

    internal ScrapMissionJournal(ScrapHybridWorld world) => this.world = world;

    internal ScrapMissionId Tracked => CanFollow(tracked) ? tracked : ScrapMissionId.Story;

    internal ScrapMissionStatus Status(ScrapMissionId id)
    {
        switch (id)
        {
            case ScrapMissionId.DepotRecovery: return world.RecoveryJob.Status;
            case ScrapMissionId.WetlandEscape: return world.WetlandEscape.Status;
            case ScrapMissionId.PineRelay:
            case ScrapMissionId.QuarryScan: return world.FieldJobs.Status(id);
            case ScrapMissionId.RescueConvoy: return world.RescueConvoy.Status;
            default: return ScrapWorkshopStory.Active && ScrapWorkshopStory.Active.CurrentStep == ScrapWorkshopStory.Step.StoryComplete
                ? ScrapMissionStatus.Completed : ScrapMissionStatus.InProgress;
        }
    }

    internal bool CanFollow(ScrapMissionId id)
    {
        if (id == ScrapMissionId.Story) return true;
        var status = Status(id);
        return status == ScrapMissionStatus.Available || status == ScrapMissionStatus.InProgress;
    }

    internal bool Follow(ScrapMissionId id)
    {
        if (!CanFollow(id)) return false;
        if (tracked == id) return true;
        tracked = id;
        if (ScrapSaveSystem.Active) ScrapSaveSystem.Active.SaveNow();
        return true;
    }

    internal string Export()
    {
        foreach (var entry in Entries)
            if (entry.Id == Tracked) return entry.SaveId;
        return Entries[0].SaveId;
    }

    internal void Restore(ScrapSaveData save)
    {
        tracked = ScrapMissionId.Story;
        if (string.IsNullOrEmpty(save.trackedMission))
        {
            if (save.wetlandEscape != null && save.wetlandEscape.phase < 3 &&
                (save.wetlandEscape.tracking || save.wetlandEscape.phase == 1))
                tracked = ScrapMissionId.WetlandEscape;
            else if (save.recovery != null && save.recovery.tracking && !save.recovery.completed)
                tracked = ScrapMissionId.DepotRecovery;
            return;
        }
        foreach (var entry in Entries)
            if (entry.SaveId == save.trackedMission) { tracked = entry.Id; return; }
    }

    internal ScrapObjectiveGuidance Objective(ScrapMissionId id, ScrapWorkshopStory story, Vector3 origin)
    {
        switch (id)
        {
            case ScrapMissionId.DepotRecovery: return world.RecoveryJob.GetGuidance(origin);
            case ScrapMissionId.WetlandEscape: return world.WetlandEscape.GetGuidance(origin);
            case ScrapMissionId.PineRelay:
            case ScrapMissionId.QuarryScan: return world.FieldJobs.Objective(id, origin);
            case ScrapMissionId.RescueConvoy: return world.RescueConvoy.Guidance(origin);
            default: return story ? story.Guidance : default;
        }
    }

    internal static ScrapObjectiveGuidance Guidance(ScrapWorkshopStory story, Vector3 origin)
    {
        if (ScrapAssemblyLockdown.ActiveSeal && story) return story.Guidance;
        var world = ScrapHybridWorld.Active;
        return world && world.Missions != null ? world.Missions.Objective(world.Missions.Tracked, story, origin)
            : story ? story.Guidance : default;
    }
}
