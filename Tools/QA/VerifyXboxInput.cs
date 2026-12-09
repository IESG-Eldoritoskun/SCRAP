// Execute with Unity Pipeline eval in Play mode, from the main menu only.
if (!Application.isPlaying || UnityEngine.Object.FindAnyObjectByType<ScrapFirstPersonPlayer>())
    throw new InvalidOperationException("Run from the main menu with no active campaign.");
ScrapSaveSystem.TestDirectory = System.IO.Path.GetFullPath("Library/SCRAP_QA/Xbox/Save");
ScrapSaveSystem.ResumeRequested = false;
Application.runInBackground = true;
var host = new GameObject("SCRAP · Xbox QA").AddComponent<ScrapPersistentId>();
UnityEngine.Object.DontDestroyOnLoad(host.gameObject);
System.Collections.IEnumerator Verify()
{
    var checks = new System.Collections.Generic.List<string>();
    var real = UnityEngine.InputSystem.Gamepad.current;
    var pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
    void Check(bool ok, string name) { if (!ok) throw new Exception(name); checks.Add(name); }
    void State(UnityEngine.InputSystem.LowLevel.GamepadState state) => UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, state);
    try
    {
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Assets/Scenes/Zone01_Taller.unity");
        yield return null;
        ScrapSaveSystem.Active.BeginSession();
        var story = ScrapWorkshopStory.Active;
        var state = story.ExportState(); state.introSeen = true; story.RestoreState(state);
        story.GetComponent<ScrapStoryView>().Close();
        foreach (var help in UnityEngine.Object.FindObjectsByType<ScrapItemHelpView>(FindObjectsSortMode.None)) help.Dismiss();
        Time.timeScale = 1;
        var player = UnityEngine.Object.FindAnyObjectByType<ScrapFirstPersonPlayer>();
        player.enabled = true;
        var modules = player.GetComponent<ScrapRobotModules>();
        Check(ScrapSaveSystem.SavePath.Contains("SCRAP_QA"), "isolated save");
        Check(Application.isFocused, "game focused");
        var before = player.transform.position;
        State(new UnityEngine.InputSystem.LowLevel.GamepadState { leftStick = new Vector2(0, .65f), rightStick = new Vector2(.4f, 0) });
        float yaw = player.transform.eulerAngles.y;
        yield return new WaitForSecondsRealtime(.5f);
        Check(Vector3.Distance(before, player.transform.position) > .1f, "analog movement moves player");
        Check(Mathf.Abs(Mathf.DeltaAngle(yaw, player.transform.eulerAngles.y)) > 2, "right stick turns camera");
        State(new UnityEngine.InputSystem.LowLevel.GamepadState());
        yield return new WaitForSecondsRealtime(.2f);
        Check(ScrapInput.Move.sqrMagnitude < .001f, "neutral stick stops input");
        State(new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadDown));
        bool wasThird = player.IsThirdPerson;
        yield return new WaitForSecondsRealtime(.15f);
        Check(player.IsThirdPerson != wasThird, "dpad switches perspective");
        State(new UnityEngine.InputSystem.LowLevel.GamepadState()); yield return null; yield return null;
        State(new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.Select));
        yield return new WaitForSecondsRealtime(.2f);
        Check(modules.PanelOpen || modules.InventoryOpen, "View opens inventory");
        var events = UnityEngine.EventSystems.EventSystem.current;
        Check(events && events.currentSelectedGameObject, "menu has gamepad selection");
        State(new UnityEngine.InputSystem.LowLevel.GamepadState()); yield return null; yield return null;
        State(new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.East));
        yield return new WaitForSecondsRealtime(.2f);
        Check(!modules.PanelOpen && !modules.InventoryOpen, "B closes inventory");
        State(new UnityEngine.InputSystem.LowLevel.GamepadState()); yield return null; yield return null;
        State(new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.Start));
        yield return new WaitForSecondsRealtime(.2f);
        Check(ScrapPauseView.Active.IsOpen && Time.timeScale == 0, "Menu pauses gameplay");
        State(new UnityEngine.InputSystem.LowLevel.GamepadState { leftTrigger = 1, rightTrigger = 1 });
        yield return null; yield return null;
        Check(ScrapInput.Aim && ScrapInput.Fire, "triggers aim and fire");
        System.IO.File.WriteAllText("Library/SCRAP_QA/Xbox/result.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { passed = checks.Count, checks }));
    }
    finally
    {
        UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);
        if (real != null && real.added) real.MakeCurrent();
    }
}
host.StartCoroutine(Verify());
return "Started Xbox runtime QA with isolated save";
