if(!Application.isPlaying || UnityEngine.Object.FindAnyObjectByType<ScrapFirstPersonPlayer>())throw new Exception("Run from the main menu without an active campaign");
ScrapSaveSystem.TestDirectory=System.IO.Path.GetFullPath("Library/SCRAP_QA/Sun/Save");ScrapSaveSystem.ResumeRequested=false;
var host=new GameObject("SCRAP · Solar orbit QA").AddComponent<ScrapPersistentId>();UnityEngine.Object.DontDestroyOnLoad(host.gameObject);
System.Collections.IEnumerator Verify()
{
    yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Assets/Scenes/Exterior_Fabrica.unity");
    yield return null;
    var cycle=UnityEngine.Object.FindAnyObjectByType<ExteriorDayNightCycle>();
    if(!cycle)throw new Exception("Exterior cycle missing");
    cycle.enabled=false;
    var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
    var tick=typeof(ExteriorDayNightCycle).GetMethod("Tick",flags);
    void Set(ExteriorDayNightCycle.DayPhase phase,float elapsed)
    {
        typeof(ExteriorDayNightCycle).GetField("phase",flags).SetValue(cycle,phase);
        typeof(ExteriorDayNightCycle).GetField("phaseElapsed",flags).SetValue(cycle,elapsed);
        typeof(ExteriorDayNightCycle).GetField("phasePosition",flags).SetValue(cycle,-1f);
        tick.Invoke(cycle,new object[]{0f});
    }
    var checks=new System.Collections.Generic.List<string>();
    void Check(bool ok,string name){if(!ok)throw new Exception(name);checks.Add(name);}
    float day=(float)typeof(ExteriorDayNightCycle).GetField("minutesPerPhase",flags).GetValue(cycle)*60;
    float twilight=(float)typeof(ExteriorDayNightCycle).GetField("twilightMinutes",flags).GetValue(cycle)*60;
    var light=(Light)typeof(ExteriorDayNightCycle).GetField("keyLight",flags).GetValue(cycle);
    var samples=new System.Collections.Generic.List<object>();
    foreach(var phase in new[]{ExteriorDayNightCycle.DayPhase.Day,ExteriorDayNightCycle.DayPhase.Sunset,ExteriorDayNightCycle.DayPhase.Night,ExteriorDayNightCycle.DayPhase.Dawn})
    {
        float duration=phase==ExteriorDayNightCycle.DayPhase.Day||phase==ExteriorDayNightCycle.DayPhase.Night?day:twilight;
        Set(phase,0);var start=cycle.SunDirection;
        tick.Invoke(cycle,new object[]{duration*.5f});var middle=cycle.SunDirection;
        Check(Vector3.Angle(start,middle)>10,"sun travels throughout "+phase);
        Check(Mathf.Abs(middle.magnitude-1)<.001f,"normalized orbit "+phase);
        if(phase==ExteriorDayNightCycle.DayPhase.Day)Check(middle.y>.5f,"sun high during day");
        if(phase==ExteriorDayNightCycle.DayPhase.Night)Check(middle.y<-.5f && cycle.MoonDirection.y>.5f,"sun below horizon and moon above at night");
        Check(Vector3.Angle(-light.transform.forward,middle.y>=0?middle:-middle)<.1f,"shadows follow visible body "+phase);
        Check(Vector3.Angle(RenderSettings.skybox.GetVector("_SunDirection"),middle)<.1f,"sky follows sun "+phase);
        Check(Vector3.Angle(RenderSettings.skybox.GetVector("_MoonDirection"),cycle.MoonDirection)<.1f,"sky follows moon "+phase);
        samples.Add(new{phase=phase.ToString(),sun=middle.ToString("F3"),intensity=light.intensity});
        Set(phase,duration-.01f);var edge=cycle.SunDirection;
        tick.Invoke(cycle,new object[]{.02f});
        Check(Vector3.Angle(edge,cycle.SunDirection)<.1f,"continuous boundary after "+phase);
    }
    Set(ExteriorDayNightCycle.DayPhase.Day,0);var first=cycle.SunDirection;
    tick.Invoke(cycle,new object[]{2*day+2*twilight});
    Check(cycle.Phase==ExteriorDayNightCycle.DayPhase.Day&&Vector3.Angle(first,cycle.SunDirection)<.01f,"full cycle closes without jumping");
    System.IO.Directory.CreateDirectory("Library/SCRAP_QA/Sun");
    System.IO.File.WriteAllText("Library/SCRAP_QA/Sun/result.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=checks.Count,seconds=2*day+2*twilight,checks,samples}));
    cycle.enabled=true;
}
host.StartCoroutine(Verify());return "Started solar orbit checks";
