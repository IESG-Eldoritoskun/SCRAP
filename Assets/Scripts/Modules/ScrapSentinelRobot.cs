using UnityEngine;

/// <summary>Stationary sentinels warn existing patrols; they never damage through walls.</summary>
public sealed class ScrapSentinelRobot : MonoBehaviour
{
    public Transform sensor;
    public float detectionDistance = 16f;
    public float alarmRadius = 30f;
    public bool Tracking { get; private set; }
    private ScrapFirstPersonPlayer player;
    private ScrapEnemyVitality vitality;
    private float awareness, nextAlarm;
    private void Awake()
    {
        vitality = GetComponent<ScrapEnemyVitality>();
        detectionDistance += 3f;
        alarmRadius += 5f;
    }
    private void Update()
    {
        if (Time.deltaTime <= 0) return;
        if (!player) player = FindAnyObjectByType<ScrapFirstPersonPlayer>();
        if (!player || !player.enabled || (vitality && vitality.IsStunned)) { Tracking=false; awareness=0; return; }
        var modules=player.GetComponent<ScrapRobotModules>();
        if(modules&&modules.BlocksGameplayInput)return;
        Vector3 start=sensor?sensor.position:transform.position+Vector3.up*1.3f;
        Vector3 direction=player.transform.position+Vector3.up-start;
        var combat=player.GetComponent<ScrapCombatAbilities>();
        bool visible=direction.magnitude<detectionDistance&&(!combat||!combat.IsCloaked)&&Vector3.Angle(sensor?sensor.forward:transform.forward,direction)<65f;
        visible &= !ScrapFoliageStealth.HiddenFrom(start,player);
        if(visible)foreach(var hit in Physics.RaycastAll(start,direction.normalized,direction.magnitude,~0,QueryTriggerInteraction.Ignore))
            if(!hit.transform.IsChildOf(transform)&&!hit.transform.IsChildOf(player.transform)){visible=false;break;}
        Tracking=visible;awareness=Mathf.Clamp(awareness+Time.deltaTime*(visible?1.55f:-2f),0,1);
        if(awareness<1||Time.time<nextAlarm)return;
        nextAlarm=Time.time+2.8f;
        foreach(var enemy in FindObjectsByType<ScrapDroneEnemy>())if(Vector3.Distance(enemy.transform.position,transform.position)<alarmRadius)enemy.Alert(player.transform.position);
        foreach(var enemy in FindObjectsByType<ScrapHeavyRobotEnemy>())if(Vector3.Distance(enemy.transform.position,transform.position)<alarmRadius)enemy.Alert(player.transform.position);
        ScrapCombatFeedback.Sound("moduleon",start,false,.22f);
        if(modules)modules.ShowWorldNotice("CENTINELA · Alarma de patrulla · Rompe su línea de visión");
    }
}
