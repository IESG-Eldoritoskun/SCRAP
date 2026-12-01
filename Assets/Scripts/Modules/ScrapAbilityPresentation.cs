using UnityEngine;

/// <summary>Asset-based, scene-owned ability effects; no changes to damage or movement rules.</summary>
[DefaultExecutionOrder(250), DisallowMultipleComponent]
public sealed class ScrapAbilityPresentation : MonoBehaviour
{
    private enum Effect { Pulse, Shield, ShieldHit, Dash, Jump, Landing, Cloak, Muzzle }
    private sealed class Slot
    {
        public GameObject root;
        public ParticleSystem[] particles;
        public float remaining;
        public bool follow;
        public Vector3 offset;
    }
    private readonly Slot[,] bank = new Slot[8, 3];
    private readonly int[] cursors = new int[8];
    private GameObject bankRoot;
    private ScrapCombatAbilities combat;
    private ScrapRobotModules modules;
    private ScrapRobotIntegrity health;
    private AudioSource hum;
    private bool wasShield, wasCloaked, initialized;
    private float gestureAge = 10, gestureDuration, shieldHitAt;
    private ScrapAbility gesture;
    public bool LastJumpBoosted { get; private set; }
    public float GestureWeight => gestureAge < gestureDuration && health && !health.IsDead && !modules.BlocksGameplayInput
        ? Mathf.SmoothStep(0, 1, Mathf.Min(gestureAge / .09f, (gestureDuration - gestureAge) / .2f)) : 0;
    public Quaternion ViewRotation => Quaternion.Euler(-GestureWeight * (gesture == ScrapAbility.Dash ? .7f : .3f), 0,
        GestureWeight * (gesture == ScrapAbility.Dash ? -1.2f : gesture == ScrapAbility.Shield ? .45f : 0));

