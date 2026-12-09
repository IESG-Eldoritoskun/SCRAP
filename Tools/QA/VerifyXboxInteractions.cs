if(!Application.isPlaying || !ScrapSaveSystem.Active || !ScrapSaveSystem.SavePath.Contains("SCRAP_QA"))throw new Exception("Use an isolated Xbox QA session");
var real=UnityEngine.InputSystem.Gamepad.current;
var pad=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
System.Collections.IEnumerator Verify()
{
    var checks=new System.Collections.Generic.List<string>();
    void Check(bool ok,string name){if(!ok)throw new Exception(name);checks.Add(name);Debug.Log("Xbox interaction PASS: "+name);}
    void State(UnityEngine.InputSystem.LowLevel.GamepadState state)=>UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,state);
    System.Collections.IEnumerator Press(UnityEngine.InputSystem.LowLevel.GamepadButton button)
    {
        State(new UnityEngine.InputSystem.LowLevel.GamepadState());yield return null;yield return null;
        State(new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(button));yield return new WaitForSecondsRealtime(.18f);
        State(new UnityEngine.InputSystem.LowLevel.GamepadState());yield return null;yield return null;
    }
    try
    {
        if(ScrapPauseView.Active.IsOpen)ScrapPauseView.Active.Resume();
        var player=UnityEngine.Object.FindAnyObjectByType<ScrapFirstPersonPlayer>();
        var modules=player.GetComponent<ScrapRobotModules>();var robot=player.GetComponent<ScrapRobotProgression>();
        yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadRight);
        Check(modules.MapOpen,"dpad opens map");
        var map=player.GetComponent<ScrapWorldMapView>();
        var content=map.GetComponentsInChildren<RectTransform>().First(t=>t.name=="Plano");
        State(new UnityEngine.InputSystem.LowLevel.GamepadState{rightTrigger=1,rightStick=new Vector2(.8f,.5f)});
        yield return new WaitForSecondsRealtime(.6f);
        Check(content.localScale.x>1.1f && content.anchoredPosition.sqrMagnitude>1,"map trigger zoom and right stick pan");
        State(new UnityEngine.InputSystem.LowLevel.GamepadState());yield return null;yield return null;
        yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.RightStick);
        Check(Mathf.Approximately(content.localScale.x,1)&&content.anchoredPosition.sqrMagnitude<.1f,"RS recenters map");
        yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.West);
        Check(!modules.MapOpen && modules.PanelOpen && !modules.InventoryOpen,"X switches map to equipment");
        yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.East);
        Check(!modules.PanelOpen,"B closes equipment");
        var item=robot.Catalog.First(i=>i&&i.kind==ScrapItemKind.Strength);
        int before=robot.Count(item);
        var pickup=new GameObject("Xbox QA pickup").AddComponent<ScrapUpgradePickup>();pickup.item=item;pickup.transform.position=player.transform.position;
        yield return null;yield return null;
        Check(ScrapUpgradePickup.Nearby(player.transform.position)==pickup,"test object is interactable");
        yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.North);
        Check(robot.Count(item)==before+1,"Y collects world object");
        foreach(var help in UnityEngine.Object.FindObjectsByType<ScrapItemHelpView>(FindObjectsSortMode.None))help.Dismiss();
        yield return null;yield return null;
        var ability=robot.Catalog.First(i=>i&&i.kind==ScrapItemKind.Ability&&i.ability==ScrapAbility.ElectricPulse);
        robot.Add(ability,1);yield return null;yield return null;
        foreach(var help in UnityEngine.Object.FindObjectsByType<ScrapItemHelpView>(FindObjectsSortMode.None))help.Dismiss();
        foreach(var equipped in robot.Equipped.ToArray())robot.ToggleAbility(equipped);
        modules.SetInventoryOpen(true);yield return null;
        var view=player.GetComponent<ScrapUpgradeView>();
        view.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.name=="Armas y equipo").onClick.Invoke();
        yield return null;yield return null;
        var cell=view.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.name.StartsWith("Casilla")&&b.GetComponentsInChildren<TMPro.TMP_Text>().Any(t=>t.text==ability.displayName));
        cell.Select();yield return null;yield return null;
        Check(cell.targetGraphic.GetComponent<UnityEngine.UI.Outline>().enabled,"focused inventory item is visible");
        yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.South);
        yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.North);
        Check(robot.IsEquipped(ScrapAbility.ElectricPulse),"A selects and Y equips item");
        yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.East);
        var combat=player.GetComponent<ScrapCombatAbilities>();
        Check(combat.SlotText(0).StartsWith("LB /"),"equipped ability shows Xbox binding");
        Check(ScrapInput.Hint("E · Recuperar")=="Y · Recuperar","world prompt uses Y");
        Check(ScrapInput.Hint("Pulsa Espacio; Q / C; Clic izquierdo; Mantén R")=="Pulsa A; LB / RB; RT; Mantén X","item help shows Xbox actions");
        var text=new GameObject("Xbox QA hint",typeof(RectTransform)).AddComponent<TMPro.TextMeshProUGUI>();
        text.text="E · Recoger";text.gameObject.AddComponent<ScrapInputHintText>();yield return null;yield return null;
        Check(text.text=="Y · Recoger","hint adapter displays Xbox");
        State(new UnityEngine.InputSystem.LowLevel.GamepadState());yield return null;yield return null;
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.F6));
        yield return null;yield return null;yield return null;
        Check(text.text=="E · Recoger","hint adapter restores keyboard");
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState());
        UnityEngine.Object.Destroy(text.gameObject);
        System.IO.File.WriteAllText("Library/SCRAP_QA/Xbox/interactions.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=checks.Count,checks}));
    }
    finally{UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);if(real!=null&&real.added)real.MakeCurrent();}
}
ScrapPauseView.Active.StartCoroutine(Verify());return "Started Xbox interaction QA";
