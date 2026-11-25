using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public sealed class ScrapCloakModule : MonoBehaviour
{
    public Material cloakTemplate;
    private sealed class Target { public Renderer renderer;public Material[] original; }
    private readonly List<Target> targets=new List<Target>();
    private readonly Dictionary<Material,Material> materials=new Dictionary<Material,Material>();
    private MaterialPropertyBlock block;
    private ScrapRobotProgression robot;
    private ScrapRobotIntegrity health;
    private ScrapCombatAbilities combat;
    private Transform lastWeapon;
    private float until,blend;
    public bool IsActive=>Time.time<until&&robot&&robot.IsEquipped(ScrapAbility.Camouflage)&&health&&!health.IsDead;
    public float Remaining=>IsActive?until-Time.time:0;
    private void Awake()
    {
        block=new MaterialPropertyBlock();robot=GetComponent<ScrapRobotProgression>();health=GetComponent<ScrapRobotIntegrity>();combat=GetComponent<ScrapCombatAbilities>();
        var camera=GetComponentInChildren<Camera>();
        if(camera)camera.GetUniversalAdditionalCameraData().requiresColorOption=UnityEngine.Rendering.Universal.CameraOverrideOption.On;
    }
    public void Activate(float duration)
    {
        until=Time.time+duration;
        foreach(var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))Capture(r);
        RefreshWeapon();ScrapCombatFeedback.Sound("shield",transform.position,true,.2f);
    }
    public void Break(){until=0;}
    private void RefreshWeapon()
    {
        if(!combat||combat.WeaponTransform==lastWeapon)return;lastWeapon=combat.WeaponTransform;
        if(lastWeapon)foreach(var r in lastWeapon.GetComponentsInChildren<Renderer>())Capture(r);
    }
    private void Capture(Renderer r)
    {
        if(!r||r.name.StartsWith("SCRAP · Escudo")||!cloakTemplate||targets.Exists(t=>t.renderer==r))return;
        var original=r.sharedMaterials;var changed=new Material[original.Length];
        for(int n=0;n<original.Length;n++)
        {
            var source=original[n];if(!source){changed[n]=source;continue;}
            if(!materials.TryGetValue(source,out var clone))
            {
                clone=new Material(cloakTemplate);clone.name="Camuflaje · "+source.name;
                if(source.HasProperty("_BaseMap"))clone.SetTexture("_BaseMap",source.GetTexture("_BaseMap"));
                if(source.HasProperty("_BaseColor"))clone.SetColor("_BaseColor",source.GetColor("_BaseColor"));materials.Add(source,clone);
            }
            changed[n]=clone;
        }
        targets.Add(new Target{renderer=r,original=original});r.sharedMaterials=changed;
    }
    private void Update()
    {
        if(health.IsDead||!robot.IsEquipped(ScrapAbility.Camouflage))until=0;
        if(Time.deltaTime<=0)return;blend=Mathf.MoveTowards(blend,IsActive?1:0,Time.deltaTime*4);
        if(blend>0)
        {
            RefreshWeapon();foreach(var t in targets)if(t.renderer){t.renderer.GetPropertyBlock(block);block.SetFloat("_Cloak",blend);t.renderer.SetPropertyBlock(block);}
        }
        else if(targets.Count>0)Restore();
    }
    private void Restore()
    {
        foreach(var t in targets)if(t.renderer){t.renderer.sharedMaterials=t.original;t.renderer.GetPropertyBlock(block);block.SetFloat("_Cloak",0);t.renderer.SetPropertyBlock(block);}
        targets.Clear();lastWeapon=null;
    }
    private void OnDisable(){until=0;blend=0;Restore();}
    private void OnDestroy(){Restore();foreach(var m in materials.Values)if(m)Destroy(m);}
}
