using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class ScrapFirstPersonPlayer : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Animator robotAnimator;
    [SerializeField] private Transform equipmentMount;
    [SerializeField] private float walkSpeed = 2.2f;
    [SerializeField] private float runSpeed = 5.5f;
    [SerializeField] private float crouchSpeed = 1.1f;
    [SerializeField] private float crouchHeight = 1.15f;
    [SerializeField] private float crouchCameraDrop = 0.55f;
    [SerializeField] private float postureCameraSpeed = 4f;
    [SerializeField] private float jumpHeight = 1f;
    [SerializeField, Range(0f, 1f)] private float jumpAnimationStart = 0.30f;
    [SerializeField, Range(0f, 1f)] private float jumpAnimationEnd = 0.60f;
    [SerializeField] private float mouseSensitivity = 0.12f;
    public void ApplyMouseSensitivity(float value) => mouseSensitivity = value;
    [SerializeField] private float thirdPersonDistance = 3.5f;
    [SerializeField] private float cameraCollisionRadius = 0.2f;
    private Vector3 firstPersonPosition;
    private Vector3 currentViewPosition;
    private Vector3 standingCenter;
    private Vector3 standingEquipmentPosition;
    private float standingHeight;
    private bool crouched;
    private readonly Collider[] standingObstacles = new Collider[32];
    private const int IgnoreRaycastLayer = 2;
    private const int FirstPersonEquipmentLayer = 9;
    private int bodyLayerMask;
    private int originalBodyMask;
    private bool thirdPerson;
    public bool IsThirdPerson => thirdPerson;
    public bool IsCrouched => crouched;
    private CharacterController controller;
    private ScrapBattery battery;
    private ScrapRobotModules modules;
    private ScrapRobotProgression progression;
    private ScrapRobotIntegrity integrity;
    private ScrapCombatAbilities combat;
    private float verticalSpeed;
    private Vector3 dashVelocity;
    private float dashRemaining;
    public bool IsDashing=>dashRemaining>0;
    public void BeginDash(Vector3 direction,float distance,float duration){dashVelocity=direction.normalized*(distance/duration);dashRemaining=duration;}
    private float jumpLaunchSpeed;
    private float pitch;
    private const float Gravity = 20f;
    private float timeWithoutGround;
    private Quaternion visualForward;
    private Vector3 visualRestPosition;
    private Transform leftFoot, rightFoot, leftToes, rightToes;
    private float visualGroundOffset;
    private float visualGroundOffsetVelocity;
    private readonly RaycastHit[] footGroundHits = new RaycastHit[16];
    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int GroundedId = Animator.StringToHash("Grounded");
    private static readonly int JumpPhaseId = Animator.StringToHash("JumpPhase");
    private static readonly int CrouchedId = Animator.StringToHash("Crouched");
    private readonly List<Behaviour> suspended = new List<Behaviour>();
    private CursorLockMode previousLock;
    private bool previousVisibility;
    private bool resumeMouseLook;

    private void OnEnable()
    {
        controller = GetComponent<CharacterController>();
        if (standingHeight <= 0f)
        {
            standingHeight = controller.height;
            standingCenter = controller.center;
        }
        crouched = controller.height < standingHeight - 0.01f;
        if (equipmentMount) standingEquipmentPosition = equipmentMount.localPosition;
        battery = GetComponent<ScrapBattery>();
        modules = GetComponent<ScrapRobotModules>();
        progression = GetComponent<ScrapRobotProgression>();
        integrity = GetComponent<ScrapRobotIntegrity>();
        combat = GetComponent<ScrapCombatAbilities>();
        mouseSensitivity = PlayerPrefs.GetFloat("SCRAP.MouseSensitivity", mouseSensitivity);
        if (robotAnimator)
        {
            robotAnimator.applyRootMotion = false;
            visualForward = robotAnimator.transform.localRotation;
            visualRestPosition = robotAnimator.transform.localPosition;
            visualGroundOffset = 0f;
            visualGroundOffsetVelocity = 0f;
            if (robotAnimator.isHuman)
            {
                leftFoot = robotAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFoot = robotAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
                leftToes = robotAnimator.GetBoneTransform(HumanBodyBones.LeftToes);
                rightToes = robotAnimator.GetBoneTransform(HumanBodyBones.RightToes);
            }
            robotAnimator.SetBool(GroundedId, true);
            robotAnimator.SetBool(CrouchedId, crouched);
        }
        timeWithoutGround = 0f;
        if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
        firstPersonPosition = playerCamera.transform.localPosition;
        currentViewPosition = firstPersonPosition;
        int bodyLayer = LayerMask.NameToLayer("SCRAP Player Body");
        bodyLayerMask = bodyLayer < 0 ? 0 : 1 << bodyLayer;
        originalBodyMask = playerCamera.cullingMask & bodyLayerMask;
        if (robotAnimator && bodyLayer >= 0)
        {
            foreach (var renderer in robotAnimator.GetComponentsInChildren<Renderer>(true))
            {
                // The armed first-person pose uses its own arms mesh under the same rig.
                if (renderer.gameObject.layer != FirstPersonEquipmentLayer)
                    renderer.gameObject.layer = bodyLayer;
            }
        }
        SetBodyVisible(thirdPerson);
        previousLock = Cursor.lockState;
        previousVisibility = Cursor.visible;
        LockCursor();
    }

    // All additive scenes have finished enabling their cameras before Start.
    private void Start()
    {
        if (!GetComponent<ScrapLightShadowBudget>()) gameObject.AddComponent<ScrapLightShadowBudget>();
        if (!GetComponent<ScrapPlayerAudio>()) gameObject.AddComponent<ScrapPlayerAudio>();
        if (!GetComponent<ScrapZoneMusic>()) gameObject.AddComponent<ScrapZoneMusic>();
        foreach (var camera in FindObjectsByType<Camera>())
            if (camera != playerCamera && camera.enabled && camera.targetTexture == null)
            { suspended.Add(camera); camera.enabled = false; }
        foreach (var listener in FindObjectsByType<AudioListener>())
            if (listener.gameObject != playerCamera.gameObject && listener.enabled)
            { suspended.Add(listener); listener.enabled = false; }
    }

    private void Update()
    {
        if ((modules && modules.BlocksGameplayInput) || (integrity && integrity.IsDead))
        {
            if (robotAnimator) robotAnimator.SetFloat(SpeedId, 0);
            return;
        }
        var mouse = Mouse.current;
        if (ScrapInput.Available && Application.isFocused && ScrapInput.Pressed(UnityEngine.InputSystem.Key.V))
        {
            thirdPerson = !thirdPerson;
            pitch = Mathf.Clamp(pitch, thirdPerson ? -35f : -85f, thirdPerson ? 70f : 85f);
        }
        if (ScrapInput.Available && ScrapInput.Pressed(UnityEngine.InputSystem.Key.Escape))
        { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        bool focus = Application.isFocused;
        bool resumed = TryResumeMouseLook(focus);
        if (!resumed && focus && mouse != null && mouse.leftButton.wasPressedThisFrame &&
            Cursor.lockState != CursorLockMode.Locked)
        {
            LockCursor();
            resumed = true;
        }
        // The recentering frame can contain motion from the cursor's last position in the menu.
        if (!resumed && Cursor.lockState == CursorLockMode.Locked && mouse != null)
        {
            var delta = mouse.delta.ReadValue() * mouseSensitivity;
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, thirdPerson ? -35f : -85f, thirdPerson ? 70f : 85f);
            playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
        if (focus && ScrapInput.Look.sqrMagnitude > .001f)
        {
            var delta = ScrapInput.Look * (150f * PlayerPrefs.GetFloat("SCRAP.MouseSensitivity", .12f) / .12f * Time.deltaTime);
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, thirdPerson ? -35f : -85f, thirdPerson ? 70f : 85f);
        }
        Vector2 input = Vector2.zero;
        bool running = false;
        if (ScrapInput.Available && Application.isFocused)
        {
            input = ScrapInput.Move;
            running = ScrapInput.Held(UnityEngine.InputSystem.Key.LeftShift) || ScrapInput.Held(UnityEngine.InputSystem.Key.RightShift);
            if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.LeftCtrl) || ScrapInput.Pressed(UnityEngine.InputSystem.Key.RightCtrl))
                TrySetCrouched(!crouched);
            if (!crouched && !IsChangingPosture() && controller.isGrounded && ScrapInput.Pressed(UnityEngine.InputSystem.Key.Space))
            {
                float boost=1;if(progression)progression.TryJumpBoost(out boost);
                verticalSpeed = Mathf.Sqrt(jumpHeight * boost * 2f * Gravity);
                jumpLaunchSpeed=verticalSpeed;
                if(boost>1)GetComponent<ScrapAbilityPresentation>()?.Activate(ScrapAbility.JumpAssist);
            }
        }
        if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed -= Gravity * Time.deltaTime;
        input = Vector2.ClampMagnitude(input, 1f);
        bool changingPosture = IsChangingPosture();
        if (changingPosture) input = Vector2.zero;
        running = running && !crouched && !changingPosture && (!battery || battery.CanSprint);
        var velocity = (transform.right * input.x + transform.forward * input.y)
            * (crouched ? crouchSpeed : running ? runSpeed : walkSpeed) * (battery ? battery.MovementMultiplier : 1f) * (progression?progression.SpeedMultiplier:1f);
        velocity.y = verticalSpeed;
        float dashStep=IsDashing?Mathf.Min(Time.deltaTime,dashRemaining):0;
        if(dashStep>0&&Time.deltaTime>0){velocity.x=dashVelocity.x*dashStep/Time.deltaTime;velocity.z=dashVelocity.z*dashStep/Time.deltaTime;}
        var beforeMove = transform.position;
        controller.Move(velocity * Time.deltaTime);
        dashRemaining=Mathf.Max(0,dashRemaining-dashStep);
        ScrapAssemblyLockdown.FollowPlayerMovement(this, beforeMove, controller.radius);
        if (battery)
        {
            var displacement = transform.position - beforeMove;
            displacement.y = 0;
            battery.ReportMovement(displacement.magnitude, running);
        }
        if ((controller.collisionFlags & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
            verticalSpeed = 0f;
        if (robotAnimator)
        {
            var horizontalVelocity = controller.velocity;
            horizontalVelocity.y = 0f;
            float speed = horizontalVelocity.magnitude;
            robotAnimator.SetFloat(SpeedId, speed < 0.08f ? 0f : speed, 0.1f, Time.deltaTime);

            // Small gaps between floor colliders must not restart the jump animation.
            timeWithoutGround = controller.isGrounded ? 0f : timeWithoutGround + Time.deltaTime;
            bool grounded = verticalSpeed <= 0f && (controller.isGrounded || timeWithoutGround < 0.08f);
            robotAnimator.SetBool(GroundedId, grounded);
            float launchSpeed = jumpLaunchSpeed>0?jumpLaunchSpeed:Mathf.Sqrt(Mathf.Max(0.01f, jumpHeight) * 2f * Gravity);
            float flight = Mathf.Clamp01((launchSpeed - verticalSpeed) / (2f * launchSpeed));
            // Match the clip's airborne interval to the physical jump arc.
            robotAnimator.SetFloat(JumpPhaseId, Mathf.Lerp(jumpAnimationStart, jumpAnimationEnd, flight));

            // Face the mesh toward travel, including strafing and walking backward.
            if ((combat && combat.HasEquippedWeapon) || (input.sqrMagnitude > 0.01f && speed > 0.08f))
            {
                var facing = combat && combat.HasEquippedWeapon ? visualForward : Quaternion.Euler(0f, Mathf.Atan2(input.x, input.y) * Mathf.Rad2Deg, 0f) * visualForward;
                robotAnimator.transform.localRotation = Quaternion.Slerp(robotAnimator.transform.localRotation,
                    facing, 1f - Mathf.Exp(-12f * Time.deltaTime));
            }
        }
    }

    private void LateUpdate()
    {
        AlignVisualWithGround();
        var targetViewPosition = firstPersonPosition - Vector3.up * (crouched ? crouchCameraDrop : 0f);
        currentViewPosition = Vector3.MoveTowards(currentViewPosition, targetViewPosition,
            postureCameraSpeed * Time.deltaTime);
        if (equipmentMount)
            equipmentMount.localPosition = standingEquipmentPosition + Vector3.up * (currentViewPosition.y - firstPersonPosition.y);
        var cameraTransform = playerCamera.transform;
        cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f) * (combat ? combat.ViewReaction : Quaternion.identity);
        if (!thirdPerson)
        {
            cameraTransform.localPosition = currentViewPosition + (combat ? combat.ViewDisplacement : Vector3.zero);
            SetBodyVisible(false);
            return;
        }

        var pivot = transform.TransformPoint(currentViewPosition);
        var direction = -cameraTransform.forward;
        float distance = thirdPersonDistance;
        // Ignore triggers and the player's own colliders when retracting at walls.
        foreach (var hit in Physics.SphereCastAll(pivot, cameraCollisionRadius,
                     direction, thirdPersonDistance, ~(1 << IgnoreRaycastLayer), QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(transform))
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - 0.05f));
        }
        cameraTransform.position = pivot + direction * distance;
        // Hide the mesh when a wall pushes the camera inside the robot.
        SetBodyVisible(distance > 0.6f);
    }

    private void SetBodyVisible(bool visible)
    {
        if (!playerCamera) return;
        int currentMask = playerCamera.cullingMask;
        int mask = (currentMask & ~bodyLayerMask) | (visible ? originalBodyMask : 0);
        if (mask != currentMask) playerCamera.cullingMask = mask;
    }

    private void AlignVisualWithGround()
    {
        if (!robotAnimator || !leftFoot || !rightFoot) return;
        float targetOffset = 0f;
        if (controller.isGrounded)
        {
            // Foot and toe joints sit slightly above the visible sole. Use the lowest
            // supported foot so the swinging foot keeps its walking animation.
            float gap = float.PositiveInfinity;
            MeasureFootGap(leftFoot, leftToes, ref gap);
            MeasureFootGap(rightFoot, rightToes, ref gap);
            if (!float.IsPositiveInfinity(gap))
                targetOffset = Mathf.Clamp(visualGroundOffset - gap / Mathf.Max(.01f, Mathf.Abs(transform.lossyScale.y)), -.45f, .20f);
        }
        // Following every airborne footfall makes the whole robot hop at stride rate.
        // Ease the terrain correction while preserving the clip's smaller body motion.
        visualGroundOffset = Mathf.SmoothDamp(visualGroundOffset, targetOffset,
            ref visualGroundOffsetVelocity, .18f, 1f, Time.deltaTime);
        robotAnimator.transform.localPosition = visualRestPosition + Vector3.up * visualGroundOffset;
    }

    private void MeasureFootGap(Transform foot, Transform toes, ref float lowestGap)
    {
        var sole = foot.position;
        if (toes && toes.position.y < sole.y) sole = toes.position;
        sole.y -= .045f;
        int count = Physics.RaycastNonAlloc(sole + Vector3.up * .35f, Vector3.down,
            footGroundHits, 1f, ~0, QueryTriggerInteraction.Ignore);
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = footGroundHits[i];
            if (hit.transform.IsChildOf(transform) || hit.normal.y < .5f) continue;
            if (Physics.GetIgnoreLayerCollision(gameObject.layer, hit.collider.gameObject.layer)) continue;
            if (hit.distance < nearest)
            {
                nearest = hit.distance;
                lowestGap = Mathf.Min(lowestGap, sole.y - hit.point.y);
            }
        }
    }

    public bool TrySetCrouched(bool value)
    {
        if (!controller || !controller.enabled || (modules && modules.BlocksGameplayInput)) return false;
        if (value == crouched) return true;
        if (value && !controller.isGrounded) return false;
        if (!value && !CanStand()) return false;

        // Keep the capsule's bottom fixed when changing its height.
        float height = value ? Mathf.Clamp(crouchHeight, controller.radius * 2f, standingHeight) : standingHeight;
        controller.height = height;
        controller.center = standingCenter - Vector3.up * ((standingHeight - height) * 0.5f);
        crouched = value;
        if (robotAnimator) robotAnimator.SetBool(CrouchedId, crouched);
        return true;
    }

    public bool CanStand()
    {
        if (!controller) return false;
        var scale = transform.lossyScale;
        float radius = controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float halfHeight = Mathf.Max(radius, standingHeight * Mathf.Abs(scale.y) * 0.5f);
        var center = transform.TransformPoint(standingCenter);
        var offset = transform.up * (halfHeight - radius);
        // A small inset avoids treating the supporting floor or a touching wall as a ceiling.
        int count = Physics.OverlapCapsuleNonAlloc(center - offset, center + offset,
            Mathf.Max(0.01f, radius - 0.02f), standingObstacles, ~0, QueryTriggerInteraction.Ignore);
        if (count == standingObstacles.Length) return false;
        for (int i = 0; i < count; i++)
        {
            var obstacle = standingObstacles[i];
            if (!obstacle || obstacle.transform.IsChildOf(transform)) continue;
            if (Physics.GetIgnoreLayerCollision(gameObject.layer, obstacle.gameObject.layer)) continue;
            return false;
        }
        return true;
    }

    private bool IsChangingPosture()
    {
        if (!robotAnimator || !robotAnimator.isActiveAndEnabled) return false;
        var state = robotAnimator.GetCurrentAnimatorStateInfo(0);
        if (state.IsName("Standing To Crouched") || state.IsName("Crouched To Standing")) return true;
        if (!robotAnimator.IsInTransition(0)) return false;
        var next = robotAnimator.GetNextAnimatorStateInfo(0);
        return next.IsName("Standing To Crouched") || next.IsName("Crouched To Standing");
    }

    internal void RequestMouseLook() => resumeMouseLook = true;

    private bool TryResumeMouseLook(bool focused)
    {
        if (!resumeMouseLook || !focused) return false;
        LockCursor();
        resumeMouseLook = Cursor.lockState != CursorLockMode.Locked;
        return true;
    }

    private static void LockCursor()
    { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

    internal void StopAtLockdown(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
        dashRemaining = 0f;
        verticalSpeed = Mathf.Min(0f, verticalSpeed);
    }

    public void ResetAfterReboot(Vector3 position, Quaternion rotation)
    {
        bool wasEnabled = controller.enabled;
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        controller.height = standingHeight;
        controller.center = standingCenter;
        crouched = false;
        verticalSpeed = -2f;
        dashRemaining=0;
        timeWithoutGround = jumpLaunchSpeed = visualGroundOffset = 0;
        pitch = 0;
        currentViewPosition = firstPersonPosition;
        if (equipmentMount) equipmentMount.localPosition = standingEquipmentPosition;
        if (robotAnimator)
        {
            robotAnimator.SetBool(CrouchedId, false);
            robotAnimator.SetBool(GroundedId, true);
            robotAnimator.SetFloat(SpeedId, 0);
            robotAnimator.transform.localPosition = visualRestPosition;
        }
        controller.enabled = wasEnabled;
    }

    private void OnDisable()
    {
        resumeMouseLook = false;
        SetBodyVisible(true);
        if (robotAnimator && standingHeight > 0f)
            robotAnimator.transform.localPosition = visualRestPosition;
        if (controller && standingHeight > 0f)
        {
            // Preserve a safe crouched capsule when disabled underneath a low ceiling.
            if (!crouched || CanStand())
            {
                controller.height = standingHeight;
                controller.center = standingCenter;
                crouched = false;
            }
        }
        if (playerCamera)
        {
            playerCamera.transform.localPosition = firstPersonPosition;
        }
        if (equipmentMount) equipmentMount.localPosition = standingEquipmentPosition;
        foreach (var item in suspended) if (item) item.enabled = true;
        suspended.Clear();
        Cursor.lockState = previousLock;
        Cursor.visible = previousVisibility;
    }
}
