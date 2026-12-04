#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

/// <summary>Applies consistent NPC proportions without changing geometry, skin weights, IDs or patrols.</summary>
public static class ScrapRobotProportionPass
{
    const string Status="Library/SCRAP_QA/RobotMotionAudit/proportion-status.txt";
    static int step;
    [MenuItem("SCRAP/Robots/Corregir proporciones y locomoción")]
    public static void Queue()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Salir de Play antes de editar los robots.");
        Directory.CreateDirectory("Library/SCRAP_QA/RobotMotionAudit/Backup");step=0;EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try
        {
            if(step<11){Prefab((ScrapRobotVisualMotion.Kind)step++);File.WriteAllText(Status,"Prefabs "+step+" / 11");return;}
            EditorApplication.update-=Tick;
            var motions=Object.FindObjectsByType<ScrapRobotVisualMotion>(FindObjectsInactive.Include).Where(m=>m.gameObject.scene.IsValid()&&!EditorSceneManager.IsPreviewScene(m.gameObject.scene)).ToArray();
            var scenes=new HashSet<UnityEngine.SceneManagement.Scene>();
            foreach(var m in motions){Actor(m);scenes.Add(m.gameObject.scene);}
            AssetDatabase.SaveAssets();foreach(var scene in scenes){EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
            File.WriteAllText(Status,"COMPLETO: "+motions.Length+" robots");
        }
        catch(Exception e){EditorApplication.update-=Tick;File.WriteAllText(Status,"ERROR: "+e);Debug.LogException(e);}
    }
    static bool Flying(ScrapRobotVisualMotion.Kind kind)=>kind==ScrapRobotVisualMotion.Kind.Scout||kind==ScrapRobotVisualMotion.Kind.RepairDrone;
    static float Target(ScrapRobotVisualMotion.Kind kind)
    {
        switch(kind)
        {
            case ScrapRobotVisualMotion.Kind.Scout:return 1.2f;
            case ScrapRobotVisualMotion.Kind.Attacker:return 1.7f;
            case ScrapRobotVisualMotion.Kind.Gunner:return 1.85f;
            case ScrapRobotVisualMotion.Kind.HeavyGuardian:return 2.8f;
            case ScrapRobotVisualMotion.Kind.HeavyGunner:return 3f;
            case ScrapRobotVisualMotion.Kind.Collector:return 1.55f;
            case ScrapRobotVisualMotion.Kind.Maintenance:return 1.7f;
            case ScrapRobotVisualMotion.Kind.Charger:return 1.7f;
            case ScrapRobotVisualMotion.Kind.Transporter:return 1.35f;
            case ScrapRobotVisualMotion.Kind.Sentinel:return 1.8f;
            case ScrapRobotVisualMotion.Kind.Tuerca:return .45f;
            default:return 1.2f;
        }
    }
    public static Bounds Geometry(Transform visual,Transform space)
    {
        Bounds result=default;bool first=true;
        foreach(var r in visual.GetComponentsInChildren<Renderer>(true))
        {
            if(!(r is MeshRenderer)&&!(r is SkinnedMeshRenderer))continue;
            var b=r.localBounds;var matrix=space.worldToLocalMatrix*r.localToWorldMatrix;
            for(int i=0;i<8;i++)
            {
                var p=matrix.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                if(first){result=new Bounds(p,Vector3.zero);first=false;}else result.Encapsulate(p);
            }
        }
        return result;
    }
    static void Normalize(ScrapRobotVisualMotion m,Transform space)
    {
        if(m.kind==ScrapRobotVisualMotion.Kind.Transporter)m.transform.localRotation=Quaternion.Euler(0,90,0);
        var before=Geometry(m.transform,space);float measure=Flying(m.kind)?Mathf.Max(before.size.x,before.size.z):before.size.y;
        m.transform.localScale*=Target(m.kind)/Mathf.Max(.01f,measure);
        m.stature=Flying(m.kind)?Geometry(m.transform,space).size.y:Target(m.kind);
        m.quadrupedStride=m.kind==ScrapRobotVisualMotion.Kind.Tuerca?.12f:.44f;
        m.quadrupedStepHeight=m.kind==ScrapRobotVisualMotion.Kind.Tuerca?.025f:.12f;
        Controller(m);EditorUtility.SetDirty(m);
    }
    static void Controller(ScrapRobotVisualMotion m)
    {
        if(!m.animator)return;
        var c=m.animator.runtimeAnimatorController as AnimatorController;if(!c)return;
        string path=AssetDatabase.GetAssetPath(c);
        if(!path.StartsWith("Assets/Characters/Enemies/Tripo/",StringComparison.Ordinal))return;
        string backup="Library/SCRAP_QA/RobotMotionAudit/Backup/"+Path.GetFileName(path);
        if(!File.Exists(backup))File.Copy(path,backup);
        if(!c.parameters.Any(p=>p.name=="LocomotionRate")){c.AddParameter("LocomotionRate",AnimatorControllerParameterType.Float);var pars=c.parameters;for(int i=0;i<pars.Length;i++)if(pars[i].name=="LocomotionRate")pars[i].defaultFloat=1;c.parameters=pars;}
        foreach(var child in c.layers[0].stateMachine.states)
        {
            var state=child.state;if(state.name!="Locomotion"||!(state.motion is BlendTree tree))continue;
            state.speedParameter="LocomotionRate";state.speedParameterActive=true;
            var clips=tree.children;if(clips.Length>=3){m.walkBlendSpeed=clips[1].threshold;m.runBlendSpeed=clips[2].threshold;m.walkClipRate=clips[1].timeScale;m.runClipRate=clips[2].timeScale;}
            EditorUtility.SetDirty(state);
        }
        EditorUtility.SetDirty(c);
    }
    static void Prefab(ScrapRobotVisualMotion.Kind kind)
    {
        string path="Assets/Characters/Enemies/Tripo/"+kind+"/SCRAP_"+kind+".prefab";
        if(!AssetDatabase.LoadAssetAtPath<GameObject>(path))throw new InvalidOperationException("Falta "+path);
        string backup="Library/SCRAP_QA/RobotMotionAudit/Backup/SCRAP_"+kind+".prefab";if(!File.Exists(backup))File.Copy(path,backup);
        var prefab=PrefabUtility.LoadPrefabContents(path);var motion=prefab.GetComponentInChildren<ScrapRobotVisualMotion>(true);
        // Prefab roots have no gameplay parent. A temporary unit-space frame keeps scale measurement stable.
        var frame=new GameObject("Unit space");frame.transform.position=prefab.transform.position;frame.transform.rotation=Quaternion.identity;
        Normalize(motion,frame.transform);
        PrefabUtility.SaveAsPrefabAsset(prefab,path);Object.DestroyImmediate(frame);PrefabUtility.UnloadPrefabContents(prefab);
    }
    static void Actor(ScrapRobotVisualMotion motion)
    {
        var agent=motion.GetComponentInParent<NavMeshAgent>();if(!agent)return;
        agent.transform.rotation=Quaternion.Euler(0,agent.transform.eulerAngles.y,0);
        Normalize(motion,agent.transform);
        bool flying=Flying(motion.kind);float bottom=flying?(motion.kind==ScrapRobotVisualMotion.Kind.Scout?.65f:.9f):.02f;
        var b=Geometry(motion.transform,agent.transform);motion.transform.position+=Vector3.up*(bottom-b.min.y);
        b=Geometry(motion.transform,agent.transform);
        agent.height=b.max.y;agent.angularSpeed=motion.kind==ScrapRobotVisualMotion.Kind.HeavyGuardian||motion.kind==ScrapRobotVisualMotion.Kind.HeavyGunner?140:motion.kind==ScrapRobotVisualMotion.Kind.Transporter?300:360;
        if(flying)
        {
            foreach(var capsule in agent.GetComponents<CapsuleCollider>())Object.DestroyImmediate(capsule);
            var box=agent.GetComponent<BoxCollider>();if(!box)box=agent.gameObject.AddComponent<BoxCollider>();
            box.center=b.center;box.size=b.size+new Vector3(.03f,.06f,.03f);
        }
        else foreach(var capsule in agent.GetComponents<CapsuleCollider>())
        {
            capsule.height=b.size.y;capsule.radius=Mathf.Min(capsule.radius,b.size.y*.49f);capsule.center=new Vector3(0,b.center.y,0);
        }
        var robot=agent.GetComponent<ScrapServiceRobot>();if(robot&&robot.label)robot.label.position=agent.transform.position+Vector3.up*(b.max.y+.28f);
        EditorUtility.SetDirty(agent);EditorUtility.SetDirty(motion.transform);
    }
}
#endif
