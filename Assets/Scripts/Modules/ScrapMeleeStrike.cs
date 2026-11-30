using UnityEngine;
using UnityEngine.AI;

/// <summary>A telegraphed battery strike for humanoid light attackers.</summary>
[RequireComponent(typeof(NavMeshAgent))]
public sealed class ScrapMeleeStrike : MonoBehaviour
{
    public Animator animator;
    [Min(.1f)] public float windup = .6f;
    [Min(.1f)] public float recovery = .8f;
    [Min(.1f)] public float reach = 1.65f;
    private const float SwingSeconds = .18f;
    private NavMeshAgent agent;
    private ScrapEnemyVitality vitality;
    private ScrapFirstPersonPlayer target;
    private ScrapBattery battery;
    private ScrapRobotModules modules;
    private Transform upperArm, forearm, hand, chest;
    private float elapsed, damage;
    private bool busy, resolved;
    private static readonly int Speed = Animator.StringToHash("Speed");

    public bool IsBusy => busy;
    public int Hits { get; private set; }
    public string State => elapsed < windup ? "PREPARA GOLPE" :
        elapsed < windup + SwingSeconds ? "GOLPE" : "RECUPERANDO";

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        vitality = GetComponent<ScrapEnemyVitality>();
        if (!animator || !animator.isHuman) return;
        upperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        forearm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        chest = animator.GetBoneTransform(HumanBodyBones.Chest);
    }

    public void BeginStrike(ScrapFirstPersonPlayer player, ScrapBattery playerBattery,
        ScrapRobotModules playerModules, float amount)
    {
        if (busy || !player || !playerBattery) return;
        target = player; battery = playerBattery; modules = playerModules; damage = amount;
        elapsed = 0f; resolved = false; busy = true;
        Vector3 facing = target.transform.position - transform.position; facing.y = 0f;
        if (facing.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(facing);
        ScrapCombatFeedback.Sound("moduleon", transform.position + Vector3.up, false, .12f);
    }

    private void Update()
    {
        if (animator) animator.SetFloat(Speed, busy || !agent || !agent.enabled ? 0f :
            agent.velocity.magnitude, .12f, Time.deltaTime);
        AdvanceStrike(Time.deltaTime);
    }

    private void AdvanceStrike(float seconds)
    {
        if (!busy || seconds <= 0f) return;
        if (!target || !target.enabled || !battery || battery.Energy <= 0f ||
            (vitality && (vitality.IsStunned || vitality.IsDefeated)))
        { CancelStrike(); return; }
        if (modules && modules.BlocksGameplayInput) return;
        elapsed += seconds;
        if (!resolved && elapsed >= windup)
        {
            resolved = true;
            ResolveStrike();
        }
        if (elapsed >= windup + SwingSeconds + recovery) busy = false;
    }

    private void ResolveStrike()
    {
        ScrapCombatFeedback.Sound("dash", transform.position + Vector3.up, false, .10f);
        if (!CanHit(target)) return;
        var collider = target.GetComponent<CharacterController>();
        Vector3 end = collider ? collider.bounds.center : target.transform.position + Vector3.up;
        if (ScrapDeployableBarrier.AbsorbBetween(transform.position + Vector3.up, end, damage)) return;
        battery.TakeDamage(damage);
        if (battery.LastDamageAmount <= 0f) return;
        Hits++;
        ScrapCombatFeedback.Sound("impact", end, false, .18f);
        var feedback = target.GetComponent<ScrapImpactDirector>();
        if (feedback) feedback.Punch(.12f);
        if (modules) modules.ShowWorldNotice("ATACANTE · −" + battery.LastDamageAmount.ToString("0") +
            " de batería · Esquiva cuando levante el brazo");
    }

    // Check range, facing and obstructions when the fist lands, rather than when it winds up.
    private bool CanHit(ScrapFirstPersonPlayer player)
    {
        Vector3 delta = player.transform.position - transform.position;
        if (Mathf.Abs(delta.y) > 1.4f) return false;
        delta.y = 0f;
        if (delta.sqrMagnitude > reach * reach ||
            (delta.sqrMagnitude > .001f && Vector3.Dot(transform.forward, delta.normalized) < .55f)) return false;
        var collider = player.GetComponent<CharacterController>();
        Vector3 start = transform.position + Vector3.up;
        Vector3 end = collider ? collider.bounds.center : player.transform.position + Vector3.up;
        Vector3 ray = end - start;
        foreach (var hit in Physics.RaycastAll(start, ray.normalized, ray.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(player.transform) ||
                hit.collider.GetComponent<ScrapBarrierPanel>()) continue;
            return false;
        }
        return true;
    }

    private void LateUpdate()
    {
        if (Time.deltaTime <= 0f || !busy || !upperArm || !forearm || !hand || !animator || !animator.enabled) return;
        float weight = Mathf.SmoothStep(0f, 1f, elapsed / .15f) *
            (1f - Mathf.SmoothStep(0f, 1f, (elapsed - windup - SwingSeconds) / recovery));
        if (chest) chest.rotation = Quaternion.AngleAxis(7f * weight, transform.right) * chest.rotation;
        Vector3 shoulder = upperArm.position;
        float upperLength = Vector3.Distance(shoulder, forearm.position);
        float lowerLength = Vector3.Distance(forearm.position, hand.position);
        float extension = Mathf.SmoothStep(0f, 1f, (elapsed - windup + .08f) / SwingSeconds);
        Vector3 ready = shoulder - transform.forward * .12f + transform.right * .16f + Vector3.up * .12f;
        Vector3 strike = shoulder + transform.forward * ((upperLength + lowerLength) * .96f) - Vector3.up * .04f;
        Vector3 goal = Vector3.Lerp(hand.position, Vector3.Lerp(ready, strike, extension), weight);
        SolveArm(shoulder, goal, upperLength, lowerLength);
    }

    private void SolveArm(Vector3 shoulder, Vector3 goal, float upperLength, float lowerLength)
    {
        if (upperLength < .001f || lowerLength < .001f) return;
        Vector3 direction = goal - shoulder;
        float distance = Mathf.Clamp(direction.magnitude, Mathf.Abs(upperLength - lowerLength) + .001f,
            (upperLength + lowerLength) * .995f);
        if (direction.sqrMagnitude < .000001f) return;
        direction.Normalize();
        Vector3 bend = Vector3.ProjectOnPlane(transform.right, direction).normalized;
        if (bend.sqrMagnitude < .01f) bend = Vector3.ProjectOnPlane(Vector3.up, direction).normalized;
        float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
        Vector3 elbow = shoulder + direction * along + bend * Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
        upperArm.rotation = Quaternion.FromToRotation(forearm.position - shoulder, elbow - shoulder) * upperArm.rotation;
        forearm.rotation = Quaternion.FromToRotation(hand.position - forearm.position,
            shoulder + direction * distance - forearm.position) * forearm.rotation;
    }

    public void CancelStrike() { busy = false; resolved = true; }
    private void OnDisable() => CancelStrike();
}
