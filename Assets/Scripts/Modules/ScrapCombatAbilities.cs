using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(200)]
public sealed class ScrapCombatAbilities : MonoBehaviour
{
    public Material effectMaterial;
    public GameObject cannonModel,rifleModel,energyModel,laserModel;
    public Transform thirdPersonMount;
    private ScrapRobotProgression robot;
    private ScrapRobotModules modules;
    private ScrapBattery battery;
    private ScrapRobotIntegrity health;
    private ScrapFirstPersonPlayer player;
    private Camera aim;
    private readonly float[] readyAt=new float[System.Enum.GetValues(typeof(ScrapAbility)).Length];
    private ScrapImpactDirector effects;
    private ScrapCloakModule cloak;
    private ScrapAbilityPresentation presentation;
    private ScrapPersonalShieldVisual shieldSurface;
    private ScrapDeployableBarrier barrier;
    public Transform WeaponTransform=>weapon?weapon.transform:null;
    public bool IsCloaked=>cloak&&cloak.IsActive;
    public Quaternion ViewReaction=>(effects?effects.ViewRotation:Quaternion.identity)*(presentation?presentation.ViewRotation:Quaternion.identity);
    public Vector3 ViewDisplacement=>effects?effects.ViewOffset:Vector3.zero;
    public string HitLabel {get;private set;}="IMPACTO";
    private float shieldUntil,shieldPoints;
    private GameObject weapon;
    private ScrapAbility shownWeapon=(ScrapAbility)(-1),activeWeapon=ScrapAbility.ScrapCannon;
    private bool third;
    private float recoil,hitUntil;
    private float recoilVelocity;
    private Transform muzzle;
    private Transform chest;
    private readonly Transform[] shoulders=new Transform[2];
    private readonly float[] armReach=new float[2];
    private float aimWeight;
    [SerializeField, Range(0f, .3f)] private float aimZoomFraction = .12f;
    [SerializeField, HideInInspector] private float normalFieldOfView;
    public bool HasEquippedWeapon { get { if(!robot)return false;foreach(var a in robot.Equipped)if(IsWeapon(a))return true;return false; } }
    public bool WeaponPresented=>weapon&&weapon.activeSelf&&!health.IsDead&&!modules.PanelOpen;
    public ScrapAbility? EquippedWeapon => robot && IsWeapon(activeWeapon) && robot.IsEquipped(activeWeapon) ? activeWeapon : null;
    public float AimWeight=>aimWeight;
    public float RecoilAmount=>recoil;
    public bool ConfirmedHit=>Time.time<hitUntil;
    public void ConfirmHit(float damage=0,bool defeated=false,bool armored=false){hitUntil=Time.time+.22f;HitLabel=defeated?"NEUTRALIZADO":(damage>0?"−"+damage.ToString("0"):"IMPACTO")+(armored?" · BLINDAJE":"");if(effects)effects.Punch(.2f);}
    public string TargetInfo {get;private set;}="";
    public float ShieldPoints=>Time.time<shieldUntil?shieldPoints:0;
    private void Awake()
    {
        robot=GetComponent<ScrapRobotProgression>();modules=GetComponent<ScrapRobotModules>();battery=GetComponent<ScrapBattery>();health=GetComponent<ScrapRobotIntegrity>();player=GetComponent<ScrapFirstPersonPlayer>();aim=GetComponentInChildren<Camera>();
        if(aim)normalFieldOfView=aim.fieldOfView;
        effects=GetComponent<ScrapImpactDirector>();cloak=GetComponent<ScrapCloakModule>();
        presentation=GetComponent<ScrapAbilityPresentation>();if(!presentation)presentation=gameObject.AddComponent<ScrapAbilityPresentation>();
        shieldSurface=GetComponent<ScrapPersonalShieldVisual>();if(!shieldSurface)shieldSurface=gameObject.AddComponent<ScrapPersonalShieldVisual>();
        var animator=GetComponentInChildren<Animator>();if(!animator||!animator.isHuman)return;
        chest=animator.GetBoneTransform(HumanBodyBones.Chest);
        for(int n=0;n<2;n++)
        {
            shoulders[n]=animator.GetBoneTransform(n==0?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);
            var elbow=animator.GetBoneTransform(n==0?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);
            var hand=animator.GetBoneTransform(n==0?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
            if(shoulders[n]&&elbow&&hand)armReach[n]=(Vector3.Distance(shoulders[n].position,elbow.position)+Vector3.Distance(elbow.position,hand.position))*.96f;
        }
    }
    public float Cooldown(ScrapAbility ability)=>Mathf.Max(0,readyAt[(int)ability]-Time.time);
    public string SlotText(int slot)
    {
        if(slot>=robot.Equipped.Count)return ScrapInput.Hint(slot==0?"Q":"C")+" / VACÍO";
        var a=robot.Equipped[slot];string key=ScrapInput.Hint(a==ScrapAbility.Flashlight?"F":a==ScrapAbility.JumpAssist?"ESPACIO":slot==0?"Q":"C");
        if(a==ScrapAbility.Camouflage&&IsCloaked)return key+" / CAMUFLAJE · "+cloak.Remaining.ToString("0.0")+" s";
        if(a==ScrapAbility.DeployableBarrier&&barrier)return key+" / BARRERA · "+barrier.Remaining.ToString("0.0")+" s";
        return key+" / "+ScrapRobotProgression.AbilityName(a).ToUpperInvariant()+(a==ScrapAbility.Shield&&ShieldPoints>0?" · "+ShieldPoints.ToString("0"):Cooldown(a)>.1f?" · "+Cooldown(a).ToString("0.0")+" s":"");
    }
    private bool CanAct=>player.enabled&&!health.IsDead&&!modules.BlocksGameplayInput&&Time.timeScale>0;
    internal static float DelayAtLevel(float delay, int level) =>
        Mathf.Max(.1f, delay - (level - 1) * delay * .08f);

    private bool Pay(ScrapAbility ability,float cost,float cooldown)
    {
        if(!CanAct||!robot.IsEquipped(ability)||Cooldown(ability)>0)return false;
        if(!battery.TrySpend(cost*robot.EnergyMultiplier)){modules.ShowWorldNotice("ENERGÍA INSUFICIENTE · Recarga antes de usar el módulo");return false;}
        if(health.IsDead)return false;
        readyAt[(int)ability] = Time.time + DelayAtLevel(cooldown, robot.Level(ability));
        ScrapRobotWorld.Active?.NoteCombat();
        return true;
    }
    public bool UseSlot(int index)
    {
        if(index<0||index>=robot.Equipped.Count||!CanAct)return false;
        switch(robot.Equipped[index])
        {
            case ScrapAbility.Flashlight:return modules.ToggleLight();
            case ScrapAbility.JumpAssist:modules.ShowWorldNotice("SALTO ASISTIDO · Usa Espacio para saltar");return false;
            case ScrapAbility.ElectricPulse:return Pulse();
            case ScrapAbility.Shield:return Shield();
            case ScrapAbility.Dash:return Dash();
            case ScrapAbility.Camouflage:return Camouflage();
            case ScrapAbility.DeployableBarrier:return DeployBarrier();
            default:activeWeapon=robot.Equipped[index];return Fire(activeWeapon);
        }
    }
    public bool Pulse()
    {
        if(!Pay(ScrapAbility.ElectricPulse,8,7))return false;
        GetComponent<ScrapFoliageStealth>()?.Reveal();
        float range=5+(robot.Level(ScrapAbility.ElectricPulse)-1)*.4f;
        foreach(var enemy in FindObjectsByType<ScrapEnemyVitality>())
        {
            var center=enemy.transform.position+Vector3.up*.8f;
            if(Vector3.Distance(transform.position,enemy.transform.position)>range||!ClearLine(transform.position+Vector3.up,center,enemy.transform))continue;
            enemy.TakeDamage(25+(robot.Level(ScrapAbility.ElectricPulse)-1)*5,center,true);
        }
        Ring(transform.position+Vector3.up*.2f,range,new Color(.15f,.85f,1),.35f);
        presentation.Activate(ScrapAbility.ElectricPulse,range);
        ScrapCombatFeedback.Sound("pulse",transform.position,true,.3f);
        modules.ShowWorldNotice("PULSO ELÉCTRICO · Drones aturdidos; el blindaje pesado reduce su efecto");return true;
    }
    public bool Shield()
    {
        if(!Pay(ScrapAbility.Shield,8,12))return false;
        shieldUntil=Time.time+4+(robot.Level(ScrapAbility.Shield)-1)*.5f;shieldPoints=45+(robot.Level(ScrapAbility.Shield)-1)*10;
        Ring(transform.position+Vector3.up*.9f,1.1f,new Color(.1f,.9f,.75f),.6f);
        ScrapCombatFeedback.Sound("shield",transform.position,true,.22f);
        presentation.Activate(ScrapAbility.Shield);
        modules.ShowWorldNotice("ESCUDO ACTIVO · "+shieldPoints.ToString("0")+" puntos de absorción");return true;
    }
    public float FilterDamage(float amount)
    {
        if(player.IsDashing)return 0;
        if(!robot.IsEquipped(ScrapAbility.Shield)||Time.time>=shieldUntil||shieldPoints<=0)return amount;
        float absorbed=Mathf.Min(shieldPoints,amount);shieldPoints-=absorbed;
        if(absorbed>0){shieldSurface.Hit();presentation.ShieldImpact();ScrapCombatFeedback.Burst(effectMaterial,transform.position+transform.forward*.6f+Vector3.up,new Color(.1f,.9f,.75f));ScrapCombatFeedback.Sound(shieldPoints>0?"shieldhit":"shieldbreak",transform.position,true,.18f);}
        modules.ShowWorldNotice("ESCUDO · Impacto absorbido · Reserva "+shieldPoints.ToString("0"));return amount-absorbed;
    }
    public bool Dash()
    {
        if(!Pay(ScrapAbility.Dash,5,3.5f))return false;
        Vector3 direction=transform.forward;
        var move=ScrapInput.Move;
        if(move.sqrMagnitude>.001f)direction=(transform.right*move.x+transform.forward*move.y).normalized;
        player.BeginDash(direction,2.7f+(robot.Level(ScrapAbility.Dash)-1)*.15f,.18f);
        ScrapCombatFeedback.Sound("dash",transform.position,true,.28f);
        presentation.Activate(ScrapAbility.Dash);
        ScrapCombatFeedback.Burst(effectMaterial,transform.position+Vector3.up*.4f,new Color(.15f,.8f,1));return true;
    }
    public bool Fire(ScrapAbility ability)
    {
        if (!TryGetWeaponStats(ability, out var stats) || !Pay(ability, stats.Energy, stats.Delay)) return false;
        bool cannon=ability==ScrapAbility.ScrapCannon;
        bool energy=ability==ScrapAbility.EnergyGun,laser=ability==ScrapAbility.LaserCarbine;
        GetComponent<ScrapFoliageStealth>()?.Reveal();
        if(cloak)cloak.Break();
        activeWeapon=ability;UpdateWeapon();
        if(TryGetWeaponPose(out var weaponPosition,out var weaponRotation,out var weaponScale)){weapon.transform.SetPositionAndRotation(weaponPosition,weaponRotation);weapon.transform.localScale=Vector3.one*weaponScale;}
        var start=aim.transform.position;var direction=aim.transform.forward;float range=stats.Range;var end=start+direction*range;
        var hits=Physics.RaycastAll(start,direction,range,~0,QueryTriggerInteraction.Ignore);System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var hit in hits)
        {
            if(hit.transform.IsChildOf(transform))continue;
            var panel=hit.collider.GetComponent<ScrapBarrierPanel>();if(panel&&panel.AllowsPlayerShot(start))continue;
            end=hit.point;break;
        }
        var origin=muzzle?muzzle.position:start+aim.transform.forward*.85f+aim.transform.right*.25f-aim.transform.up*.15f;
        // The camera chooses the aim point, but cover between the physical muzzle and target stops the shot.
        System.Action impact = null;
        var barrelHits=Physics.RaycastAll(origin,(end-origin).normalized,Vector3.Distance(origin,end)+.03f,~0,QueryTriggerInteraction.Ignore);System.Array.Sort(barrelHits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var hit in barrelHits)
        {
            if(hit.transform.IsChildOf(transform)||weapon&&hit.transform.IsChildOf(weapon.transform))continue;
            var panel=hit.collider.GetComponent<ScrapBarrierPanel>();if(panel&&panel.AllowsPlayerShot(origin))continue;
            float damage = stats.DamageAtLevel(robot.Level(ability));
            if(panel)panel.Absorb(damage,hit.point);
            end=hit.point;var enemy=hit.transform.GetComponentInParent<ScrapEnemyVitality>();if(enemy)enemy.TakeDamage(damage,hit.point);
            bool struckRobot = enemy != null, struckBarrier = panel != null;
            impact = () =>
            {
                if (effects) effects.Impact(hit.point, hit.normal, struckRobot, false);
                else if (!struckRobot) ScrapCombatFeedback.Burst(effectMaterial, hit.point + hit.normal * .02f, new Color(1, .65f, .2f));
                if (!struckRobot && !struckBarrier) ScrapCombatFeedback.Sound("shotSurface", hit.point, false, .20f);
            };
            break;
        }
        ScrapCombatFeedback.WeaponShot(effectMaterial,ability,origin,end,direction,impact);
        if(effects)effects.Punch(energy||cannon?.75f:.35f);
        recoil=Mathf.Min(1.4f,recoil+(energy?1.2f:cannon?1:laser?.3f:.45f));recoilVelocity=0;return true;
    }
    public bool Camouflage(){if(!cloak||!Pay(ScrapAbility.Camouflage,10,18))return false;cloak.Activate(6+robot.Level(ScrapAbility.Camouflage)-1);presentation.Activate(ScrapAbility.Camouflage);modules.ShowWorldNotice("CAMUFLAJE ÓPTICO · Disparar te vuelve visible");return true;}
    public bool DeployBarrier()
    {
        if(!CanAct||!robot.IsEquipped(ScrapAbility.DeployableBarrier)||Cooldown(ScrapAbility.DeployableBarrier)>0)return false;
        if(!ScrapDeployableBarrier.FindPlacement(transform,out var position,out var rotation))
        {modules.ShowWorldNotice("BARRERA · Busca suelo plano y espacio libre delante");return false;}
        if(!Pay(ScrapAbility.DeployableBarrier,12,24))return false;
        if(barrier)Destroy(barrier.gameObject);
        barrier=ScrapDeployableBarrier.Create(position,rotation,robot.Level(ScrapAbility.DeployableBarrier),gameObject);
        presentation.Activate(ScrapAbility.DeployableBarrier);modules.ShowWorldNotice("BARRERA DESPLEGADA · Dispara desde detrás; los paneles pueden romperse");return true;
    }
    private static bool IsWeapon(ScrapAbility ability) => TryGetWeaponStats(ability, out _);

