using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Shared low-poly interface palette, typography and control states.</summary>
public static class ScrapUiTheme
{
    public static readonly Color Panel = Hex(0x202D3E);
    public static readonly Color Surface = Hex(0x2D3E52);
    public static readonly Color Raised = Hex(0x3B5066);
    public static readonly Color Border = Hex(0x60758A);
    public static readonly Color Text = Hex(0xF0EADC);
    public static readonly Color Muted = Hex(0xAFBFC9);
    public static readonly Color Leaf = Hex(0xA7CE7D);
    public static readonly Color Teal = Hex(0x63D1C2);
    public static readonly Color Amber = Hex(0xEBC784);
    public static readonly Color Danger = Hex(0xE88D79);
    private static TMP_FontAsset body, heading;
    public static TMP_FontAsset Body => body ? body : body = Resources.Load<TMP_FontAsset>("ScrapUI/Fonts/Barlow_Regular");
    public static TMP_FontAsset Heading => heading ? heading : heading = Resources.Load<TMP_FontAsset>("ScrapUI/Fonts/Barlow_Semibold");
    public static Color Hex(uint rgb, float alpha = 1) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);
    public static Color Alpha(Color c, float alpha) { c.a = alpha; return c; }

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
                if (canvas.renderMode != RenderMode.WorldSpace) Apply(canvas.gameObject);
    }

    public static void Apply(GameObject root)
    {
        bool inGame=root.scene.IsValid()&&root.scene.name!="MainMenu";
        var canvas=root.GetComponent<Canvas>();
        if(inGame&&canvas&&canvas.sortingOrder<50)
            foreach(var plate in root.GetComponentsInChildren<ScrapHudGraphic>(true))
                if(plate.shape==ScrapHudGraphic.Shape.Frame)
                    plate.color=Alpha(plate.color,Mathf.Min(plate.color.a,.85f));
        if(inGame&&canvas&&canvas.sortingOrder>=50)
        {
            if(root.TryGetComponent<Image>(out var scrim))scrim.color=Alpha(Hex(0x111925),.16f);
            foreach(var plate in root.GetComponentsInChildren<ScrapHudGraphic>(true))
                if(plate.shape==ScrapHudGraphic.Shape.Frame&&plate.rectTransform.rect.width>=500)
                    plate.color=Alpha(plate.color,Mathf.Min(plate.color.a,.78f));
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
            if (!image.sprite && image.color.maxColorComponent < .17f && image.color.g >= image.color.r * .7f)
                image.color = Alpha(image.GetComponent<Canvas>() ? Hex(0x111925) : Panel, image.color.a);
        foreach (var frame in root.GetComponentsInChildren<ScrapHudGraphic>(true))
        {
            if (frame.shape == ScrapHudGraphic.Shape.Frame || frame.shape == ScrapHudGraphic.Shape.Key)
            {
                frame.color = PanelColor(frame.color);
                frame.outline = StrokeColor(frame.outline);
                frame.accent = TextColor(frame.accent);
                frame.cut = Mathf.Min(frame.cut, 10);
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
            if (slider.fillRect && slider.fillRect.TryGetComponent<Image>(out var fill)) fill.color = Leaf;
            if (slider.handleRect && slider.handleRect.TryGetComponent<Image>(out var handle)) handle.color = Text;
        }
        foreach (var toggle in root.GetComponentsInChildren<Toggle>(true)) if (toggle.graphic) toggle.graphic.color = Leaf;
    }

    public static Color PanelColor(Color c)
    {
        if (c.a <= 0) return c;
        if (c.maxColorComponent < .18f && c.g >= c.r * .7f) return Alpha(Surface, c.a);
        return c;
    }
    public static Color StrokeColor(Color c)
    {
        if (c.r > .5f && c.g > .5f && Mathf.Abs(c.r - c.g) < .18f && Mathf.Abs(c.g - c.b) < .3f)
            return Alpha(Border, c.a);
        return c;
    }
    public static Color TextColor(Color c)
    {
        if (c.r > .68f && c.g > .63f && c.b > .48f && c.r >= c.b) return Alpha(Text, c.a);
        if (c.r > .42f && c.r < .68f && c.g > .5f && c.g < .76f && Mathf.Abs(c.g - c.b) < .13f) return Alpha(Muted, c.a);
        if (c.r < .4f && c.g > .65f && c.b > .5f && c.b < .9f) return Alpha(Leaf, c.a);
        return c;
    }
}
