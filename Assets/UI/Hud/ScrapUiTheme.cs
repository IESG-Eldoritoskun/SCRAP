using ImmersiveTraining.TrainingInteractions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Shared low-poly interface palette, typography and control states.</summary>
public static class ScrapUiTheme
{
    public static readonly Color Panel = Hex(0x202426);
    public static readonly Color Surface = Hex(0x2C3131);
    public static readonly Color Raised = Hex(0x41463F);
    public static readonly Color Border = Hex(0x71695B);
    public static readonly Color Text = Hex(0xF2E4CC);
    public static readonly Color Muted = Hex(0xC8C1B2);
    public static readonly Color Leaf = Hex(0xA7CE7D);
    public static readonly Color Teal = Hex(0x46D6B8);
    public static readonly Color Amber = Hex(0xFFB433);
    public static readonly Color Danger = Hex(0xE88D79);
    public static readonly Color Backdrop = Hex(0x111416);
    private static TMP_FontAsset body, heading;
    public static TMP_FontAsset Body => body ? body : body = Resources.Load<TMP_FontAsset>("ScrapUI/Fonts/Barlow_Regular");
    public static TMP_FontAsset Heading => heading ? heading : heading = Resources.Load<TMP_FontAsset>("ScrapUI/Fonts/Barlow_Semibold");
    public static Color Hex(uint rgb, float alpha = 1) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);
    public static Color Alpha(Color c, float alpha) { c.a = alpha; return c; }

    public static void UseBodyText(TextMeshProUGUI label)
    {
        if (!label || !Body) return;
        label.font = Body;
        label.fontSharedMaterial = Body.material;
        label.characterSpacing = .15f;
    }

    public static void ConfigureScale(CanvasScaler scaler)
    {
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneLoaded += SceneLoaded;
        for (int i = 0; i < SceneManager.sceneCount; i++) ApplyScene(SceneManager.GetSceneAt(i));
    }
    private static void SceneLoaded(Scene scene, LoadSceneMode mode) => ApplyScene(scene);
    private static void ApplyScene(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                if (canvas.renderMode != RenderMode.WorldSpace) Apply(canvas.gameObject);
                else StyleDiagnosticScreen(canvas);
            }
    }

    private static void StyleDiagnosticScreen(Canvas canvas)
    {
        foreach (var trigger in canvas.GetComponentsInChildren<FireAutoPlayEvent>(true))
        {
            if (!trigger.TryGetComponent<Button>(out var button) || !(button.targetGraphic is Image background))
                continue;
            var panel = new GameObject("Marco del diagnóstico", typeof(RectTransform), typeof(ScrapHudGraphic));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(button.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.SetAsFirstSibling();
            var frame = panel.GetComponent<ScrapHudGraphic>();
            frame.shape = ScrapHudGraphic.Shape.MaintenancePlate;
            frame.color = Panel;
            frame.outline = Border;
            frame.accent = Amber;
            frame.raycastTarget = false;
            background.color = Color.clear;
            button.targetGraphic = frame;
            Apply(button.gameObject);
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label && label.text == "SHOW ME")
            {
                label.text = "Ver diagnóstico";
                label.color = Text;
                label.raycastTarget = false;
            }
        }
    }

    public static void Apply(GameObject root)
    {
        bool inGame=root.scene.IsValid()&&root.scene.name!="MainMenu";
        var canvas=root.GetComponent<Canvas>();
        if(inGame&&canvas&&canvas.sortingOrder>=50)
        {
            if(!root.GetComponent<ScrapUiPanelMotion>())root.AddComponent<ScrapUiPanelMotion>();
        }
        foreach (var text in root.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            bool strong = text.fontSize >= 24 || (text.fontStyle & FontStyles.Bold) != 0 || text.GetComponentInParent<Button>();
            var font = strong ? Heading : Body;
            if (font) { text.font = font; text.fontSharedMaterial = font.material; }
            text.fontStyle &= ~(FontStyles.Italic | FontStyles.Bold);
            text.fontWeight = FontWeight.Regular;
            text.fontSize = Mathf.Max(14, text.fontSize);
            if (text.enableAutoSizing)
            {
                text.fontSizeMin = Mathf.Max(14, text.fontSizeMin);
                text.fontSizeMax = Mathf.Max(text.fontSizeMin, text.fontSizeMax);
            }
            text.characterSpacing = strong ? .7f : .15f;
            text.lineSpacing = Mathf.Max(2, text.lineSpacing);
            text.extraPadding = true;
            text.color = TextColor(text.color);
            if (text.name == "Logo" && text.text == "S C R A P")
            {
                text.fontSize = inGame ? 22 : 30;
                text.characterSpacing = 2;
                text.overflowMode = TextOverflowModes.Overflow;
            }
        }
        foreach (var image in root.GetComponentsInChildren<Image>(true))
        {
            if (!image.sprite && image.color.a > .025f && image.color.maxColorComponent < .35f)
                image.color = PanelColor(image.color);
            if (image.name == "Track") image.color = Raised;
            if (image.name == "HeaderRule" || image.name == "FooterRule") image.color = Alpha(Border, .8f);
            if (image.name == "TopAccent") image.enabled = false;
        }
        foreach (var frame in root.GetComponentsInChildren<ScrapHudGraphic>(true))
        {
            if (frame.shape == ScrapHudGraphic.Shape.Frame || frame.shape == ScrapHudGraphic.Shape.Key)
            {
                frame.color = PanelColor(frame.color);
                frame.outline = StrokeColor(frame.outline);
                frame.accent = TextColor(frame.accent);
                frame.SetVerticesDirty();
            }
        }
        foreach (var button in root.GetComponentsInChildren<Button>(true))
        {
            button.transition = Selectable.Transition.None;
            if (!button.GetComponent<ScrapUiButtonMotion>()) button.gameObject.AddComponent<ScrapUiButtonMotion>();
            if(Application.isPlaying&&!button.GetComponent<ScrapUiSound>())button.gameObject.AddComponent<ScrapUiSound>();
        }
        if(inGame)foreach(var image in root.GetComponentsInChildren<RawImage>(true))
            if((image.name=="Vista ampliada"||image.name=="Modelo del objeto")&&!image.GetComponent<ScrapUiObjectMotion>())image.gameObject.AddComponent<ScrapUiObjectMotion>();
        foreach (var slider in root.GetComponentsInChildren<Slider>(true))
        {
            if (slider.fillRect && slider.fillRect.TryGetComponent<Image>(out var fill)) fill.color = Teal;
            if (slider.handleRect && slider.handleRect.TryGetComponent<Image>(out var handle))
            {
                handle.color = Text;
                slider.targetGraphic = handle;
                StyleControlFocus(slider);
            }
        }
        foreach (var toggle in root.GetComponentsInChildren<Toggle>(true))
        {
            if (toggle.graphic) toggle.graphic.color = Teal;
            if (toggle.targetGraphic) StyleControlFocus(toggle);
        }
    }

    private static void StyleControlFocus(Selectable control)
    {
        var colors = control.colors;
        colors.normalColor = Color.white;
        colors.selectedColor = Amber;
        colors.highlightedColor = Amber;
        colors.pressedColor = Teal;
        colors.disabledColor = Muted;
        colors.colorMultiplier = 1;
        control.colors = colors;
        control.transition = Selectable.Transition.ColorTint;
    }

    public static Color PanelColor(Color c)
    {
        if (c.a <= .025f) return c;
        // Earlier screens serialized several shades of blue and green metal.
        if (c.maxColorComponent < .42f && Mathf.Min(c.g, c.b) >= c.r + .025f)
            return Alpha(c.maxColorComponent < .14f ? Backdrop : c.maxColorComponent < .29f ? Panel : Surface, c.a);
        return c;
    }
    public static Color StrokeColor(Color c)
    {
        if ((c.r > .5f && c.g > .5f && Mathf.Abs(c.r - c.g) < .18f && Mathf.Abs(c.g - c.b) < .3f) ||
            (c.b > .35f && c.b < .65f && c.b - c.r > .11f && c.g - c.r < .19f))
            return Alpha(Border, c.a);
        return c;
    }
    public static Color TextColor(Color c)
    {
        if (c.r > .68f && c.g > .63f && c.b > .48f && c.r >= c.b) return Alpha(Text, c.a);
        if (c.r > .42f && c.r < .68f && c.g > .5f && c.g < .76f && Mathf.Abs(c.g - c.b) < .13f) return Alpha(Muted, c.a);
        if (c.r < .4f && c.g > .65f && c.b > .5f && c.b < .9f) return Alpha(Teal, c.a);
        if (c.r > .54f && c.g > .65f && c.b < .6f && c.g > c.r + .08f) return Alpha(Amber, c.a);
        return c;
    }
}
