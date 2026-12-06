using System.Collections.Generic;
using UnityEngine;

public sealed class ScrapChargingStation : MonoBehaviour
{
    public static readonly List<ScrapChargingStation> ActiveStations = new List<ScrapChargingStation>();
    [SerializeField, Min(.5f)] private float interactionRadius = 3.2f;
    public float InteractionRadius => interactionRadius;
    public bool Available {get{var civilian=GetComponentInParent<ScrapCivilianRobot>();return !civilian||civilian.ServiceAvailable;}}
    private void OnEnable() { if (!ActiveStations.Contains(this)) ActiveStations.Add(this); }
    private void OnDisable() => ActiveStations.Remove(this);
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }
}
