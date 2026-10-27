using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class ScrapFirstPersonPlayer : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Animator robotAnimator;
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float runSpeed = 6f;
    [SerializeField] private float jumpHeight = 1f;
    [SerializeField] private float mouseSensitivity = 0.12f;
    [SerializeField] private float thirdPersonDistance = 3.5f;
    [SerializeField] private float cameraCollisionRadius = 0.2f;
    private Vector3 firstPersonPosition;
    private int originalCameraMask;
    private bool thirdPerson;
    public bool IsThirdPerson => thirdPerson;
    private CharacterController controller;
    private float verticalSpeed;
    private float pitch;
    private readonly List<Behaviour> suspended = new List<Behaviour>();
    private CursorLockMode previousLock;
    private bool previousVisibility;

    private void OnEnable()
    {
        controller = GetComponent<CharacterController>();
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
        foreach (var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            if (camera != playerCamera && camera.enabled && camera.targetTexture == null)
            { suspended.Add(camera); camera.enabled = false; }
        foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            if (listener.gameObject != playerCamera.gameObject && listener.enabled)
            { suspended.Add(listener); listener.enabled = false; }
    }

    private void Update()
    {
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
                verticalSpeed = Mathf.Sqrt(jumpHeight * 2f * 20f);
        }
        if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed -= 20f * Time.deltaTime;
        input = Vector2.ClampMagnitude(input, 1f);
        var velocity = (transform.right * input.x + transform.forward * input.y)
            * (running ? runSpeed : walkSpeed);
        velocity.y = verticalSpeed;
        controller.Move(velocity * Time.deltaTime);
        if (robotAnimator)
        {
            var horizontalVelocity = controller.velocity;
            horizontalVelocity.y = 0f;
            robotAnimator.SetFloat("Speed", horizontalVelocity.magnitude, 0.12f, Time.deltaTime);
            robotAnimator.SetBool("Grounded", controller.isGrounded);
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
