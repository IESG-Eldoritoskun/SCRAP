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
    private bool charging;
    public float Energy => energy;
    public float Capacity => capacity;
    public float Fraction => capacity > 0 ? energy / capacity : 0;
    public bool IsCharging => charging;
    public bool CanSprint => energy > capacity * .1f;
    public float MovementMultiplier => energy <= 0 ? .5f : 1f;
    public float WalkingRange => walkingCostPerMeter > 0 ? energy / walkingCostPerMeter : float.PositiveInfinity;
    public ScrapChargingStation NearbyStation { get; private set; }

    private void Awake() => energy = capacity;

    private void Update()
    {
        var modules = GetComponent<ScrapRobotModules>();
        if (modules && modules.BlocksGameplayInput) return;
        NearbyStation = null;
        float closest = float.PositiveInfinity;
        foreach (var station in ScrapChargingStation.ActiveStations)
        {
            if (!station) continue;
            float distance = (station.transform.position - transform.position).sqrMagnitude;
            if (distance <= station.InteractionRadius * station.InteractionRadius && distance < closest)
            { NearbyStation = station; closest = distance; }
        }
        if (!NearbyStation) charging = false;
        if (Application.isFocused && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && !(modules && modules.PickupNearby))
        {
            if (NearbyStation) charging = !charging && energy < capacity;
            else
            {
                var gate = ScrapEnergyGate.Nearby(transform.position);
                if (gate) gate.TryOpen(this);
            }
        }
        if (charging)
        {
            energy = Mathf.Min(capacity, energy + rechargePerSecond * Time.deltaTime);
            if (energy >= capacity) charging = false;
        }
    }

    // Called with actual horizontal displacement, so blocked movement costs nothing.
    public void ReportMovement(float meters, bool running)
    {
        if (meters <= .0001f || meters > 10f) return;
        charging = false;
        energy = Mathf.Max(0, energy - meters * (running ? runningCostPerMeter : walkingCostPerMeter));
    }

    // Shared entry point for future arm, sensor and propulsion abilities.
    public bool TrySpend(float amount)
    {
        if (amount < 0 || energy < amount) return false;
        energy -= amount;
        return true;
    }

    public bool StartCharging()
    {
        if (!NearbyStation || energy >= capacity) return false;
        charging = true;
        return true;
    }
}
