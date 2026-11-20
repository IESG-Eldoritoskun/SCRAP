using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class ScrapEnergyGate : MonoBehaviour
{
    public static readonly List<ScrapEnergyGate> ActiveGates = new List<ScrapEnergyGate>();
    [SerializeField] private Transform gatePanel;
    [SerializeField, Min(0)] private float activationCost = 12f;
    private bool opened;
    private Vector3 closedPosition;
    public bool Opened => opened;
    private void Awake(){if(gatePanel)closedPosition=gatePanel.localPosition;}
    public void RestoreOpened(bool value){StopAllCoroutines();opened=value;if(gatePanel)gatePanel.localPosition=closedPosition+(value?Vector3.up*3.4f:Vector3.zero);}
    public string Prompt => "E · Abrir atajo (" + activationCost.ToString("0") + " de energía)";
    private void OnEnable() { if (!ActiveGates.Contains(this)) ActiveGates.Add(this); }
    private void OnDisable() => ActiveGates.Remove(this);

    public static ScrapEnergyGate Nearby(Vector3 position)
    {
        ScrapEnergyGate result = null;
        float closest = 3.2f * 3.2f;
        foreach (var gate in ActiveGates)
        {
            if (!gate || gate.opened) continue;
            float distance = (gate.transform.position - position).sqrMagnitude;
            if (distance < closest) { closest = distance; result = gate; }
        }
        return result;
    }

    public bool TryOpen(ScrapBattery battery)
    {
        if (opened || !gatePanel || !battery || !battery.TrySpend(activationCost)) return false;
        opened = true;
        StartCoroutine(RaisePanel());
        return true;
    }

    private IEnumerator RaisePanel()
    {
        Vector3 start = gatePanel.localPosition;
        float elapsed = 0;
        while (elapsed < 1.2f)
        {
            elapsed += Time.deltaTime;
            gatePanel.localPosition = start + Vector3.up * (3.4f * Mathf.SmoothStep(0, 1, elapsed / 1.2f));
            yield return null;
        }
    }
}
