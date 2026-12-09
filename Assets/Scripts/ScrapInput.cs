using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>Shared keyboard and Xbox bindings, with processed stick dead zones.</summary>
public static class ScrapInput
{
    public static bool Available => Keyboard.current != null || Gamepad.current != null;
    public static bool UsingGamepad { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        UsingGamepad = Gamepad.current != null;
        var helper = new GameObject("SCRAP · Mando Xbox", typeof(ScrapGamepadUI));
        Object.DontDestroyOnLoad(helper);
    }
    public static void TrackDevice()
    {
        var g = Gamepad.current;
        if (g == null) { UsingGamepad = false; return; }
        if (g.leftStick.ReadValue().sqrMagnitude > .001f || g.rightStick.ReadValue().sqrMagnitude > .001f ||
            g.buttonSouth.isPressed || g.buttonNorth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed ||
            g.dpad.ReadValue().sqrMagnitude > .1f || g.startButton.isPressed || g.selectButton.isPressed ||
            g.leftShoulder.isPressed || g.rightShoulder.isPressed || g.leftTrigger.isPressed || g.rightTrigger.isPressed) UsingGamepad = true;
        else if ((Keyboard.current?.anyKey.wasPressedThisFrame ?? false) ||
            (Mouse.current?.delta.ReadValue().sqrMagnitude ?? 0) > 1 ||
            (Mouse.current?.leftButton.wasPressedThisFrame ?? false) || (Mouse.current?.rightButton.wasPressedThisFrame ?? false) ||
            (Mouse.current?.scroll.ReadValue().sqrMagnitude ?? 0)>0) UsingGamepad = false;
    }
    public static Vector2 Move
    {
        get
        {
            var k = Keyboard.current;
            Vector2 keys = k == null ? Vector2.zero : new Vector2(
                (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0),
                (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0));
            var stick = Gamepad.current?.leftStick.ReadValue() ?? Vector2.zero;
            if (stick.sqrMagnitude > .001f) UsingGamepad = true;
            if (keys.sqrMagnitude > 0) UsingGamepad = false;
            return Vector2.ClampMagnitude(keys + stick, 1);
        }
    }
    public static Vector2 Look => Gamepad.current?.rightStick.ReadValue() ?? Vector2.zero;
    public static bool Fire => (Mouse.current?.leftButton.isPressed ?? false) || (Gamepad.current?.rightTrigger.isPressed ?? false);
    public static bool Aim => (Mouse.current?.rightButton.isPressed ?? false) || (Gamepad.current?.leftTrigger.isPressed ?? false);
    public static bool Pressed(Key key) => Read(key, true);
    public static bool Held(Key key) => Read(key, false);
    public static string Hint(string text)
    {
        if (!UsingGamepad || string.IsNullOrEmpty(text)) return text;
        text=text.Replace("Clic izquierdo","RT").Replace("clic izquierdo","RT").Replace("Clic derecho","LT").Replace("clic derecho","LT")
            .Replace("teclado numérico 1","LT + X").Replace("teclado numérico 2","LT + Y")
            .Replace("Pulsa Espacio", "Pulsa A").Replace("pulsa Espacio", "pulsa A").Replace("Usa Espacio", "Usa A")
            .Replace("Pulsa Tab", "Abre View y pulsa X").Replace("pulsa Tab", "abre View y pulsa X")
            .Replace("TAB · Equipa", "View → X · Equipa").Replace("1 ·", "LT + X ·").Replace("2 ·", "LT + Y ·");
        return System.Text.RegularExpressions.Regex.Replace(text,
            @"(?<![\p{L}\p{N}_#])(?:WASD|ESPACIO|SHIFT|Shift|CTRL|Ctrl|ALT|Alt|TAB|Tab|tab|ESC|Esc|F5|E|Q|C|F|V|I|M|L|J|H|R)(?![\p{L}\p{N}_])", match => match.Value switch
            {
                "E"=>"Y", "Q"=>"LB", "C"=>"RB", "F"=>"Cruceta arriba", "V"=>"Cruceta abajo",
                "I"=>"View", "M"=>"Cruceta derecha", "L"=>"Cruceta izquierda", "J"=>"LT + cruceta izquierda", "H"=>"LT + View",
                "WASD"=>"Stick izquierdo", "Espacio" or "ESPACIO"=>"A", "R"=>"X",
                "Shift" or "SHIFT"=>"LS", "Ctrl" or "CTRL"=>"B", "Alt" or "ALT"=>"RS",
                "Tab" or "TAB" or "tab"=>"X", "Esc" or "ESC"=>"B", "F5"=>"Pausa > Guardar partida", _=>match.Value
            });
    }
    private static bool Read(Key key, bool pressed)
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && (pressed ? keyboard[key].wasPressedThisFrame : keyboard[key].isPressed))
        { UsingGamepad = false; return true; }
        var g = Gamepad.current;
        if (g == null) return false;
        bool modifier = g.leftTrigger.isPressed;
        ButtonControl button = null;
        switch (key)
        {
            case Key.Space: button = g.buttonSouth; break;
            case Key.E: if (!modifier) button = g.buttonNorth; break;
            case Key.LeftCtrl: button = g.buttonEast; break;
            case Key.LeftShift: button = g.leftStickButton; break;
            case Key.LeftAlt: button = g.rightStickButton; break;
            case Key.Q: button = g.leftShoulder; break;
            case Key.C: button = g.rightShoulder; break;
            case Key.F: button = g.dpad.up; break;
            case Key.V: button = g.dpad.down; break;
            case Key.M: button = g.dpad.right; break;
            case Key.L: if (!modifier) button = g.dpad.left; break;
            case Key.J: if (modifier) button = g.dpad.left; break;
            case Key.I: if (!modifier) button = g.selectButton; break;
            case Key.Tab: if (Cursor.lockState != CursorLockMode.Locked) button = g.buttonWest; break;
            case Key.H: if (modifier) button = g.selectButton; break;
            case Key.R: if (!modifier) button = g.buttonWest; break;
            case Key.Digit1: if (modifier) button = g.buttonWest; break;
            case Key.Digit2: if (modifier) button = g.buttonNorth; break;
            case Key.Escape:
                if (g.startButton.wasPressedThisFrame) { UsingGamepad = true; return true; }
                if (Cursor.lockState != CursorLockMode.Locked) button = g.buttonEast;
                break;
        }
        bool value = button != null && (pressed ? button.wasPressedThisFrame : button.isPressed);
        if (value) UsingGamepad = true;
        return value;
    }
}

