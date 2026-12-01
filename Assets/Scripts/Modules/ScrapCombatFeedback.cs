using System.Collections.Generic;
using UnityEngine;

/// <summary>Short, bounded combat effects. All motion and lifetimes follow game time.</summary>
public sealed class ScrapCombatFeedback : MonoBehaviour
{
    private static readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    private static int live;
    private static GameObject poolRoot;
    private static readonly Stack<ScrapCombatFeedback> available=new Stack<ScrapCombatFeedback>();
    private static readonly List<ScrapCombatFeedback> all=new List<ScrapCombatFeedback>();
    private AudioSource audioSource;
    private LineRenderer line;
    private static Material shotMaterial;
    private static MaterialPropertyBlock shotProperties;
    private static readonly int FlareShape = Shader.PropertyToID("_FlareShape");
    private Color tint;
    private float age,duration,radius,width;
    private bool ring,counted;
    private bool audioPaused;
    private Vector3 origin,direction;
    private Vector3 segmentEnd;
    private bool segment;
    private float tracerLength, travelTime;
    private System.Action onArrival;
    public static void Prepare(UnityEngine.SceneManagement.Scene scene)
    {
        if(poolRoot&&poolRoot.scene==scene)return;Shutdown();poolRoot=new GameObject("SCRAP · Banco respuesta corta");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(poolRoot,scene);
        for(int n=0;n<48;n++)
        {
            var go=new GameObject("Respuesta "+n);go.transform.SetParent(poolRoot.transform,false);
            var effect=go.AddComponent<ScrapCombatFeedback>();effect.line=go.AddComponent<LineRenderer>();effect.line.enabled=false;
            effect.audioSource=go.AddComponent<AudioSource>();effect.audioSource.playOnAwake=false;go.SetActive(false);all.Add(effect);available.Push(effect);
        }
    }
    public static void Shutdown(){foreach(var effect in all)if(effect)effect.counted=false;if(poolRoot)Destroy(poolRoot);poolRoot=null;all.Clear();available.Clear();live=0;}
    private static ScrapCombatFeedback Acquire(Vector3 position,float seconds)
    {
        if(!poolRoot)Prepare(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        if(available.Count==0)return null;var effect=available.Pop();
        effect.line.SetPropertyBlock(null);
        effect.audioSource.Stop();effect.audioPaused=false;effect.line.enabled=false;effect.line.positionCount=0;effect.age=0;effect.duration=seconds;effect.ring=false;effect.segment=false;effect.tracerLength=0f;effect.travelTime=0f;effect.onArrival=null;effect.direction=Vector3.zero;effect.origin=position;
        effect.transform.position=position;effect.counted=true;live++;effect.gameObject.SetActive(true);return effect;
    }
    private void Release(){if(!counted)return;counted=false;live--;audioSource.Stop();gameObject.SetActive(false);available.Push(this);}
    public static void Sound(string kind,Vector3 position,bool local=false,float volume=.25f)
    {
        if(Time.timeScale<=0 || AudioListener.pause)return;
        if(!clips.TryGetValue(kind,out var imported)||!imported)
        {
            string path=kind=="moduleon"?"Interactions/switch_on":kind=="moduleoff"||kind=="cloakoff"?"Interactions/switch_off":kind=="cloak"?"Interactions/spark_01":kind=="boost"?"Combat/jump":kind=="laser"||kind=="arc"?"Combat/rifle":kind=="energy"?"Combat/cannon":"Combat/"+kind;
            if(kind=="laser")path="Combat/ShotLaser";
            else if(kind=="arc"||kind=="rifle")path="Combat/ShotArc";
            else if(kind=="energy")path="Combat/ShotEnergy";
            else if(kind=="cannon")path="Combat/ShotCannon";
            else if(kind=="shotSurface")path="Combat/ShotSurface";
            else if(kind=="shield")path="Combat/FieldDeploy";
            else if(kind=="shieldhit")path="Combat/FieldImpact";
            else if(kind=="shieldbreak")path="Combat/FieldBreak";
            imported=Resources.Load<AudioClip>("ScrapAudio/"+path);
            if(imported&&(kind=="dash"||kind=="jump"||kind=="boost"||kind=="shieldhit"||kind=="impact"||kind=="landing"))
            {
                float limit=kind=="dash"?.36f:kind=="boost"?.4f:kind=="jump"?.2f:.3f;
                int frames=Mathf.Min(imported.samples,Mathf.RoundToInt(imported.frequency*limit));
                var samples=new float[frames*imported.channels];
                if(imported.GetData(samples,0))
                {
                    for(int frame=0;frame<frames;frame++)
                    {
                        float fade=Mathf.Min(1,frame/(imported.frequency*.008f),(frames-1-frame)/(imported.frequency*.05f));
                        for(int channel=0;channel<imported.channels;channel++)samples[frame*imported.channels+channel]*=fade;
                    }
                    var shortClip=AudioClip.Create("Kenney · "+kind,frames,imported.channels,imported.frequency,false);shortClip.SetData(samples,0);imported=shortClip;
                }
            }
            if(imported)clips[kind]=imported;
        }
        if(!clips.TryGetValue(kind,out var clip)||!clip)
        {
            float length=kind=="pulse"?.6f:kind=="shield"?.48f:kind=="dash"?.32f:kind=="defeat"?.65f:.18f;
            int count=Mathf.CeilToInt(22050*length);var data=new float[count];var random=new System.Random(kind.GetHashCode());
            double phase=0;
            for(int i=0;i<count;i++)
            {
                float t=(float)i/22050,u=t/length;
                float frequency=kind=="pulse"?Mathf.Lerp(230,55,u):kind=="shield"?Mathf.Lerp(330,660,u):kind=="dash"?Mathf.Lerp(160,480,u):kind=="rifle"?Mathf.Lerp(1100,180,u):kind=="cannon"?Mathf.Lerp(150,42,u):kind=="jump"?Mathf.Lerp(200,400,u):Mathf.Lerp(180,55,u);
                phase+=frequency/22050.0*Mathf.PI*2;
                float noise=(float)(random.NextDouble()*2-1);
                float tone=(float)System.Math.Sin(phase);
                float mix=kind=="shield"?.12f:kind=="dash"?.8f:kind=="pulse"?.3f:.6f;
                float envelope=Mathf.Min(1,t/.008f)*Mathf.Pow(1-u,kind=="defeat"?1.5f:2.5f);
                data[i]=(tone*(1-mix)+noise*mix)*envelope*.65f;
            }
            clip=AudioClip.Create("SCRAP · "+kind,count,1,22050,false);clip.SetData(data,0);clips[kind]=clip;
        }
        // One-shots are scene-owned, capped and paused by the shared listener.
        if(live>=48)return;
        float pitch=kind=="rifle"?.9f:kind=="boost"?.85f:1;
        ImportedSound(clip,position,local,volume,pitch);
    }
    public static void ImportedSound(AudioClip clip,Vector3 position,bool local,float volume,float pitch=1)
    {
        if(!clip||Time.timeScale<=0||AudioListener.pause||live>=48)return;
        pitch=Mathf.Clamp(pitch,.25f,2)*Random.Range(.96f,1.04f);
        var effect=Acquire(position,clip.length/pitch+.1f);if(!effect)return;
        var source=effect.audioSource;source.spatialBlend=local?0:1;source.minDistance=2;source.maxDistance=28;source.rolloffMode=AudioRolloffMode.Linear;source.dopplerLevel=0;source.volume=Mathf.Clamp01(volume);source.pitch=pitch;source.clip=clip;source.priority=local?70:110;source.Play();
    }
    private static ScrapCombatFeedback Create(Material material,Vector3 center,Color color,float seconds,float thickness)
    {
        if(!material||live>=48)return null;
        var effect=Acquire(center,seconds);if(!effect)return null;effect.tint=color;effect.width=thickness;
        effect.line.enabled=true;effect.line.sharedMaterial=material;effect.line.useWorldSpace=true;effect.line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;effect.line.receiveShadows=false;effect.line.renderingLayerMask=3;effect.line.numCapVertices=2;
        effect.line.startWidth=effect.line.endWidth=thickness;effect.line.startColor=effect.line.endColor=color;return effect;
    }
    public static void Wave(Material material,Vector3 center,float radius,Color color,float seconds)
    {
        var effect=Create(material,center,color,seconds,.035f);if(!effect)return;
        effect.ring=true;effect.radius=radius;effect.line.positionCount=49;effect.Draw(0);
    }
    public static void Burst(Material material,Vector3 center,Color color,bool large=false)
    {
        // One renderer per spark, limited to six or ten short strokes, with no lights.
        for(int n=0;n<(large?10:6);n++)
        {
            var effect=Create(material,center,color,large?.5f:.23f,large?.035f:.018f);if(!effect)return;
            effect.direction=(Random.onUnitSphere+Vector3.up*.6f).normalized*(large?2.5f:1.2f);
            effect.line.positionCount=2;effect.Draw(0);
        }
    }
    private static Material ShotMaterial(Material fallback)
    {
        if (shotMaterial) return shotMaterial;
        var shader = Resources.Load<Shader>("ScrapAbilityFX/ShotGlow");
        if (!shader || !shader.isSupported) return fallback;
        shotMaterial = new Material(shader) { name = "SCRAP · Resplandor de disparo", hideFlags = HideFlags.HideAndDontSave };
        return shotMaterial;
    }

    public static void WeaponShot(Material fallback, ScrapAbility ability, Vector3 from, Vector3 to, Vector3 forward,
        System.Action impact = null)
    {
        bool cannon = ability == ScrapAbility.ScrapCannon;
        bool energy = ability == ScrapAbility.EnergyGun;
        bool laser = ability == ScrapAbility.LaserCarbine;
        Color color = cannon ? new Color(1f, .54f, .16f) : energy ? new Color(.26f, 1f, .59f) :
            laser ? new Color(1f, .24f, .14f) : new Color(.18f, .72f, 1f);
        string sound = cannon ? "cannon" : energy ? "energy" : laser ? "laser" : "arc";
        Sound(sound, from, true, cannon ? .48f : energy ? .42f : laser ? .31f : .36f);

        var material = ShotMaterial(fallback);
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance > .01f)
        {
            float speed = cannon ? 155f : energy ? 125f : laser ? 205f : 170f;
            float travel = Mathf.Clamp(distance / speed, .046f, .26f);
            float tail = cannon ? 3.5f : energy ? 8f : laser ? 12f : 9f;
            var beam = Segment(material, from, to, color, travel + .083f,
                cannon ? .115f : energy ? .14f : laser ? .066f : .091f);
            if (beam)
            {
                beam.tracerLength = Mathf.Min(distance, tail);
                beam.travelTime = travel;
                beam.onArrival = impact;
                beam.Draw(0f);
            }
            else impact?.Invoke();
        }
        else impact?.Invoke();

        Flash(material, from, distance > .01f ? delta / distance : forward, color, cannon || energy);
    }

