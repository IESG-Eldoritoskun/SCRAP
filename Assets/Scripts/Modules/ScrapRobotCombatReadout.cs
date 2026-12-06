using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Proximity identification and attack cues shared by the whole robot fleet.</summary>
[DefaultExecutionOrder(120)]
public sealed class ScrapRobotCombatReadout : MonoBehaviour
{
    [Min(2)] public float visibilityDistance = 12f;
    private ScrapEnemyVitality vitality;
    private ScrapHeavyRobotEnemy heavy;
    private ScrapDroneEnemy drone;
    private ScrapMeleeStrike melee;
    private ScrapServiceRobot service;
    private ScrapCivilianRobot civilian;
    private ScrapSentinelRobot sentinel;
    private ScrapZoneBossEncounter encounter;
    private ScrapRobotVisualMotion motion;
    private ScrapFirstPersonPlayer player;
    private ScrapRobotModules playerModules;
    private Camera view;
    private Transform head, panel;
    private TextMeshPro title, detail, category, value;
    private ScrapRobotHealthGraphic healthGraphic;
    private LineRenderer cue;
    private Material cueMaterial;
    private static AudioClip chargeSound, readySound;
    private static readonly List<ScrapRobotCombatReadout> active = new List<ScrapRobotCombatReadout>();
    private readonly RaycastHit[] hits = new RaycastHit[24];
    private float nextCheck, displayedHealth = 1f, trailHealth = 1f, previousHealth = 1f, damageHoldUntil, nextGround;
    private bool nearby, wasPreparing, finalBeep;
    private int lastWarningSequence;
    private Vector3 ringCenter;
    private string robotName, displayedState;
    private int displayedDistance = -1, displayedValue = -1, displayedMaximum = -1;
    public bool IsVisible => panel && panel.gameObject.activeSelf;
    public bool WarningVisible => cue && cue.enabled;

    private void Start()
    {
        vitality = GetComponent<ScrapEnemyVitality>();
        heavy = GetComponent<ScrapHeavyRobotEnemy>(); drone = GetComponent<ScrapDroneEnemy>();
        melee = GetComponent<ScrapMeleeStrike>(); service = GetComponent<ScrapServiceRobot>();
        civilian = GetComponent<ScrapCivilianRobot>();
        sentinel = GetComponent<ScrapSentinelRobot>(); encounter = GetComponentInParent<ScrapZoneBossEncounter>();
        motion = GetComponentInChildren<ScrapRobotVisualMotion>();
        if (motion && motion.animator && motion.animator.isHuman) head = motion.animator.GetBoneTransform(HumanBodyBones.Head);
        robotName = encounter ? encounter.title : name.StartsWith("LUMA") ? "LUMA" : motion ? NameFor(motion.kind) : "ROBOT";
        foreach (var oldText in GetComponentsInChildren<TextMeshPro>(true)) oldText.gameObject.SetActive(false);
        // Existing service and arena plates are replaced, not layered over the new one.
        if (service && service.label) service.label.gameObject.SetActive(false);
        if (encounter && encounter.nameplate) encounter.nameplate.transform.parent.gameObject.SetActive(false);
    }

    private static string NameFor(ScrapRobotVisualMotion.Kind kind)
    {
        switch (kind)
        {
            case ScrapRobotVisualMotion.Kind.Scout: return "EXPLORADOR";
            case ScrapRobotVisualMotion.Kind.Attacker: return "ATACANTE";
            case ScrapRobotVisualMotion.Kind.Gunner: return "ARTILLERO";
            case ScrapRobotVisualMotion.Kind.HeavyGuardian: return "GUARDIÁN PESADO";
            case ScrapRobotVisualMotion.Kind.HeavyGunner: return "ARTILLERO PESADO";
            case ScrapRobotVisualMotion.Kind.Collector: return "RECOLECTOR";
            case ScrapRobotVisualMotion.Kind.Maintenance: return "MANTENIMIENTO";
            case ScrapRobotVisualMotion.Kind.Charger: return "ESTACIÓN MÓVIL";
            case ScrapRobotVisualMotion.Kind.Transporter: return "TRANSPORTADOR";
            case ScrapRobotVisualMotion.Kind.Sentinel: return "CENTINELA";
            case ScrapRobotVisualMotion.Kind.Tuerca: return "TUERCA / RECOLECTOR";
            default: return "DRON REPARADOR";
        }
    }

