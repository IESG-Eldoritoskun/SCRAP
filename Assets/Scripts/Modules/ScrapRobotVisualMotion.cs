using UnityEngine;
using UnityEngine.AI;

/// <summary>Motion shared by the Tripo robot family; never drives gameplay position.</summary>
[DefaultExecutionOrder(80)]
public sealed class ScrapRobotVisualMotion : MonoBehaviour
{
    public enum Kind { Scout, Attacker, Gunner, HeavyGuardian, HeavyGunner, Collector, Maintenance, Charger, Transporter, Sentinel, RepairDrone, Tuerca }
    public Kind kind;
    public Animator animator;
    public Transform[] rotors = System.Array.Empty<Transform>();
    public Vector3 rotorAxis = Vector3.up;
    public Transform sensorHead, tool;
    public Transform[] hips = System.Array.Empty<Transform>();
    public Transform[] knees = System.Array.Empty<Transform>();
    public Transform[] feet = System.Array.Empty<Transform>();
    [Tooltip("Standing height in metres, used to match the in-place humanoid stride to movement.")]
    public float stature = 1.7f;
    public float walkBlendSpeed = 1.15f, runBlendSpeed = 3.1f;
    public float walkClipRate = 1f, runClipRate = 1f;
    public float quadrupedStride = .44f, quadrupedStepHeight = .12f;
    internal Vector3? ManualVelocity { get; set; }
    private Transform owner, upperArm, forearm, hand, leftArm, leftForearm, leftHand;
    private NavMeshAgent agent;
    private ScrapHeavyRobotEnemy heavy;
    private ScrapMeleeStrike melee;
    private ScrapEnemyVitality vitality;
    private ScrapFirstPersonPlayer player;
    private Vector3 rest, velocity;
    private Quaternion rotation, headRest, toolRest;
    private Vector3[] footRest;
    private float[] footSoles;
    private Quaternion[] footRotations;
    private Vector3[] legPoles;
    private Transform leftFoot, rightFoot, headBone;
    private float headTop;
    private float groundOffset;
    private Quaternion terrainTilt = Quaternion.identity;
    private float clock, gait, yaw, turn, leftSole, rightSole, stateAge, rotorSpeed, aimWeight;
    private string previousState;
    private bool hasLocomotionRate;
    private static readonly int LocomotionRate = Animator.StringToHash("LocomotionRate");
    private bool Flight => kind == Kind.Scout || kind == Kind.RepairDrone;
    private readonly RaycastHit[] groundHits = new RaycastHit[24];
    private CapsuleCollider[] bodyCapsules;
    private BoxCollider[] bodyBoxes;
    private float fixedBottom;