    private void Awake()
    {
        combat = GetComponent<ScrapCombatAbilities>(); modules = GetComponent<ScrapRobotModules>(); health = GetComponent<ScrapRobotIntegrity>();
    }
    private void Start() => Initialize();
    private void Initialize()
    {
        if (initialized) return;
        initialized = true;
        bankRoot = new GameObject("SCRAP · Efectos de habilidades");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(bankRoot, gameObject.scene);
        for (int type = 0; type < 8; type++)
        {
            var prefab = Resources.Load<GameObject>("ScrapAbilityFX/" + (Effect)type);
            if (!prefab) continue;
            for (int i = 0; i < 3; i++)
            {
                var go = Instantiate(prefab, bankRoot.transform); go.SetActive(false);
                bank[type, i] = new Slot { root = go, particles = go.GetComponentsInChildren<ParticleSystem>(true) };
            }
        }
        var audio = new GameObject("Resonancia de módulos"); audio.transform.SetParent(transform, false);
        hum = audio.AddComponent<AudioSource>(); hum.playOnAwake = false; hum.loop = true;
        hum.spatialBlend = 0; hum.dopplerLevel = 0; hum.volume = 0;
        hum.clip = Resources.Load<AudioClip>("ScrapAudio/Ambient/StationHum");
        var filter = audio.AddComponent<AudioLowPassFilter>(); filter.cutoffFrequency = 1800;
    }
    private void Emit(Effect effect, Vector3 position, Quaternion rotation, float scale, bool follow = false, Color? tint = null)
    {
        Initialize();
        int type = (int)effect; var slot = bank[type, cursors[type]++ % 3]; if (slot == null) return;
        foreach (var ps in slot.particles) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        slot.root.transform.SetPositionAndRotation(position, rotation); slot.root.transform.localScale = Vector3.one * scale;
        slot.follow = follow; slot.offset = transform.InverseTransformPoint(position); slot.remaining = 1.25f;
        slot.root.SetActive(true);
        foreach (var ps in slot.particles) { if (tint.HasValue) { var main = ps.main; main.startColor = tint.Value; } ps.Play(false); }
    }
    public void Activate(ScrapAbility ability, float radius = 1)
    {
        gesture = ability; gestureAge = 0;
        gestureDuration = ability == ScrapAbility.ElectricPulse ? .65f : ability == ScrapAbility.Camouflage ? .7f : .45f;
        switch (ability)
        {
            case ScrapAbility.ElectricPulse:
                Emit(Effect.Pulse, transform.position + Vector3.up * .15f, Quaternion.identity, radius);
                if (combat) GetComponent<ScrapImpactDirector>()?.Punch(.3f);
                break;
            case ScrapAbility.Shield:
            case ScrapAbility.DeployableBarrier:
                Emit(Effect.Shield, transform.position + Vector3.up, Quaternion.identity, 1, true);
                ScrapCombatFeedback.Sound("moduleon", transform.position, true, .12f); break;
            case ScrapAbility.Dash:
                Emit(Effect.Dash, transform.position + Vector3.up * .35f, Quaternion.LookRotation(-transform.forward), 1);
                break;
            case ScrapAbility.JumpAssist:
                LastJumpBoosted = true;
                Emit(Effect.Jump, transform.position + Vector3.up * .08f, Quaternion.LookRotation(Vector3.down), 1);
                ScrapCombatFeedback.Sound("boost", transform.position, true, .22f); break;
            case ScrapAbility.Camouflage:
                Emit(Effect.Cloak, transform.position + Vector3.up, Quaternion.identity, 1, true);
                ScrapCombatFeedback.Sound("cloak", transform.position, true, .19f); break;
        }
    }
    public void ShieldImpact()
    {
        if (Time.time < shieldHitAt) return;
        shieldHitAt = Time.time + .12f;
        Emit(Effect.ShieldHit, transform.position + Vector3.up + transform.forward * .7f, transform.rotation, 1);
    }
    public void Muzzle(Vector3 position, Vector3 direction, Color color, bool heavy)
    {
        Emit(Effect.Muzzle, position, Quaternion.LookRotation(direction), heavy ? .7f : .35f, false, color);
    }
    public void Land(float airTime)
    {
        if (LastJumpBoosted || airTime > .2f)
        {
            Emit(Effect.Landing, transform.position + Vector3.up * .04f, Quaternion.identity, LastJumpBoosted ? .8f : Mathf.Clamp(airTime, .25f, .6f));
            var feedback = GetComponent<ScrapImpactDirector>();
            if (feedback) feedback.Punch(LastJumpBoosted ? .3f : Mathf.Clamp(airTime * .35f, .06f, .22f));
        }
        LastJumpBoosted = false;
    }
    public bool TryGesture(bool right, out Vector3 target, out Quaternion rotation)
    {
        float sign = right ? 1 : -1;
        float extend = Mathf.Sin(Mathf.Clamp01(gestureAge / Mathf.Max(.01f, gestureDuration)) * Mathf.PI);
        var local = new Vector3(sign * .28f, 1.12f, .26f);
        if (gesture == ScrapAbility.Flashlight) local = new Vector3(sign * .24f, right ? 1.42f : 1.03f, .25f);
        else if (gesture == ScrapAbility.ElectricPulse) local += new Vector3(sign * .08f, .05f, .18f) * extend;
        else if (gesture == ScrapAbility.Shield || gesture == ScrapAbility.DeployableBarrier) local = new Vector3(sign * .22f, right ? 1.08f : 1.3f, right ? .24f : .45f);
        else if (gesture == ScrapAbility.Camouflage) local = new Vector3(-sign * .1f, 1.18f, .28f);
        else local = new Vector3(sign * .28f, .95f, .19f);
        target = transform.TransformPoint(local); rotation = transform.rotation * Quaternion.Euler(-15 * extend, 0, sign * 8);
        return GestureWeight > 0;
    }
    private void Update()
    {
        if (!initialized) return;
        if (Time.deltaTime > 0) gestureAge += Time.deltaTime;
        bool shield = health && !health.IsDead && combat.ShieldPoints > 0 && GetComponent<ScrapRobotProgression>().IsEquipped(ScrapAbility.Shield);
        bool cloaked = health && !health.IsDead && combat.IsCloaked;
        if (wasShield && !shield) ScrapCombatFeedback.Sound("moduleoff", transform.position, true, .1f);
        if (wasCloaked && !cloaked)
        {
            Emit(Effect.Cloak, transform.position + Vector3.up, Quaternion.identity, .7f, true);
            ScrapCombatFeedback.Sound("cloakoff", transform.position, true, .12f);
        }
        wasShield = shield; wasCloaked = cloaked;
        if (hum && hum.clip)
        {
            bool audible = (shield || cloaked) && !modules.BlocksGameplayInput;
            hum.volume = Mathf.MoveTowards(hum.volume, audible ? (shield ? .045f : .025f) : 0, Time.deltaTime * .15f);
            hum.pitch = shield ? 1.15f : .72f;
            if (hum.volume > .001f && !hum.isPlaying) hum.Play();
            if (!audible && hum.volume <= .001f && hum.isPlaying) hum.Stop();
        }
        foreach (var slot in bank)
        {
            if (slot == null || slot.remaining <= 0) continue;
            slot.remaining -= Time.deltaTime;
            if (slot.follow) slot.root.transform.position = transform.TransformPoint(slot.offset);
            if (slot.remaining <= 0) slot.root.SetActive(false);
        }
    }
    private void OnDestroy() { if (bankRoot) Destroy(bankRoot); }
}
