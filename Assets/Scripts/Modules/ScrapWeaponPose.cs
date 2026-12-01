using System.Collections.Generic;
using UnityEngine;

/// <summary>Late arm posing preserves the Animator's legs, spine and locomotion clips.</summary>
[DefaultExecutionOrder(100), DisallowMultipleComponent, RequireComponent(typeof(Animator))]
public sealed class ScrapWeaponPose : MonoBehaviour
{
    [SerializeField] private Mesh firstPersonArms;
    private Animator animator;
    private ScrapFirstPersonPlayer player;
    private ScrapCombatAbilities combat;
    private ScrapAbilityPresentation abilities;
    private SkinnedMeshRenderer arms;
    private float weight;
    private Arm right,left;
    private readonly List<Transform> posedBones=new List<Transform>();
    private Quaternion[] pausedRotations;
    private Quaternion[] animatedRotations;
    private bool hasAnimatedPose;
    private sealed class Finger { public Transform bone; public Vector3 axis; public float angle; public Quaternion restRotation; }
    private sealed class Arm
    {
        public Transform upper,lower,hand;
        public Quaternion localFrame;
        public Vector3 palmOffset;
        public bool hasTarget;
        public Vector3 lastTarget;
        public Quaternion lastRotation;
        public readonly List<Finger> fingers=new List<Finger>();
    }
    public float PoseWeight=>weight;
    public bool FirstPersonArmsVisible=>arms&&arms.enabled;

