using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-200)]
public sealed class ScrapPauseView : MonoBehaviour
{
    public static ScrapPauseView Active { get; private set; }
    public static bool BlocksInput => Active && (Active.IsOpen || Active.changedFrame == Time.frameCount);
    public bool IsOpen { get; private set; }
    private GameObject window, main, options, confirmation, controls, settingsTabs, createdInput;
    private RectTransform frameRect;
    private ScrapRobotModules modules;
    private ScrapRobotIntegrity health;
    private TMP_FontAsset font;
    private TextMeshProUGUI title, status, volume, sensitivity, fullscreen, renderResolution, navigationHint;
    private UnityEngine.UI.Button resume, optionsBack, cancel, resolutionButton, keyboardTab, xboxTab, generalTab, controlsTab;
    private readonly UnityEngine.UI.Button[] categoryTabs = new UnityEngine.UI.Button[4];
    private readonly TextMeshProUGUI[] bindingActions = new TextMeshProUGUI[8], bindingKeys = new TextMeshProUGUI[8];
    private bool xboxBindings;
    private int bindingCategory;
    private const string ResolutionKey = "SCRAP.RenderResolution";
    private static readonly int[] ResolutionPresets = { 100, 85, 70 };
    private RenderPipelineAsset originalQualityPipeline;
    private UniversalRenderPipelineAsset runtimePipeline;
    private float originalRenderScale;
    private float previousScale;
    private bool previousAudio, previousCursor, leaving;
    private CursorLockMode previousLock;
    private int changedFrame = -1;
    private readonly Color ivory = ScrapUiTheme.Text;

    private void Awake() { Active=this; modules=GetComponent<ScrapRobotModules>(); health=GetComponent<ScrapRobotIntegrity>(); }
    private void Start() => ApplyRenderResolution();

