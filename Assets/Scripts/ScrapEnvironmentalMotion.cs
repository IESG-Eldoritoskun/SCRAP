using System;
using UnityEngine;

/// <summary>Nearby mechanical motion and low-amplitude exterior wind.</summary>
public sealed class ScrapEnvironmentalMotion : MonoBehaviour
{
    public enum Motion { Rotate, FaultyRoller, TreeWind, EnergyPulse, Indicator }
    [Serializable]
    public sealed class Element
    {
        public Transform target;
        public Motion motion;
        public Vector3 axis = Vector3.up;
        public float speed = 20f;
        public float phase;
        [NonSerialized] public Quaternion restRotation;
        [NonSerialized] public Vector3 restScale;
        [NonSerialized] public Renderer renderer;
        [NonSerialized] public Color emission;
        [NonSerialized] public float angle;
        [NonSerialized] public bool visibleLastTick;
    }
    [SerializeField] private Element[] elements = Array.Empty<Element>();
    public Element[] Elements => elements;
    [SerializeField] private float activationDistance = 35f;
    private ScrapFirstPersonPlayer player;
    private float elapsed, tick;
    private MaterialPropertyBlock properties;

    private void Awake()
    {
        properties = new MaterialPropertyBlock();
        foreach (var e in elements)
        {
            if (!e.target) continue;
            e.restRotation = e.target.localRotation;
            e.restScale = e.target.localScale;
            e.renderer = e.target.GetComponent<Renderer>();
            if (e.renderer && e.renderer.sharedMaterial && e.renderer.sharedMaterial.HasProperty("_EmissionColor"))
                e.emission = e.renderer.sharedMaterial.GetColor("_EmissionColor");
        }
    }

    private void Update()
    {
        if (!player) player = FindFirstObjectByType<ScrapFirstPersonPlayer>();
        if (!player || Time.deltaTime <= 0f) return;
        elapsed += Time.deltaTime;
        tick += Time.deltaTime;
        if (tick < .033f) return;
        float delta = tick;
        tick = 0f;
        foreach (var e in elements)
        {
            if (!e.target) continue;
            bool nearby = (e.target.position - player.transform.position).sqrMagnitude < activationDistance * activationDistance;
            if (!nearby)
            {
                if (e.visibleLastTick && e.motion == Motion.TreeWind) e.target.localRotation = e.restRotation;
                e.visibleLastTick = false;
                continue;
            }
            e.visibleLastTick = true;
            float t = elapsed + e.phase;
            switch (e.motion)
            {
                case Motion.Rotate:
                    e.angle = Mathf.Repeat(e.angle + delta * e.speed, 360f);
                    e.target.localRotation = e.restRotation * Quaternion.AngleAxis(e.angle, e.axis);
                    break;
                case Motion.FaultyRoller:
                    float drive = Mathf.Repeat(t, 8f) < 5f ? 1f : -.12f;
                    e.angle = Mathf.Repeat(e.angle + delta * e.speed * drive, 360f);
                    e.target.localRotation = e.restRotation * Quaternion.AngleAxis(e.angle + Mathf.Sin(t * 19f) * .7f, e.axis);
                    break;
                case Motion.TreeWind:
                    float gust = Mathf.Sin(t * .65f) * .65f + Mathf.Sin(t * 1.13f) * .25f;
                    e.target.localRotation = e.restRotation * Quaternion.Euler(gust * .7f, 0f, Mathf.Sin(t * .8f) * .6f);
                    break;
                case Motion.EnergyPulse:
                    e.target.localScale = e.restScale * (1f + Mathf.Sin(t * 1.7f) * .018f);
                    SetEmission(e, .8f + Mathf.Sin(t * 1.7f) * .2f);
                    break;
                case Motion.Indicator:
                    SetEmission(e, Mathf.Repeat(t, 3.7f) < .18f ? .15f : 1f);
                    break;
            }
        }
    }

    private void SetEmission(Element e, float amount)
    {
        if (!e.renderer) return;
        e.renderer.GetPropertyBlock(properties);
        properties.SetColor("_EmissionColor", e.emission * amount);
        e.renderer.SetPropertyBlock(properties);
    }

    private void OnDisable()
    {
        foreach (var e in elements)
        {
            if (!e.target) continue;
            e.target.localRotation = e.restRotation;
            e.target.localScale = e.restScale;
            if (e.renderer && properties != null) SetEmission(e, 1f);
        }
    }
}
