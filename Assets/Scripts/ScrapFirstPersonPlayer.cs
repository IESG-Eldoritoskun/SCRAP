using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class ScrapFirstPersonPlayer : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Animator robotAnimator;
    [SerializeField] private float walkSpeed = 2.2f;
    [SerializeField] private float runSpeed = 5.5f;
    [SerializeField] private float jumpHeight = 1f;
    [SerializeField] private float mouseSensitivity = 0.12f;
    [SerializeField] private float thirdPersonDistance = 3.5f;
    [SerializeField] private float cameraCollisionRadius = 0.2f;
    private Vector3 firstPersonPosition;
    private int originalCameraMask;
    private bool thirdPerson;
    public bool IsThirdPerson => thirdPerson;
    private CharacterController controller;
    private ScrapBattery battery;
    private ScrapRobotModules modules;
    private float verticalSpeed;
    private float pitch;
    private const float Gravity = 20f;
    private float timeWithoutGround;
    private Quaternion visualForward;
    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int GroundedId = Animator.StringToHash("Grounded");
    private static readonly int JumpPhaseId = Animator.StringToHash("JumpPhase");
    private readonly List<Behaviour> suspended = new List<Behaviour>();
    private CursorLockMode previousLock;
    private bool previousVisibility;

    private void OnEnable()
    {
        controller = GetComponent<CharacterController>();
        battery = GetComponent<ScrapBattery>();
        modules = GetComponent<ScrapRobotModules>();
        mouseSensitivity = PlayerPrefs.GetFloat("SCRAP.MouseSensitivity", mouseSensitivity);
        if (robotAnimator)
        {
            robotAnimator.applyRootMotion = false;
            visualForward = robotAnimator.transform.localRotation;
            robotAnimator.SetBool(GroundedId, true);
        }
        timeWithoutGround = 0f;
        if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
        firstPersonPosition = playerCamera.transform.localPosition;
        originalCameraMask = playerCamera.cullingMask;
        previousLock = Cursor.lockState;
        previousVisibility = Cursor.visible;
        LockCursor();
    }

    // All additive scenes have finished enabling their cameras before Start.
    private void Start()
    {
        foreach (var camera in FindObjectsByType<Camera>())
            if (camera != playerCamera && camera.enabled && camera.targetTexture == null)
            { suspended.Add(camera); camera.enabled = false; }
        foreach (var listener in FindObjectsByType<AudioListener>())
            if (listener.gameObject != playerCamera.gameObject && listener.enabled)
            { suspended.Add(listener); listener.enabled = false; }
    }

    private void Update()
    {
        if (modules && modules.BlocksGameplayInput)
        {
            if (robotAnimator) robotAnimator.SetFloat(SpeedId, 0);
            return;
        }
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard != null && Application.isFocused && keyboard.vKey.wasPressedThisFrame)
        {
            thirdPerson = !thirdPerson;
            pitch = Mathf.Clamp(pitch, thirdPerson ? -35f : -85f, thirdPerson ? 70f : 85f);
        }
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Application.isFocused)
            LockCursor();
        if (Cursor.lockState == CursorLockMode.Locked && mouse != null)
        {
            var delta = mouse.delta.ReadValue() * mouseSensitivity;
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, thirdPerson ? -35f : -85f, thirdPerson ? 70f : 85f);
            playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
        Vector2 input = Vector2.zero;
        bool running = false;
        if (keyboard != null && Application.isFocused)
        {
            input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
            input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            running = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            if (controller.isGrounded && keyboard.spaceKey.wasPressedThisFrame)
                verticalSpeed = Mathf.Sqrt(jumpHeight * 2f * Gravity);
        }
        if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed -= Gravity * Time.deltaTime;
        input = Vector2.ClampMagnitude(input, 1f);
        running = running && (!battery || battery.CanSprint);
        var velocity = (transform.right * input.x + transform.forward * input.y)
            * (running ? runSpeed : walkSpeed) * (battery ? battery.MovementMultiplier : 1f);
        velocity.y = verticalSpeed;
        var beforeMove = transform.position;
        controller.Move(velocity * Time.deltaTime);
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
            float launchSpeed = Mathf.Sqrt(Mathf.Max(0.01f, jumpHeight) * 2f * Gravity);
            float flight = Mathf.Clamp01((launchSpeed - verticalSpeed) / (2f * launchSpeed));
            // The source clip takes off at 30% and touches down at 60%.
            // Follow the physical arc instead of replaying its long anticipation in midair.
            robotAnimator.SetFloat(JumpPhaseId, Mathf.Lerp(0.30f, 0.60f, flight));

            // Face the mesh toward travel, including strafing and walking backward.
            if (input.sqrMagnitude > 0.01f && speed > 0.08f)
            {
                var facing = Quaternion.Euler(0f, Mathf.Atan2(input.x, input.y) * Mathf.Rad2Deg, 0f) * visualForward;
                robotAnimator.transform.localRotation = Quaternion.Slerp(robotAnimator.transform.localRotation,
                    facing, 1f - Mathf.Exp(-12f * Time.deltaTime));
            }
        }
    }

    private void LateUpdate()
    {
        var cameraTransform = playerCamera.transform;
        cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        if (!thirdPerson)
        {
            cameraTransform.localPosition = firstPersonPosition;
            playerCamera.cullingMask = originalCameraMask & ~(1 << 2);
            return;
        }

        var pivot = transform.TransformPoint(firstPersonPosition);
        var direction = -cameraTransform.forward;
        float distance = thirdPersonDistance;
        // Ignore triggers and the player's own colliders when retracting at walls.
        foreach (var hit in Physics.SphereCastAll(pivot, cameraCollisionRadius,
                     direction, thirdPersonDistance, ~(1 << 2), QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(transform))
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - 0.05f));
        }
        cameraTransform.position = pivot + direction * distance;
        // Hide the mesh when a wall pushes the camera inside the robot.
        playerCamera.cullingMask = distance > 0.6f
            ? originalCameraMask | (1 << 2)
            : originalCameraMask & ~(1 << 2);
    }

    private static void LockCursor()
    { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

    private void OnDisable()
    {
        if (playerCamera)
        {
            playerCamera.transform.localPosition = firstPersonPosition;
            playerCamera.cullingMask = originalCameraMask;
        }
        foreach (var item in suspended) if (item) item.enabled = true;
        suspended.Clear();
        Cursor.lockState = previousLock;
        Cursor.visible = previousVisibility;
    }
}