    private void Update()
    {
        if (navigationHint) navigationHint.text = ScrapInput.UsingGamepad
            ? "Stick / cruceta  Navegar   ·   A  Seleccionar   ·   B / Menu  Volver"
            : "↑ ↓  Navegar     ·     Enter  Seleccionar     ·     Esc  Volver";
        if (ScrapWorkshopStory.BlocksInput || !Application.isFocused || leaving || !ScrapInput.Available || !ScrapInput.Pressed(UnityEngine.InputSystem.Key.Escape)) return;
        if (IsOpen) { if(options.activeSelf || confirmation.activeSelf || controls.activeSelf) ShowMain(); else Resume(); }
        else if (!health.IsDead && !modules.PanelOpen && !modules.InventoryOpen && !modules.MapOpen && !modules.HelpOpen && Time.timeScale>0 && !FindAnyObjectByType<ScrapMainMenu>()) Open();
    }
    public void Open()
    {
        if(IsOpen || leaving || health.IsDead || modules.PanelOpen || modules.InventoryOpen || modules.MapOpen || modules.HelpOpen || Time.timeScale<=0) return;
        if(!window) Build();
        previousScale=Time.timeScale; previousAudio=AudioListener.pause;
        previousLock=Cursor.lockState; previousCursor=Cursor.visible;
        IsOpen=true; changedFrame=Time.frameCount; Time.timeScale=0; AudioListener.pause=true;
        Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        if(!EventSystem.current)
        {
            createdInput=new GameObject("SCRAP · Entrada pausa",typeof(EventSystem),typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            createdInput.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
        }
        window.SetActive(true); status.text=""; ShowMain();
        ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Open);
    }
    public void Resume()
    {
        if(!IsOpen || leaving) return;
        Restore(); window.SetActive(false); if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
        if(createdInput)Destroy(createdInput);
        ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Back);
    }
    private void Restore()
    {
        if(!IsOpen)return;
        IsOpen=false; changedFrame=Time.frameCount; Time.timeScale=previousScale; AudioListener.pause=previousAudio;
        Cursor.lockState=previousLock; Cursor.visible=previousCursor;
    }
    private void Select(UnityEngine.UI.Button button) { if(EventSystem.current)EventSystem.current.SetSelectedGameObject(button.gameObject); }
    private void SettingsLayout(bool settings)
    {
        frameRect.sizeDelta=new Vector2(settings?1600:850,settings?960:790);
        title.rectTransform.sizeDelta=new Vector2(settings?1420:710,84);
        title.rectTransform.anchoredPosition=new Vector2(0,settings?382:278);
        navigationHint.rectTransform.anchoredPosition=new Vector2(0,settings?-445:-355);
        navigationHint.rectTransform.sizeDelta=new Vector2(settings?1420:760,42);
        settingsTabs.SetActive(settings);
    }
    private void ShowMain() { SettingsLayout(false); title.text="Pausa"; status.gameObject.SetActive(true); controls.SetActive(false); main.SetActive(true); options.SetActive(false); confirmation.SetActive(false); Select(resume); }
    public void ShowOptions() { SettingsLayout(true); title.text="Opciones"; status.text=""; status.gameObject.SetActive(true); controls.SetActive(false); main.SetActive(false); options.SetActive(true); confirmation.SetActive(false); MarkTab(generalTab,true); MarkTab(controlsTab,false); UpdateOptions(); Select(generalTab); }
    public void ConfirmMenu() { SettingsLayout(false); title.text="¿Volver al menú?"; status.text=""; status.gameObject.SetActive(true); controls.SetActive(false); main.SetActive(false); options.SetActive(false); confirmation.SetActive(true); Select(cancel); }
    public void ShowControls()
    {
        SettingsLayout(true); title.text="Opciones"; status.gameObject.SetActive(false);
        main.SetActive(false); options.SetActive(false); confirmation.SetActive(false); controls.SetActive(true);
        MarkTab(generalTab,false); MarkTab(controlsTab,true);
        ShowBindings(ScrapInput.UsingGamepad);
        Select(controlsTab);
    }
    private void ShowBindings(bool xbox)
    {
        xboxBindings=xbox; MarkTab(keyboardTab,!xbox); MarkTab(xboxTab,xbox); ShowCategory(bindingCategory);
    }
    private void MarkTab(UnityEngine.UI.Button tab,bool active)
    {
        tab.GetComponentInChildren<TextMeshProUGUI>().color=active?ScrapUiTheme.Amber:ScrapUiTheme.Muted;
        tab.GetComponent<ScrapHudGraphic>().outline=active?ScrapUiTheme.Amber:ScrapUiTheme.Border;
    }
    private void ShowCategory(int category)
    {
        bindingCategory=category;
        string[][] actions={new[]{"Moverse","Mirar","Correr","Saltar / salto asistido","Agacharse"},new[]{"Interactuar","Apuntar","Disparar","Habilidad 1","Habilidad 2","Impulso","Linterna","Cambiar cámara"},new[]{"Inventario","Equipo","Mapa","Misiones","Archivo","Mostrar controles","Pausa / volver","Guardar partida"},new[]{"Restablecer puzle","Elegir ruta 1","Elegir ruta 2"}};
        string[][] keyboard={new[]{"W A S D / flechas","Mover ratón","Shift","Espacio","Ctrl"},new[]{"E","Clic derecho","Clic izquierdo","Q","C","Alt izquierdo","F","V"},new[]{"I","Tab","M","L","J","H","Esc","F5 / menú de pausa"},new[]{"Mantener R","1 / teclado numérico 1","2 / teclado numérico 2"}};
        string[][] xbox={new[]{"Stick izquierdo","Stick derecho","Pulsar LS","A","B"},new[]{"Y","LT","RT","LB","RB","Pulsar RS","Cruceta arriba","Cruceta abajo"},new[]{"View","X en inventario / mapa","Cruceta derecha","Cruceta izquierda","LT + cruceta izquierda","LT + View","Menu / B en menús","Desde pausa"},new[]{"Mantener X","LT + X","LT + Y"}};
        for(int i=0;i<categoryTabs.Length;i++)MarkTab(categoryTabs[i],i==category);
        for(int i=0;i<bindingActions.Length;i++)
        {
            bool visible=i<actions[category].Length;
            bindingActions[i].transform.parent.gameObject.SetActive(visible);
            if(!visible)continue;
            bindingActions[i].text=actions[category][i]; bindingKeys[i].text=(xboxBindings?xbox:keyboard)[category][i];
        }
    }
    public void Save()
    {
        if(!ScrapSaveSystem.Active){status.text="El guardado todavía no está disponible.";return;}
        ScrapSaveSystem.Active.SaveNow();
        status.text=ScrapSaveSystem.Active.Status=="PARTIDA GUARDADA"?"Partida guardada.":"No se pudo guardar la partida.";
    }
    public void ReturnToMenu()
    {
        if(!IsOpen || leaving)return;
        Save();
        if(!ScrapSaveSystem.Active || ScrapSaveSystem.Active.Status!="PARTIDA GUARDADA") {ShowMain();return;}
        leaving=true; PlayerPrefs.Save();
        SceneManager.LoadSceneAsync("Assets/Scenes/MainMenu.unity",LoadSceneMode.Single);
    }
    private void AdjustVolume(float change)
    {
        AudioListener.volume=Mathf.Clamp01(AudioListener.volume+change);
        PlayerPrefs.SetFloat("SCRAP.MasterVolume",AudioListener.volume); PlayerPrefs.Save(); UpdateOptions();
    }
    private void AdjustSensitivity(float change)
    {
        float value=Mathf.Clamp(PlayerPrefs.GetFloat("SCRAP.MouseSensitivity",.12f)+change,.03f,.36f);
        PlayerPrefs.SetFloat("SCRAP.MouseSensitivity",value); PlayerPrefs.Save();
        GetComponent<ScrapFirstPersonPlayer>().ApplyMouseSensitivity(value); UpdateOptions();
    }
    private void ToggleFullscreen()
    {
        bool value=PlayerPrefs.GetInt("SCRAP.Fullscreen",Screen.fullScreen?1:0)==0;
        PlayerPrefs.SetInt("SCRAP.Fullscreen",value?1:0);PlayerPrefs.Save();if(!Application.isEditor)Screen.fullScreen=value;UpdateOptions();
    }
    private static int ResolutionIndex => Mathf.Clamp(PlayerPrefs.GetInt(ResolutionKey), 0, ResolutionPresets.Length - 1);

    private void ChangeRenderResolution()
    {
        PlayerPrefs.SetInt(ResolutionKey, (ResolutionIndex + 1) % ResolutionPresets.Length);
        PlayerPrefs.Save();
        ApplyRenderResolution();
        UpdateOptions();
    }

    private void ApplyRenderResolution()
    {
        if (ResolutionIndex == 0)
        {
            ReleaseRuntimePipeline();
            return;
        }

        if (!runtimePipeline)
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset source)) return;
            originalQualityPipeline = QualitySettings.renderPipeline;
            originalRenderScale = source.renderScale;
            runtimePipeline = Instantiate(source);
            runtimePipeline.hideFlags = HideFlags.HideAndDontSave;
            runtimePipeline.renderScale = originalRenderScale * ResolutionPresets[ResolutionIndex] / 100f;
            QualitySettings.renderPipeline = runtimePipeline;
        }
        else runtimePipeline.renderScale = originalRenderScale * ResolutionPresets[ResolutionIndex] / 100f;
    }

    private void ReleaseRuntimePipeline()
    {
        if (!runtimePipeline) return;
        if (QualitySettings.renderPipeline == runtimePipeline) QualitySettings.renderPipeline = originalQualityPipeline;
        Destroy(runtimePipeline);
        runtimePipeline = null;
    }

    private void UpdateOptions()
    {
        volume.text="Volumen general  ·  "+Mathf.RoundToInt(AudioListener.volume*100)+" %";
        sensitivity.text="Sensibilidad de cámara  ·  "+(PlayerPrefs.GetFloat("SCRAP.MouseSensitivity",.12f)/.12f).ToString("0.0")+"×";
        fullscreen.text="Pantalla completa  ·  "+(PlayerPrefs.GetInt("SCRAP.Fullscreen",Screen.fullScreen?1:0)!=0?"Sí":"No");
        renderResolution.text = "Resolución 3D  ·  " + ResolutionPresets[ResolutionIndex] + " %";
        resolutionButton.interactable = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset;
    }
    private RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform; r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
    }
    private TextMeshProUGUI Text(string name,Transform parent,string value,float x,float y,float w,float h,float size)
    {
        var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=ivory;t.raycastTarget=false;t.alignment=TextAlignmentOptions.MidlineLeft;return t;
    }
    private UnityEngine.UI.Button Button(string label,Transform parent,float x,float y,float w,UnityEngine.Events.UnityAction action)
    {
        var r=Rect(label,parent,x,y,w,74);var g=r.gameObject.AddComponent<ScrapHudGraphic>();g.shape=ScrapHudGraphic.Shape.Key;g.color=ScrapUiTheme.Surface;g.outline=ScrapUiTheme.Border;g.accent=ScrapUiTheme.Amber;g.details=false;
        var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=g;b.onClick.AddListener(action);
        bool wide=w>=550;
        Text("Texto",r,label,wide?8:0,0,w-48,74,wide?34:w<100?32:24).alignment=wide?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Center;return b;
    }
    private void Build()
    {
        var hud=FindAnyObjectByType<ScrapBatteryHud>();font=hud.GetComponentInChildren<TextMeshProUGUI>(true).font;
        window=new GameObject("SCRAP · Pausa",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));window.transform.SetParent(transform,false);
        var canvas=window.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=200;
        ScrapUiTheme.ConfigureScale(window.GetComponent<UnityEngine.UI.CanvasScaler>());
        window.AddComponent<UnityEngine.UI.Image>().color=ScrapUiTheme.Alpha(ScrapUiTheme.Backdrop, .72f);
        var frame=Rect("Panel",window.transform,0,0,850,790).gameObject.AddComponent<ScrapHudGraphic>();frame.shape=ScrapHudGraphic.Shape.Frame;frame.cut=26;frame.color=ScrapUiTheme.Panel;frame.outline=ScrapUiTheme.Border;frame.accent=ScrapUiTheme.Amber;frame.raycastTarget=false;
        frameRect=(RectTransform)frame.transform;
        title=Text("Título",frame.transform,"Pausa",0,278,710,84,60);
        status=Text("Estado",frame.transform,"",0,-254,710,48,27);
        navigationHint=Text("Ayuda",frame.transform,"",0,-355,760,42,21);navigationHint.color=ScrapUiTheme.Muted;
        main=Rect("Principal",frame.transform,0,0,720,420).gameObject;
        resume=Button("Continuar",main.transform,0,166,710,Resume);
        Button("Guardar partida",main.transform,0,78,710,Save);
        Button("Opciones",main.transform,0,-10,710,ShowOptions);
        Button("Volver al menú principal",main.transform,0,-110,710,ConfirmMenu);
        settingsTabs=Rect("Pestañas de opciones",frame.transform,0,295,1420,74).gameObject;
        generalTab=Button("General",settingsTabs.transform,-359,0,698,ShowOptions);
        controlsTab=Button("Controles",settingsTabs.transform,359,0,698,ShowControls);
        options=Rect("Opciones",frame.transform,0,0,1400,650).gameObject;
        volume=Text("Volumen",options.transform,"",-180,169,950,60,32);Button("−",options.transform,500,169,82,()=>AdjustVolume(-.1f));Button("+",options.transform,610,169,82,()=>AdjustVolume(.1f));
        sensitivity=Text("Sensibilidad",options.transform,"",-180,49,950,60,32);Button("−",options.transform,500,49,82,()=>AdjustSensitivity(-.012f));Button("+",options.transform,610,49,82,()=>AdjustSensitivity(.012f));
        fullscreen=Text("Pantalla",options.transform,"",-180,-71,950,60,32);Button("Cambiar",options.transform,550,-71,200,ToggleFullscreen);
        renderResolution = Text("Resolución 3D", options.transform, "", -180, -191, 950, 44, 32);
        Text("Ayuda de resolución", options.transform, "Bájala si el juego pierde fluidez.", -180, -235, 950, 32, 25).color = ScrapUiTheme.Muted;
        resolutionButton = Button("Cambiar", options.transform, 550, -191, 200, ChangeRenderResolution);
        optionsBack=Button("Volver",options.transform,0,-383,698,ShowMain);
        confirmation=Rect("Confirmación",frame.transform,0,0,720,420).gameObject;
        Text("Mensaje",confirmation.transform,"Tu partida se guardará. Podrás retomarla desde el menú principal con Continuar.",0,125,710,116,30);
        Button("Guardar y volver",confirmation.transform,0,-52,710,ReturnToMenu);
        cancel=Button("Seguir jugando",confirmation.transform,0,-156,710,ShowMain);
        controls=Rect("Controles",frame.transform,0,0,760,650).gameObject;
        keyboardTab=Button("Teclado y ratón",controls.transform,-359,198,698,()=>ShowBindings(false));
        xboxTab=Button("Mando Xbox",controls.transform,359,198,698,()=>ShowBindings(true));
        string[] groups={"Movimiento","Combate","Interfaz","Puzles"};
        for(int i=0;i<groups.Length;i++)
        {
            int category=i;
            categoryTabs[i]=Button(groups[i],controls.transform,-537+i*358,106,340,()=>ShowCategory(category));
            ((RectTransform)categoryTabs[i].transform).sizeDelta=new Vector2(340,52);
        }
        for(int i=0;i<bindingActions.Length;i++)
        {
            var row=Rect("Asignación "+i,controls.transform,i%2==0?-359:359,18-(i/2)*83,698,64);
            var surface=row.gameObject.AddComponent<UnityEngine.UI.Image>(); surface.color=ScrapUiTheme.Surface;surface.raycastTarget=false;
            bindingActions[i]=Text("Acción",row,"",-187,0,300,64,27);
            var badge=Rect("Tecla",row,162,0,350,50).gameObject.AddComponent<UnityEngine.UI.Image>();badge.color=ScrapUiTheme.Alpha(ScrapUiTheme.Amber,.10f);badge.raycastTarget=false;
            bindingKeys[i]=Text("Asignación",badge.transform,"",0,0,330,50,26);
            bindingKeys[i].alignment=TextAlignmentOptions.Center;
            bindingKeys[i].enableAutoSizing=true;bindingKeys[i].fontSizeMin=22;bindingKeys[i].fontSizeMax=26;
            bindingKeys[i].color=ScrapUiTheme.Amber;
        }
        Text("Nota",controls.transform,"LS / RS: pulsa el stick.   ·   LT + botón: mantén LT y pulsa el botón.",0,-315,1420,36,24).color=ScrapUiTheme.Muted;
        var back=Button("Volver a pausa",controls.transform,0,-383,698,ShowMain);
        ((RectTransform)back.transform).sizeDelta=new Vector2(698,64);
        ScrapUiTheme.Apply(window);
        window.SetActive(false);
    }
    private void OnDisable(){if(IsOpen){Restore();if(window)window.SetActive(false);}if(createdInput)Destroy(createdInput);}
    private void OnDestroy()
    {
        Restore();
        ReleaseRuntimePipeline();
        if (Active == this) Active = null;
        if (createdInput) Destroy(createdInput);
    }
}
