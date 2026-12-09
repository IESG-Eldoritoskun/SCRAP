using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ScrapWorkshopTutorial : MonoBehaviour
{
    [SerializeField] private ScrapPushCrate crate;
    [SerializeField] private BoxCollider plate;
    [SerializeField] private Transform door;
    [SerializeField] private Transform doorSeam;
    [SerializeField] private Transform doorControl;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private GameObject lockedSign;
    [SerializeField] private Renderer[] plateIndicators;
    private ScrapFirstPersonPlayer player;
    private Vector3 doorClosed, seamClosed;
    private float opening, weightTime;
    private ScrapDoorAudio doorAudio;
    private float resetHoldTime;
    private bool resetConsumed;
    public bool Unlocked { get; private set; }
    public bool IsOpen { get; private set; }
    public void RestoreState(bool unlocked,bool open){Unlocked=unlocked;IsOpen=open&&unlocked;if(lockedSign)lockedSign.SetActive(!unlocked);if(unlocked&&statusText)statusText.text="ACCESO HABILITADO\nE · ABRIR / CERRAR";}
    public static ScrapWorkshopTutorial Active { get; private set; }
    private void OnEnable() => Active = this;
    private void OnDisable() { if (doorAudio) doorAudio.SetMotion(opening, opening); if (Active == this) Active = null; }
    private void Awake()
    {
        if(statusText && !statusText.GetComponent<ScrapInputHintText>())statusText.gameObject.AddComponent<ScrapInputHintText>();
        doorAudio = door.GetComponent<ScrapDoorAudio>() ?? door.gameObject.AddComponent<ScrapDoorAudio>();
        doorClosed = door.localPosition;
        if (doorSeam) seamClosed = doorSeam.localPosition;
        player = FindAnyObjectByType<ScrapFirstPersonPlayer>();
    }
    public string Prompt(Vector3 position)
    {
        if (NearDoor(position)) return Unlocked ? (IsOpen ? "E · Cerrar puerta" : "E · Abrir puerta") : "ACCESO BLOQUEADO · Lleva la caja a la placa";
        if (Vector3.Distance(position, crate.transform.position) < 3f)
            return "WASD · Empuja la caja hacia la placa   |   Mantén R · Recolocar caja";
        return !Unlocked && Vector3.Distance(position, plate.transform.position) < 13f
            ? "TALLER · Coloca la caja sobre la placa de carga pesada" : "";
    }
    private bool NearDoor(Vector3 position)
    {
        var delta = position - doorControl.position;
        return new Vector2(delta.x, delta.z).magnitude < 3.2f && Mathf.Abs(delta.y) < 3f;
    }
    public bool TryToggle(Vector3 position)
    {
        if (!Unlocked || !NearDoor(position)) return false;
        IsOpen = !IsOpen;
        return true;
    }
    private void FixedUpdate()
    {
        if (Unlocked) return;
        // Only this crate counts; the player and incidental props cannot complete the tutorial.
        var center = crate.GetComponent<BoxCollider>().bounds.center;
        var target = plate.bounds;
        bool onPlate = Mathf.Abs(center.x - target.center.x) < .6f
            && Mathf.Abs(center.z - target.center.z) < .6f
            && Mathf.Abs(crate.GetComponent<BoxCollider>().bounds.min.y - target.min.y) < .35f;
        weightTime = onPlate ? weightTime + Time.fixedDeltaTime : 0;
        if (weightTime < .4f) return;
        Unlocked = true;
        if (lockedSign) lockedSign.SetActive(false);
        if (statusText) statusText.text = "ACCESO HABILITADO\nE · ABRIR / CERRAR";
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", new Color(50f / 255f, 223f / 255f, 192f / 255f));
        block.SetColor("_EmissionColor", new Color(50f / 255f, 223f / 255f, 192f / 255f) * 2f);
        foreach (var indicator in plateIndicators) if (indicator) indicator.SetPropertyBlock(block);
    }
    private void Update()
    {
        if (!player) player = FindAnyObjectByType<ScrapFirstPersonPlayer>();
        var modules = player ? player.GetComponent<ScrapRobotModules>() : null;
        if (player && Application.isFocused && ScrapInput.Available && !(modules && (modules.BlocksGameplayInput || modules.PickupNearby)))
        {
            if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.E)) TryToggle(player.transform.position);
            bool wantsReset = ScrapInput.Held(UnityEngine.InputSystem.Key.R) && Vector3.Distance(player.transform.position, crate.transform.position) < 3f;
            if (!wantsReset) { resetHoldTime = 0; resetConsumed = false; }
            else if (!resetConsumed)
            {
                resetHoldTime += Time.deltaTime;
                if (resetHoldTime >= 1f) { crate.ResetCrate(); resetConsumed = true; }
            }
        }
        else { resetHoldTime = 0; resetConsumed = false; }
        // Keep the gate raised while the player occupies the threshold.
        bool occupied = player && Mathf.Abs(player.transform.position.x - door.position.x) < .9f
            && Mathf.Abs(player.transform.position.z - door.position.z) < 2f;
        float previousOpening = opening;
        opening = Mathf.MoveTowards(opening, IsOpen || occupied && Unlocked ? 1f : 0f, Time.deltaTime);
        doorAudio.SetMotion(previousOpening, opening);
        door.localPosition = doorClosed + Vector3.up * (opening * 3.1f);
        if (doorSeam) doorSeam.localPosition = seamClosed + Vector3.up * (opening * 3.1f);
    }
}
