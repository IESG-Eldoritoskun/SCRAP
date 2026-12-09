using System.Collections.Generic;
using UnityEngine;

public sealed class ScrapStoryInteractable : MonoBehaviour
{
    public enum Kind { MaintenanceRobot, Terminal, CircuitSelector, DistributionConfirm, RecyclingRelay, RecyclingPump, CoreIsolation, CoreCooling, CoreRelay, CoreRestart, CoreExit }
    public Kind kind;
    public string recordId;
    public string displayName;
    public float range = 2.8f;
    public Vector3 focusOffset = Vector3.up * 1.1f;
    public int circuitIndex;
    public Transform selector;
    public Renderer statusIndicator;
    public TMPro.TMP_Text statusText;
    private Quaternion selectorRest;
    private MaterialPropertyBlock indicatorProperties;
    private void Awake() { if (selector) selectorRest = selector.localRotation; }
    private static readonly List<ScrapStoryInteractable> active = new List<ScrapStoryInteractable>();
    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);
    public bool IsCoreControl => kind >= Kind.CoreIsolation && kind <= Kind.CoreExit;
    public string Prompt
    {
        get
        {
            var story = ScrapWorkshopStory.Active;
            string verb;
            switch (kind)
            {
                case Kind.MaintenanceRobot: verb = "Hablar con "; break;
                case Kind.CircuitSelector: verb = story && story.CircuitActive(circuitIndex) ? "Desactivar " : "Activar "; break;
                case Kind.DistributionConfirm: verb = "Confirmar "; break;
                case Kind.RecyclingRelay: verb = story && story.RelayActive(circuitIndex) ? "Comprobar " : "Conectar "; break;
                case Kind.RecyclingPump: verb = story && story.RecyclingPumped ? "Consultar " : "Iniciar bombeo · "; break;
                case Kind.CoreIsolation: verb = story && story.CoreIsolated ? "Comprobar " : "Aislar "; break;
                case Kind.CoreCooling: verb = "Confirmar "; break;
                case Kind.CoreRelay: verb = "Sincronizar "; break;
                case Kind.CoreRestart: verb = story && story.CoreRestored ? "Consultar " : "Restaurar "; break;
                case Kind.CoreExit: verb = "Consultar "; break;
                default: verb = "Consultar "; break;
            }
            return (ScrapInput.UsingGamepad ? "Y · " : "E · ") + verb + displayName;
        }
    }
    private void Update()
    {
        bool recycling = kind == Kind.RecyclingRelay || kind == Kind.RecyclingPump;
        if (kind != Kind.CircuitSelector && kind != Kind.DistributionConfirm && !recycling && !IsCoreControl) return;
        var story = ScrapWorkshopStory.Active;
        bool on = story && (recycling ? kind == Kind.RecyclingRelay ? story.RelayActive(circuitIndex) : story.RecyclingPumped : kind == Kind.CircuitSelector ? story.CircuitActive(circuitIndex) : story.AssemblyPowerConfirmed);
        if (IsCoreControl) on = kind == Kind.CoreExit || story && (kind == Kind.CoreIsolation ? story.CoreIsolated : kind == Kind.CoreCooling ? story.CoreCoolingLatched || ScrapCorePuzzle.Active && ScrapCorePuzzle.Active.LoadReady : kind == Kind.CoreRelay ? story.CoreRelayActive(circuitIndex) : story.CoreRestored);
        if (selector) selector.localRotation = Quaternion.Slerp(selector.localRotation, selectorRest * Quaternion.Euler(0, 0, on ? -30 : 30), 1 - Mathf.Exp(-12 * Time.deltaTime));
        if (statusIndicator)
        {
            if (indicatorProperties == null) indicatorProperties = new MaterialPropertyBlock();
            var color = on ? new Color(.2f, .88f, .75f) : new Color(.45f, .26f, .1f);
            statusIndicator.GetPropertyBlock(indicatorProperties);
            indicatorProperties.SetColor("_BaseColor", color);
            indicatorProperties.SetColor("_EmissionColor", color * (on ? 1.3f : .15f));
            statusIndicator.SetPropertyBlock(indicatorProperties);
        }
        if (statusText && story)
        {
            string text = IsCoreControl ? story.CoreStatus : recycling ? story.RecyclingStatus : story.DistributionStatus;
            if (statusText.text != text) statusText.text = text;
        }
    }
    public static ScrapStoryInteractable Nearby(Vector3 position)
    {
        ScrapStoryInteractable nearest = null;
        float best = float.PositiveInfinity;
        var camera = Camera.main;
        foreach (var point in active)
        {
            if (!point) continue;
            Vector3 target = point.transform.position + point.focusOffset;
            Vector3 start = position + Vector3.up * 1.1f;
            float distance = (target - start).sqrMagnitude;
            if (distance > point.range * point.range) continue;
            float score = distance;
            if (camera && (point.kind == Kind.CircuitSelector || point.kind == Kind.DistributionConfirm || point.IsCoreControl))
            {
                float facing = Vector3.Dot(camera.transform.forward, (target - camera.transform.position).normalized);
                if (facing < .5f) continue;
                score += (1 - facing) * 15;
            }
            if (score >= best) continue;
            bool blocked = false;
            foreach (var hit in Physics.RaycastAll(start, (target - start).normalized, Mathf.Sqrt(distance), ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(point.transform) && !hit.collider.GetComponentInParent<ScrapFirstPersonPlayer>()) { blocked = true; break; }
            if (!blocked) { nearest = point; best = score; }
        }
        return nearest;
    }
}