    private Vector3 LabelPosition => head ? head.position + Vector3.up * .55f :
        motion ? motion.transform.position + Vector3.up * (motion.stature + .35f) : transform.position + Vector3.up * 2.2f;

    private void LateUpdate()
    {
        if(!vitality)vitality=GetComponent<ScrapEnemyVitality>();
        if(service&&!civilian)civilian=GetComponent<ScrapCivilianRobot>();
        if (!player)
        {
            player = FindAnyObjectByType<ScrapFirstPersonPlayer>();
            if (!player) return;
            playerModules = player.GetComponent<ScrapRobotModules>();
        }
        if (!view || !view.isActiveAndEnabled) view = player.GetComponentInChildren<Camera>();
        if (!view) return;
        float distance = Vector3.Distance(transform.position, player.transform.position);
        bool alive = !vitality || !vitality.IsDefeated;
        bool gameplay = player.enabled && !(playerModules && playerModules.BlocksGameplayInput);
        if (Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + .15f;
            nearby = alive && distance <= visibilityDistance && InSight();
        }
        bool visible = nearby && alive && gameplay && distance <= visibilityDistance && !OverlapsCloserPlate(distance);
        if (visible && !panel) BuildPanel();
        if (panel)
        {
            if (panel.gameObject.activeSelf != visible) panel.gameObject.SetActive(visible);
            if (visible) UpdatePanel();
        }
        UpdateWarning(alive && gameplay && distance < 35f);
    }

    private bool OverlapsCloserPlate(float distance)
    {
        Vector3 screen = view.WorldToViewportPoint(LabelPosition);
        foreach (var other in active)
        {
            if (other == this || !other.nearby || (other.vitality && other.vitality.IsDefeated)) continue;
            float otherDistance = Vector3.Distance(other.transform.position, player.transform.position);
            if (otherDistance > other.visibilityDistance || otherDistance >= distance - .05f) continue;
            Vector3 otherScreen = view.WorldToViewportPoint(other.LabelPosition);
            if (screen.z > 0 && otherScreen.z > 0 && Mathf.Abs(screen.x-otherScreen.x)<.13f && Mathf.Abs(screen.y-otherScreen.y)<.085f) return true;
        }
        return false;
    }

    private bool InSight()
    {
        Vector3 point = head ? head.position : transform.position + Vector3.up;
        Vector3 delta = point - view.transform.position;
        if (Vector3.Dot(view.transform.forward, delta) <= 0) return false;
        int count = Physics.RaycastNonAlloc(view.transform.position, delta.normalized, hits, delta.magnitude, ~0, QueryTriggerInteraction.Ignore);
        if (count == hits.Length) return false;
        for (int i = 0; i < count; i++)
            if (!hits[i].transform.IsChildOf(transform) && !hits[i].transform.IsChildOf(player.transform)) return false;
        return true;
    }

    private void BuildPanel()
    {
        panel = new GameObject("SCRAP · Identificación cercana").transform;
        panel.SetParent(transform, false);
        panel.localScale = Vector3.one * .7f;
        Color accent = service ? ScrapUiTheme.Teal : encounter ? ScrapUiTheme.Amber : ScrapUiTheme.Danger;
        healthGraphic = panel.gameObject.AddComponent<ScrapRobotHealthGraphic>();
        healthGraphic.Initialize(accent, encounter != null);
        category = Label("Identificación", new Vector2(.05f,.275f), new Vector2(2.02f,.14f), .8f, TextAlignmentOptions.MidlineLeft);
        category.color = accent;
        category.text = service ? "NO HOSTIL / SERVICIO" : encounter ? "CUSTODIO / AMENAZA MAYOR" : heavy && !heavy.lightVariant ? "HOSTIL / CLASE PESADA" : "HOSTIL / UNIDAD AUTÓNOMA";
        title = Label("Nombre", new Vector2(-.37f,.065f), new Vector2(1.60f,.23f), 1.55f, TextAlignmentOptions.MidlineLeft);
        title.font = ScrapUiTheme.Heading; title.text = robotName;
        value = Label("Integridad", new Vector2(.86f,.055f), new Vector2(.63f,.23f), 1.1f, TextAlignmentOptions.MidlineRight);
        value.color = accent;
        detail = Label("Estado", new Vector2(-.14f,-.285f), new Vector2(2.06f,.17f), .88f, TextAlignmentOptions.MidlineLeft);
        detail.color = ScrapUiTheme.Muted;
        displayedHealth = trailHealth = previousHealth = vitality ? Mathf.Clamp01(vitality.Current / Mathf.Max(1, vitality.maximum)) : 1;
    }

