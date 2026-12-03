using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>One menu score and a small shared bank for interface sounds, including paused menus.</summary>
public sealed class ScrapInterfaceAudio : MonoBehaviour
{
    public enum Cue { Focus, Confirm, Back, Open, Success, Denied }
    private static ScrapInterfaceAudio instance;
    private readonly AudioSource[] voices=new AudioSource[3];
    private readonly AudioClip[] clips=new AudioClip[6];
    private AudioSource music;
    private ScrapMainMenu menu;
    private float scanAt,nextCue;
    private bool musicPaused;
    private int cursor;
    private Cue previousCue;
    private AudioSource previousVoice;
    public static float MusicGain {get;set;}=1f;
    public static float InterfaceGain {get;set;}=1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState(){instance=null;MusicGain=InterfaceGain=1f;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if(!instance)new GameObject("SCRAP · Audio de interfaz").AddComponent<ScrapInterfaceAudio>();
    }
    private void Awake()
    {
        if(instance&&instance!=this){Destroy(gameObject);return;}
        instance=this;DontDestroyOnLoad(gameObject);
        string[] names={"Focus","Confirm","Back","Open","Success","Denied"};
        for(int i=0;i<clips.Length;i++)clips[i]=Resources.Load<AudioClip>("ScrapAudio/UI/"+names[i]);
        for(int i=0;i<voices.Length;i++)
        {
            var child=new GameObject("Interfaz · "+i);child.transform.SetParent(transform,false);
            var source=child.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.ignoreListenerPause=true;source.priority=32;voices[i]=source;
        }
        music=new GameObject("Música · Menú").AddComponent<AudioSource>();music.transform.SetParent(transform,false);
        music.playOnAwake=false;music.loop=true;music.spatialBlend=0;music.priority=180;
        music.clip=Resources.Load<AudioClip>("ScrapAudio/Score/Menu");
        music.volume=0;SceneManager.sceneLoaded+=SceneLoaded;WireControls();
    }
    private void SceneLoaded(Scene scene,LoadSceneMode mode){scanAt=0;menu=null;}
    private void WireControls()
    {
        foreach(var control in FindObjectsByType<Selectable>(FindObjectsInactive.Include))
            if(!control.GetComponent<ScrapUiSound>())control.gameObject.AddComponent<ScrapUiSound>();
    }
    private void Update()
    {
        if(Time.unscaledTime>=scanAt){scanAt=Time.unscaledTime+.35f;WireControls();if(!menu)menu=FindAnyObjectByType<ScrapMainMenu>();}
        if(!Application.isFocused){if(!musicPaused){music.Pause();musicPaused=true;}return;}
        if(musicPaused){music.UnPause();musicPaused=false;}
        float target=menu&&menu.isActiveAndEnabled&&!menu.IsLoading&&!menu.IsPresentingStudio?.075f*Mathf.Clamp01(MusicGain):0;
        if(target>0&&!music.isPlaying&&music.clip)music.Play();
        music.volume=Mathf.MoveTowards(music.volume,target,Time.unscaledDeltaTime*.06f);
        if(target==0&&music.volume<=0&&music.isPlaying)music.Stop();
    }
    public static void Play(Cue cue)
    {
        if(!instance||!Application.isFocused)return;
        if(Time.unscaledTime<instance.nextCue)
        {
            if(cue==Cue.Focus||instance.previousCue!=Cue.Focus)return;
            if(instance.previousVoice)instance.previousVoice.Stop();
        }
        var clip=instance.clips[(int)cue];if(!clip)return;
        instance.nextCue=Time.unscaledTime+(cue==Cue.Focus?.075f:.04f);
        var source=instance.voices[instance.cursor++%instance.voices.Length];source.Stop();source.clip=clip;
        instance.previousCue=cue;instance.previousVoice=source;
        source.volume=(cue==Cue.Focus?.16f:.26f)*Mathf.Clamp01(InterfaceGain);source.pitch=cue==Cue.Back?.9f:1;source.Play();
    }
    private void OnDestroy(){SceneManager.sceneLoaded-=SceneLoaded;if(instance==this)instance=null;}
}
