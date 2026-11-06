using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Press F8 while playing to preview the exterior from a moving camera.
/// Press F8 again to return control to the cameras that were active before the preview.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class ExteriorFlyoverPreview : MonoBehaviour
{
    [SerializeField] private Transform[] waypoints;
    [SerializeField, Min(5f)] private float secondsPerSegment = 7f;
    [SerializeField] private bool loop = true;

    private Camera previewCamera;
    private float elapsed;
    private int segment;
    private bool previewing;
    private readonly Dictionary<Camera, bool> cameraStates = new Dictionary<Camera, bool>();
    private readonly Dictionary<AudioListener, bool> listenerStates = new Dictionary<AudioListener, bool>();

    private void Awake()
    {
        previewCamera = GetComponent<Camera>();
        previewCamera.enabled = false;
        var listener = GetComponent<AudioListener>();
        if (listener) listener.enabled = false;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)
        {
            if (previewing) EndPreview();
            else BeginPreview();
        }

        if (!previewing || waypoints == null || waypoints.Length < 2) return;

        elapsed += Time.unscaledDeltaTime;
        float rawProgress = elapsed / secondsPerSegment;
        if (rawProgress >= 1f)
        {
            elapsed = 0f;
            segment++;
            if (segment >= waypoints.Length - 1)
            {
                if (loop) segment = 0;
                else { EndPreview(); return; }
            }
        }

        Transform from = waypoints[segment];
        Transform to = waypoints[(segment + 1) % waypoints.Length];
        float progress = Mathf.SmoothStep(0f, 1f, rawProgress);
        transform.position = Vector3.Lerp(from.position, to.position, progress);
        Vector3 target = Vector3.Lerp(from.position + from.forward * 60f, to.position + to.forward * 60f, progress);
        transform.rotation = Quaternion.Slerp(from.rotation, Quaternion.LookRotation(target - transform.position, Vector3.up), .72f);
    }

    private void BeginPreview()
    {
        if (waypoints == null || waypoints.Length < 2) return;
        cameraStates.Clear();
        listenerStates.Clear();
        foreach (Camera camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (camera == previewCamera) continue;
            cameraStates[camera] = camera.enabled;
            camera.enabled = false;
        }
        foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
        {
            listenerStates[listener] = listener.enabled;
            listener.enabled = false;
        }
        transform.SetPositionAndRotation(waypoints[0].position, waypoints[0].rotation);
        elapsed = 0f;
        segment = 0;
        previewCamera.enabled = true;
        previewing = true;
    }

    private void EndPreview()
    {
        previewCamera.enabled = false;
        foreach (var state in cameraStates)
            if (state.Key) state.Key.enabled = state.Value;
        foreach (var state in listenerStates)
            if (state.Key) state.Key.enabled = state.Value;
        previewing = false;
    }

    private void OnDisable()
    {
        if (previewing) EndPreview();
    }
}
