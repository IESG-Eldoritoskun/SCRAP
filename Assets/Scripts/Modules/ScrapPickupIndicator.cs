using UnityEngine;
using UnityEngine.Rendering;

/// <summary>A quiet, depth-tested marker attached to a pickup's visible root.</summary>
[DisallowMultipleComponent]
public sealed class ScrapPickupIndicator : MonoBehaviour
{
    [SerializeField] private Material indicatorMaterial;
    [SerializeField] private Camera viewer;
    [SerializeField] private Color tint = new Color(.28f, .75f, .69f, 1f);
    [SerializeField] private float ringRadius = .24f;
    [SerializeField] private float ringOffset = -.12f;
    [SerializeField] private float markerHeight = .39f;
    [SerializeField] private float visibleDistance = 18f;
    private LineRenderer ring;
    private LineRenderer marker;
    private LineRenderer orbit;
    private const int RingSegments = 48;
    public void SetTint(Color value) => tint = value;

    private void Awake()
    {
        if (!viewer) viewer = Camera.main;
        if (!indicatorMaterial) { enabled = false; return; }
        ring = CreateLine("Pickup ring", RingSegments, .008f);
        marker = CreateLine("Pickup marker", 4, .007f);
        orbit = CreateLine("Pickup orbit", 10, .009f);
        orbit.loop = false;
    }

    private LineRenderer CreateLine(string label, int count, float width)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        child.layer = gameObject.layer;
        var line = child.AddComponent<LineRenderer>();
        line.sharedMaterial = indicatorMaterial;
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = count;
        line.widthMultiplier = width;
        line.numCornerVertices = 2;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.lightProbeUsage = LightProbeUsage.Off;
        line.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return line;
    }

    private void LateUpdate()
    {
        if (!ring || !marker) return;
        if (!viewer) viewer = Camera.main;
        var origin = transform.position;
        float distance = viewer ? Vector3.Distance(viewer.transform.position, origin) : 3f;
        float fade = Mathf.InverseLerp(.45f, .95f, distance)
            * (1f - Mathf.InverseLerp(visibleDistance - 3f, visibleDistance, distance));
        float breath = .85f + .15f * Mathf.Sin(Time.time * 1.6f);
        ring.enabled = marker.enabled = orbit.enabled = fade > .01f;
        SetColor(ring, .30f * fade * breath);
        SetColor(marker, .48f * fade * breath);
        SetColor(orbit, .38f * fade * breath);
        var center = origin + Vector3.up * ringOffset;
        float radius = ringRadius * (1f + .035f * Mathf.Sin(Time.time * 1.6f));
        for (int i = 0; i < RingSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / RingSegments;
            ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius);
        }
        for (int i = 0; i < orbit.positionCount; i++)
        {
            float angle = Time.time * .65f + i * .065f;
            orbit.SetPosition(i, center + Vector3.up * .004f + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius);
        }
        // A tiny outline, rather than a glowing billboard, keeps the object readable.
        var up = viewer ? viewer.transform.up : Vector3.up;
        var right = viewer ? viewer.transform.right : Vector3.right;
        center = origin + Vector3.up * (markerHeight + Mathf.Sin(Time.time * 1.6f) * .025f);
        float turn = Mathf.Sin(Time.time * .8f) * 12f * Mathf.Deg2Rad;
        var rotatedRight = right * Mathf.Cos(turn) + up * Mathf.Sin(turn);
        up = up * Mathf.Cos(turn) - right * Mathf.Sin(turn);
        right = rotatedRight;
        marker.SetPosition(0, center + up * .065f);
        marker.SetPosition(1, center + right * .045f);
        marker.SetPosition(2, center - up * .065f);
        marker.SetPosition(3, center - right * .045f);
    }

    private void SetColor(LineRenderer line, float alpha)
    {
        var color = tint;
        color.a = alpha;
        line.startColor = line.endColor = color;
    }

    private void OnDisable()
    {
        if (ring) ring.enabled = false;
        if (marker) marker.enabled = false;
        if (orbit) orbit.enabled = false;
    }
}