/// <summary>Keeps authored help and dynamic item descriptions in the current input scheme.</summary>
public sealed class ScrapInputHintText : MonoBehaviour
{
    private TMPro.TMP_Text label;
    private string source, displayed;
    private bool lastGamepad;
    private void Awake() => label=GetComponent<TMPro.TMP_Text>();
    private void LateUpdate()
    {
        if(!label)return;
        if(source!=null && label.text==displayed && lastGamepad==ScrapInput.UsingGamepad)return;
        if(source==null || label.text!=displayed)source=label.text;
        lastGamepad=ScrapInput.UsingGamepad;
        displayed=ScrapInput.Hint(source);
        if(label.text!=displayed)label.text=displayed;
    }
}

public sealed class ScrapGamepadUI : MonoBehaviour
{
    private UnityEngine.UI.Outline focusOutline;
    private GameObject focusedObject;
    private void LateUpdate()
    {
        ScrapInput.TrackDevice();
        if (!ScrapInput.UsingGamepad || Cursor.lockState == CursorLockMode.Locked)
        { if(focusOutline)focusOutline.enabled=false; focusedObject=null; return; }
        var events = UnityEngine.EventSystems.EventSystem.current;
        if (!events) return;
        var selected = events.currentSelectedGameObject;
        if (!selected || !selected.activeInHierarchy || !selected.TryGetComponent<UnityEngine.UI.Selectable>(out var current) || !current.IsInteractable())
            foreach (var control in UnityEngine.UI.Selectable.allSelectablesArray)
                if (control.IsActive() && control.IsInteractable()) { control.Select(); selected=control.gameObject; break; }
        if(selected!=focusedObject)
        {
            if(focusOutline)focusOutline.enabled=false;
            focusedObject=selected; focusOutline=null;
            if(selected && selected.TryGetComponent<UnityEngine.UI.Selectable>(out var control) && control.targetGraphic)
            {
                focusOutline=control.targetGraphic.GetComponent<UnityEngine.UI.Outline>();
                if(!focusOutline)focusOutline=control.targetGraphic.gameObject.AddComponent<UnityEngine.UI.Outline>();
                focusOutline.effectColor=ScrapUiTheme.Amber; focusOutline.effectDistance=new Vector2(3,-3);
            }
        }
        if(focusOutline)focusOutline.enabled=true;
        if(events.currentSelectedGameObject)
        {
            var scroll=events.currentSelectedGameObject.GetComponentInParent<UnityEngine.UI.ScrollRect>();
            if(scroll && scroll.vertical && ScrapInput.Look.sqrMagnitude>.01f)
                scroll.verticalNormalizedPosition=Mathf.Clamp01(scroll.verticalNormalizedPosition+ScrapInput.Look.y*Time.unscaledDeltaTime);
        }
    }
}