    internal readonly struct WeaponStats
    {
        internal readonly float Damage, Range, Energy, Delay;

        internal WeaponStats(float damage, float range, float energy, float delay)
        {
            Damage = damage;
            Range = range;
            Energy = energy;
            Delay = delay;
        }

        internal float DamageAtLevel(int level) => Damage * (1 + (level - 1) * .15f);
    }

    internal static bool TryGetWeaponStats(ScrapAbility ability, out WeaponStats stats)
    {
        switch (ability)
        {
            case ScrapAbility.ScrapCannon: stats = new WeaponStats(28, 30, 4, .65f); return true;
            case ScrapAbility.ArcRifle: stats = new WeaponStats(10, 24, 1.5f, .22f); return true;
            case ScrapAbility.EnergyGun: stats = new WeaponStats(42, 35, 6, .9f); return true;
            case ScrapAbility.LaserCarbine: stats = new WeaponStats(7, 22, 1, .15f); return true;
            default: stats = default; return false;
        }
    }
    private void LateUpdate()
    {
        if(Time.timeScale<=0)return;
        if(TryGetWeaponPose(out var position,out var rotation,out var scale)){weapon.transform.SetPositionAndRotation(position,rotation);weapon.transform.localScale=Vector3.one*scale;}
    }
    public bool TryGetWeaponPose(out Vector3 position,out Quaternion rotation,out float scale)
    {
        position=Vector3.zero;rotation=Quaternion.identity;scale=1;
        if(!WeaponPresented||!aim)return false;
        rotation=aim.transform.rotation*Quaternion.Euler(-recoil*6,recoil*.7f,-recoil*1.5f);
        float settle=Mathf.Sin(Time.time*1.8f)*.0015f;
        if(player.IsThirdPerson)
        {
            Vector3 anchor=chest?chest.position:transform.position+Vector3.up*1.15f;
            position=anchor+transform.right*.14f+transform.up*.08f+aim.transform.forward*Mathf.Lerp(.26f,.33f,aimWeight);scale=.8f;
        }
        else {position=aim.transform.TransformPoint(Vector3.Lerp(new Vector3(.14f,-.3f,.4f),new Vector3(.08f,-.23f,.4f),aimWeight));scale=.48f;}
        position+=aim.transform.rotation*new Vector3(recoil*.008f,settle+recoil*.015f,-recoil*.075f);
        // Keep both grips reachable even when looking steeply up or down in first person.
        for(int iteration=0;iteration<3;iteration++)for(int n=0;n<2;n++)
        {
            if(!shoulders[n]||armReach[n]<=0)continue;
            Vector3 grip=position+rotation*(GripLocal(n==0)*scale),offset=grip-shoulders[n].position;
            if(offset.magnitude>armReach[n])position+=shoulders[n].position+offset.normalized*armReach[n]-grip;
        }
        return true;
    }
    private Vector3 GripLocal(bool right)
    {
        var grip=weapon.transform.Find(right?"RightGrip":"LeftGrip");
        return grip?grip.localPosition:right?new Vector3(0,.1f,-.1f):new Vector3(-.06f,.15f,.05f);
    }
    public bool TryGetGripPose(bool right,out Vector3 position,out Quaternion rotation)
    {
        if(!TryGetWeaponPose(out position,out rotation,out var scale))return false;
        position+=rotation*(GripLocal(right)*scale);
        var grip=weapon.transform.Find(right?"RightGrip":"LeftGrip");
        // Grip rotation is a hand frame: +Z follows the fingers, +Y faces out of the palm.
        rotation*=grip?grip.localRotation:Quaternion.LookRotation(right?Vector3.forward:Vector3.right,right?Vector3.left:Vector3.up);
        return true;
    }
    private bool ClearLine(Vector3 start,Vector3 end,Transform target)
    {foreach(var hit in Physics.RaycastAll(start,(end-start).normalized,Vector3.Distance(start,end),~0,QueryTriggerInteraction.Ignore))if(!hit.transform.IsChildOf(transform)&&!hit.transform.IsChildOf(target))return false;return true;}
    private void Ring(Vector3 center,float radius,Color color,float duration)
    {ScrapCombatFeedback.Wave(effectMaterial,center,radius,color,duration);}
    private void Update()
    {
        UpdateWeapon();TargetInfo="";
        if(!CanAct || !WeaponPresented || !Application.isFocused)aimWeight=0;
        if(Time.deltaTime>0)
        {
            recoil=Mathf.SmoothDamp(recoil,0,ref recoilVelocity,.09f,20,Time.deltaTime);
            bool aiming=CanAct&&WeaponPresented&&Application.isFocused&&ScrapInput.Aim;
            aimWeight=Mathf.MoveTowards(aimWeight,aiming?1:0,Time.deltaTime*5);
        }
        if(aim && normalFieldOfView>0)
            aim.fieldOfView=Mathf.Lerp(normalFieldOfView,normalFieldOfView*(1f-aimZoomFraction),Mathf.SmoothStep(0,1,aimWeight));
        if(!CanAct)return;
        if(Application.isFocused)
        {
            if(ScrapInput.Available){if(ScrapInput.Pressed(UnityEngine.InputSystem.Key.Q))UseSlot(0);if(ScrapInput.Pressed(UnityEngine.InputSystem.Key.C))UseSlot(1);if(ScrapInput.Pressed(UnityEngine.InputSystem.Key.LeftAlt))Dash();}
            if(ScrapInput.Fire)Fire(activeWeapon);
        }
        var targets=Physics.RaycastAll(aim.transform.position,aim.transform.forward,35,~0,QueryTriggerInteraction.Ignore);
        System.Array.Sort(targets,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var hit in targets)
        {
            if(hit.transform.IsChildOf(transform))continue;
            var panel=hit.collider.GetComponent<ScrapBarrierPanel>();if(panel&&panel.AllowsPlayerShot(aim.transform.position))continue;
            var enemy = hit.transform.GetComponentInParent<ScrapEnemyVitality>();
            if (enemy)
            {
                var civilian = enemy.GetComponent<ScrapCivilianRobot>();
                string label = civilian ? (civilian.Essential ? "MISIÓN / PROTEGIDA" : "NO HOSTIL / SERVICIO")
                    : (enemy.Heavy ? "PESADO" : "DRON");
                TargetInfo = $"{label} · {Mathf.CeilToInt(enemy.Current)} / {enemy.maximum}";
                if (enemy.Heavy) TargetInfo += " · Núcleo vulnerable tras atacar";
            }
            break;
        }
    }
    private void OnDisable()
    {
        aimWeight=0;
        if(aim && normalFieldOfView>0)aim.fieldOfView=normalFieldOfView;
    }
    private void UpdateWeapon()
    {
        if(!robot.IsEquipped(activeWeapon)){activeWeapon=ScrapAbility.ScrapCannon;foreach(var a in robot.Equipped)if(IsWeapon(a)){activeWeapon=a;break;}}
        bool present=robot.IsEquipped(activeWeapon)&&!modules.PanelOpen&&!health.IsDead;
        if(!present){if(weapon)weapon.SetActive(false);return;}
        bool thirdPerson=player.IsThirdPerson;
        if(!weapon||shownWeapon!=activeWeapon)
        {if(weapon)Destroy(weapon);var prefab=activeWeapon==ScrapAbility.EnergyGun?energyModel:activeWeapon==ScrapAbility.LaserCarbine?laserModel:activeWeapon==ScrapAbility.ScrapCannon?cannonModel:rifleModel;if(!prefab)return;weapon=Instantiate(prefab);muzzle=weapon.transform.Find("Muzzle");recoil=0;recoilVelocity=0;foreach(var t in weapon.GetComponentsInChildren<Transform>())t.gameObject.layer=9;foreach(var r in weapon.GetComponentsInChildren<Renderer>())r.renderingLayerMask=3;shownWeapon=activeWeapon;third=!thirdPerson;}
        if(third!=thirdPerson||!weapon.transform.parent)
        {third=thirdPerson;weapon.transform.SetParent(third?transform:aim.transform,false);foreach(var r in weapon.GetComponentsInChildren<Renderer>())r.shadowCastingMode=third?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;}
        weapon.SetActive(true);
    }
}