    private void Start()
    {
        animator=GetComponent<Animator>();player=GetComponentInParent<ScrapFirstPersonPlayer>();
        if(!player||player.GetComponentInChildren<Animator>()!=animator||!animator.isHuman){enabled=false;return;}
        combat=player.GetComponent<ScrapCombatAbilities>();if(!combat){enabled=false;return;}
        abilities=player.GetComponent<ScrapAbilityPresentation>();
        animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        right=BuildArm(true);left=BuildArm(false);
        foreach(var arm in new[]{right,left})
        {
            posedBones.Add(arm.upper);posedBones.Add(arm.lower);posedBones.Add(arm.hand);
            foreach(var finger in arm.fingers)posedBones.Add(finger.bone);
        }
        pausedRotations=new Quaternion[posedBones.Count];
        animatedRotations=new Quaternion[posedBones.Count];CachePose();
        if(firstPersonArms)
        {
            var source=animator.GetComponentInChildren<SkinnedMeshRenderer>();
            var go=new GameObject("SCRAP · Brazos primera persona",typeof(SkinnedMeshRenderer));
            go.transform.SetParent(source.transform.parent,false);go.transform.localPosition=source.transform.localPosition;
            go.transform.localRotation=source.transform.localRotation;go.transform.localScale=source.transform.localScale;go.layer=9;
            arms=go.GetComponent<SkinnedMeshRenderer>();arms.sharedMesh=firstPersonArms;arms.sharedMaterials=source.sharedMaterials;
            arms.bones=source.bones;arms.rootBone=source.rootBone;arms.localBounds=source.localBounds;arms.updateWhenOffscreen=true;
            arms.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;arms.renderingLayerMask=3;arms.enabled=false;
        }
    }
    private Arm BuildArm(bool isRight)
    {
        var arm=new Arm{upper=animator.GetBoneTransform(isRight?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm),lower=animator.GetBoneTransform(isRight?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm),hand=animator.GetBoneTransform(isRight?HumanBodyBones.RightHand:HumanBodyBones.LeftHand)};
        var middle=animator.GetBoneTransform(isRight?HumanBodyBones.RightMiddleProximal:HumanBodyBones.LeftMiddleProximal);
        var index=animator.GetBoneTransform(isRight?HumanBodyBones.RightIndexProximal:HumanBodyBones.LeftIndexProximal);
        var little=animator.GetBoneTransform(isRight?HumanBodyBones.RightLittleProximal:HumanBodyBones.LeftLittleProximal);
        if(!little)little=animator.GetBoneTransform(isRight?HumanBodyBones.RightRingProximal:HumanBodyBones.LeftRingProximal);
        Vector3 forward=middle?(middle.position-arm.hand.position).normalized:(arm.hand.position-arm.lower.position).normalized;
        // The index/little cross product has opposite signs on mirrored hands.
        // Store the actual palm normal on both sides, rather than a dorsal frame on the right.
        Vector3 normal=index&&little?Vector3.Cross(index.position-arm.hand.position,little.position-arm.hand.position).normalized*(isRight?-1:1):animator.transform.forward;
        if(normal.sqrMagnitude<.5f)normal=animator.transform.forward;
        arm.localFrame=Quaternion.LookRotation(arm.hand.InverseTransformDirection(forward),arm.hand.InverseTransformDirection(normal));
        arm.palmOffset=Quaternion.Inverse(arm.hand.rotation*arm.localFrame)*(middle?(middle.position-arm.hand.position)*.7f:forward*.055f);
        var names=isRight?new[]{HumanBodyBones.RightThumbProximal,HumanBodyBones.RightIndexProximal,HumanBodyBones.RightMiddleProximal,HumanBodyBones.RightRingProximal,HumanBodyBones.RightLittleProximal}:new[]{HumanBodyBones.LeftThumbProximal,HumanBodyBones.LeftIndexProximal,HumanBodyBones.LeftMiddleProximal,HumanBodyBones.LeftRingProximal,HumanBodyBones.LeftLittleProximal};
        for(int finger=0;finger<names.Length;finger++)
        {
            for(int joint=0;joint<3;joint++)
            {
                var bone=animator.GetBoneTransform((HumanBodyBones)((int)names[finger]+joint));if(!bone)continue;
                Transform next=joint<2?animator.GetBoneTransform((HumanBodyBones)((int)names[finger]+joint+1)):null;
                Vector3 segment=next?(next.position-bone.position).normalized:forward;
                Vector3 curl=finger==0&&middle?(middle.position-bone.position).normalized:normal;
                Vector3 axis=Vector3.Cross(segment,curl).normalized;
                if(axis.sqrMagnitude<.1f)axis=Vector3.Cross(forward,normal).normalized;
                float angle=finger==0?(joint==0?25:joint==1?35:25):finger==1?(joint==0?32:joint==1?55:30):(joint==0?48:joint==1?65:40);
                arm.fingers.Add(new Finger{bone=bone,axis=bone.InverseTransformDirection(axis),angle=angle,restRotation=bone.localRotation});
            }
        }
        return arm;
    }
    private void Update()
    {
        // Remove last frame's procedural offsets before the Animator evaluates.
        // Clips with Write Defaults disabled may not rewrite every finger joint.
        if(!hasAnimatedPose||Time.timeScale<=0||Time.deltaTime<=0)return;
        RestoreAnimatedPose();
    }
    private void RestoreAnimatedPose()
    {
        if(!hasAnimatedPose)return;
        for(int i=0;i<posedBones.Count;i++)if(posedBones[i])posedBones[i].localRotation=animatedRotations[i];
        hasAnimatedPose=false;
    }
    private void LateUpdate()
    {
        if(!animator||!animator.isActiveAndEnabled||!player||!combat)return;
        bool visible=combat.WeaponPresented;
        float cast=abilities?abilities.GestureWeight:0;
        if(arms)arms.enabled=(visible||cast>0)&&!player.IsThirdPerson&&player.enabled;
        if(Time.timeScale<=0||Time.deltaTime<=0)
        {
            if(weight>0&&visible||cast>0)for(int n=0;n<posedBones.Count;n++)if(posedBones[n])posedBones[n].localRotation=pausedRotations[n];
            return;
        }
        if(!player.enabled)return;
        weight=Mathf.MoveTowards(weight,visible?1:0,Time.deltaTime*6);
        if(weight<=0&&cast<=0)return;
        for(int i=0;i<posedBones.Count;i++)if(posedBones[i])animatedRotations[i]=posedBones[i].localRotation;
        hasAnimatedPose=true;
        if(weight>0){Pose(right,true);Pose(left,false);}
        if(cast>0)
        {
            if(abilities.TryGesture(true,out var rt,out var rr))Solve(right,true,rt,rr,cast);
            if(abilities.TryGesture(false,out var lt,out var lr))Solve(left,false,lt,lr,cast);
        }
        CachePose();
    }
    private void CachePose(){for(int n=0;n<posedBones.Count;n++)if(posedBones[n])pausedRotations[n]=posedBones[n].localRotation;}
    private void Pose(Arm arm,bool isRight)
    {
        if(arm==null||!arm.upper||!arm.lower||!arm.hand)return;
        Vector3 target;Quaternion rotation;
        if(combat.TryGetGripPose(isRight,out target,out rotation))
        {
            arm.lastTarget=player.transform.InverseTransformPoint(target);arm.lastRotation=Quaternion.Inverse(player.transform.rotation)*rotation;arm.hasTarget=true;
        }
        else
        {
            if(!arm.hasTarget)return;
            target=player.transform.TransformPoint(arm.lastTarget);rotation=player.transform.rotation*arm.lastRotation;
        }
        // Markers describe contact at the palm, not the wrist joint behind it.
        Solve(arm,isRight,target-rotation*arm.palmOffset,rotation,weight,true);
    }
    private void Solve(Arm arm,bool isRight,Vector3 target,Quaternion rotation,float blend,bool gripping=false)
    {
        if(arm==null||!arm.upper||!arm.lower||!arm.hand)return;
        Vector3 shoulder=arm.upper.position;
        float upperLength=Vector3.Distance(shoulder,arm.lower.position),lowerLength=Vector3.Distance(arm.lower.position,arm.hand.position);
        if(upperLength<.001f||lowerLength<.001f)return;
        var direction=target-shoulder;if(direction.sqrMagnitude<.0001f)return;direction.Normalize();
        float distance=Mathf.Clamp(Vector3.Distance(target,shoulder),Mathf.Abs(upperLength-lowerLength)+.005f,(upperLength+lowerLength)*.98f);
        Vector3 pole=player.transform.right*(isRight?1:-1)*.28f-player.transform.up*.65f-player.transform.forward*.12f;
        Vector3 bend=Vector3.ProjectOnPlane(pole,direction).normalized;if(bend.sqrMagnitude<.1f)bend=Vector3.ProjectOnPlane(-player.transform.up,direction).normalized;
        float along=(upperLength*upperLength-lowerLength*lowerLength+distance*distance)/(2*distance);
        float height=Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
        Vector3 elbow=shoulder+direction*along+bend*height,wrist=shoulder+direction*distance;
        arm.upper.rotation=Quaternion.Slerp(arm.upper.rotation,Quaternion.FromToRotation(arm.lower.position-shoulder,elbow-shoulder)*arm.upper.rotation,blend);
        arm.lower.rotation=Quaternion.Slerp(arm.lower.rotation,Quaternion.FromToRotation(arm.hand.position-arm.lower.position,wrist-arm.lower.position)*arm.lower.rotation,blend);
        Vector3 palm=rotation*(isRight?Vector3.left:Vector3.up);
        Quaternion frame=gripping?rotation:Quaternion.LookRotation(rotation*(isRight?Vector3.forward:Vector3.right),palm);
        Quaternion handRotation=frame*Quaternion.Inverse(arm.localFrame);
        arm.hand.rotation=Quaternion.Slerp(arm.hand.rotation,handRotation,blend);
        if(gripping)foreach(var finger in arm.fingers)finger.bone.localRotation=Quaternion.Slerp(finger.bone.localRotation,finger.restRotation*Quaternion.AngleAxis(finger.angle,finger.axis),blend);
    }
    private void OnDisable(){RestoreAnimatedPose();if(arms)arms.enabled=false;weight=0;}
    private void OnDestroy(){if(arms)Destroy(arms.gameObject);}
}
