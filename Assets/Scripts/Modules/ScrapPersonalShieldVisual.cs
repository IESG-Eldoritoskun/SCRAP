using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(350)]
public sealed class ScrapPersonalShieldVisual : MonoBehaviour
{
    private sealed class Surface { public SkinnedMeshRenderer source, overlay; }
    private readonly List<Surface> surfaces = new List<Surface>();
    private ScrapCombatAbilities combat;
    private ScrapRobotProgression robot;
    private ScrapRobotIntegrity health;
    private ScrapFirstPersonPlayer player;
    private Camera view;
    private Renderer visor;
    private MaterialPropertyBlock block;
    private float strength, hitTime = -100;
    private void Start()
    {
        combat=GetComponent<ScrapCombatAbilities>();robot=GetComponent<ScrapRobotProgression>();health=GetComponent<ScrapRobotIntegrity>();player=GetComponent<ScrapFirstPersonPlayer>();
        view=GetComponentInChildren<Camera>();block=new MaterialPropertyBlock();
        var material=Resources.Load<Material>("ScrapDefenses/Armor");
        if(!material){enabled=false;return;}
        foreach(var source in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(source.name.StartsWith("SCRAP · Escudo"))continue;
            var go=new GameObject("SCRAP · Escudo armadura");go.transform.SetParent(source.transform.parent,false);
            go.transform.localPosition=source.transform.localPosition;go.transform.localRotation=source.transform.localRotation;go.transform.localScale=source.transform.localScale;go.layer=source.gameObject.layer;
            var overlay=go.AddComponent<SkinnedMeshRenderer>();overlay.sharedMesh=source.sharedMesh;overlay.bones=source.bones;overlay.rootBone=source.rootBone;
            var materials=new Material[source.sharedMaterials.Length];for(int n=0;n<materials.Length;n++)materials[n]=material;
            overlay.sharedMaterials=materials;overlay.localBounds=source.localBounds;overlay.updateWhenOffscreen=true;overlay.renderingLayerMask=3;
            overlay.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;overlay.enabled=false;
            surfaces.Add(new Surface{source=source,overlay=overlay});
        }
        var plane=GameObject.CreatePrimitive(PrimitiveType.Quad);plane.name="SCRAP · Escudo visor";Destroy(plane.GetComponent<Collider>());
        plane.transform.SetParent(view.transform,false);plane.layer=9;
        visor=plane.GetComponent<Renderer>();visor.sharedMaterial=Resources.Load<Material>("ScrapDefenses/Visor");
        visor.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;visor.renderingLayerMask=3;visor.enabled=false;
    }
    public void Hit() => hitTime=Time.time;
    private void LateUpdate()
    {
        if(!combat||!view||block==null)return;
        bool active=!health.IsDead&&robot.IsEquipped(ScrapAbility.Shield)&&combat.ShieldPoints>0;
        strength=Mathf.MoveTowards(strength,active?1:0,Time.deltaTime*6);
        float visible=combat.IsCloaked?0:strength;
        block.Clear();block.SetFloat("_Strength",visible);block.SetFloat("_HitTime",hitTime);
        foreach(var surface in surfaces)
        {
            if(!surface.source||!surface.overlay)continue;
            surface.overlay.enabled=visible>.001f&&surface.source.enabled;
            surface.overlay.gameObject.layer=surface.source.gameObject.layer;
            surface.overlay.SetPropertyBlock(block);
        }
        if(visor)
        {
            visor.enabled=strength>.001f&&!player.IsThirdPerson;
            float distance=view.nearClipPlane+.025f;
            float height=2*distance*Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
            visor.transform.localPosition=new Vector3(0,0,distance);visor.transform.localScale=new Vector3(height*view.aspect,height,1);
            block.SetFloat("_Strength",strength);visor.SetPropertyBlock(block);
        }
    }
    private void OnDestroy(){foreach(var s in surfaces)if(s.overlay)Destroy(s.overlay.gameObject);if(visor)Destroy(visor.gameObject);}
}