    private TextMeshPro Label(string name, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
    {
        var text = new GameObject(name, typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        text.transform.SetParent(panel, false); text.transform.localPosition = new Vector3(position.x,position.y,-.02f);
        text.font = ScrapUiTheme.Body; text.fontSize = fontSize; text.color = ScrapUiTheme.Text;
        text.GetComponent<MeshRenderer>().sortingOrder = 12;
        text.alignment = alignment; text.rectTransform.sizeDelta = size;
        text.textWrappingMode = TextWrappingModes.NoWrap; text.overflowMode = TextOverflowModes.Truncate;
        text.enableAutoSizing = true; text.fontSizeMin = fontSize * .65f; text.fontSizeMax = fontSize;
        return text;
    }

    private void UpdatePanel()
    {
        panel.position = LabelPosition;
        panel.rotation = Quaternion.LookRotation(panel.position - view.transform.position);
        float fraction = vitality ? Mathf.Clamp01(vitality.Current / Mathf.Max(1, vitality.maximum)) : 1;
        if (fraction < previousHealth - .001f) damageHoldUntil = Time.time + .28f;
        displayedHealth = Mathf.Lerp(displayedHealth, fraction, 1-Mathf.Exp(-18*Time.deltaTime));
        if (Time.time >= damageHoldUntil) trailHealth = Mathf.Lerp(trailHealth, fraction, 1-Mathf.Exp(-4*Time.deltaTime));
        trailHealth = Mathf.Max(trailHealth, displayedHealth); previousHealth = fraction;
        healthGraphic.SetHealth(displayedHealth, trailHealth, vitality && fraction <= .25f);
        int current = vitality ? Mathf.CeilToInt(vitality.Current) : 0;
        int maximum = vitality ? Mathf.RoundToInt(vitality.maximum) : 0;
        if (current != displayedValue || maximum != displayedMaximum)
        {
            displayedValue = current;
            displayedMaximum = maximum;
            value.text = vitality ? current + " / " + maximum : "EN LÍNEA";
        }
        string state = vitality && vitality.IsStunned ? "ATURDIDO" : heavy ? heavy.State : drone ? drone.State : sentinel ? "ALARMA DE PATRULLA" : "SERVICIO";
        if (service) state = motion && motion.kind == ScrapRobotVisualMotion.Kind.Charger ? "RECARGA DISPONIBLE" : "SISTEMAS OPERATIVOS";
        if(civilian&&civilian.Distrust)state=civilian.Essential?"PROTECCIÓN DE MISIÓN / AUTORREPARACIÓN":"CONFIANZA PERDIDA / SERVICIO RETIRADO";
        bool preparing = (heavy && heavy.IsPreparing) || (melee && melee.IsPreparing) || (drone && drone.IsPreparing);
        detail.color = preparing ? ScrapUiTheme.Amber : vitality && fraction <= .25f ? ScrapUiTheme.Danger : ScrapUiTheme.Muted;
        int meters = Mathf.RoundToInt(Vector3.Distance(player.transform.position, transform.position));
        if (state != displayedState || meters != displayedDistance)
        {
            displayedState = state;
            displayedDistance = meters;
            detail.text = state + "  /  " + meters + " m";
        }
    }

    private void UpdateWarning(bool allowed)
    {
        bool preparing = allowed && ((heavy && heavy.enabled && heavy.IsPreparing) ||
            (melee && melee.enabled && melee.IsPreparing) || (drone && drone.enabled && drone.IsPreparing));
        if (!preparing)
        {
            if (cue) cue.enabled = false;
            wasPreparing = false; finalBeep = false; return;
        }
        float progress = heavy && heavy.enabled ? heavy.ChargeProgress : melee && melee.IsPreparing ? melee.ChargeProgress : drone.ChargeProgress;
        int warningSequence = heavy && heavy.enabled ? heavy.WarningSequence : 0;
        if (!wasPreparing || warningSequence != lastWarningSequence)
        {
            lastWarningSequence = warningSequence;
            wasPreparing = true; finalBeep = false; nextGround = 0;
            if (Time.timeScale > 0) ScrapCombatFeedback.ImportedSound(WarningSound(false), transform.position + Vector3.up, false, .22f);
        }
        if (!finalBeep && progress >= .72f)
        {
            finalBeep = true;
            if (Time.timeScale > 0) ScrapCombatFeedback.ImportedSound(WarningSound(true), transform.position + Vector3.up, false, .17f);
        }
        if (!cue) BuildWarning();
        cue.enabled = true;
        Color tint = Color.Lerp(ScrapUiTheme.Amber, ScrapUiTheme.Danger, progress);
        tint.a = .65f + .35f * Mathf.Sin(Time.time * (12 + 12*progress)) * Mathf.Sin(Time.time * (12 + 12*progress));
        cue.startColor = cue.endColor = tint;
        cue.startWidth = cue.endWidth = Mathf.Lerp(.035f, .085f, progress);
        bool ranged = heavy && heavy.enabled && heavy.role == ScrapHeavyRobotEnemy.Role.Gunner;
        if (ranged)
        {
            cue.positionCount = 2;
            cue.SetPosition(0, heavy.muzzle ? heavy.muzzle.position : transform.position + Vector3.up * 1.5f);
            cue.SetPosition(1, heavy.AimPoint);
        }
        else
        {
            if (Time.time >= nextGround)
            {
                nextGround = Time.time + .12f; ringCenter = transform.position;
                int count = Physics.RaycastNonAlloc(transform.position + Vector3.up*1.2f, Vector3.down, hits, 6f, ~0, QueryTriggerInteraction.Ignore);
                float closest = float.PositiveInfinity;
                for (int i=0;i<count;i++) if (!hits[i].transform.IsChildOf(transform) && !hits[i].collider.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() && hits[i].normal.y > .6f && hits[i].distance < closest)
                { closest=hits[i].distance;ringCenter=hits[i].point; }
            }
            float radius = heavy && heavy.enabled ? heavy.ImpactRadius : melee ? melee.reach : drone.attackDistance;
            bool cone = melee && melee.IsPreparing;
            cue.positionCount = cone ? 35 : 49;
            for (int i=0;i<cue.positionCount;i++)
            {
                Vector3 point;
                if (cone && (i==0 || i==34)) point=ringCenter;
                else
                {
                    float angle = cone ? Mathf.Lerp(-56,56,(i-1)/32f)*Mathf.Deg2Rad : i*Mathf.PI*2/48;
                    Vector3 direction = cone ? transform.forward*Mathf.Cos(angle)+transform.right*Mathf.Sin(angle) : new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    point=ringCenter+direction*radius;
                }
                cue.SetPosition(i,point+Vector3.up*.065f);
            }
        }
    }

    private void BuildWarning()
    {
        cueMaterial = new Material(Shader.Find("Sprites/Default")) { name="Aviso de ataque", hideFlags=HideFlags.DontSave };
        cue = new GameObject("SCRAP · Alcance del ataque", typeof(LineRenderer)).GetComponent<LineRenderer>();
        cue.transform.SetParent(transform, false); cue.sharedMaterial=cueMaterial; cue.useWorldSpace=true;
        cue.shadowCastingMode=ShadowCastingMode.Off;cue.receiveShadows=false;cue.numCapVertices=3;
        // A single telegraph renderer replaces the old heavy warning line.
        if (heavy && heavy.warning) heavy.warning.enabled = false;
    }

    private static AudioClip WarningSound(bool final)
    {
        var cached=final?readySound:chargeSound;if(cached)return cached;
        const int rate=22050;float length=final?.09f:.28f;var samples=new float[Mathf.RoundToInt(rate*length)];
        float phase=0;
        for(int i=0;i<samples.Length;i++)
        {
            float t=i/(float)rate,u=t/length;phase+=2*Mathf.PI*(final?780:330+350*u)/rate;
            float envelope=Mathf.Min(1,t/.012f)*Mathf.Min(1,(length-t)/.025f);
            samples[i]=(Mathf.Sin(phase)+.15f*Mathf.Sin(phase*2))*envelope*.23f;
        }
        cached=AudioClip.Create(final?"Ataque inminente":"Carga enemiga",samples.Length,1,rate,false);cached.SetData(samples,0);
        if(final)readySound=cached;else chargeSound=cached;return cached;
    }

    private void OnDisable()
    {
        active.Remove(this);
        if(panel)panel.gameObject.SetActive(false);if(cue)cue.enabled=false;
        wasPreparing=false;finalBeep=false;nearby=false;
    }
    private void OnEnable() { if (!active.Contains(this)) active.Add(this); }
    private void OnDestroy()
    {
        if(cueMaterial)Destroy(cueMaterial);
    }
}
