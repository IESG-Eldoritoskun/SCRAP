using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100), DisallowMultipleComponent, RequireComponent(typeof(ScrapBattery))]
public sealed class ScrapRobotModules : MonoBehaviour
{
    public const float UpgradeCost = 5f;
    [SerializeField] private Transform pickupPoint;
    [SerializeField] private GameObject pickupVisual;
    [SerializeField] private GameObject mountedVisual;
    [SerializeField] private Transform lampMount;
    [SerializeField] private Light flashlight;
    [SerializeField] private Camera aimCamera;
    [SerializeField] private ScrapEquipmentView equipmentView;
    [SerializeField] private ScrapInventoryView inventoryView;
    [SerializeField] private ScrapWorldMapView mapView;
    [SerializeField] private ScrapUpgradeView upgradeView;
    private ScrapRobotProgression progression;
    private ScrapBattery battery;
    private ScrapRobotIntegrity integrity;
    private ScrapItemHelpView helpView;
    private ScrapMissionView missionView;
    private AudioSource switchAudio;
    private bool lightWasOn;
    private float lampResponse = 1;
    private int panelChangedFrame = -1;
    private float noticeUntil;
    private string notice;
    public bool Owned { get; private set; }
    public bool Equipped { get; private set; }
    public bool IsOn { get; private set; }
    public bool Tested { get; private set; }
    public void RestoreTutorial(bool owned,bool tested){Owned=owned;Tested=tested;IsOn=false;if(pickupVisual)pickupVisual.SetActive(!owned);SyncAbilities();}
    private int level=1;
    public int Level => progression?progression.Level(ScrapAbility.Flashlight):level;
    public bool PanelOpen { get; private set; }
    public bool InventoryOpen { get; private set; }
    public bool MapOpen { get; private set; }
    public bool MissionsOpen { get; private set; }
    public bool HelpOpen => helpView && helpView.IsOpen;
    public bool BlocksGameplayInput => ScrapWorkshopStory.BlocksInput || ScrapPauseView.BlocksInput || PanelOpen || HelpOpen || panelChangedFrame == Time.frameCount || (integrity && integrity.IsDead);
    public void NotifyHelpChanged()=>panelChangedFrame=Time.frameCount;
    public bool TutorialComplete => Owned && Tested && Level >= 2;
    public float Range => Level >= 2 ? 24f+(Level-2)*3f : 14f;
    public float DrainPerSecond => Mathf.Max(.03f,Level>=2?.06f-(Level-2)*.005f:.08f)*(progression?progression.EnergyMultiplier:1f);
    public float Energy => battery ? battery.Energy : 0;
    public Vector3 PickupPosition => pickupPoint ? pickupPoint.position : transform.position;
    public bool PickupNearby => !Owned && pickupPoint && Vector3.Distance(transform.position, pickupPoint.position) <= 2.5f;
    public string Notice => Time.unscaledTime < noticeUntil ? ScrapInput.Hint(notice) : "";
    public string TutorialObjective
    {
        get
        {
            if (!Owned) return "<size=28><b>RECUPERA LA LINTERNA</b></size>\n<size=22><color=#E0D9BE>Busca el módulo en el banco\nde herramientas del Taller.</color></size>";
            if (!Equipped && !TutorialComplete) return "<size=28><b>EQUIPA TU PRIMER MÓDULO</b></size>\n<size=22><color=#E0D9BE>Pulsa Tab y equipa la linterna\nen el panel del robot.</color></size>";
            if (!Tested) return "<size=28><b>PRUEBA LA LINTERNA</b></size>\n<size=22><color=#E0D9BE>Cierra el panel y pulsa F\npara iluminar el Taller.</color></size>";
            return "<size=28><b>MEJORA LA LINTERNA</b></size>\n<size=22><color=#E0D9BE>Recupera un núcleo universal.\nInstálalo desde I / Inventario.</color></size>";
        }
    }
    private void Awake()
    {
        if (!upgradeView) upgradeView = GetComponent<ScrapUpgradeView>();
        progression=GetComponent<ScrapRobotProgression>();
        helpView=GetComponent<ScrapItemHelpView>();
        if(progression)progression.Changed+=SyncAbilities;
        switchAudio = ScrapInteractionAudio.Source(transform, "Interruptor linterna", false);
        battery = GetComponent<ScrapBattery>();
        integrity = GetComponent<ScrapRobotIntegrity>();
        if (!aimCamera) aimCamera = GetComponentInChildren<Camera>();
        ApplyLight();
    }
    private void Update()
    {
        if(ScrapWorkshopStory.BlocksInput || ScrapPauseView.BlocksInput || HelpOpen || (integrity && integrity.IsDead))return;
        if (Application.isFocused && ScrapInput.Available)
        {
            if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.L)) SetMissionsOpen(!MissionsOpen);
            else if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.M)) SetMapOpen(!MapOpen);
            else if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.I)) SetInventoryOpen(!InventoryOpen);
            else if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.Tab)) SetPanelOpen(!PanelOpen || InventoryOpen || MapOpen || MissionsOpen);
            else if (PanelOpen && ScrapInput.Pressed(UnityEngine.InputSystem.Key.Escape)) SetPanelOpen(false);
            else if (!PanelOpen && ScrapInput.Pressed(UnityEngine.InputSystem.Key.E) && progression && ScrapLostLoot.Nearby(transform.position)) ScrapLostLoot.Nearby(transform.position).Recover(progression);
            else if (!PanelOpen && ScrapInput.Pressed(UnityEngine.InputSystem.Key.E) && progression && ScrapUpgradePickup.Nearby(transform.position)) ScrapUpgradePickup.Nearby(transform.position).Collect(progression);
            else if (!PanelOpen && ScrapInput.Pressed(UnityEngine.InputSystem.Key.E) && PickupNearby) TryCollect();
            else if (!PanelOpen && ScrapInput.Pressed(UnityEngine.InputSystem.Key.F)) ToggleLight();
        }
        if (IsOn && !PanelOpen)
        {
            float cost = DrainPerSecond * Time.deltaTime;
            if (battery.Energy <= cost)
            {
                battery.TrySpend(battery.Energy);
                IsOn = false;
                Notify("SIN ENERGÍA · Busca una estación de recarga");
                ApplyLight();
            }
            else battery.TrySpend(cost);
        }
    }
    private void LateUpdate()
    {
        if (!flashlight || !lampMount || !aimCamera) return;
        // The beam starts on the robot, including in third person, and follows the viewing direction.
        flashlight.transform.SetPositionAndRotation(lampMount.position, aimCamera.transform.rotation);
        if (IsOn && Equipped)
        {
            lampResponse = Mathf.MoveTowards(lampResponse, 1, Time.deltaTime * 7);
            flashlight.intensity = (Level >= 2 ? 900 : 600) * Mathf.SmoothStep(.15f, 1, lampResponse);
        }
    }
    public bool TryCollect()
    {
        if (!PickupNearby) return false;
        Owned = true;
        if(progression)progression.RegisterFlashlight();
        if (pickupVisual) pickupVisual.SetActive(false);
        Notify("MÓDULO RECUPERADO · Equipa la linterna");
        SetPanelOpen(true);
        return true;
    }
    public bool ToggleEquipped()
    {
        if (!Owned) return false;
        if(progression)return progression.ToggleAbility(ScrapAbility.Flashlight);
        Equipped = !Equipped;
        if (!Equipped) IsOn = false;
        ApplyLight();
        Notify(Equipped ? "LINTERNA EQUIPADA · Cierra el panel y pulsa F" : "LINTERNA RETIRADA · Sigue disponible en módulos");
        return true;
    }
    public bool ToggleLight()
    {
        if (PanelOpen) return false;
        if (!Equipped) { Notify(Owned ? "TAB · Equipa la linterna para utilizarla" : "Recoge primero la linterna del Taller"); return false; }
        if (!IsOn && battery.Energy <= 0) { Notify("SIN ENERGÍA · Recarga la batería"); return false; }
        IsOn = !IsOn;
        if (IsOn) GetComponent<ScrapAbilityPresentation>()?.Activate(ScrapAbility.Flashlight);
        if (IsOn) Tested = true;
        ApplyLight();
        return true;
    }
    public bool TryUpgrade()
    {
        if (!Owned || !Equipped || Level >= 2) return false;
        if(progression)
        {
            foreach(var stack in progression.Inventory)
                if(stack.item&&stack.item.kind==ScrapItemKind.AbilityCore&&stack.count>0)
                    return progression.TryInstall(stack.item,ScrapAbility.Flashlight);
            Notify("Necesitas un núcleo universal para mejorar la linterna.");return false;
        }
        if (!battery.TrySpend(UpgradeCost)) return false;
        level = 2;
        ApplyLight();
        Notify("NIVEL II INSTALADO · −5 de batería");
        return true;
    }
    public void SetPanelOpen(bool open)
    {
        if (open && integrity && integrity.IsDead) return;
        if (MissionsOpen) { SetMissionsOpen(false); if (!open) return; }
        if (MapOpen) { SetMapOpen(false); if (!open) return; }
        if (InventoryOpen)
        {
            SetInventoryOpen(false);
            if (!open) return;
        }
        if (PanelOpen == open || (!upgradeView && !equipmentView)) return;
        panelChangedFrame = Time.frameCount;
        PanelOpen = open;
        UpdatePanelCursor(open);
        if(upgradeView)upgradeView.Show(open,false);else equipmentView.Show(open);
        ScrapInterfaceAudio.Play(open?ScrapInterfaceAudio.Cue.Open:ScrapInterfaceAudio.Cue.Back);
    }
    public void SetInventoryOpen(bool open)
    {
        if (open && integrity && integrity.IsDead) return;
        if ((!upgradeView && !inventoryView) || InventoryOpen == open) return;
        if (open && PanelOpen) SetPanelOpen(false);
        panelChangedFrame = Time.frameCount;
        InventoryOpen = open;
        PanelOpen = open;
        UpdatePanelCursor(open);
        if(upgradeView)upgradeView.Show(open,true);else inventoryView.Show(open);
        ScrapInterfaceAudio.Play(open?ScrapInterfaceAudio.Cue.Open:ScrapInterfaceAudio.Cue.Back);
    }
    public void SetMapOpen(bool open)
    {
        if (open && integrity && integrity.IsDead) return;
        if (!mapView || MapOpen == open) return;
        if (open && PanelOpen) SetPanelOpen(false);
        panelChangedFrame = Time.frameCount;
        MapOpen = open;
        PanelOpen = open;
        UpdatePanelCursor(open);
        mapView.Show(open);
        ScrapInterfaceAudio.Play(open?ScrapInterfaceAudio.Cue.Open:ScrapInterfaceAudio.Cue.Back);
    }
    public void SetMissionsOpen(bool open)
    {
        if (MissionsOpen == open) return;
        var world = ScrapHybridWorld.Active;
        if (open)
        {
            if (!world || world.Missions == null || (integrity && integrity.IsDead) ||
                ScrapWorkshopStory.BlocksInput || ScrapPauseView.BlocksInput || HelpOpen) return;
            if (PanelOpen) SetPanelOpen(false);
            if (!missionView) missionView = gameObject.AddComponent<ScrapMissionView>();
        }
        panelChangedFrame = Time.frameCount;
        MissionsOpen = PanelOpen = open;
        UpdatePanelCursor(open);
        if (missionView) missionView.Show(open, world ? world.Missions : null);
        ScrapInterfaceAudio.Play(open ? ScrapInterfaceAudio.Cue.Open : ScrapInterfaceAudio.Cue.Back);
    }

    private void UpdatePanelCursor(bool open)
    {
        if (open)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (TryGetComponent<ScrapFirstPersonPlayer>(out var player))
        {
            player.RequestMouseLook();
        }
    }

    private void Notify(string value) { notice = value; noticeUntil = Time.unscaledTime + 4f; }
    public void ShowWorldNotice(string value)=>Notify(value);
    public void CloseForDeath()
    {
        if (HelpOpen) helpView.Dismiss();
        if (PanelOpen) SetPanelOpen(false);
    }
    private void SyncAbilities()
    {
        Equipped=progression.IsEquipped(ScrapAbility.Flashlight);
        if(!Equipped)IsOn=false;
        ApplyLight();
    }
    private void ApplyLight()
    {
        // The equipped module is functional but has no visible prop on the robot.
        if (mountedVisual) mountedVisual.SetActive(false);
        if (!flashlight) return;
        // Exterior roads use a separate rendering layer from the workshop.
        flashlight.renderingLayerMask = -1;
        var lightData = flashlight.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
        if (lightData) lightData.renderingLayers = (UnityEngine.RenderingLayerMask)uint.MaxValue;
        flashlight.renderMode = LightRenderMode.ForcePixel;
        bool next = Equipped && IsOn;
        if (next && !lightWasOn) lampResponse = 0;
        if (next != lightWasOn) switchAudio.PlayOneShot(ScrapInteractionAudio.Clip(next ? "switch_on" : "switch_off"), .32f);
        lightWasOn = next;
        flashlight.enabled = next;
        flashlight.range = Range;
        flashlight.spotAngle = Level >= 2 ? 60 : 48;
        flashlight.innerSpotAngle = Level >= 2 ? 35 : 26;
        flashlight.intensity = Level >= 2 ? 900 : 600;
    }
    private void OnDisable()
    {
        if (flashlight) flashlight.enabled = false;
        if (PanelOpen) SetPanelOpen(false);
    }
    private void OnDestroy(){if(progression)progression.Changed-=SyncAbilities;}
}