    private void Awake()
    {
        agent = GetComponentInParent<NavMeshAgent>();
        owner = agent ? agent.transform : transform.parent ? transform.parent : transform;
        if (!owner.GetComponent<ScrapRobotCombatReadout>()) owner.gameObject.AddComponent<ScrapRobotCombatReadout>();
        heavy = owner.GetComponent<ScrapHeavyRobotEnemy>();
        melee = owner.GetComponent<ScrapMeleeStrike>();
        vitality = owner.GetComponent<ScrapEnemyVitality>();
        rest = transform.localPosition; rotation = transform.localRotation; yaw = owner.eulerAngles.y;
        bodyCapsules = owner.GetComponents<CapsuleCollider>();
        bodyBoxes = owner.GetComponents<BoxCollider>();
        fixedBottom = float.PositiveInfinity;
        foreach (var renderer in GetComponentsInChildren<Renderer>())
            if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer) fixedBottom = Mathf.Min(fixedBottom, renderer.bounds.min.y - owner.position.y);
        if (fixedBottom == float.PositiveInfinity) fixedBottom = 0;
        gait = Mathf.Repeat(owner.position.x * .13f + owner.position.z * .07f, 1f);
        if(animator)foreach(var parameter in animator.parameters)
            if(parameter.nameHash==LocomotionRate&&parameter.type==AnimatorControllerParameterType.Float)hasLocomotionRate=true;
        if (sensorHead) headRest = sensorHead.localRotation;
        if (tool) toolRest = tool.localRotation;
        footRest = new Vector3[feet.Length];
        footSoles = new float[feet.Length];
        footRotations = new Quaternion[feet.Length];
        legPoles = new Vector3[feet.Length];
        for (int i = 0; i < feet.Length; i++) if (feet[i])
        {
            footRest[i] = transform.InverseTransformPoint(feet[i].position);
            footRotations[i] = Quaternion.Inverse(owner.rotation) * feet[i].rotation;
            Vector3 plane = Vector3.ProjectOnPlane(knees[i].position - hips[i].position,
                feet[i].position - hips[i].position).normalized;
            legPoles[i] = owner.InverseTransformDirection(plane.sqrMagnitude > .01f ? plane : owner.forward);
            var sole = feet[i].GetComponentInChildren<MeshRenderer>();
            footSoles[i] = sole ? Mathf.Max(.025f, feet[i].position.y - sole.bounds.min.y) : kind == Kind.Tuerca ? .018f : .05f;
        }
        if (!animator || !animator.isHuman) return;
        headBone = animator.GetBoneTransform(HumanBodyBones.Head);
        headTop = MeasureHeadTop(headBone);
        upperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        forearm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        leftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        leftForearm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        leftSole = MeasureSole(leftFoot);
        rightSole = MeasureSole(rightFoot);
    }

    private void Update()
    {
        if (Time.deltaTime <= 0f) return;
        clock += Time.deltaTime;
        float aiming = heavy && heavy.IsAttacking && !(vitality && vitality.IsStunned) ? 1f : 0f;
        aimWeight = Mathf.MoveTowards(aimWeight, aiming, Time.deltaTime * (aiming > 0 ? 4f : 3f));
        Vector3 desired = ManualVelocity ?? (agent && agent.enabled && agent.isOnNavMesh ? agent.velocity : Vector3.zero);
        desired.y = 0;
        velocity = Vector3.Lerp(velocity, desired, 1f - Mathf.Exp(-8f * Time.deltaTime));
        bool stationaryAction = (melee && melee.IsBusy) || (heavy && heavy.IsAttacking) || (vitality && vitality.IsStunned);
        float locomotionSpeed = stationaryAction ? 0f : velocity.magnitude;
        // Blending a slow walk with the long idle clip stretches the foot cycle.
        // Select a full gait and match its playback to the already smoothed velocity.
        if (animator) animator.SetFloat("Speed", hasLocomotionRate && locomotionSpeed > .04f
            ? Mathf.Max(walkBlendSpeed, locomotionSpeed) : locomotionSpeed);
        if(animator&&hasLocomotionRate)
        {
            float speed=locomotionSpeed, rate=1;
            if(speed>.04f)
            {
                float scale=Mathf.Max(.4f,stature/1.7f);
                float reference=speed<=walkBlendSpeed
                    ?1.15f*scale*walkClipRate
                    :Mathf.Lerp(1.15f*scale*walkClipRate,3.1f*scale*runClipRate,Mathf.InverseLerp(walkBlendSpeed,runBlendSpeed,speed));
                rate=Mathf.Clamp(speed/Mathf.Max(.04f,reference),.08f,3f);
            }
            // Only the Locomotion state reads this parameter. Attack timers and upper-body poses stay independent.
            animator.SetFloat(LocomotionRate,rate);
        }
        float angle = owner.eulerAngles.y;
        turn = Mathf.Lerp(turn, Mathf.Clamp(Mathf.DeltaAngle(yaw, angle) / Mathf.Max(.001f, Time.deltaTime), -90, 90), 1f - Mathf.Exp(-6f * Time.deltaTime));
        yaw = angle;
        if (!player) player = FindAnyObjectByType<ScrapFirstPersonPlayer>();
        if (heavy)
        {
            if (previousState != heavy.State) { previousState = heavy.State; stateAge = 0; }
            else stateAge += Time.deltaTime;
        }
    }

    private void LateUpdate()
    {
        if (!owner || Time.deltaTime <= 0f) return;
        float speed = velocity.magnitude;
        if (Flight)
        {
            Vector3 local = owner.InverseTransformDirection(velocity);
            transform.localPosition = rest + Vector3.up * (Mathf.Sin(clock * 1.4f) * .025f + Mathf.Sin(clock * .9f) * .008f);
            transform.localRotation = rotation * Quaternion.Euler(Mathf.Clamp(local.z * 2.5f, -7, 7), 0, Mathf.Clamp(-local.x * 3f - turn * .025f, -7, 7));
        }
        else if (animator) transform.localRotation = rotation * Quaternion.Euler(Mathf.Min(speed, 3f) * .7f, 0, -turn * .015f);
        float targetRotorSpeed = Flight ? 950f : heavy && heavy.IsAttacking ? Mathf.Lerp(140, 1250, heavy.ChargeProgress) : 0f;
        rotorSpeed = Mathf.Lerp(rotorSpeed, targetRotorSpeed, 1f - Mathf.Exp(-6f * Time.deltaTime));
        for (int i = 0; i < rotors.Length; i++)
        {
            if (rotors[i]) rotors[i].Rotate(rotorAxis, rotorSpeed * Time.deltaTime * (Flight && i % 2 == 1 ? -1 : 1), Space.Self);
        }
        if (sensorHead)
        {
            var sentinel = owner.GetComponent<ScrapSentinelRobot>();
            float targetYaw = Mathf.Sin(clock * .35f) * 55f;
            if (sentinel && sentinel.Tracking && player)
                targetYaw = Mathf.Clamp(Vector3.SignedAngle(owner.forward, player.transform.position - sensorHead.position, Vector3.up), -80, 80);
            sensorHead.localRotation = Quaternion.Slerp(sensorHead.localRotation, headRest * Quaternion.Euler(0, targetYaw, 0), 1 - Mathf.Exp(-4f * Time.deltaTime));
        }
        if (tool) tool.localRotation = toolRest * Quaternion.Euler(Mathf.Sin(clock * .65f) * 7f, 0, 0);
        if (kind == Kind.Transporter || kind == Kind.Tuerca) AnimateTransporter(speed);
        if (heavy && upperArm && forearm && hand && !(vitality && vitality.IsStunned))
        {
            if (heavy.role == ScrapHeavyRobotEnemy.Role.Gunner && aimWeight > .001f)
            {
                if (heavy.muzzle)
                {
                    Vector3 elbowDirection = (owner.forward * .25f + owner.right * .4f - Vector3.up * .8f).normalized;
                    Quaternion ready = Quaternion.FromToRotation(forearm.position - upperArm.position, elbowDirection) * upperArm.rotation;
                    upperArm.rotation = Quaternion.Slerp(upperArm.rotation, ready, aimWeight);
                    Vector3 direction = heavy.AimPoint - heavy.muzzle.position;
                    if (direction.sqrMagnitude > .01f)
                    {
                        Quaternion aim = Quaternion.FromToRotation(heavy.muzzle.forward, direction.normalized) * forearm.rotation;
                        forearm.rotation = Quaternion.Slerp(forearm.rotation, aim, aimWeight);
                    }
                }
            }
            else if (heavy.role == ScrapHeavyRobotEnemy.Role.Guardian && heavy.IsAttacking)
            {
                float raise = heavy.State == "CARGANDO" ? heavy.ChargeProgress : 1f - Mathf.SmoothStep(0, .7f, stateAge);
                PoseHammer(upperArm, forearm, hand, 1, raise);
                if (leftArm && leftForearm && leftHand) PoseHammer(leftArm, leftForearm, leftHand, -1, raise);
            }
        }
        if (animator && leftFoot && rightFoot) GroundHumanoid();
        else if (!Flight && kind != Kind.Transporter && kind != Kind.Tuerca) GroundFixed();
    }

    private void PoseHammer(Transform arm, Transform elbow, Transform wrist, float side, float raise)
    {
        float length = Vector3.Distance(arm.position, elbow.position) + Vector3.Distance(elbow.position, wrist.position);
        Vector3 ready = arm.position + owner.forward * length * .35f + Vector3.up * length * .55f + owner.right * side * length * .15f;
        Solve(arm, elbow, wrist, Vector3.Lerp(wrist.position, ready, raise), owner.right * side);
    }

    private void AnimateTransporter(float speed)
    {
        const float stance=.62f;
        float strideLength=Mathf.Max(.15f,quadrupedStride);
        gait += speed * Time.deltaTime / (strideLength/stance);
        if(Ground(owner.position+Vector3.up*1.2f,out var centerGround,2.7f))
        {
            float correction=Mathf.Clamp(centerGround.point.y-owner.position.y,-.6f,.6f);
            groundOffset=Mathf.Lerp(groundOffset,correction,1-Mathf.Exp(-12*Time.deltaTime));
            var targetTilt=Quaternion.FromToRotation(Vector3.up,owner.InverseTransformDirection(centerGround.normal));
            float angle=Quaternion.Angle(Quaternion.identity,targetTilt);
            if(angle>25)targetTilt=Quaternion.Slerp(Quaternion.identity,targetTilt,25/angle);
            terrainTilt=Quaternion.Slerp(terrainTilt,targetTilt,1-Mathf.Exp(-8*Time.deltaTime));
        }
        transform.localPosition = rest + Vector3.up * (groundOffset-(kind==Kind.Tuerca?.004f:.04f) + Mathf.Sin(gait*Mathf.PI*4)*(kind==Kind.Tuerca?.002f:.012f)*Mathf.Clamp01(speed));
        transform.localRotation = terrainTilt*Quaternion.Euler(Mathf.Min(speed,2)*.7f,0,Mathf.Clamp(-turn*.01f,-2,2))*rotation;
        if (Ground(owner.position + Vector3.up * .6f, out var bodyGround, 3)) AlignColliders(bodyGround.point.y);
        Vector3 direction=velocity.sqrMagnitude>.0025f?velocity.normalized:owner.forward;
        for (int i = 0; i < feet.Length && i < hips.Length && i < knees.Length; i++)
        {
            if (!hips[i] || !knees[i] || !feet[i]) continue;
            float phase = Mathf.Repeat(gait + (i == 0 || i == 3 ? 0 : .5f), 1);
            float stride = Mathf.Min(speed / .25f, 1f) * strideLength;
            float forward = phase < stance ? Mathf.Lerp(.5f, -.5f, phase / stance) : Mathf.Lerp(-.5f, .5f, Mathf.SmoothStep(0, 1, (phase - stance) / (1-stance)));
            float lift = phase < stance ? 0 : Mathf.Sin((phase - stance) / (1-stance) * Mathf.PI) * quadrupedStepHeight * Mathf.Min(speed, 1);
            Vector3 point = transform.TransformPoint(footRest[i]) + direction * (forward * stride);
            bool grounded=Ground(point + Vector3.up * .8f, out var ground, 1.8f);
            if (grounded) point.y = ground.point.y + footSoles[i];
            point.y += lift;
            Solve(hips[i], knees[i], feet[i], point, owner.TransformDirection(legPoles[i]));
            feet[i].rotation = (grounded?Quaternion.FromToRotation(owner.up,ground.normal):Quaternion.identity)*owner.rotation*footRotations[i];
        }
    }

    private bool Ground(Vector3 start, out RaycastHit result, float distance = .85f)
    {
        int count = Physics.RaycastNonAlloc(start, Vector3.down, groundHits, distance, ~0, QueryTriggerInteraction.Ignore);
        float nearest = float.PositiveInfinity;
        result = default;
        for (int i = 0; i < count; i++)
        {
            var hit = groundHits[i];
            if (hit.transform.IsChildOf(owner) || hit.collider.GetComponentInParent<ScrapFirstPersonPlayer>()) continue;
            if (hit.normal.y < .55f || hit.point.y > owner.position.y + (kind==Kind.Transporter?.9f:.75f) ||
                hit.collider.GetComponentInParent<NavMeshAgent>()) continue;
            if (hit.distance >= nearest) continue;
            nearest = hit.distance; result = hit;
        }
        return nearest < float.PositiveInfinity;
    }

    private float MeasureSole(Transform foot)
    {
        if (!foot) return .06f;
        float bottom = float.PositiveInfinity;
        foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mesh = skin.sharedMesh;
            int index = System.Array.IndexOf(skin.bones, foot);
            if (index < 0 || !mesh || !mesh.isReadable) continue;
            var points = mesh.vertices; var weights = mesh.boneWeights;
            Matrix4x4 matrix = foot.localToWorldMatrix * mesh.bindposes[index];
            for (int i = 0; i < points.Length; i++)
            {
                var w = weights[i];
                if ((w.boneIndex0 == index && w.weight0 > .5f) || (w.boneIndex1 == index && w.weight1 > .5f) ||
                    (w.boneIndex2 == index && w.weight2 > .5f) || (w.boneIndex3 == index && w.weight3 > .5f))
                    bottom = Mathf.Min(bottom, matrix.MultiplyPoint3x4(points[i]).y);
            }
        }
        return bottom < float.PositiveInfinity ? Mathf.Clamp(foot.position.y - bottom, .025f, .45f) : .06f;
    }

    private void GroundHumanoid()
    {
        float gap = float.PositiveInfinity;
        var leftStart = new Vector3(leftFoot.position.x, Mathf.Max(owner.position.y + .6f, leftFoot.position.y + .3f), leftFoot.position.z);
        var rightStart = new Vector3(rightFoot.position.x, Mathf.Max(owner.position.y + .6f, rightFoot.position.y + .3f), rightFoot.position.z);
        if (Ground(leftStart, out var left, 4))
            gap = leftFoot.position.y - leftSole - left.point.y;
        if (Ground(rightStart, out var right, 4))
            gap = Mathf.Min(gap, rightFoot.position.y - rightSole - right.point.y);
        if (gap == float.PositiveInfinity) return;
        float range = Mathf.Max(1.5f, stature * .9f);
        float target = Mathf.Clamp(groundOffset - gap, -range, range);
        groundOffset = Mathf.Lerp(groundOffset, target, 1f - Mathf.Exp(-14f * Time.deltaTime));
        transform.localPosition = rest + Vector3.up * groundOffset;
        if (Ground(owner.position + Vector3.up * .6f, out var center, 3)) AlignColliders(center.point.y);
    }

    private void GroundFixed()
    {
        if (!Ground(owner.position + Vector3.up * .6f, out var ground, 3)) return;
        float target = Mathf.Clamp(ground.point.y - owner.position.y - fixedBottom, -1.5f, 1.5f);
        groundOffset = Mathf.Lerp(groundOffset, target, 1 - Mathf.Exp(-14 * Time.deltaTime));
        transform.localPosition = rest + Vector3.up * groundOffset;
        AlignColliders(ground.point.y);
    }

    private void AlignColliders(float floor)
    {
        // Navigation still owns the root. Physics hitboxes follow the real floor instead of an approximate NavMesh height.
        float localFloor = owner.InverseTransformPoint(new Vector3(owner.position.x, floor + .02f, owner.position.z)).y;
        if (bodyCapsules != null) foreach (var capsule in bodyCapsules) if (capsule && capsule.direction == 1)
        {
            if (headBone)
            {
                float top = owner.InverseTransformPoint(headBone.position + Vector3.up * headTop).y;
                capsule.height = Mathf.Max(capsule.radius * 2, top - localFloor);
            }
            var center = capsule.center; center.y = localFloor + Mathf.Max(capsule.height * .5f, capsule.radius); capsule.center = center;
        }
        if (bodyBoxes != null) foreach (var box in bodyBoxes) if (box)
        {
            var center = box.center; center.y = localFloor + box.size.y * .5f; box.center = center;
        }
    }

    private float MeasureHeadTop(Transform head)
    {
        if (!head) return stature * .14f;
        float highest = float.NegativeInfinity;
        foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mesh = skin.sharedMesh; int bone = System.Array.IndexOf(skin.bones, head);
            if (bone < 0 || !mesh || !mesh.isReadable) continue;
            var vertices = mesh.vertices; var weights = mesh.boneWeights;
            var matrix = head.localToWorldMatrix * mesh.bindposes[bone];
            // Segment meshes can retain unused vertices. Only rendered triangles define the head shape.
            foreach (int i in mesh.triangles)
            {
                var w = weights[i];
                if ((w.boneIndex0 == bone && w.weight0 > .5f) || (w.boneIndex1 == bone && w.weight1 > .5f) ||
                    (w.boneIndex2 == bone && w.weight2 > .5f) || (w.boneIndex3 == bone && w.weight3 > .5f))
                    highest = Mathf.Max(highest, matrix.MultiplyPoint3x4(vertices[i]).y);
            }
        }
        return highest > float.NegativeInfinity ? Mathf.Clamp(highest - head.position.y, .08f, stature * .3f) : stature * .14f;
    }

    private void OnAnimatorIK(int layer)
    {
        if (!animator || !animator.isHuman || !owner) return;
        Foot(AvatarIKGoal.LeftFoot, HumanBodyBones.LeftFoot, leftSole);
        Foot(AvatarIKGoal.RightFoot, HumanBodyBones.RightFoot, rightSole);
        if (player && Vector3.Distance(owner.position, player.transform.position) < 7f)
        {
            animator.SetLookAtWeight(.25f, 0, .7f, .15f, .65f);
            animator.SetLookAtPosition(player.transform.position + Vector3.up * 1.3f);
        }
        else animator.SetLookAtWeight(0);
    }

    private void Foot(AvatarIKGoal goal, HumanBodyBones bone, float sole)
    {
        animator.SetIKPositionWeight(goal, 0); animator.SetIKRotationWeight(goal, 0);
        Transform foot = animator.GetBoneTransform(bone);
        if (!foot || !Ground(foot.position + Vector3.up * .3f, out var hit)) return;
        Vector3 desired = hit.point + Vector3.up * sole;
        if (Mathf.Abs(desired.y - foot.position.y) > .22f) return;
        float planted = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.04f, .16f, foot.position.y - desired.y));
        animator.SetIKPositionWeight(goal, .7f * planted); animator.SetIKRotationWeight(goal, .5f * planted);
        animator.SetIKPosition(goal, desired);
        animator.SetIKRotation(goal, Quaternion.FromToRotation(Vector3.up, hit.normal) * owner.rotation);
    }

    public static void Solve(Transform arm, Transform elbow, Transform end, Vector3 goal, Vector3 pole)
    {
        Vector3 origin = arm.position, delta = goal - origin;
        float a = Vector3.Distance(origin, elbow.position), b = Vector3.Distance(elbow.position, end.position);
        if (a < .001f || b < .001f || delta.sqrMagnitude < .000001f) return;
        float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .001f, (a+b)*.995f);
        Vector3 direction = delta.normalized, bend = Vector3.ProjectOnPlane(pole, direction).normalized;
        if (bend.sqrMagnitude < .01f) bend = Vector3.ProjectOnPlane(Vector3.up, direction).normalized;
        float along = (a*a-b*b+distance*distance)/(2f*distance);
        Vector3 joint = origin + direction*along + bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        arm.rotation = Quaternion.FromToRotation(elbow.position-origin,joint-origin)*arm.rotation;
        elbow.rotation = Quaternion.FromToRotation(end.position-elbow.position,origin+direction*distance-elbow.position)*elbow.rotation;
    }
}
