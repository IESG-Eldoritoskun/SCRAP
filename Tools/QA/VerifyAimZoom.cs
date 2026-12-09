if(!Application.isPlaying||!ScrapSaveSystem.Active||!ScrapSaveSystem.SavePath.Contains("SCRAP_QA"))throw new Exception("Use isolated Xbox QA session");
var realPad=UnityEngine.InputSystem.Gamepad.current;var realMouse=UnityEngine.InputSystem.Mouse.current;
var pad=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
var mouse=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>();
System.Collections.IEnumerator Verify()
{
    var checks=new System.Collections.Generic.List<string>();
    void Check(bool ok,string name){if(!ok)throw new Exception(name);checks.Add(name);Debug.Log("Aim zoom PASS: "+name);}
    try
    {
        if(ScrapPauseView.Active.IsOpen)ScrapPauseView.Active.Resume();
        var player=UnityEngine.Object.FindAnyObjectByType<ScrapFirstPersonPlayer>();
        var robot=player.GetComponent<ScrapRobotProgression>();var combat=player.GetComponent<ScrapCombatAbilities>();var camera=player.GetComponentInChildren<Camera>();
        float normal=camera.fieldOfView;
        foreach(var help in UnityEngine.Object.FindObjectsByType<ScrapItemHelpView>(FindObjectsSortMode.None))help.Dismiss();
        foreach(var ability in new[]{ScrapAbility.ScrapCannon,ScrapAbility.ArcRifle,ScrapAbility.EnergyGun,ScrapAbility.LaserCarbine})
        {
            foreach(var a in robot.Equipped.ToArray())robot.ToggleAbility(a);
            if(!robot.Owns(ability))robot.Add(robot.Catalog.First(i=>i&&i.kind==ScrapItemKind.Ability&&i.ability==ability),1);
            yield return null;yield return null;
            foreach(var help in UnityEngine.Object.FindObjectsByType<ScrapItemHelpView>(FindObjectsSortMode.None))help.Dismiss();
            robot.ToggleAbility(ability);yield return new WaitForSecondsRealtime(.2f);
            Check(combat.WeaponPresented,"weapon shown "+ability);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState{leftTrigger=1});
            yield return new WaitForSecondsRealtime(.08f);
            Check(camera.fieldOfView<normal&&camera.fieldOfView>normal*.88f,"smooth zoom transition "+ability);
            yield return new WaitForSecondsRealtime(.22f);
            Check(Mathf.Abs(camera.fieldOfView-normal*.88f)<.1f,"small LT zoom "+ability);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState());
            yield return new WaitForSecondsRealtime(.25f);
            Check(Mathf.Abs(camera.fieldOfView-normal)<.1f,"release restores FOV "+ability);
        }
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadDown));
        yield return null;yield return null;
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState{leftTrigger=1});
        yield return new WaitForSecondsRealtime(.3f);
        Check(Mathf.Abs(camera.fieldOfView-normal*.88f)<.1f,"zoom after changing camera perspective");
        ScrapPauseView.Active.Open();yield return null;yield return null;
        Check(Mathf.Abs(camera.fieldOfView-normal)<.1f,"pause restores normal FOV");
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState());
        ScrapPauseView.Active.Resume();yield return null;yield return null;
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new UnityEngine.InputSystem.LowLevel.MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right));
        yield return new WaitForSecondsRealtime(.3f);
        Check(Mathf.Abs(camera.fieldOfView-normal*.88f)<.1f,"right mouse button zoom");
        foreach(var a in robot.Equipped.ToArray())robot.ToggleAbility(a);yield return null;yield return null;
        Check(Mathf.Abs(camera.fieldOfView-normal)<.1f,"removing weapon restores FOV");
        System.IO.File.WriteAllText("Library/SCRAP_QA/Xbox/aim-zoom.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=checks.Count,normal,zoomed=normal*.88f,checks}));
    }
    finally
    {
        UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);
        if(realPad!=null&&realPad.added)realPad.MakeCurrent();if(realMouse!=null&&realMouse.added)realMouse.MakeCurrent();
    }
}
ScrapPauseView.Active.StartCoroutine(Verify());return "Started aim zoom checks";
