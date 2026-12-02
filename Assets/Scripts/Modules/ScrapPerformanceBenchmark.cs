#if UNITY_EDITOR || DEVELOPMENT_BUILD || SCRAP_PERFORMANCE_QA
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Opt-in development benchmark. Never runs in a normal game or writes the user's save.</summary>
public sealed class ScrapPerformanceBenchmark : MonoBehaviour
{
    [Serializable] public sealed class Metric { public string name;public double mean; }
    [Serializable] public sealed class ViewResult
    {
        public string name;public int frames,width,height;public double fps,medianMs,p95Ms,cpuMs,gpuMs;public Metric[] metrics;
    }
    [Serializable] public sealed class Report
    {
        public string unity,device,cpu,gpu,mode,savePath,error;public int seed=68317;public List<ViewResult> views=new List<ViewResult>();
    }
    private static string requestedDirectory;
    private string directory;
    private bool quit;
    private int originalVsync,originalTarget;
    private bool originalBackground;
    private readonly List<ProfilerRecorder> recorders=new List<ProfilerRecorder>();
    private readonly List<string> names=new List<string>();
    private readonly FrameTiming[] timing=new FrameTiming[1];
    private Report report;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConfigureCommandLine()
    {
        requestedDirectory=null;var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-scrapBenchmark");
        if(i<0||i+1>=args.Length)return;
        requestedDirectory=Path.GetFullPath(args[i+1]);Directory.CreateDirectory(requestedDirectory);
        ScrapSaveSystem.TestDirectory=Path.Combine(requestedDirectory,"Save");ScrapSaveSystem.ResumeRequested=false;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void LaunchCommandLine(){if(!string.IsNullOrEmpty(requestedDirectory))Run(requestedDirectory,true);}
    public static void Run(string output,bool quitWhenFinished=false)
    {
        if(FindAnyObjectByType<ScrapPerformanceBenchmark>())throw new InvalidOperationException("Benchmark already running");
        var go=new GameObject("SCRAP · Performance QA");DontDestroyOnLoad(go);var probe=go.AddComponent<ScrapPerformanceBenchmark>();
        probe.directory=Path.GetFullPath(output);probe.quit=quitWhenFinished;Directory.CreateDirectory(probe.directory);probe.StartCoroutine(probe.Measure());
    }
    private void Status(string value)=>File.WriteAllText(Path.Combine(directory,"status.txt"),value);
    private IEnumerator Measure()
    {
        originalVsync=QualitySettings.vSyncCount;originalTarget=Application.targetFrameRate;originalBackground=Application.runInBackground;
        Application.runInBackground=true;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        report=new Report{unity=Application.unityVersion,device=SystemInfo.deviceModel,cpu=SystemInfo.processorType,gpu=SystemInfo.graphicsDeviceName,mode=Application.isEditor?"Editor":Debug.isDebugBuild?"Windows Development":"Windows QA Release"};
        Application.logMessageReceived+=ErrorReceived;
        Status("Loading scenes");
        if(!FindAnyObjectByType<ScrapFirstPersonPlayer>())yield return SceneManager.LoadSceneAsync("Assets/Scenes/Zone01_Taller.unity",LoadSceneMode.Single);
        foreach(string path in new[]{"Zone02_Ensamblaje","Zone03_Reciclaje","Zone04_NucleoEnergetico","Exterior_Fabrica"})
            if(!SceneManager.GetSceneByName(path).isLoaded)yield return SceneManager.LoadSceneAsync("Assets/Scenes/"+path+".unity",LoadSceneMode.Additive);
        yield return null;
        ScrapSaveSystem.TestDirectory=Path.Combine(directory,"Save");ScrapSaveSystem.ResumeRequested=false;
        if(ScrapSaveSystem.Active.IsReady&&!ScrapSaveSystem.SavePath.StartsWith(directory,StringComparison.OrdinalIgnoreCase))
        {report.error="Refusing to benchmark a real save";Finish();yield break;}
        ScrapSaveSystem.Active.BeginSession();report.savePath=ScrapSaveSystem.SavePath;
        var player=FindAnyObjectByType<ScrapFirstPersonPlayer>();player.enabled=true;
        var story=ScrapWorkshopStory.Active;var state=story.ExportState();state.introSeen=true;story.RestoreState(state);story.GetComponent<ScrapStoryView>().Close();Time.timeScale=1;
        ScrapHybridWorld.Active.Initialize(report.seed,null);
        var camera=player.GetComponentInChildren<Camera>();foreach(var c in FindObjectsByType<Camera>())if(!c.targetTexture)c.enabled=c==camera;
        foreach(var listener in FindObjectsByType<AudioListener>())listener.enabled=listener.gameObject==camera.gameObject;
        var cycle=FindAnyObjectByType<ExteriorDayNightCycle>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        typeof(ExteriorDayNightCycle).GetField("phase",flags).SetValue(cycle,ExteriorDayNightCycle.DayPhase.Day);
        typeof(ExteriorDayNightCycle).GetField("phasePosition",flags).SetValue(cycle,0f);typeof(ExteriorDayNightCycle).GetMethod("ApplyLighting",flags).Invoke(cycle,null);cycle.enabled=false;
        var terrain=ScrapHybridWorld.Active.GetComponent<ScrapWorldBoundary>().terrain;
        var spawn=player.transform.position;
        var positions=new[]{spawn,new Vector3(-50.81f,0,-265.38f),new Vector3(-195,0,-35),new Vector3(620,0,130)};
        var labels=new[]{"Taller","Carretera","Bosque denso","Bosque y robots este"};var headings=new[]{0f,220f,-90f,90f};
        var wanted=new HashSet<string>{"Main Thread","PlayerLoop","BehaviourUpdate","LateBehaviourUpdate","Physics.Simulate","RenderLoop.Draw","Gfx.WaitForPresentOnGfxThread","Gfx.WaitForRenderThread","WaitForTargetFPS","Draw Calls Count","Triangles Count","SetPass Calls Count","GC Allocated In Frame"};
        var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
        foreach(var handle in handles){var description=ProfilerRecorderHandle.GetDescription(handle);if(!wanted.Remove(description.Name))continue;var recorder=new ProfilerRecorder(handle,1,ProfilerRecorderOptions.StartImmediately|ProfilerRecorderOptions.SumAllSamplesInFrame|ProfilerRecorderOptions.WrapAroundWhenCapacityReached);if(recorder.Valid){names.Add(description.Name);recorders.Add(recorder);}else recorder.Dispose();}
        for(int view=0;view<positions.Length;view++)
        {
            Status("Warming "+labels[view]);var point=positions[view];if(view>0)point.y=terrain.SampleHeight(point)+terrain.transform.position.y+.15f;
            player.ResetAfterReboot(point,Quaternion.Euler(0,headings[view],0));
            yield return new WaitForSecondsRealtime(3);
            Status("Measuring "+labels[view]);var frames=new List<double>(1024);var sums=new double[recorders.Count];double cpu=0,gpu=0;int timings=0;double until=Time.realtimeSinceStartupAsDouble+6;
            while(Time.realtimeSinceStartupAsDouble<until)
            {
                yield return null;frames.Add(Time.unscaledDeltaTime*1000);
                for(int j=0;j<recorders.Count;j++)sums[j]+=recorders[j].LastValue;
                FrameTimingManager.CaptureFrameTimings();if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].cpuFrameTime>0){cpu+=timing[0].cpuFrameTime;gpu+=timing[0].gpuFrameTime;timings++;}
            }
            var sorted=frames.OrderBy(v=>v).ToArray();report.views.Add(new ViewResult{name=labels[view],frames=frames.Count,width=camera.pixelWidth,height=camera.pixelHeight,fps=1000/frames.Average(),medianMs=sorted[sorted.Length/2],p95Ms=sorted[Mathf.Min(sorted.Length-1,Mathf.FloorToInt(sorted.Length*.95f))],cpuMs=timings>0?cpu/timings:0,gpuMs=timings>0?gpu/timings:0,metrics=names.Select((n,j)=>new Metric{name=n,mean=sums[j]/frames.Count}).ToArray()});
            File.WriteAllText(Path.Combine(directory,"report.json"),JsonUtility.ToJson(report,true));
        }
        Finish();
    }
    private void ErrorReceived(string message,string stack,LogType type)
    {if(type==LogType.Error||type==LogType.Exception)report.error=(report.error??"")+message+"\n";}
    private void Finish()
    {
        File.WriteAllText(Path.Combine(directory,"report.json"),JsonUtility.ToJson(report,true));Status("COMPLETE");
        Application.logMessageReceived-=ErrorReceived;foreach(var r in recorders)r.Dispose();recorders.Clear();
        QualitySettings.vSyncCount=originalVsync;Application.targetFrameRate=originalTarget;Application.runInBackground=originalBackground;
        if(quit)Application.Quit(0);else Destroy(gameObject);
    }
}
#endif
