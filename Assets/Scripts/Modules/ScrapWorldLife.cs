using System.Collections.Generic;
using UnityEngine;

/// <summary>Small local volumes and timed vents, rather than map-wide particle carpets.</summary>
public sealed class ScrapWorldLife : MonoBehaviour
{
    public GameObject dustPrefab,fogPrefab,steamPrefab;
    public AudioClip stationHum;
    private ScrapFirstPersonPlayer player;
    private GameObject dust,fog;
    private float timer;
    private sealed class Vent { public GameObject go;public AudioSource sound;public Vector3 position;public bool playing; }
    private readonly List<Vent> vents=new List<Vent>();
    private static readonly Bounds[] interiors={new Bounds(new Vector3(12,4,3),new Vector3(36,20,44)),new Bounds(new Vector3(200,4,83),new Vector3(27,20,45)),new Bounds(new Vector3(196,4,-150),new Vector3(39,20,38)),new Bounds(new Vector3(420,4,1),new Vector3(39,20,39))};
    private void Start()
    {
        if(dustPrefab){dust=Instantiate(dustPrefab,transform);foreach(var ps in dust.GetComponentsInChildren<ParticleSystem>())ps.Play(false);}
        if(fogPrefab)fog=Instantiate(fogPrefab,transform);
        foreach(var station in FindObjectsByType<ScrapChargingStation>())
        {
            if(station.GetComponent<ScrapServiceRobot>()||station.gameObject.scene.name!="Exterior_Fabrica")continue;
            var vent=new Vent{position=station.transform.position+new Vector3(.5f,1.3f,.1f)};
            if(steamPrefab){vent.go=Instantiate(steamPrefab,vent.position,Quaternion.identity,transform);foreach(var ps in vent.go.GetComponentsInChildren<ParticleSystem>())ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
            vent.sound=ScrapInteractionAudio.Source(station.transform,"Motor de estación",true);vent.sound.clip=stationHum;vent.sound.loop=true;vent.sound.volume=.035f;vent.sound.minDistance=1;vent.sound.maxDistance=10;vent.sound.priority=180;
            vent.sound.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency=1000;vents.Add(vent);
        }
    }
    private void Update()
    {
        if(!player)player=FindAnyObjectByType<ScrapFirstPersonPlayer>();if(!player||!player.enabled||Time.deltaTime<=0)return;
        timer-=Time.deltaTime;if(timer>0)return;timer=.25f;
        Vector3 position=player.transform.position;bool inside=false;foreach(var b in interiors)if(b.Contains(position)){inside=true;break;}
        if(dust)dust.transform.position=position+Vector3.up*1.6f;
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
    }
}
