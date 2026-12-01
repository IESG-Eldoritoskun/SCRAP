using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-150)]
public sealed class ScrapWorkshopStory : MonoBehaviour
{
    // Keep the original values: existing chapter-one saves use stages 0–12.
    public enum Step { Contact, Recharge, Light, Plate, Door, Warning, Weapon, Threat, Loot, Install, Return, FinalRecord, Complete, AssemblyArrival, AssemblyPower, AssemblyDiagnostic, AssemblyComplete, RecyclingRelays, RecyclingPump, RecyclingRecord, RecyclingComplete }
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
    private readonly System.Collections.Generic.Dictionary<string, ScrapStoryInteractable> assemblyPoints = new System.Collections.Generic.Dictionary<string, ScrapStoryInteractable>();
    public bool AssemblyPowerConfirmed => state.assemblyPowerConfirmed;
    public bool RecyclingPumped => state.recyclingPumped;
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
        state.stage = Mathf.Clamp(state.stage, 0, (int)Step.RecyclingComplete);
        state.assemblyCircuits &= 7;
        if (state.assemblyPowerConfirmed) state.assemblyCircuits = 6;
        state.recyclingRelays &= 3;
        if (state.recyclingPumped) state.recyclingRelays = 3;
        if (state.records == null) state.records = new System.Collections.Generic.List<string>();
        readyTime = 0;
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
        if (state.assemblyPowerConfirmed) { var lockdown = AssemblyLockdown; if (lockdown && !lockdown.Resolved) lockdown.ResolvePuzzle(); }
        if (state.recyclingPumped) { var lockdown = RecyclingLockdown; if (lockdown && !lockdown.Resolved) lockdown.ResolvePuzzle(); }
        return true;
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
        if (ModalOpen || modules.BlocksGameplayInput || !Application.isFocused || Keyboard.current == null) return;
        if (Keyboard.current.jKey.wasPressedThisFrame) { view.ShowArchive(); return; }
        var nearby = ScrapStoryInteractable.Nearby(player.transform.position);
        if (nearby && Keyboard.current.eKey.wasPressedThisFrame) Interact(nearby);
    }
    public bool Interact(ScrapStoryInteractable point)
    {
        if (!Ready() || !point || ModalOpen || modules.BlocksGameplayInput || ScrapStoryInteractable.Nearby(player.transform.position) != point) return false;
        changedFrame = Time.frameCount;
        if (point.kind == ScrapStoryInteractable.Kind.MaintenanceRobot)
        {
            if (!state.contactDone) view.ShowConversation(ScrapStoryContent.Dialogue("brida_welcome"), () => { state.contactDone = true; Advance(); Save(); });
            else if (CurrentStep == Step.Return) view.ShowConversation(ScrapStoryContent.Dialogue("brida_return"), () => { state.returnDone = true; Advance(); Save(); });
            else if (CurrentStep >= Step.RecyclingComplete) view.ShowConversation(ScrapStoryContent.Dialogue("brida_recycling"));
            else if (CurrentStep >= Step.AssemblyComplete) view.ShowConversation(ScrapStoryContent.Dialogue("brida_assembly"));
            else if (CurrentStep >= Step.Complete) view.ShowConversation(ScrapStoryContent.Dialogue("brida_after"));
            else view.ShowConversation(new ScrapStoryContent.Conversation { title = "BRIDA / ENLACE LOCAL", lines = new[] { new ScrapStoryContent.Line { speaker = "BRIDA · Mantenimiento", text = Hint } } });
        }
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
    private bool ReadRecord(string id)
    {
        var record = ScrapStoryContent.Terminal(id);
        if (record == null) return false;
        if (!state.records.Contains(id)) { state.records.Add(id); Advance(); Save(); }
        view.ShowArchive(record);
        return true;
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
            default: return false;
        }
    }
    private void Advance()
    {
        int before = state.stage;
        while (CurrentStep != Step.RecyclingComplete && Satisfied(CurrentStep)) state.stage++;
        if (state.stage != before)
        {
            modules.ShowWorldNotice(CurrentStep == Step.RecyclingComplete ? "CAPÍTULO 03 COMPLETADO · Copia de contingencia recuperada" : CurrentStep == Step.AssemblyComplete ? "CAPÍTULO 02 COMPLETADO · Diagnóstico recuperado" : before <= (int)Step.Complete && CurrentStep >= Step.AssemblyArrival ? "CAPÍTULO 01 COMPLETADO · Siguiente destino: Ensamblaje" : "MISIÓN ACTUALIZADA · " + Title);
            ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Success); Save();
        }
    }
    private string Title => new[] { "HABLA CON BRIDA", "REVISA TU BATERÍA", "RECUPERA LA LUZ", "DESBLOQUEA LA SALIDA", "ABRE LA PUERTA", "LEE LA ADVERTENCIA", "PREPARA TU DEFENSA", "RECUPERA EL ACCESO", "RECOGE LOS COMPONENTES", "PRUEBA UNA INSTALACIÓN", "REGRESA CON BRIDA", "RECUPERA EL REGISTRO", "ENLACE RECUPERADO", "ECOS EN ENSAMBLAJE", "RESTAURA EL ENLACE LOCAL", "RECUPERA EL DIAGNÓSTICO", "UNA SEÑAL CON TU NOMBRE", "PROTEGE LA COPIA LOCAL", "ACTIVA EL BOMBEO", "RECUPERA TU ADVERTENCIA", "LOS NOMBRES QUE QUEDAN" }[state.stage];
    private string Hint
    {
        get
        {
            switch (CurrentStep)
            {
                case Step.Contact: return "Una unidad de mantenimiento sigue operativa. Acércate a BRIDA y pulsa E.";
                case Step.Recharge: return "Acércate a la estación del Taller. Pulsa E si necesitas recargar; si está llena, basta con comprobarla.";
                case Step.Light: return !modules.Owned ? "Busca la linterna en el banco de herramientas y recógela con E." : !modules.Equipped ? "Pulsa Tab o I y equipa la linterna en uno de tus dos espacios." : "Cierra el panel y pulsa F para probar la linterna.";
                case Step.Plate: return "Empuja la caja hasta la placa de carga pesada. Mantén R cerca de la caja si necesitas recolocarla.";
                case Step.Door: return "Sube a la plataforma y pulsa E junto al control de la puerta. Quedará disponible para abrir y cerrar.";
                case Step.Warning: return "Consulta la terminal de diagnóstico junto a la zona de reparación. Hay una transmisión pendiente.";
                case Step.Weapon: return "Recupera el cañón de chatarra del área de módulos y equípalo desde I o Tab. Dispara con clic izquierdo.";
                case Step.Threat: return "Una unidad de seguridad bloquea la ruta exterior. Sigue el marcador ámbar, vigila tu batería y mantén la distancia.";
                case Step.Loot: return "Acércate a las piezas luminosas de la unidad derrotada y pulsa E para recoger sus componentes.";
                case Step.Install: return "Pulsa I, elige una pieza o núcleo y confirma un intento de instalación. El intento cuenta aunque falle.";
                case Step.Return: return "Lleva el diagnóstico a BRIDA en el Taller. Pulsa E para hablar con ella.";
                case Step.FinalRecord: return "BRIDA ha recuperado una clave local. Lee el registro de Mara en la terminal de la plataforma de salida.";
                case Step.AssemblyPower: return "La reserva es de 3 unidades. En el tablero activa B, transporte (2 U), y C, seguridad (1 U). Deja A, prensa (3 U), apagado y confirma la distribución debajo de los selectores.";
                case Step.AssemblyDiagnostic: return "El enlace local está aislado del Núcleo y las salidas vuelven a responder. Recupera el diagnóstico de Mara en la terminal T-04, junto a la línea de montaje.";
                case Step.AssemblyComplete: return "El emisor de la advertencia figura como SCRAP. Busca la copia de contingencia en Reciclaje. J abre los registros; BRIDA sigue disponible en el Taller.";
                case Step.RecyclingRelays: return "Reconecta los relés A y B en las plataformas tercera y sexta. Puedes hacerlo en cualquier orden. Se conservan conectados si caes o vuelves al Taller.";
                case Step.RecyclingPump: return "Los dos relés protegen la copia. Sigue las plataformas hasta T-06, en la salida elevada, y pulsa E para iniciar el bombeo local.";
                case Step.RecyclingRecord: return "El bombeo está activo. Vuelve a pulsar E en T-06 para recuperar el tramo que faltaba de tu advertencia.";
                case Step.RecyclingComplete: return "La advertencia pedía comprobar las unidades antes de reconectar. Lleva la copia al Núcleo cuando su protocolo de reinicio esté preparado. Puedes hablar con BRIDA y releer todo con J.";
                default: return "Sigue la ruta hasta Ensamblaje y consulta la terminal T-03. El diagnóstico de Mara continúa allí.";
            }
        }
    }
    public string Objective
    {
        get
        {
            string[] hints = {
                "Busca a BRIDA junto al área de reparación.\nE · Hablar",
                "Visita la estación del Taller.\nE · Recargar si lo necesitas",
                !modules || !modules.Owned ? "Recoge la linterna del banco.\nE · Recoger" : !modules.Equipped ? "I o Tab · Equipa la linterna\nen uno de tus dos espacios" : "Cierra el panel y pulsa F\npara probar la linterna",
                "Empuja la caja hasta la placa marcada.\nMantén R cerca para recolocarla",
                "Sube a la plataforma.\nE · Usar el control de la puerta",
                "Terminal de diagnóstico T-01.\nE · Leer / J · Archivo",
                "Recoge el cañón del área de módulos.\nI o Tab · Equipar arma",
                "Sigue el marcador del exterior.\nDerrota a la unidad de seguridad",
                "Recoge una pieza de la unidad vencida.\nE · Recuperar componentes",
                "I · Elige una pieza y confirma.\nEl intento cuenta aunque falle",
                "Vuelve al Taller y habla con BRIDA.\nE · Hablar",
                "Terminal T-02, plataforma de salida.\nE · Leer la nota de Mara",
                "Próximo destino: Ensamblaje.\nJ · Registros recuperados",
                "Viaja a Ensamblaje y consulta T-03.\nE · Leer el informe local",
                "Reserva: 3 U · Activa B (2) y C (1).\nApaga A y confirma en el tablero",
                "Terminal T-04, línea de montaje.\nE · Recuperar el archivo de Mara",
                "Reciclaje · Consulta T-05 en la entrada.\nJ · Releer el diagnóstico",
                "Reconecta los relés A y B.\nE · Conectar / Plataformas marcadas",
                "T-06 · Salida elevada.\nE · Iniciar bombeo local",
                "Vuelve a consultar T-06.\nE · Recuperar copia de contingencia",
                "Copia recuperada · Próximo: Núcleo.\nJ · Archivo / BRIDA · Conversar"
            };
            return "<size=22><b>" + Title + "</b></size>\n<size=18>" + hints[state.stage] + "</size>";
        }
    }
    public Vector3 ObjectivePosition
    {
        get
        {
            switch (CurrentStep)
            {
                case Step.Recharge: return charger.transform.position;
                case Step.Light: return modules.PickupPosition;
                case Step.Plate: return crate.position;
                case Step.Door: return exitControl.position;
                case Step.Warning: return warningTerminal.transform.position;
                case Step.Weapon: return firstWeapon.transform.position;
                case Step.Threat: case Step.Loot: return missionEnemy ? missionEnemy.transform.position : new Vector3(43, 0, 6);
                case Step.FinalRecord: return finalTerminal.transform.position;
                case Step.Complete: return new Vector3(181, 0, 90);
                case Step.AssemblyArrival: return AssemblyPosition("assembly_01", new Vector3(204, 0, 102));
                case Step.AssemblyPower: return AssemblyPosition("assembly_confirm", new Vector3(209.7f, 1.1f, 103.4f));
                case Step.AssemblyDiagnostic: return AssemblyPosition("assembly_02", new Vector3(199.5f, 0, 73));
                case Step.AssemblyComplete: return AssemblyPosition("recycling_01", new Vector3(180, .3f, -164.4f));
                case Step.RecyclingRelays: return AssemblyPosition(RelayActive(0) ? "recycling_relay_B" : "recycling_relay_A", new Vector3(190.5f, 2.25f, -153));
                case Step.RecyclingPump: case Step.RecyclingRecord: return AssemblyPosition("recycling_02", new Vector3(196.2f, 3.5f, -134.7f));
                case Step.RecyclingComplete: return new Vector3(400, 0, -110);
                default: return brida.transform.position;
            }
        }
    }
    private Vector3 AssemblyPosition(string id, Vector3 fallback)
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
