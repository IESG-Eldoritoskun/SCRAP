#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

/// <summary>Authors six local navigation regions and clones the established Tripo gameplay actors.</summary>
public static class ScrapExpansionPopulationBuilder
{
    const string Folder="Assets/World/MapExpansion/Population";
    const string Status="Library/SCRAP_QA/population-status.txt";
    static ScrapHybridWorld world;
    static GameObject root;
    static int sector;
    static readonly Dictionary<string,GameObject> templates=new Dictionary<string,GameObject>();
    static readonly string[][] Enemies={
        new[]{"Scout","Attacker","Sentinel"},new[]{"Scout","Attacker","Gunner"},
        new[]{"HeavyGuardian","Attacker","Scout"},new[]{"Gunner","Scout","Attacker"},
        new[]{"HeavyGunner","Scout","Attacker"},new[]{"Scout","Attacker","Sentinel"}
    };
    static readonly string[][] Services={
        new[]{"Maintenance","Charger"},new[]{"Collector","Transporter"},
        new[]{"Maintenance","RepairDrone"},new[]{"Charger","Collector"},
        new[]{"Collector","RepairDrone"},new[]{"Maintenance","Transporter"}
    };
    [MenuItem("SCRAP/Mapa/Añadir robots a la ampliación")]
    public static void Queue()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Salir de Play.");
        world=Object.FindAnyObjectByType<ScrapHybridWorld>();if(!world)throw new InvalidOperationException("Abrir Exterior_Fabrica.");
        if(world.transform.Find("07 · Robots de la ampliación"))throw new InvalidOperationException("La población ya existe; no se duplicará.");
        templates.Clear();var originals=Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include).Where(a=>a.gameObject.scene==world.gameObject.scene).ToArray();
        foreach(string kind in Enemies.SelectMany(x=>x).Concat(Services.SelectMany(x=>x)).Distinct())
            templates[kind]=originals.First(a=>a.name.StartsWith(kind+" ·",StringComparison.Ordinal)).gameObject;
        Directory.CreateDirectory(Folder);Directory.CreateDirectory("Library/SCRAP_QA");
        root=new GameObject("07 · Robots de la ampliación");root.transform.SetParent(world.transform,false);
        sector=0;EditorApplication.update+=Tick;File.WriteAllText(Status,"En cola");
    }
    static void Tick()
    {
        try
        {
            if(sector<world.sites.Length){BuildSector(sector++);File.WriteAllText(Status,"Sectores "+sector+" / "+world.sites.Length);return;}
            EditorApplication.update-=Tick;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(world.gameObject.scene);EditorSceneManager.SaveScene(world.gameObject.scene);File.WriteAllText(Status,"COMPLETO");
        }
        catch(Exception ex){EditorApplication.update-=Tick;File.WriteAllText(Status,"ERROR: "+ex);Debug.LogException(ex);}
    }
    static GameObject Group(string name,Transform parent,Vector3 position)
    {
        var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.position=position;return g;
    }
    static void BuildSector(int index)
    {
        var site=world.sites[index];var sectorRoot=Group(site.label,root.transform,site.position);
        var nav=Group("Navegación local",sectorRoot.transform,site.position).AddComponent<NavMeshSurface>();
        nav.agentTypeID=0;nav.collectObjects=CollectObjects.Volume;nav.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        nav.center=new Vector3(0,10,-8);nav.size=new Vector3(125,40,125);nav.ignoreNavMeshAgent=true;
        nav.overrideVoxelSize=true;nav.voxelSize=.2f;nav.overrideTileSize=true;nav.tileSize=128;nav.minRegionArea=3;
        // All three seeded buildings fit inside this common exclusion. Their selection cannot invalidate patrols.
        var reserve=Group("Reserva de variantes del edificio",sectorRoot.transform,site.position).AddComponent<NavMeshModifierVolume>();
        reserve.center=new Vector3(0,6,0);reserve.size=new Vector3(50,24,48);reserve.area=NavMesh.GetAreaFromName("Not Walkable");
        nav.BuildNavMesh();if(!nav.navMeshData)throw new InvalidOperationException("No se creó navegación: "+site.label);
        AssetDatabase.CreateAsset(nav.navMeshData,Folder+"/Navegacion_"+index+".asset");
        var actors=Group("Robots activos por proximidad",sectorRoot.transform,site.position);
        var zone=sectorRoot.AddComponent<ScrapRobotPopulationZone>();zone.actors=actors;
        var enemyPoints=new[]{new Vector3(30,0,-29),new Vector3(44,0,-28),new Vector3(47,0,-9),new Vector3(30,0,-9)}.Select(p=>Sample(site.position+p)).ToArray();
        var friendlyPoints=new[]{new Vector3(-33,0,-29),new Vector3(-44,0,-29),new Vector3(-44,0,-40),new Vector3(-30,0,-40)}.Select(p=>Sample(site.position+p)).ToArray();
        ValidateRoute(enemyPoints,site.label+" hostiles");ValidateRoute(friendlyPoints,site.label+" servicio");
        var patrol=Group("Patrulla hostil",actors.transform,enemyPoints[0]).AddComponent<ScrapRobotGroup>();
        patrol.hostile=true;patrol.route=enemyPoints;patrol.spacing=2.1f;patrol.territoryRadius=29;patrol.sharedAttackInterval=1.7f;
        var enemies=new List<NavMeshAgent>();
        for(int i=0;i<Enemies[index].Length;i++)
        {
            string kind=Enemies[index][i];bool sentinel=kind=="Sentinel";
            var wanted=sentinel?site.position+new Vector3(47,0,-33):enemyPoints[0]+new Vector3(i*2.5f,0,-i*1.8f);
            var actor=Clone(kind,index,"hostile",i,patrol.transform,Sample(wanted));
            var agent=actor.GetComponent<NavMeshAgent>();
            if(sentinel)
            {
                agent.enabled=false;actor.transform.rotation=Quaternion.LookRotation(site.position+Vector3.back*40-actor.transform.position);
                var sensor=actor.GetComponent<ScrapSentinelRobot>();sensor.detectionDistance=15;sensor.alarmRadius=32;
            }
            else
            {
                agent.enabled=true;enemies.Add(agent);
                var light=actor.GetComponent<ScrapDroneEnemy>();if(light){light.group=patrol;light.patrolPoints=enemyPoints;light.leashDistance=29;}
                var heavy=actor.GetComponent<ScrapHeavyRobotEnemy>();if(heavy){heavy.group=patrol;heavy.patrolPoints=enemyPoints;heavy.territoryRadius=29;}
            }
        }
        patrol.members=enemies.ToArray();
        var service=Group("Grupo de servicio",actors.transform,friendlyPoints[0]).AddComponent<ScrapRobotGroup>();
        service.hostile=false;service.route=friendlyPoints;service.spacing=2.2f;service.territoryRadius=22;
        var friends=new List<NavMeshAgent>();
        for(int i=0;i<Services[index].Length;i++)
        {
            var actor=Clone(Services[index][i],index,"service",i,service.transform,Sample(friendlyPoints[0]+Vector3.back*i*3));
            var robot=actor.GetComponent<ScrapServiceRobot>();robot.patrol=true;robot.patrolPoints=friendlyPoints;robot.group=service;
            var agent=actor.GetComponent<NavMeshAgent>();agent.enabled=true;friends.Add(agent);
        }
        service.members=friends.ToArray();
    }
    static GameObject Clone(string kind,int site,string role,int number,Transform parent,Vector3 position)
    {
        var clone=Object.Instantiate(templates[kind],parent);clone.name=kind+" · Sector "+(site+1).ToString("00")+" · "+(number+1);
        clone.transform.position=position;clone.transform.rotation=Quaternion.identity;
        var id=clone.GetComponent<ScrapPersistentId>();if(!id)id=clone.AddComponent<ScrapPersistentId>();id.id="expansion.robot."+site+"."+role+"."+number;
        int child=0;foreach(var extra in clone.GetComponentsInChildren<ScrapPersistentId>(true))if(extra!=id)extra.id=id.id+".child."+(child++);
        var light=clone.GetComponent<ScrapDroneEnemy>();if(light)light.group=null;
        var heavy=clone.GetComponent<ScrapHeavyRobotEnemy>();if(heavy)heavy.group=null;
        var robot=clone.GetComponent<ScrapServiceRobot>();if(robot)robot.group=null;
        return clone;
    }
    static Vector3 Sample(Vector3 wanted)
    {
        if(NavMesh.SamplePosition(wanted+Vector3.up*3,out var hit,9,NavMesh.AllAreas))return hit.position;
        throw new InvalidOperationException("Sin suelo navegable cerca de "+wanted);
    }
    static void ValidateRoute(Vector3[] points,string label)
    {
        for(int i=0;i<points.Length;i++)
        {
            var path=new NavMeshPath();if(!NavMesh.CalculatePath(points[i],points[(i+1)%points.Length],NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException("Ruta incompleta: "+label+" / "+i);
        }
    }
}
#endif
