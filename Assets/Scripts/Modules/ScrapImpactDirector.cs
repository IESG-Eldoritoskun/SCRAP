using UnityEngine;

/// <summary>Bounded, pooled impacts and a damped camera response to real damage events.</summary>
public sealed class ScrapImpactDirector : MonoBehaviour
{
    public GameObject metalImpact, solidImpact, shutdownImpact;
    [SerializeField, Range(0, 1)] private float damageCameraStrength = .75f;
    private sealed class Slot { public GameObject root; public ParticleSystem[] particles; public float remaining; }
    private readonly Slot[,] bank = new Slot[5, 4];
    private readonly int[] cursor = new int[5];
    private GameObject root;
    private float kick, damageFlash, nextDamageSound;
    private Vector3 damageAngles, angularVelocity, damagePosition, positionVelocity;
    private ScrapRobotModules modules;
    private ScrapFirstPersonPlayer player;
    private ScrapRobotIntegrity integrity;
    private ScrapBattery battery;
    private AudioClip[] hullHits;
    private AudioClip batteryHit;
    private int previousHit = -1, hitSide;
    private Color damageTint;
    private bool Blocked => !player || !player.enabled || (integrity && integrity.IsDead) || (modules && modules.BlocksGameplayInput) || Time.timeScale <= 0;
    public float DamageFlash => Blocked ? 0 : damageFlash;
    public Color DamageTint => damageTint;
    public Quaternion ViewRotation => Blocked ? Quaternion.identity : Quaternion.Euler(damageAngles * damageCameraStrength + new Vector3(-kick * .45f, Mathf.Sin(Time.time * 31) * kick * .13f, Mathf.Sin(Time.time * 23) * kick * .18f));
    public Vector3 ViewOffset => Blocked ? Vector3.zero : damagePosition * damageCameraStrength + new Vector3(Mathf.Sin(Time.time * 29), Mathf.Cos(Time.time * 23), 0) * kick * .003f;

