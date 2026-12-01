using UnityEngine;

/// <summary>Local simulation for the additional fleet; navigation and individual save state remain loaded.</summary>
[DefaultExecutionOrder(900)]
public sealed class ScrapRobotPopulationZone : MonoBehaviour
{
    public GameObject actors;
    public float activationDistance = 180;
    private Transform player;
    private float nextCheck;
    private void Start() => Refresh();
    private void Update()
    {
        if(Time.unscaledTime<nextCheck)return;
        nextCheck=Time.unscaledTime+.5f;Refresh();
    }
    private void Refresh()
    {
        if(!actors)return;
        if(!player){var p=FindAnyObjectByType<ScrapFirstPersonPlayer>();if(p)player=p.transform;}
        if(!player)return;
        float distance=activationDistance+(actors.activeSelf?30:0);
        bool active=(player.position-transform.position).sqrMagnitude<distance*distance;
        // Only the parent is toggled. A defeated robot's activeSelf remains false across unload/reload.
        if(actors.activeSelf!=active)actors.SetActive(active);
    }
}
