using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-150)]
public sealed class ScrapWorkshopStory : MonoBehaviour
{
    // Keep the original values: existing chapter-one saves use stages 0–12.
    public enum Step { Contact, Recharge, Light, Plate, Door, Warning, Weapon, Threat, Loot, Install, Return, FinalRecord, Complete, AssemblyArrival, AssemblyPower, AssemblyDiagnostic, AssemblyComplete, RecyclingRelays, RecyclingPump, RecyclingRecord, RecyclingComplete, CoreIsolation, CoreCooling, CoreSequence, CoreRestart, CoreEpilogue, StoryComplete }
    public static ScrapWorkshopStory Active { get; private set; }
    public static bool BlocksInput => Active && (Active.ModalOpen || Active.changedFrame == Time.frameCount);
    public bool ModalOpen => view && view.IsOpen;
    public Step CurrentStep => (Step)state.stage;
    public ScrapStoryInteractable brida, warningTerminal, finalTerminal;
    [NonSerialized] public ScrapEnemyVitality missionEnemy;
    public string missionEnemyId = "24a26dfad9b04ce1ade0f82d0d1097d2";
    public ScrapUpgradePickup firstWeapon;
    public ScrapChargingStation charger;
    public Transform crate, plate, exitControl;
    private ScrapSaveData.Story state = new ScrapSaveData.Story();
    private ScrapStoryView view;
    private ScrapFirstPersonPlayer player;
    private ScrapRobotModules modules;
    private ScrapRobotProgression robot;
    private ScrapBattery battery;
    private bool subscribed, legacy;
    private int changedFrame = -1;
    private float readyTime;
    private float nextGuidance;
    private ScrapObjectiveGuidance cachedGuidance;
    private readonly System.Collections.Generic.Dictionary<string, ScrapStoryInteractable> assemblyPoints = new System.Collections.Generic.Dictionary<string, ScrapStoryInteractable>();
    public bool AssemblyPowerConfirmed => state.assemblyPowerConfirmed;
    public bool RecyclingPumped => state.recyclingPumped;
    public bool CoreIsolated => state.coreIsolated;
    public bool CoreCoolingLatched => state.coreCoolingLatched;
    public bool CoreRestored => state.coreRestored;
    public int CoreSequenceProgress => state.coreSequenceProgress;
    public bool CoreRelayActive(int index) => index >= 0 && index < 3 && state.coreSequenceProgress >= (index == 0 ? 1 : index == 2 ? 2 : 3);
    public string CoreStatus => "MEMORIAS: " + (CoreIsolated ? "AISLADAS" : "SIN PROTEGER") + "\nREFRIGERACIÓN: " + (CoreCoolingLatched ? "FIJADA" : "PENDIENTE") + "\nRELÉS A > C > B: " + CoreSequenceProgress + "/3";
    public static ScrapAssemblyLockdown CoreLockdown => FindObjectsByType<ScrapAssemblyLockdown>(FindObjectsInactive.Include).FirstOrDefault(x => x.gameObject.scene.name == "Zone04_NucleoEnergetico");
    public bool RelayActive(int index) => index >= 0 && index < 2 && (state.recyclingRelays & (1 << index)) != 0;
    public string RecyclingStatus => state.recyclingPumped ? "BOMBEO ESTABLE\nCOPIA LOCAL DISPONIBLE" : "RELÉS: " + (RelayActive(0) ? "A LISTO" : "A PENDIENTE") + " / " + (RelayActive(1) ? "B LISTO" : "B PENDIENTE") + "\n" + (state.recyclingRelays == 3 ? "INICIA EL BOMBEO EN T-06" : "PROTEGE LA COPIA ANTES DEL BOMBEO");
    public static ScrapAssemblyLockdown RecyclingLockdown => FindObjectsByType<ScrapAssemblyLockdown>(FindObjectsInactive.Include).FirstOrDefault(x => x.gameObject.scene.name == "Zone03_Reciclaje");
    public bool CircuitActive(int index) => index >= 0 && index < 3 && (state.assemblyCircuits & (1 << index)) != 0;
    public int CircuitLoad => (CircuitActive(0) ? 3 : 0) + (CircuitActive(1) ? 2 : 0) + (CircuitActive(2) ? 1 : 0);
    public string DistributionStatus => state.assemblyPowerConfirmed ? "ENLACE LOCAL ESTABLE\nSALIDAS AUTORIZADAS" : "RESERVA: 3 U / CARGA: " + CircuitLoad + " U\n" + (CircuitLoad > 3 ? "SOBRECARGA · REVISA LOS CIRCUITOS" : state.assemblyCircuits == 6 ? "B + C LISTOS · CONFIRMA AQUÍ" : "TRANSPORTE B + SEGURIDAD C");
    public static ScrapAssemblyLockdown AssemblyLockdown => FindObjectsByType<ScrapAssemblyLockdown>(FindObjectsInactive.Include).FirstOrDefault(x => x.gameObject.scene.name == "Zone02_Ensamblaje");
    public bool HasRecord(string id) => state.records.Contains(id);
    public ScrapSaveData.Story ExportState() => state;
    public void RestoreState(ScrapSaveData.Story value)
    {
        legacy = value == null;
        state = value ?? new ScrapSaveData.Story();
        state.stage = Mathf.Clamp(state.stage, 0, (int)Step.StoryComplete);
        state.assemblyCircuits &= 7;
        if (state.assemblyPowerConfirmed) state.assemblyCircuits = 6;
        state.recyclingRelays &= 3;
        if (state.recyclingPumped) state.recyclingRelays = 3;
        state.coreSequenceProgress = Mathf.Clamp(state.coreSequenceProgress, 0, 3);
        if (state.coreRestored) { state.coreIsolated = state.coreCoolingLatched = true; state.coreSequenceProgress = 3; }
        else if (!state.coreIsolated) { state.coreCoolingLatched = false; state.coreSequenceProgress = 0; }
        else if (!state.coreCoolingLatched) state.coreSequenceProgress = 0;
        if (state.records == null) state.records = new System.Collections.Generic.List<string>();
        readyTime = 0;
        nextGuidance = 0;
    }
    private void Awake()
    {
        Active = this;
        view = GetComponent<ScrapStoryView>(); if (!view) view = gameObject.AddComponent<ScrapStoryView>();
    }
    private bool Ready()
    {
        if (!missionEnemy)
        {
            var id = FindObjectsByType<ScrapPersistentId>(FindObjectsInactive.Include).FirstOrDefault(x => x.id == missionEnemyId);
            if (id) missionEnemy = id.GetComponent<ScrapEnemyVitality>();
        }
        if (!player)
        {
            player = FindAnyObjectByType<ScrapFirstPersonPlayer>();
            if (!player) return false;
            modules = player.GetComponent<ScrapRobotModules>(); robot = player.GetComponent<ScrapRobotProgression>(); battery = player.GetComponent<ScrapBattery>();
        }
        var save = player.GetComponent<ScrapSaveSystem>();
        if (!save || !save.IsReady || !player.enabled || FindAnyObjectByType<ScrapMainMenu>()) return false;
        if (!subscribed) { robot.InstallAttempted += Installed; ScrapLostLoot.Recovered += Recovered; subscribed = true; }
        RestoreResolvedGates();
        return true;
    }