    private static ScrapCombatFeedback Segment(Material material, Vector3 from, Vector3 to, Color color, float duration, float width, bool flare = false)
    {
        var effect = Create(material, from, color, duration, width);
        if (!effect) return null;
        effect.segment = true;
        effect.segmentEnd = to;
        effect.line.textureMode = LineTextureMode.Stretch;
        effect.line.numCapVertices = 0;
        if (flare)
        {
            if (shotProperties == null) shotProperties = new MaterialPropertyBlock();
            shotProperties.SetFloat(FlareShape, 1f);
            effect.line.SetPropertyBlock(shotProperties);
        }
        effect.line.positionCount = 2;
        effect.line.SetPosition(0, from);
        effect.line.SetPosition(1, to);
        return effect;
    }

    public static void Flash(Material fallback, Vector3 origin, Vector3 direction, Color color, bool heavy)
    {
        float length = heavy ? .37f : .22f;
        Segment(ShotMaterial(fallback), origin - direction * .025f, origin + direction * length, color,
            heavy ? .082f : .058f, heavy ? .22f : .135f, flare: true);
    }
    private void Update()
    {
        if(Time.deltaTime<=0){if(!audioPaused){audioSource.Pause();audioPaused=true;}return;}
        if(audioPaused){audioSource.UnPause();audioPaused=false;}
        float previousAge = age;
        age += Time.deltaTime;
        if (travelTime > 0f && previousAge < travelTime && age >= travelTime)
        {
            age = travelTime;
            var impact = onArrival;
            onArrival = null;
            impact?.Invoke();
        }
        if(age>=duration){Release();return;}
        if(line&&line.enabled)Draw(age/duration);
    }
    private void Draw(float u)
    {
        float fade = travelTime > 0f ? Mathf.InverseLerp(travelTime, duration, age) : u;
        var color=tint;color.a*=1-fade;line.startColor=line.endColor=color;
        line.startWidth=line.endWidth=width*(1-fade*.75f);
        if(ring)
        {
            float r=radius*Mathf.Lerp(.08f,1,1-Mathf.Pow(1-u,2));
            for(int i=0;i<49;i++){float a=i*Mathf.PI/24;line.SetPosition(i,origin+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*r);}
        }
        else if (segment)
        {
            if (travelTime <= 0f) return;
            Vector3 head = Vector3.Lerp(Vector3.MoveTowards(origin, segmentEnd, .24f), segmentEnd,
                Mathf.Clamp01(age / travelTime));
            line.SetPosition(0, Vector3.MoveTowards(head, origin, tracerLength));
            line.SetPosition(1, head);
        }
        else
        {
            Vector3 p=origin+direction*age+Vector3.down*age*age;
            line.SetPosition(0,p);line.SetPosition(1,p-direction*.055f);
        }
    }
    private void OnDestroy(){if(counted)live=Mathf.Max(0,live-1);}
}
