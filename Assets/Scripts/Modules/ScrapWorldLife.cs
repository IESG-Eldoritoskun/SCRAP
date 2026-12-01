using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Small local volumes and timed vents, rather than map-wide particle carpets.</summary>
public sealed class ScrapWorldLife : MonoBehaviour
{
    public GameObject dustPrefab,fogPrefab,steamPrefab;
    public AudioClip stationHum;
    private ScrapFirstPersonPlayer player;
    private GameObject dust,fog,leaves;
    private ParticleSystem[] leafParticles;
    private ScrapPlayerAudio playerAudio;
    private bool audioPaused;
    private sealed class Machine { public AudioSource sound; public AudioLowPassFilter filter; public GameObject spark; public ParticleSystem[] particles; public float nextSpark, sparkUntil; public bool occluded; }
    private readonly List<Machine> machines=new List<Machine>();
    private float timer;
    private sealed class Vent { public GameObject go;public AudioSource sound;public Vector3 position;public bool playing; }
    private readonly List<Vent> vents=new List<Vent>();
    private static readonly Bounds[] interiors={new Bounds(new Vector3(12,4,3),new Vector3(36,20,44)),new Bounds(new Vector3(200,4,83),new Vector3(27,20,45)),new Bounds(new Vector3(196,4,-150),new Vector3(39,20,38)),new Bounds(new Vector3(420,4,1),new Vector3(39,20,39))};
    private void Start()
    {
        if(dustPrefab){dust=Instantiate(dustPrefab,transform);foreach(var ps in dust.GetComponentsInChildren<ParticleSystem>())ps.Play(false);}
        if(fogPrefab)fog=Instantiate(fogPrefab,transform);
        var leafPrefab=Resources.Load<GameObject>("ScrapWorld/Immersion/WindLeaves");
        if(leafPrefab){leaves=Instantiate(leafPrefab,transform);leafParticles=leaves.GetComponentsInChildren<ParticleSystem>(true);foreach(var ps in leafParticles)ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);}
        foreach(var station in FindObjectsByType<ScrapChargingStation>())
        {
            if(station.GetComponent<ScrapServiceRobot>()||station.gameObject.scene.name!="Exterior_Fabrica")continue;
            var vent=new Vent{position=station.transform.position+new Vector3(.5f,1.3f,.1f)};
            if(steamPrefab){vent.go=Instantiate(steamPrefab,vent.position,Quaternion.identity,transform);foreach(var ps in vent.go.GetComponentsInChildren<ParticleSystem>())ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
            vent.sound=ScrapInteractionAudio.Source(station.transform,"Motor de estación",true);vent.sound.clip=stationHum;vent.sound.loop=true;vent.sound.volume=.035f;vent.sound.minDistance=1;vent.sound.maxDistance=10;vent.sound.priority=180;
            vent.sound.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency=1000;vents.Add(vent);
        }
        BuildMechanicalAmbience();
    }
    private void Update()
    {
        if(!player){player=FindAnyObjectByType<ScrapFirstPersonPlayer>();if(player)playerAudio=player.GetComponent<ScrapPlayerAudio>();}
        bool paused=!player||!player.enabled||Time.deltaTime<=0||!Application.isFocused;
        if(paused!=audioPaused){audioPaused=paused;foreach(var vent in vents)Pause(vent.sound,paused);foreach(var machine in machines)Pause(machine.sound,paused);}
        if(paused)return;
        UpdateMachines();
        timer-=Time.deltaTime;if(timer>0)return;timer=.25f;
        Vector3 position=player.transform.position;bool inside=false;foreach(var b in interiors)if(b.Contains(position)){inside=true;break;}
        if(playerAudio)inside=playerAudio.IsSheltered;
        if(dust)dust.transform.position=position+Vector3.up*1.6f;
        if(leaves)
        {
            leaves.transform.position=position+player.transform.forward*3+Vector3.up*2.2f;
            foreach(var ps in leafParticles){if(inside)ps.Stop(false,ParticleSystemStopBehavior.StopEmitting);else if(!ps.isPlaying)ps.Play(false);}
        }
        if(fog)
        {
            fog.transform.position=position+Vector3.up*.1f;
            if(inside){foreach(var ps in fog.GetComponentsInChildren<ParticleSystem>())ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);}
            else foreach(var ps in fog.GetComponentsInChildren<ParticleSystem>())if(!ps.isPlaying)ps.Play(false);
        }
        for(int n=0;n<vents.Count;n++)
        {
            var vent=vents[n];float distance=Vector3.Distance(position,vent.position);bool play=distance<28&&Mathf.Repeat(Time.time+n*4.1f,18)<3;
            if(vent.go&&play!=vent.playing)
            {
                foreach(var ps in vent.go.GetComponentsInChildren<ParticleSystem>()){if(play)ps.Play(false);else ps.Stop(false,ParticleSystemStopBehavior.StopEmitting);}
                vent.playing=play;
            }
            if(vent.sound&&vent.sound.clip)
            {
                bool hear=distance<12&&Application.isFocused;
                if(hear&&!vent.sound.isPlaying)vent.sound.Play();else if(!hear&&vent.sound.isPlaying)vent.sound.Stop();
            }
        }
        foreach(var machine in machines)
        {
            var start=position+Vector3.up*1.2f;var end=machine.sound.transform.position;
            machine.occluded=Physics.Linecast(start,end,out var hit,~0,QueryTriggerInteraction.Ignore)&&hit.distance<Vector3.Distance(start,end)-.8f&&!hit.transform.IsChildOf(player.transform);
        }
    }
    private static void Pause(AudioSource source,bool pause){if(!source)return;if(pause)source.Pause();else source.UnPause();}
    private void BuildMechanicalAmbience()
    {
        var positions=new List<Vector3>();var counts=new Dictionary<string,int>();
        foreach(var motion in FindObjectsByType<ScrapEnvironmentalMotion>())foreach(var element in motion.Elements.OrderBy(e=>e.motion==ScrapEnvironmentalMotion.Motion.FaultyRoller?0:e.motion==ScrapEnvironmentalMotion.Motion.EnergyPulse?1:2))
        {
            if(!element.target||element.motion==ScrapEnvironmentalMotion.Motion.TreeWind||element.motion==ScrapEnvironmentalMotion.Motion.Indicator)continue;
            string scene=motion.gameObject.scene.name;counts.TryGetValue(scene,out int count);if(count>=3)continue;
            Vector3 position=element.target.position;bool close=false;foreach(var previous in positions)if((position-previous).sqrMagnitude<81){close=true;break;}if(close)continue;
            AddMachine(position,element.motion==ScrapEnvironmentalMotion.Motion.EnergyPulse,element.motion==ScrapEnvironmentalMotion.Motion.FaultyRoller);
            positions.Add(position);counts[scene]=count+1;
        }
        foreach(var assembly in FindObjectsByType<ScrapAssemblyMachinery>())AddMachine(assembly.SoundPosition+Vector3.up*.4f,false,false);
    }
    private void AddMachine(Vector3 position,bool electrical,bool faulty)
    {
        var go=new GameObject(electrical?"Resonancia de maquinaria":"Motor industrial cercano");go.transform.SetParent(transform,false);go.transform.position=position;
        var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.spatialBlend=1;source.dopplerLevel=0;source.minDistance=1.5f;source.maxDistance=16;source.rolloffMode=AudioRolloffMode.Linear;source.priority=190;source.volume=0;source.pitch=Random.Range(.82f,1.02f);
        source.clip=electrical?stationHum:Resources.Load<AudioClip>("ScrapAudio/Immersion/MotorIdle");
        var machine=new Machine{sound=source,filter=go.AddComponent<AudioLowPassFilter>(),nextSpark=Time.time+Random.Range(9f,19f)};
        var prefab=faulty?Resources.Load<GameObject>("ScrapWorld/Immersion/AmbientSpark"):null;
        if(prefab){machine.spark=Instantiate(prefab,position+Vector3.up*.1f,Quaternion.identity,transform);machine.particles=machine.spark.GetComponentsInChildren<ParticleSystem>(true);machine.spark.SetActive(false);}
        machines.Add(machine);
    }
    private void UpdateMachines()
    {
        foreach(var machine in machines)
        {
            float distance=Vector3.Distance(player.transform.position,machine.sound.transform.position);
            float target=distance<18?(machine.occluded?.012f:.045f):0;
            machine.sound.volume=Mathf.MoveTowards(machine.sound.volume,target,Time.deltaTime*.08f);
            machine.filter.cutoffFrequency=Mathf.Lerp(machine.filter.cutoffFrequency,machine.occluded?650:3800,1-Mathf.Exp(-Time.deltaTime*3));
            if(machine.sound.clip){if(machine.sound.volume>.001f&&!machine.sound.isPlaying)machine.sound.Play();else if(target==0&&machine.sound.volume<=.001f&&machine.sound.isPlaying)machine.sound.Stop();}
            if(!machine.spark)continue;
            if(machine.spark.activeSelf&&Time.time>machine.sparkUntil)machine.spark.SetActive(false);
            if(Time.time<machine.nextSpark)continue;machine.nextSpark=Time.time+Random.Range(14f,27f);
            if(distance>14||machine.occluded)continue;
            machine.spark.SetActive(true);foreach(var ps in machine.particles){ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);ps.Play(false);}machine.sparkUntil=Time.time+.8f;
            ScrapCombatFeedback.ImportedSound(Resources.Load<AudioClip>("ScrapAudio/Immersion/BatteryDischarge"),machine.spark.transform.position,false,.055f,.75f);
        }
    }
    private void OnDisable(){foreach(var vent in vents)if(vent.sound)vent.sound.Stop();foreach(var machine in machines)if(machine.sound)machine.sound.Stop();}
}
