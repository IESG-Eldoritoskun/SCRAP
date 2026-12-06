using UnityEngine;

/// <summary>Structural health, independent of the battery and upgrade resources.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(ScrapFirstPersonPlayer))]
public sealed class ScrapRobotIntegrity : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maximum = 100f;
    [SerializeField, Min(0f)] private float spawnProtection = 3f;
    [SerializeField] private ScrapLostLoot lootPrefab;
    private ScrapFirstPersonPlayer player;
    private ScrapRobotModules modules;
    private ScrapBattery battery;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private float current, lastHit = float.NegativeInfinity, protectedUntil;
    public enum Failure { Integrity, Battery }
    public event System.Action Died;
    public event System.Action<float, Vector3> Damaged;

    public float Current => current;
    public float Maximum => maximum;
    public float Fraction => maximum > 0 ? current / maximum : 0;
    public float LastDamageAmount { get; private set; }
    public bool RecentlyDamaged => Time.unscaledTime - lastHit < .8f;
    public bool IsDead { get; private set; }
    public Failure Cause { get; private set; }
    public int DroppedQuantity { get; private set; }
    public ScrapLostLoot LootPrefab => lootPrefab;
    public void RestoreIntegrity(float value){current=Mathf.Clamp(value,1,Maximum);IsDead=false;lastHit=float.NegativeInfinity;}
    public bool IsProtected => Time.unscaledTime < protectedUntil;

    private void Awake()
    {
        player = GetComponent<ScrapFirstPersonPlayer>();
        modules = GetComponent<ScrapRobotModules>();
        battery = GetComponent<ScrapBattery>();
        if (battery) battery.Depleted += BatteryDepleted;
        current = maximum;
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
    }

    public bool TakeDamage(float amount) => TakeDamage(amount, transform.position + transform.forward);
    public bool TakeDamage(float amount, Vector3 source)
    {
        if (amount <= 0 || !player.enabled || IsDead || IsProtected || (modules && modules.BlocksGameplayInput)) return false;
        var combat=GetComponent<ScrapCombatAbilities>();if(combat)amount=combat.FilterDamage(amount);if(amount<=0)return false;
        LastDamageAmount = Mathf.Min(current, amount);
        current = Mathf.Max(0, current - amount);
        lastHit = Time.unscaledTime;
        Damaged?.Invoke(LastDamageAmount, source);
        if (current <= 0) EnterDeath(Failure.Integrity);
        return true;
    }

    private void Update()
    {
        // Also covers a depleted value set before the player finished loading.
        if (!IsDead && player.enabled && battery && battery.Energy <= 0) EnterDeath(Failure.Battery);
    }

    private void BatteryDepleted() => EnterDeath(Failure.Battery);

    private void EnterDeath(Failure cause)
    {
        if (IsDead || !player.enabled) return;
        Cause = cause;
        IsDead = true;
        ScrapAssemblyLockdown.ReleaseAfterPlayerDeath();
        if (modules) modules.CloseForDeath();
        DropLoot();
        Died?.Invoke();
    }

    private void DropLoot()
    {
        DroppedQuantity = 0;
        var progression = GetComponent<ScrapRobotProgression>();
        if (!progression || !lootPrefab) return;
        Vector3 position = transform.position;
        var hits = Physics.RaycastAll(position + Vector3.up * 2f, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (hit.normal.y < .6f || hit.transform.IsChildOf(transform) || hit.transform.GetComponentInParent<UnityEngine.AI.NavMeshAgent>()) continue;
            position = hit.point; break;
        }
        var cache = Instantiate(lootPrefab, position + Vector3.up * .12f, Quaternion.identity);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cache.gameObject, gameObject.scene);
        var loot = progression.ExtractCarriedLoot();
        foreach (var entry in loot) DroppedQuantity += entry.count;
        if (DroppedQuantity == 0) { Destroy(cache.gameObject); return; }
        cache.Initialize(loot);
    }

    public void RespawnAtWorkshop()
    {
        if (!IsDead) return;
        player.ResetAfterReboot(spawnPosition, spawnRotation);
        foreach (var lockdown in FindObjectsByType<ScrapAssemblyLockdown>()) lockdown.ResetAfterPlayerReboot();
        current = maximum;
        if (battery) battery.RestoreFull();
        lastHit = float.NegativeInfinity;
        protectedUntil = Time.unscaledTime + spawnProtection;
        IsDead = false;
        if (modules) modules.ShowWorldNotice(DroppedQuantity > 0 ? "REINICIO COMPLETADO · Regresa a recuperar tu botín perdido (marcado en el mapa)" : "REINICIO COMPLETADO · Integridad y batería restauradas");
    }

    private void OnDestroy() { if (battery) battery.Depleted -= BatteryDepleted; }
}
