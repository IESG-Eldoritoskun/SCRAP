using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class ScrapBattery : MonoBehaviour
{
    [SerializeField, Min(1)] private float capacity = 100f;
    [SerializeField, Min(0)] private float walkingCostPerMeter = .14f;
    [SerializeField, Min(0)] private float runningCostPerMeter = .22f;
    [SerializeField, Min(1)] private float rechargePerSecond = 15f;
    private float energy;
    public event System.Action Depleted;
    public event System.Action<float, Vector3> Damaged;
    private bool charging;
    private ScrapRobotProgression progression;
    public float Energy => Mathf.Min(energy,Capacity);
    public float Capacity => capacity+(progression?progression.CapacityBonus:0);
    private float CostMultiplier => progression?progression.EnergyMultiplier:1;
    public float Fraction => Capacity > 0 ? Energy / Capacity : 0;
    public bool IsCharging => charging;
    private float lastDamageTime = float.NegativeInfinity;
    public bool RecentlyDamaged => Time.unscaledTime - lastDamageTime < .8f;
    public float LastDamageAmount { get; private set; }
    public bool CanSprint => energy > Capacity * .1f;
    public float MovementMultiplier => energy <= 0 ? .5f : 1f;
    public float WalkingRange => walkingCostPerMeter > 0 ? Energy / (walkingCostPerMeter*CostMultiplier) : float.PositiveInfinity;
    public ScrapChargingStation NearbyStation { get; private set; }

    private void Awake() { progression=GetComponent<ScrapRobotProgression>();energy=capacity; }

    private void Update()
    {
        energy=Mathf.Min(energy,Capacity);
        var modules = GetComponent<ScrapRobotModules>();
        if (modules && modules.BlocksGameplayInput) return;
        NearbyStation = null;
        bool deniedService = false;
        float closest = float.PositiveInfinity;
        foreach (var station in ScrapChargingStation.ActiveStations)
        {
            if (!station) continue;
            float distance = (station.transform.position - transform.position).sqrMagnitude;
            if(!station.Available){if(distance<=station.InteractionRadius*station.InteractionRadius)deniedService=true;continue;}
            if (distance <= station.InteractionRadius * station.InteractionRadius && distance < closest)
            { NearbyStation = station; closest = distance; }
        }
        if (!NearbyStation) charging = false;
        if (Application.isFocused && ScrapInput.Available && ScrapInput.Pressed(UnityEngine.InputSystem.Key.E) && !(modules && modules.PickupNearby) && !ScrapUpgradePickup.Nearby(transform.position) && !ScrapLostLoot.Nearby(transform.position))
        {
            if (NearbyStation) charging = !charging && energy < Capacity;
            else
            {
                if(deniedService)modules?.ShowWorldNotice("SERVICIO RETIRADO · Esta unidad perdió la confianza tras ser atacada.");
                var gate = ScrapEnergyGate.Nearby(transform.position);
                if (gate) gate.TryOpen(this);
            }
        }
        if (charging)
        {
            energy = Mathf.Min(Capacity, energy + rechargePerSecond * Time.deltaTime);
            if (energy >= Capacity) charging = false;
        }
    }

    // Called with actual horizontal displacement, so blocked movement costs nothing.
    public void ReportMovement(float meters, bool running)
    {
        if (meters <= .0001f || meters > 10f) return;
        charging = false;
        Spend(meters * (running ? runningCostPerMeter : walkingCostPerMeter)*CostMultiplier);
    }

    // Shared entry point for future arm, sensor and propulsion abilities.
    public bool TrySpend(float amount)
    {
        if (amount < 0 || energy < amount) return false;
        Spend(amount);
        return true;
    }

    public bool StartCharging()
    {
        if (!NearbyStation || !NearbyStation.Available || energy >= Capacity) return false;
        charging = true;
        return true;
    }
    public void TakeDamage(float amount) => TakeDamage(amount, transform.position + transform.forward);
    public void TakeDamage(float amount, Vector3 source)
    {
        LastDamageAmount=0;var combat=GetComponent<ScrapCombatAbilities>();if(combat)amount=combat.FilterDamage(amount);
        if(amount<=0)return;
        charging=false;
        LastDamageAmount=Mathf.Min(energy,amount);
        lastDamageTime=Time.unscaledTime;
        Spend(amount);
        if (LastDamageAmount > 0) Damaged?.Invoke(LastDamageAmount, source);
    }

    private void Spend(float amount)
    {
        float previous = energy;
        energy = Mathf.Max(0, energy - amount);
        if (previous > 0 && energy <= 0) { charging = false; Depleted?.Invoke(); }
    }

    public void RestoreFull()
    {
        energy = Capacity;
        charging = false;
        lastDamageTime = float.NegativeInfinity;
    }
    public void RestoreEnergy(float value){energy=Mathf.Clamp(value,0,Capacity);charging=false;lastDamageTime=float.NegativeInfinity;}
}