    internal void RestoreResolvedGates()
    {
        if (state.assemblyPowerConfirmed) { var lockdown = AssemblyLockdown; if (lockdown && !lockdown.Resolved) lockdown.ResolvePuzzle(); }
        if (state.recyclingPumped) { var lockdown = RecyclingLockdown; if (lockdown && !lockdown.Resolved) lockdown.ResolvePuzzle(); }
        if (state.coreRestored) { var lockdown = CoreLockdown; if (lockdown && !lockdown.Resolved) lockdown.ResolvePuzzle(); }
    }

    internal bool HasLocalPuzzleObjective(string scene)
    {
        return scene switch
        {
            "Zone02_Ensamblaje" => CurrentStep is Step.AssemblyArrival or Step.AssemblyPower,
            "Zone03_Reciclaje" => HasRecord("assembly_02") && CurrentStep is Step.AssemblyComplete or Step.RecyclingRelays or Step.RecyclingPump,
            "Zone04_NucleoEnergetico" => HasRecord("recycling_02") && CurrentStep is >= Step.RecyclingComplete and <= Step.CoreRestart,
            _ => false
        };
    }
    private void Update()
    {
        if (!Ready()) return;
        if (!ModalOpen && !modules.BlocksGameplayInput)
        {
            readyTime += Time.unscaledDeltaTime;
            if (!state.introSeen && readyTime > .65f)
            {
                state.introSeen = true; Save(); view.ShowConversation(ScrapStoryContent.Dialogue("awakening")); return;
            }
            if (state.introSeen && PlayPendingChapter()) return;
        }
        if (battery.IsCharging || (battery.NearbyStation == charger && battery.Fraction >= .95f)) state.recharged = true;
        if (ScrapWorkshopTutorial.Active && ScrapWorkshopTutorial.Active.IsOpen) state.gateOpened = true;
        if (missionEnemy && missionEnemy.IsDefeated) state.enemyDefeated = true;
        if (legacy)
        {
            // Preserve old progress without respawning defeated enemies or resetting upgrades.
            state.installAttempted |= robot.StrengthMultiplier > 1 || robot.SpeedMultiplier > 1 || robot.CapacityBonus > 0 || robot.Efficiency > 0 || robot.Level(ScrapAbility.Flashlight) > 1;
            if (state.enemyDefeated && (state.installAttempted || robot.Inventory.Any(x => x.item && x.item.kind != ScrapItemKind.Ability && x.count > 0))) state.lootRecovered = true;
            legacy = false;
        }
        Advance();
        if (ModalOpen || modules.BlocksGameplayInput || !Application.isFocused || !ScrapInput.Available) return;
        if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.J)) { view.ShowArchive(); return; }
        var nearby = ScrapStoryInteractable.Nearby(player.transform.position);
        if (nearby && ScrapInput.Pressed(UnityEngine.InputSystem.Key.E)) Interact(nearby);
    }
    public bool Interact(ScrapStoryInteractable point)
    {
        if (!Ready() || !point || ModalOpen || modules.BlocksGameplayInput || ScrapStoryInteractable.Nearby(player.transform.position) != point) return false;
        changedFrame = Time.frameCount;
        if (point.kind == ScrapStoryInteractable.Kind.MaintenanceRobot)
        {
            if (!state.contactDone) view.ShowConversation(ScrapStoryContent.Dialogue("brida_welcome"), () => { state.contactDone = true; Advance(); Save(); });
            else if (CurrentStep == Step.Return) view.ShowConversation(ScrapStoryContent.Dialogue("brida_return"), () => { state.returnDone = true; Advance(); Save(); });
            else if (state.coreRestored) view.ShowConversation(ScrapStoryContent.Dialogue("brida_final"));
            else if (CurrentStep >= Step.RecyclingComplete) view.ShowConversation(ScrapStoryContent.Dialogue("brida_recycling"));
            else if (CurrentStep >= Step.AssemblyComplete) view.ShowConversation(ScrapStoryContent.Dialogue("brida_assembly"));
            else if (CurrentStep >= Step.Complete) view.ShowConversation(ScrapStoryContent.Dialogue("brida_after"));
            else view.ShowConversation(new ScrapStoryContent.Conversation { title = "LUMA / ENLACE LOCAL", lines = new[] { new ScrapStoryContent.Line { speaker = "LUMA · Mantenimiento", text = Hint } } });
        }
        else if (point.IsCoreControl) return InteractCore(point);
        else if (point.kind == ScrapStoryInteractable.Kind.RecyclingRelay || point.kind == ScrapStoryInteractable.Kind.RecyclingPump)
        {
            if (!HasRecord("assembly_02")) view.ShowConversation(ScrapStoryContent.Dialogue("recycling_previous"));
            else if (!HasRecord("recycling_01")) view.ShowConversation(ScrapStoryContent.Dialogue("recycling_instructions"));
            else if (point.kind == ScrapStoryInteractable.Kind.RecyclingRelay)
            {
                if (point.circuitIndex < 0 || point.circuitIndex > 1) return false;
                // Connections latch: revisiting a relay never erases progress.
                state.recyclingRelays |= 1 << point.circuitIndex;
                modules.ShowWorldNotice(RecyclingStatus.Replace('\n', ' '));
                ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Confirm); Advance(); Save();
            }
            else if (!state.recyclingPumped)
            {
                if (state.recyclingRelays != 3)
                {
                    modules.ShowWorldNotice("BOMBEO BLOQUEADO · Reconecta los relés A y B en las plataformas marcadas");
                    ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Denied);
                }
                else
                {
                    state.recyclingPumped = true;
                    var lockdown = RecyclingLockdown; if (lockdown) lockdown.ResolvePuzzle();
                    Advance(); Save(); view.ShowConversation(ScrapStoryContent.Dialogue("recycling_power"));
                }
            }
            else ReadRecord("recycling_02");
        }
        else if (point.kind == ScrapStoryInteractable.Kind.CircuitSelector || point.kind == ScrapStoryInteractable.Kind.DistributionConfirm)
        {
            if (!HasRecord("assembly_01")) view.ShowConversation(ScrapStoryContent.Dialogue("assembly_instructions"));
            else if (state.assemblyPowerConfirmed) modules.ShowWorldNotice("ENLACE ESTABLE · La distribución de seguridad queda fijada");
            else if (point.kind == ScrapStoryInteractable.Kind.CircuitSelector)
            {
                if (point.circuitIndex < 0 || point.circuitIndex > 2) return false;
                state.assemblyCircuits ^= 1 << point.circuitIndex;
                modules.ShowWorldNotice(DistributionStatus.Replace('\n', ' '));
                ScrapInterfaceAudio.Play(CircuitLoad > 3 ? ScrapInterfaceAudio.Cue.Denied : ScrapInterfaceAudio.Cue.Confirm); Save();
            }
            else if (state.assemblyCircuits != 6)
            {
                modules.ShowWorldNotice("DISTRIBUCIÓN RECHAZADA · Activa B (2 U) y C (1 U); apaga A (3 U)");
                ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Denied);
            }
            else
            {
                state.assemblyPowerConfirmed = true;
                var lockdown = AssemblyLockdown; if (lockdown) lockdown.ResolvePuzzle();
                Advance(); Save(); view.ShowConversation(ScrapStoryContent.Dialogue("assembly_power"));
            }
        }
        else
        {
            if (point.recordId == "core_01" && !HasRecord("recycling_02"))
            {
                view.ShowConversation(ScrapStoryContent.Dialogue("core_previous")); return true;
            }
            if (point.recordId == "recycling_01" && !HasRecord("assembly_02"))
            {
                view.ShowConversation(ScrapStoryContent.Dialogue("recycling_previous")); return true;
            }
            if (point.recordId == "workshop_02" && !state.returnDone)
            {
                view.ShowConversation(ScrapStoryContent.Dialogue("terminal_locked")); return true;
            }
            if (point.recordId == "assembly_02" && !state.assemblyPowerConfirmed)
            {
                view.ShowConversation(ScrapStoryContent.Dialogue("assembly_unpowered")); return true;
            }
            if (!ReadRecord(point.recordId)) return false;
        }
        return true;
    }
    private bool InteractCore(ScrapStoryInteractable point)
    {
        if (point.kind == ScrapStoryInteractable.Kind.CoreExit)
        {
            var gate = CoreLockdown;
            if (gate && gate.IsSealed)
            {
                modules.ShowWorldNotice("SALIDA BLOQUEADA · Derrota al custodio o completa el reinicio seguro.");
                ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Denied); return true;
            }
            modules.ShowWorldNotice("SALIDA DE MANTENIMIENTO DISPONIBLE");
            ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Back); return true;
        }
        if (!HasRecord("core_01")) { view.ShowConversation(ScrapStoryContent.Dialogue("core_instructions")); return true; }
        if (point.kind == ScrapStoryInteractable.Kind.CoreIsolation)
        {
            state.coreIsolated = true;
            modules.ShowWorldNotice("MEMORIAS AISLADAS · La red local de mantenimiento sigue protegida");
        }
        else if (!CoreIsolated)
        {
            modules.ShowWorldNotice("PROTEGE LAS MEMORIAS · Aísla el enlace global en el panel norte");
            ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Denied); return true;
        }
        else if (point.kind == ScrapStoryInteractable.Kind.CoreCooling)
        {
            if (!CoreCoolingLatched && !(ScrapCorePuzzle.Active && ScrapCorePuzzle.Active.LoadReady))
            {
                modules.ShowWorldNotice("REFRIGERACIÓN SIN CARGA · Empuja la caja a la placa oeste y espera a su testigo verde");
                ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Denied); return true;
            }
            state.coreCoolingLatched = true;
            modules.ShowWorldNotice("REFRIGERACIÓN FIJADA · La carga queda retenida; sincroniza A > C > B");
        }
        else if (point.kind == ScrapStoryInteractable.Kind.CoreRelay)
        {
            if (point.circuitIndex < 0 || point.circuitIndex > 2) return false;
            if (!CoreCoolingLatched)
            {
                modules.ShowWorldNotice("FALTA REFRIGERACIÓN · Confirma la placa de carga oeste antes de sincronizar");
                ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Denied); return true;
            }
            if (CoreSequenceProgress == 3) { modules.ShowWorldNotice("RELÉS SINCRONIZADOS · Confirma el reinicio seguro en T-08"); return true; }
            int expected = CoreSequenceProgress == 0 ? 0 : CoreSequenceProgress == 1 ? 2 : 1;
            if (point.circuitIndex != expected)
            {
                state.coreSequenceProgress = 0;
                modules.ShowWorldNotice("SECUENCIA REINICIADA · Refrigeración A > Estabilización C > Distribución B. Las otras condiciones se conservan");
                ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Denied); Save(); return true;
            }
            state.coreSequenceProgress++;
            modules.ShowWorldNotice(CoreSequenceProgress == 3 ? "SINCRONIZACIÓN COMPLETA · T-08 autoriza el reinicio seguro" : "RELÉ CONFIRMADO · " + CoreSequenceProgress + "/3 · Continúa A > C > B");
        }
        else if (point.kind == ScrapStoryInteractable.Kind.CoreRestart)
        {
            if (!CoreCoolingLatched || CoreSequenceProgress != 3)
            {
                modules.ShowWorldNotice("REINICIO BLOQUEADO · " + CoreStatus.Replace('\n', ' '));
                ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Denied); return true;
            }
            if (CoreRestored) return ReadRecord("core_02");
            state.coreRestored = true;
            var gate = CoreLockdown; if (gate) gate.ResolvePuzzle();
            Advance(); Save(); view.ShowConversation(ScrapStoryContent.Dialogue("core_restarted")); return true;
        }
        ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Confirm); Advance(); Save(); return true;
    }
    private bool ReadRecord(string id)
    {
        var record = ScrapStoryContent.Terminal(id);
        if (record == null) return false;
        if (!state.records.Contains(id))
        {
            state.records.Add(id);
            if (id == "workshop_02") state.pendingChapter = "workshop_departure";
            else if (id == "core_02") state.pendingChapter = "core_epilogue";
            Advance();
            Save();
        }
        view.ShowArchive(record);
        return true;
    }
    private bool PlayPendingChapter()
    {
        if (string.IsNullOrEmpty(state.pendingChapter)) return false;
        var chapter = ScrapStoryContent.Dialogue(state.pendingChapter);
        state.pendingChapter = null;
        view.ShowConversation(chapter);
        Save();
        return chapter != null;
    }

    internal string ChapterForRecord(string record)
    {
        if (!HasRecord(record)) return null;
        string chapter = record switch
        {
            "workshop_02" => "workshop_departure",
            "assembly_01" when AssemblyPowerConfirmed => "assembly_power",
            "recycling_01" when RecyclingPumped => "recycling_power",
            "core_01" when CoreRestored => "core_restarted",
            "core_02" when CoreRestored => "core_epilogue",
            _ => null
        };
        return chapter == state.pendingChapter ? null : chapter;
    }

    private void Recovered(ScrapLostLoot cache)
    {
        if (!cache.IsReward || !missionEnemy) return;
        var id = missionEnemy.GetComponent<ScrapPersistentId>();
        if ((id && cache.SourceId == id.id) || (string.IsNullOrEmpty(cache.SourceId) && state.enemyDefeated)) { state.lootRecovered = true; Advance(); Save(); }
    }
    private void Installed(ScrapUpgradeItem item, bool success) { state.installAttempted = true; Advance(); Save(); }
    public void NotifyClosed() => changedFrame = Time.frameCount;
    private void Save() { if (ScrapSaveSystem.Active) ScrapSaveSystem.Active.SaveNow(); }
    private bool Satisfied(Step step)
    {
        switch (step)
        {
            case Step.Contact: return state.contactDone;
            case Step.Recharge: return state.recharged;
            case Step.Light: return modules.Owned && modules.Tested;
            case Step.Plate: return ScrapWorkshopTutorial.Active && ScrapWorkshopTutorial.Active.Unlocked;
            case Step.Door: return state.gateOpened;
            case Step.Warning: return HasRecord("workshop_01");
            case Step.Weapon: return state.enemyDefeated || robot.Equipped.Any(a => (int)a >= 5 && (int)a <= 8);
            case Step.Threat: return state.enemyDefeated;
            case Step.Loot: return state.lootRecovered;
            case Step.Install: return state.installAttempted;
            case Step.Return: return state.returnDone;
            case Step.FinalRecord: return HasRecord("workshop_02");
            case Step.Complete: return true;
            case Step.AssemblyArrival: return HasRecord("assembly_01");
            case Step.AssemblyPower: return state.assemblyPowerConfirmed;
            case Step.AssemblyDiagnostic: return HasRecord("assembly_02");
            case Step.AssemblyComplete: return HasRecord("recycling_01");
            case Step.RecyclingRelays: return state.recyclingRelays == 3;
            case Step.RecyclingPump: return state.recyclingPumped;
            case Step.RecyclingRecord: return HasRecord("recycling_02");
            case Step.RecyclingComplete: return HasRecord("core_01");
            case Step.CoreIsolation: return CoreIsolated;
            case Step.CoreCooling: return CoreCoolingLatched;
            case Step.CoreSequence: return CoreSequenceProgress == 3;
            case Step.CoreRestart: return CoreRestored;
            case Step.CoreEpilogue: return HasRecord("core_02");
            default: return false;
        }
    }
    private void Advance()
    {
        int before = state.stage;
        while (CurrentStep != Step.StoryComplete && Satisfied(CurrentStep)) state.stage++;
        if (state.stage != before)
        {
            nextGuidance = 0;
            modules.ShowWorldNotice(CurrentStep == Step.StoryComplete ? "HISTORIA COMPLETADA · La red recuerda sus nombres. Puedes seguir explorando" : CurrentStep == Step.RecyclingComplete ? "CAPÍTULO 03 COMPLETADO · Copia de contingencia recuperada" : CurrentStep == Step.AssemblyComplete ? "CAPÍTULO 02 COMPLETADO · Diagnóstico recuperado" : before <= (int)Step.Complete && CurrentStep >= Step.AssemblyArrival ? "CAPÍTULO 01 COMPLETADO · Siguiente destino: Ensamblaje" : "MISIÓN ACTUALIZADA · " + Title);
            ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Success); Save();
        }
    }
    private string Title => new[] { "HABLA CON LUMA", "REVISA TU BATERÍA", "RECUPERA LA LUZ", "DESBLOQUEA LA SALIDA", "ABRE LA PUERTA", "LEE LA ADVERTENCIA", "PREPARA TU DEFENSA", "RECUPERA EL ACCESO", "RECOGE LOS COMPONENTES", "PRUEBA UNA INSTALACIÓN", "REGRESA CON LUMA", "RECUPERA EL REGISTRO", "ENLACE RECUPERADO", "ECOS EN ENSAMBLAJE", "RESTAURA EL ENLACE LOCAL", "RECUPERA EL DIAGNÓSTICO", "UNA SEÑAL CON TU NOMBRE", "PROTEGE LA COPIA LOCAL", "ACTIVA EL BOMBEO", "RECUPERA TU ADVERTENCIA", "LOS NOMBRES QUE QUEDAN", "PROTEGE SUS MEMORIAS", "ALIMENTA LA REFRIGERACIÓN", "SINCRONIZA EL NÚCLEO", "RESTAURA LA RED LOCAL", "LEE EL ÚLTIMO MENSAJE", "PEQUEÑAS PIEZAS, GRANDES RESPUESTAS" }[state.stage];
    private string Hint
    {
        get
        {
            switch (CurrentStep)
            {
                case Step.Contact: return "Una unidad de mantenimiento sigue operativa. Acércate a LUMA y pulsa E.";
                case Step.Recharge: return "Acércate a la estación del Taller. Pulsa E si necesitas recargar; si está llena, basta con comprobarla.";
                case Step.Light: return !modules.Owned ? "Busca la linterna en el banco de herramientas y recógela con E." : !modules.Equipped ? "Pulsa Tab o I y equipa la linterna en uno de tus dos espacios." : "Cierra el panel y pulsa F para probar la linterna.";
                case Step.Plate: return "Empuja la caja hasta la placa de carga pesada. Mantén R cerca de la caja si necesitas recolocarla.";
                case Step.Door: return "Sube a la plataforma y pulsa E junto al control de la puerta. Quedará disponible para abrir y cerrar.";
                case Step.Warning: return "Consulta la terminal de diagnóstico junto a la zona de reparación. Hay una transmisión pendiente.";
                case Step.Weapon: return "Recupera el cañón de chatarra del área de módulos y equípalo desde I o Tab. Dispara con clic izquierdo.";
                case Step.Threat: return "Una unidad de seguridad bloquea la ruta exterior. Sigue el marcador ámbar, vigila tu batería y mantén la distancia.";
                case Step.Loot: return "Acércate a las piezas luminosas de la unidad derrotada y pulsa E para recoger sus componentes.";
                case Step.Install: return "Pulsa I, elige una pieza o núcleo y confirma un intento de instalación. El intento cuenta aunque falle.";
                case Step.Return: return "Lleva el diagnóstico a LUMA en el Taller. Pulsa E para hablar con ella.";
                case Step.FinalRecord: return "LUMA ha recuperado una clave local. Lee el registro de Mara en la terminal de la plataforma de salida.";
                case Step.AssemblyPower: return "La reserva es de 3 unidades. En el tablero activa B, transporte (2 U), y C, seguridad (1 U). Deja A, prensa (3 U), apagado y confirma la distribución debajo de los selectores.";
                case Step.AssemblyDiagnostic: return "El enlace local está aislado del Núcleo y las salidas vuelven a responder. Recupera el diagnóstico de Mara en la terminal T-04, junto a la línea de montaje.";
                case Step.AssemblyComplete: return "El emisor de la advertencia figura como SCRAP. Busca la copia de contingencia en Reciclaje. J abre los registros; LUMA sigue disponible en el Taller.";
                case Step.RecyclingRelays: return "Reconecta los relés A y B en las plataformas tercera y sexta. Puedes hacerlo en cualquier orden. Se conservan conectados si caes o vuelves al Taller.";
                case Step.RecyclingPump: return "Los dos relés protegen la copia. Sigue las plataformas hasta T-06, en la salida elevada, y pulsa E para iniciar el bombeo local.";
                case Step.RecyclingRecord: return "El bombeo está activo. Vuelve a pulsar E en T-06 para recuperar el tramo que faltaba de tu advertencia.";
                case Step.RecyclingComplete: return "Lleva la copia al Núcleo y consulta T-07 al norte del reactor. El control de salida de mantenimiento permite marcharte si necesitas volver por registros.";
                case Step.CoreIsolation: return "En el panel norte, aísla el enlace global. Mantendrás las memorias y la red de mantenimiento fuera del reinicio.";
                case Step.CoreCooling: return "Empuja la caja a la placa oeste. Espera el testigo verde y confirma la refrigeración junto a la placa. Mantén R cerca de la caja para recolocarla.";
                case Step.CoreSequence: return "Activa A, refrigeración; C, estabilización; B, distribución. El panel norte y T-07 conservan el procedimiento. Un error solo reinicia la secuencia.";
                case Step.CoreRestart: return "Las tres condiciones están listas. Confirma el reinicio seguro de la distribución local en T-08, al sur del reactor.";
                case Step.CoreEpilogue: return "La energía vuelve sin borrar las memorias. Consulta otra vez T-08 para leer el último mensaje de Mara.";
                case Step.StoryComplete: return "La red está a salvo. Puedes regresar con LUMA, recuperar botín, buscar módulos y seguir explorando. J conserva los ocho registros.";
                default: return "Sigue la ruta hasta Ensamblaje y consulta la terminal T-03. El diagnóstico de Mara continúa allí.";
            }
        }
    }
    public ScrapObjectiveGuidance Guidance
    {
        get
        {
            if (Time.unscaledTime >= nextGuidance)
            {
                nextGuidance = Time.unscaledTime + .1f;
                cachedGuidance = ScrapObjectiveGuidance.Resolve(this, Title, StoryObjectiveInstructions, StoryObjectivePosition);
            }
            return cachedGuidance;
        }
    }
    public string Objective => Guidance.HudText;
    public Vector3 ObjectivePosition => Guidance.Position;
    public bool HasObjectiveDestination => Guidance.Track;
    private string StoryObjectiveInstructions
    {
        get
        {
            string[] hints = {
                "Busca a LUMA junto al área de reparación.\nE · Hablar",
                "Visita la estación del Taller.\nE · Recargar si lo necesitas",
                !modules || !modules.Owned ? "Recoge la linterna del banco.\nE · Recoger" : !modules.Equipped ? "I o Tab · Equipa la linterna\nen uno de tus dos espacios" : "Cierra el panel y pulsa F\npara probar la linterna",
                "Empuja la caja hasta la placa marcada.\nMantén R cerca para recolocarla",
                "Sube a la plataforma.\nE · Usar el control de la puerta",
                "Terminal de diagnóstico T-01.\nE · Leer / J · Archivo",
                "Recoge el cañón del área de módulos.\nI o Tab · Equipar arma",
                "Sigue el marcador del exterior.\nDerrota a la unidad de seguridad",
                "Recoge una pieza de la unidad vencida.\nE · Recuperar componentes",
                "I · Elige una pieza y confirma.\nEl intento cuenta aunque falle",
                "Vuelve al Taller y habla con LUMA.\nE · Hablar",
                "Terminal T-02, plataforma de salida.\nE · Leer la nota de Mara",
                "Próximo destino: Ensamblaje.\nJ · Registros recuperados",
                "Viaja a Ensamblaje y consulta T-03.\nE · Leer el informe local",
                "Reserva: 3 U · Activa B (2) y C (1).\nApaga A y confirma en el tablero",
                "Terminal T-04, línea de montaje.\nE · Recuperar el archivo de Mara",
                "Reciclaje · Consulta T-05 en la entrada.\nJ · Releer el diagnóstico",
                "Reconecta los relés A y B.\nE · Conectar / Plataformas marcadas",
                "T-06 · Salida elevada.\nE · Iniciar bombeo local",
                "Vuelve a consultar T-06.\nE · Recuperar copia de contingencia",
                "Núcleo · Consulta T-07 al norte del reactor.\nE · Leer el procedimiento",
                "Panel norte · Aísla el enlace global.\nE · Proteger memorias",
                "Caja a la placa oeste; confirma junto a ella.\nMantén R cerca de la caja para recolocarla",
                "Orden: A > C > B · Avance: " + CoreSequenceProgress + "/3\nE · Activar relé / J · Procedimiento",
                "T-08 · Sur del reactor.\nE · Confirmar reinicio seguro",
                "Vuelve a consultar T-08.\nE · Leer el último mensaje",
                "Historia completada · Exploración libre.\nLUMA te espera / J · Archivo"
            };
            return hints[state.stage];
        }
    }
    private Vector3 StoryObjectivePosition
    {
        get
        {
            switch (CurrentStep)
            {
                case Step.Recharge: return charger ? charger.transform.position : transform.position;
                case Step.Light: return modules ? modules.PickupPosition : transform.position;
                case Step.Plate: return crate ? crate.position : transform.position;
                case Step.Door: return exitControl ? exitControl.position : transform.position;
                case Step.Warning: return warningTerminal ? warningTerminal.transform.position : transform.position;
                case Step.Weapon: return firstWeapon ? firstWeapon.transform.position : transform.position;
                case Step.Threat: case Step.Loot: return missionEnemy ? missionEnemy.transform.position : new Vector3(43, 0, 6);
                case Step.FinalRecord: return finalTerminal ? finalTerminal.transform.position : transform.position;
                case Step.Complete: return new Vector3(181, 0, 90);
                case Step.AssemblyArrival: return AssemblyPosition("assembly_01", new Vector3(204, 0, 102));
                case Step.AssemblyPower: return AssemblyPosition("assembly_confirm", new Vector3(209.7f, 1.1f, 103.4f));
                case Step.AssemblyDiagnostic: return AssemblyPosition("assembly_02", new Vector3(199.5f, 0, 73));
                case Step.AssemblyComplete: return AssemblyPosition("recycling_01", new Vector3(180, .3f, -164.4f));
                case Step.RecyclingRelays: return AssemblyPosition(RelayActive(0) ? "recycling_relay_B" : "recycling_relay_A", new Vector3(190.5f, 2.25f, -153));
                case Step.RecyclingPump: case Step.RecyclingRecord: return AssemblyPosition("recycling_02", new Vector3(196.2f, 3.5f, -134.7f));
                case Step.RecyclingComplete: return AssemblyPosition("core_01", new Vector3(417, 0, 16));
                case Step.CoreIsolation: return AssemblyPosition("core_isolation", new Vector3(420, 1.8f, 18));
                case Step.CoreCooling: return ScrapCorePuzzle.Active && ScrapCorePuzzle.Active.crate ? ScrapCorePuzzle.Active.crate.transform.position : AssemblyPosition("core_cooling", new Vector3(407, 0, -1.8f));
                case Step.CoreSequence: return AssemblyPosition(CoreSequenceProgress == 0 ? "core_relay_A" : CoreSequenceProgress == 1 ? "core_relay_C" : "core_relay_B", new Vector3(407, 0, 1.4f));
                case Step.CoreRestart: case Step.CoreEpilogue: return AssemblyPosition("core_02", new Vector3(420, 0, -3.5f));
                case Step.StoryComplete: return brida ? brida.transform.position : new Vector3(5.8f, 0, -2.4f);
                default: return brida ? brida.transform.position : transform.position;
            }
        }
    }
    public Vector3 AssemblyPosition(string id, Vector3 fallback)
    {
        if (!assemblyPoints.TryGetValue(id, out var point) || !point)
        {
            point = FindObjectsByType<ScrapStoryInteractable>().FirstOrDefault(x => x.recordId == id);
            if (point) assemblyPoints[id] = point;
        }
        return point ? point.transform.position : fallback;
    }
    private void OnDestroy()
    {
        if (view) view.Close();
        if (subscribed) { if (robot) robot.InstallAttempted -= Installed; ScrapLostLoot.Recovered -= Recovered; }
        if (Active == this) Active = null;
    }
}