    private void Start()
    {
        modules = GetComponent<ScrapRobotModules>(); player = GetComponent<ScrapFirstPersonPlayer>();
        integrity = GetComponent<ScrapRobotIntegrity>(); battery = GetComponent<ScrapBattery>();
        if (integrity) integrity.Damaged += HullDamaged;
        if (battery) battery.Damaged += BatteryDamaged;
        hullHits = Resources.LoadAll<AudioClip>("ScrapAudio/Immersion/HullHits");
        batteryHit = Resources.Load<AudioClip>("ScrapAudio/Immersion/BatteryDischarge");
        root = new GameObject("SCRAP · Banco de impactos");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, gameObject.scene);
        var prefabs = new[] { metalImpact, solidImpact, shutdownImpact,
            Resources.Load<GameObject>("ScrapWorld/Immersion/ElectricHit"), Resources.Load<GameObject>("ScrapWorld/Immersion/HullHit") };
        for (int type = 0; type < 5; type++) for (int n = 0; n < 4; n++)
        {
            if (!prefabs[type]) continue;
            var go = Instantiate(prefabs[type], root.transform); go.SetActive(false);
            bank[type, n] = new Slot { root = go, particles = go.GetComponentsInChildren<ParticleSystem>(true) };
        }
        ScrapCombatFeedback.Prepare(gameObject.scene);
    }
    public void Punch(float amount) => kick = Mathf.Min(1, kick + amount);
    private void HullDamaged(float amount, Vector3 source) => Damaged(amount, source, false);
    private void BatteryDamaged(float amount, Vector3 source) => Damaged(amount, source, true);
    private void Damaged(float amount, Vector3 source, bool electrical)
    {
        if (Blocked || amount <= 0) return;
        Vector3 incoming = source - transform.position; incoming.y = 0;
        if (incoming.sqrMagnitude < .001f) incoming = transform.forward;
        incoming.Normalize();
        Vector3 local = transform.InverseTransformDirection(incoming);
        float strength = Mathf.Clamp(amount / 24f, .3f, 1) * (electrical ? .6f : 1);
        float side = Mathf.Abs(local.x) > .15f ? local.x : (++hitSide % 2 == 0 ? .35f : -.35f);
        angularVelocity += new Vector3(32 * Mathf.Clamp(local.z, -.7f, 1), -12 * side, -42 * side) * strength;
        angularVelocity = Vector3.ClampMagnitude(angularVelocity, 85);
        positionVelocity += (-local * .3f + Vector3.down * .1f) * strength;
        positionVelocity = Vector3.ClampMagnitude(positionVelocity, .65f);
        damageFlash = Mathf.Min(1, damageFlash + strength);
        damageTint = electrical ? new Color(.15f, .8f, .75f) : new Color(.9f, .25f, .07f);
        var camera = player.GetComponentInChildren<Camera>();
        Vector3 point = player.IsThirdPerson || !camera ? transform.position + Vector3.up * 1.1f + incoming * .25f
            : camera.transform.TransformPoint(new Vector3(side * .28f, -.22f, .6f));
        Play(electrical ? 3 : 4, point, -incoming, electrical ? .6f : .45f);
        if (Time.time < nextDamageSound) return;
        nextDamageSound = Time.time + .09f;
        AudioClip clip = batteryHit;
        if (!electrical && hullHits.Length > 0)
        {
            int index = Random.Range(0, hullHits.Length);
            if (index == previousHit && hullHits.Length > 1) index = (index + 1) % hullHits.Length;
            previousHit = index; clip = hullHits[index];
        }
        ScrapCombatFeedback.ImportedSound(clip, point, true, electrical ? .21f : .3f, electrical ? 1.05f : .9f);
    }
    public void Impact(Vector3 position, Vector3 normal, bool metal, bool destroyed) => Play(destroyed ? 2 : metal ? 0 : 1, position, normal, 1);
    private void Play(int type, Vector3 position, Vector3 normal, float scale)
    {
        var slot = bank[type, cursor[type]++ % 4]; if (slot == null) return;
        foreach (var ps in slot.particles) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        slot.root.transform.SetPositionAndRotation(position + normal * .025f, normal.sqrMagnitude > .01f ? Quaternion.LookRotation(normal) : Quaternion.identity);
        slot.root.transform.localScale = Vector3.one * scale; slot.root.SetActive(true);
        foreach (var ps in slot.particles) ps.Play(false);
        slot.remaining = type == 2 ? 1.1f : .8f;
    }
    private void Update()
    {
        if (Blocked) { damageAngles = angularVelocity = damagePosition = positionVelocity = Vector3.zero; kick = damageFlash = 0; }
        if (Time.deltaTime <= 0) return;
        float dt = Mathf.Min(Time.deltaTime, .05f), step = dt * .5f;
        for (int i = 0; i < 2; i++)
        {
            angularVelocity += (-damageAngles * 115 - angularVelocity * 18) * step;
            damageAngles = Vector3.ClampMagnitude(damageAngles + angularVelocity * step, 2.3f);
            positionVelocity += (-damagePosition * 140 - positionVelocity * 21) * step;
            damagePosition = Vector3.ClampMagnitude(damagePosition + positionVelocity * step, .035f);
        }
        kick *= Mathf.Exp(-18 * dt); damageFlash = Mathf.MoveTowards(damageFlash, 0, dt * 3.5f);
        for (int type = 0; type < 5; type++) for (int n = 0; n < 4; n++)
        {
            var slot = bank[type, n]; if (slot == null || slot.remaining <= 0) continue;
            slot.remaining -= Time.deltaTime; if (slot.remaining <= 0) slot.root.SetActive(false);
        }
    }
    private void OnDestroy()
    {
        if (integrity) integrity.Damaged -= HullDamaged;
        if (battery) battery.Damaged -= BatteryDamaged;
        if (root) Destroy(root); ScrapCombatFeedback.Shutdown();
    }
}
