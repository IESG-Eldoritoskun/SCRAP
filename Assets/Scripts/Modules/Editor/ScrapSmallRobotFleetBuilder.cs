#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Authors the small scavenger and independent, distance-activated flying patrols.</summary>
public static class ScrapSmallRobotFleetBuilder
{
    const string Folder = "Assets/Characters/Enemies/Tripo/Tuerca";
    const string RootName = "SCRAP · Patrullas aéreas y Tuercas";
    const string Model = Folder + "/tripo_convert_f90c8558-c487-4797-89d4-22f0d94b9578.fbx";
    static Transform Bone(string name, Transform parent, Vector3 world)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = world; return t;
    }

    [MenuItem("SCRAP/Robots/Preparar Tuerca")]
    public static void PrepareModel()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Salir de Play.");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/SCRAP_Tuerca.prefab"))
            throw new InvalidOperationException("Tuerca ya está preparado; no se sobrescribirá.");
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Model).GetComponentInChildren<MeshFilter>();
        var mesh = Object.Instantiate(source.sharedMesh); mesh.name = "Tuerca_Articulated";
        var original = mesh.vertices; float scale = .45f / mesh.bounds.size.y;
        var vertices = original.Select(v => (v - Vector3.up * mesh.bounds.min.y) * scale).ToArray();
        mesh.vertices = vertices;
        var visual = new GameObject("Tuerca · Geometría articulada");
        try
        {
            var rig = Bone("Rig mecánico", visual.transform, Vector3.zero);
            var body = Bone("Chasis", rig, Vector3.zero);
            var claw = Bone("Pinza recolectora", body, new Vector3(0, .28f, .4f) * scale);
            var bones = new List<Transform> { body, claw };
            var motion = visual.AddComponent<ScrapRobotVisualMotion>();
            motion.kind = ScrapRobotVisualMotion.Kind.Tuerca; motion.stature = .45f;
            motion.quadrupedStride = .12f; motion.quadrupedStepHeight = .025f; motion.tool = claw;
            motion.hips = new Transform[4]; motion.knees = new Transform[4]; motion.feet = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1), z = (i < 2 ? 1 : -1);
                var hip = Bone("Pata " + i + " · Cadera", body, new Vector3(x * .30f, .36f, z * .28f) * scale);
                var knee = Bone("Pata " + i + " · Rodilla", hip, new Vector3(x * .39f, .18f, z * .38f) * scale);
                var foot = Bone("Pata " + i + " · Apoyo", knee, new Vector3(x * .40f, .033f, z * .39f) * scale);
                motion.hips[i] = hip; motion.knees[i] = knee; motion.feet[i] = foot;
                bones.Add(hip); bones.Add(knee); bones.Add(foot);
            }
            var weights = new BoneWeight[vertices.Length];
            for (int i = 0; i < original.Length; i++)
            {
                var p = original[i]; var w = new BoneWeight { boneIndex0 = 0, weight0 = 1 };
                if (p.z > .30f && Mathf.Abs(p.x) < .14f && p.y < .36f)
                    w = new BoneWeight { boneIndex0 = 1, weight0 = 1 };
                else if (Mathf.Abs(p.x) > .18f && p.y < .43f)
                {
                    int leg = (p.z >= 0 ? 0 : 2) + (p.x >= 0 ? 1 : 0), hip = 2 + leg * 3;
                    float upper = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.34f, .43f, p.y));
                    float knee = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.13f, .23f, p.y));
                    float foot = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.035f, .09f, p.y));
                    w = new BoneWeight { boneIndex0 = 0, weight0 = upper, boneIndex1 = hip, weight1 = (1-upper)*knee,
                        boneIndex2 = hip+1, weight2 = (1-upper)*(1-knee)*foot, boneIndex3 = hip+2, weight3 = (1-upper)*(1-knee)*(1-foot) };
                }
                weights[i] = w;
            }
            mesh.boneWeights = weights;
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * visual.transform.localToWorldMatrix).ToArray();
            mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, Folder + "/Tuerca_Articulated.asset");
            var skin = visual.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = mesh; skin.bones = bones.ToArray(); skin.rootBone = body;
            skin.localBounds = new Bounds(new Vector3(0,.24f,0),new Vector3(.75f,.65f,.75f));
            skin.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Tuerca_PaintedMetal.mat");
            PrefabUtility.SaveAsPrefabAsset(visual, Folder + "/SCRAP_Tuerca.prefab"); AssetDatabase.SaveAssets();
        }
        finally { Object.DestroyImmediate(visual); }
    }

    static bool Free(Vector3 p, float radius, float height)
    {
        return !Physics.CheckCapsule(p + Vector3.up * (radius+.09f), p + Vector3.up * Mathf.Max(radius+.09f,height-radius),radius,~0,QueryTriggerInteraction.Ignore);
    }
    static bool Sample(Vector3 p, out Vector3 result, float radius = 3)
    {
        bool found=NavMesh.SamplePosition(p+Vector3.up*2,out var hit,radius,NavMesh.AllAreas);result=hit.position;return found;
    }
    static bool Connected(Vector3 a, Vector3 b)
    {
        var path = new NavMeshPath(); return NavMesh.CalculatePath(a,b,NavMesh.AllAreas,path) && path.status == NavMeshPathStatus.PathComplete;
    }
    static Vector3[] Route(Vector3 wanted, bool small)
    {
        foreach (var offset in new[]{Vector3.zero,new Vector3(16,0,0),new Vector3(-16,0,0),new Vector3(0,0,-12),new Vector3(0,0,12)})
        {
            var points=new List<Vector3>();float width=small?5:10, depth=small?4:6;
            foreach(var corner in new[]{new Vector3(-width,0,-depth),new Vector3(width,0,-depth),new Vector3(width,0,depth),new Vector3(-width,0,depth)})
                if(Sample(wanted+offset+corner,out var p,8)&&Free(p,small?.3f:.55f,small?.48f:1.4f))points.Add(p);
            if(points.Count==4&&Enumerable.Range(0,4).All(i=>Connected(points[i],points[(i+1)%4])))return points.ToArray();
        }
        throw new InvalidOperationException("Sin circuito libre y navegable en "+wanted);
    }
    static Vector3 Spawn(Vector3 center, int index, List<Vector3> occupied, bool small)
    {
        for(int i=0;i<40;i++)
        {
            float angle=(i*137.5f+index*90)*Mathf.Deg2Rad, radius=1+(i/8)*1.3f;
            if(Sample(center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius,out var p,4)&&
                occupied.All(o=>Vector3.Distance(o,p)>(small?.9f:1.8f))&&Free(p,small?.3f:.55f,small?.48f:1.4f)&&Connected(p,center))
            {occupied.Add(p);return p;}
        }
        throw new InvalidOperationException("Sin espacio para el miembro "+index+" en "+center);
    }
    static GameObject Child(string name,Transform parent,Vector3 p)
    {var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.position=p;return g;}

    [MenuItem("SCRAP/Robots/Añadir patrullas aéreas y Tuercas")]
    public static void Populate()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Salir de Play.");
        var scene=SceneManager.GetSceneByName("Exterior_Fabrica");if(!scene.isLoaded)throw new InvalidOperationException("Abrir Exterior_Fabrica.");
        if(scene.GetRootGameObjects().Any(g=>g.name==RootName))throw new InvalidOperationException("La población ya existe; no se duplicará.");
        var world=Object.FindAnyObjectByType<ScrapHybridWorld>();
        var templates=Object.FindObjectsByType<ScrapRobotVisualMotion>(FindObjectsInactive.Include).Where(m=>m.gameObject.scene==scene).ToArray();
        var scout=templates.First(m=>m.kind==ScrapRobotVisualMotion.Kind.Scout).GetComponentInParent<NavMeshAgent>().gameObject;
        var repair=templates.First(m=>m.kind==ScrapRobotVisualMotion.Kind.RepairDrone).GetComponentInParent<NavMeshAgent>().gameObject;
        var plans=new List<(string id,string label,bool small,bool hostile,int count,Vector3[] route)>();
        for(int s=0;s<world.sites.Length;s++)
        {
            bool hostile=s!=1&&s!=4;
            plans.Add(("air."+s,world.sites[s].label,false,hostile,s%2==0?3:4,Route(world.sites[s].position+new Vector3(0,0,36),false)));
            if(s!=3)plans.Add(("tuerca."+s,world.sites[s].label,true,false,3,Route(world.sites[s].position+new Vector3(-36,0,-36),true)));
        }
        plans.Add(("tuerca.taller","EXTERIOR DEL TALLER",true,false,3,Route(new Vector3(68,0,12),true)));
        // Resolve all routes before changing the scene. Existing actors, IDs and arena memberships are untouched.
        var previousScene=SceneManager.GetActiveScene();SceneManager.SetActiveScene(scene);
        var root=new GameObject(RootName);
        try
        {
            foreach(var plan in plans)
            {
                var zone=Child(plan.label+" · "+plan.id,root.transform,plan.route[0]);
                var actors=Child("Robots activos por proximidad",zone.transform,zone.transform.position);
                zone.AddComponent<ScrapRobotPopulationZone>().actors=actors;
                var group=actors.AddComponent<ScrapRobotGroup>();group.route=plan.route;group.hostile=plan.hostile;group.reachableFormation=true;
                group.spacing=plan.small?1.1f:2.8f;group.regroupDistance=plan.small?4:9;group.territoryRadius=36;group.sharedAttackInterval=1.8f;
                var members=new List<NavMeshAgent>();var occupied=new List<Vector3>();
                for(int i=0;i<plan.count;i++)
                {
                    var p=Spawn(plan.route[0],i,occupied,plan.small);
                    GameObject actor;
                    if(plan.small)
                    {
                        actor=Child("Tuerca · "+plan.label+" · "+(i+1),actors.transform,p);
                        var agent=actor.AddComponent<NavMeshAgent>();agent.radius=.28f;agent.height=.46f;agent.speed=.6f;agent.acceleration=3;agent.angularSpeed=240;agent.stoppingDistance=.2f;
                        var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/SCRAP_Tuerca.prefab"),actor.transform);
                        visual.transform.localPosition=Vector3.up*.012f;
                        var collider=actor.AddComponent<BoxCollider>();collider.center=new Vector3(0,.245f,0);collider.size=new Vector3(.48f,.44f,.49f);
                        var robot=actor.AddComponent<ScrapServiceRobot>();robot.visual=visual.transform;robot.patrol=true;robot.patrolSpeed=.6f;robot.patrolPoints=plan.route;robot.group=group;
                        actor.AddComponent<ScrapEnemyVitality>().maximum=35;
                        actor.AddComponent<ScrapRobotCombatReadout>().visibilityDistance=6;
                    }
                    else
                    {
                        actor=Object.Instantiate(plan.hostile?scout:repair,actors.transform);actor.name=(plan.hostile?"Scout":"RepairDrone")+" · Patrulla aérea · "+plan.label+" · "+(i+1);
                        actor.transform.SetPositionAndRotation(p,Quaternion.identity);actor.SetActive(true);
                        var drone=actor.GetComponent<ScrapDroneEnemy>();if(drone){drone.group=group;drone.patrolPoints=plan.route;drone.leashDistance=36;drone.detectionDistance=11;}
                        var service=actor.GetComponent<ScrapServiceRobot>();if(service){service.group=group;service.patrol=true;service.patrolPoints=plan.route;service.patrolSpeed=.9f;}
                    }
                    var id=actor.GetComponent<ScrapPersistentId>()??actor.AddComponent<ScrapPersistentId>();id.id="fleet.v2."+plan.id+"."+i;
                    int child=0;foreach(var extra in actor.GetComponentsInChildren<ScrapPersistentId>(true))if(extra!=id)extra.id=id.id+".child."+child++;
                    var navigation=actor.GetComponent<NavMeshAgent>();navigation.enabled=true;members.Add(navigation);
                }
                group.members=members.ToArray();
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        catch{Object.DestroyImmediate(root);throw;}
        finally{SceneManager.SetActiveScene(previousScene);}
    }
}
#endif
