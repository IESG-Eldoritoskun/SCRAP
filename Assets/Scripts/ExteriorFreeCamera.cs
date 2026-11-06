using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Press F7 while playing to enter or exit a free camera for reviewing the exterior.
/// WASD moves, Q/E moves down/up, Shift boosts speed and the mouse looks around.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class ExteriorFreeCamera : MonoBehaviour
{
    [SerializeField] private float speed = 18f;
    [SerializeField] private float boostMultiplier = 3f;
    [SerializeField] private float mouseSensitivity = 2.2f;
    [SerializeField] private bool startAutomaticallyWhenAlone = true;

    private Camera freeCamera;
    private bool activePreview;
    private float pitch;
    private float yaw;
    private CursorLockMode priorLockMode;
    private bool priorCursorVisible;
    private readonly Dictionary<Camera, bool> cameraStates = new Dictionary<Camera, bool>();
    private readonly Dictionary<AudioListener, bool> listenerStates = new Dictionary<AudioListener, bool>();

    private void Awake()
    {
        freeCamera = GetComponent<Camera>();
    }

    private void Start()
    {
        // Exterior_Fabrica can be opened and played by itself. In that case it
        // has no player camera, so start the review camera immediately instead
        // of leaving the Game view on "No cameras rendering".
        if (startAutomaticallyWhenAlone && !HasActiveAlternativeCamera())
            BeginPreview();
        else
        {
            freeCamera.enabled = false;
            var listener = GetComponent<AudioListener>();
            if (listener) listener.enabled = false;
        }
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f7Key.wasPressedThisFrame)
        {
            // When this scene is run by itself there is no player camera to
            // restore, so F7 must never turn the only rendering camera off.
            if (activePreview)
            {
                if (HasSavedActiveCamera()) EndPreview();
            }
            else BeginPreview();
        }
        if (!activePreview) return;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && HasSavedActiveCamera())
        {
            EndPreview();
            return;
        }

        var mouse = Mouse.current;
        Vector2 mouseDelta = mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
        yaw += mouseDelta.x * mouseSensitivity * 0.08f;
        pitch = Mathf.Clamp(pitch - mouseDelta.y * mouseSensitivity * 0.08f, -85f, 85f);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        if (keyboard == null) return;
        Vector3 movement = new Vector3(
            (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
            (keyboard.eKey.isPressed ? 1f : 0f) - (keyboard.qKey.isPressed ? 1f : 0f),
            (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
        if (movement.sqrMagnitude > 1f) movement.Normalize();
        float currentSpeed = speed * ((keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed) ? boostMultiplier : 1f);
        transform.position += transform.TransformDirection(movement) * currentSpeed * Time.unscaledDeltaTime;
    }

    private void BeginPreview()
    {
        cameraStates.Clear();
        listenerStates.Clear();
        foreach (Camera camera in FindObjectsByType<Camera>())
        {
            if (camera == freeCamera) continue;
            cameraStates[camera] = camera.enabled;
            camera.enabled = false;
        }
        foreach (AudioListener listener in FindObjectsByType<AudioListener>())
        {
            listenerStates[listener] = listener.enabled;
            listener.enabled = false;
        }
        yaw = transform.eulerAngles.y;
        pitch = NormalizePitch(transform.eulerAngles.x);
        priorLockMode = Cursor.lockState;
        priorCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        freeCamera.enabled = true;
        activePreview = true;
    }

    private void EndPreview()
    {
        freeCamera.enabled = false;
        foreach (var state in cameraStates)
            if (state.Key) state.Key.enabled = state.Value;
        foreach (var state in listenerStates)
            if (state.Key) state.Key.enabled = state.Value;
        Cursor.lockState = priorLockMode;
        Cursor.visible = priorCursorVisible;
        activePreview = false;
    }

    private static float NormalizePitch(float angle) => angle > 180f ? angle - 360f : angle;

    private bool HasActiveAlternativeCamera()
    {
        foreach (Camera camera in FindObjectsByType<Camera>())
            if (camera != freeCamera && camera.enabled && camera.gameObject.activeInHierarchy)
                return true;
        return false;
    }

    private bool HasSavedActiveCamera()
    {
        foreach (var state in cameraStates)
            if (state.Key && state.Value) return true;
        return false;
    }

    private void OnDisable()
    {
        if (activePreview) EndPreview();
    }
}
