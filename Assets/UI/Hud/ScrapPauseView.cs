using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-200)]
public sealed class ScrapPauseView : MonoBehaviour
{
    public static ScrapPauseView Active { get; private set; }
    public static bool BlocksInput => Active && (Active.IsOpen || Active.changedFrame == Time.frameCount);
    public bool IsOpen { get; private set; }
    private GameObject window, main, options, confirmation, createdInput;
    private ScrapRobotModules modules;
    private ScrapRobotIntegrity health;
    private TMP_FontAsset font;
    private TextMeshProUGUI status, volume, sensitivity, fullscreen;
    private UnityEngine.UI.Button resume, optionsBack, cancel;
    private float previousScale;
    private bool previousAudio, previousCursor, leaving;
    private CursorLockMode previousLock;
    private int changedFrame = -1;
    private readonly Color ivory = ScrapUiTheme.Text, teal = ScrapUiTheme.Leaf;

    private void Awake() { Active=this; modules=GetComponent<ScrapRobotModules>(); health=GetComponent<ScrapRobotIntegrity>(); }
    private void Update()
    {
        if (ScrapWorkshopStory.BlocksInput || !Application.isFocused || leaving || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (IsOpen) { if(options.activeSelf || confirmation.activeSelf) ShowMain(); else Resume(); }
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
        window.SetActive(true); status.text="El mundo está en pausa. Tu batería está a salvo."; ShowMain();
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
    private void ShowMain() { main.SetActive(true); options.SetActive(false); confirmation.SetActive(false); Select(resume); }
    public void ShowOptions() { main.SetActive(false); options.SetActive(true); confirmation.SetActive(false); UpdateOptions(); Select(optionsBack); }
    public void ConfirmMenu() { main.SetActive(false); options.SetActive(false); confirmation.SetActive(true); Select(cancel); }
    public void Save()
    {
        if(!ScrapSaveSystem.Active){status.text="El guardado todavía no está disponible.";return;}
        ScrapSaveSystem.Active.SaveNow(); status.text=ScrapSaveSystem.Active.Status;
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
    private void UpdateOptions()
    {
        volume.text="VOLUMEN GENERAL     "+Mathf.RoundToInt(AudioListener.volume*100)+" %";
        sensitivity.text="SENSIBILIDAD     "+(PlayerPrefs.GetFloat("SCRAP.MouseSensitivity",.12f)/.12f).ToString("0.0")+"×";
        fullscreen.text="PANTALLA COMPLETA     "+(PlayerPrefs.GetInt("SCRAP.Fullscreen",Screen.fullScreen?1:0)!=0?"SÍ":"NO");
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
        var r=Rect(label,parent,x,y,w,62);var g=r.gameObject.AddComponent<ScrapHudGraphic>();g.shape=ScrapHudGraphic.Shape.Key;g.color=ScrapUiTheme.Surface;g.outline=ivory;g.accent=teal;g.details=false;
        var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=g;b.onClick.AddListener(action);
        var colors=b.colors;colors.highlightedColor=new Color(.4f,1, .9f);colors.selectedColor=colors.highlightedColor;b.colors=colors;
        Text("Texto",r,label,0,0,w-32,62,23).alignment=TextAlignmentOptions.Center;return b;
    }
    private void Build()
    {
        var hud=FindAnyObjectByType<ScrapBatteryHud>();font=hud.GetComponentInChildren<TextMeshProUGUI>(true).font;
        window=new GameObject("SCRAP · Pausa",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));window.transform.SetParent(transform,false);
        var canvas=window.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=200;
        var scaler=window.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        window.AddComponent<UnityEngine.UI.Image>().color=new Color(.003f,.012f,.01f,.88f);
        var frame=Rect("Panel",window.transform,0,0,850,790).gameObject.AddComponent<ScrapHudGraphic>();frame.shape=ScrapHudGraphic.Shape.Frame;frame.cut=26;frame.color=ScrapUiTheme.Alpha(ScrapUiTheme.Panel, 1);frame.outline=ivory;frame.accent=teal;frame.raycastTarget=false;
        Text("Marca",frame.transform,"S C R A P  /  SISTEMA DEL ROBOT",0,322,710,36,19).color=teal;
        Text("Título",frame.transform,"Un momento de calma",0,250,710,70,42);
        status=Text("Estado",frame.transform,"",0,-270,710,60,19);
        Text("Ayuda",frame.transform,"ESC · Volver     /     Flechas · Navegar     /     Enter · Seleccionar",0,-335,710,35,17).color=teal;
        main=Rect("Principal",frame.transform,0,0,720,420).gameObject;
        resume=Button("CONTINUAR",main.transform,0,132,710,Resume);
        Button("GUARDAR PARTIDA",main.transform,0,48,710,Save);
        Button("OPCIONES",main.transform,0,-36,710,ShowOptions);
        Button("VOLVER AL MENÚ PRINCIPAL",main.transform,0,-120,710,ConfirmMenu);
        options=Rect("Opciones",frame.transform,0,0,720,420).gameObject;
        volume=Text("Volumen",options.transform,"",-75,135,550,45,22);Button("−",options.transform,230,135,65,()=>AdjustVolume(-.1f));Button("+",options.transform,315,135,65,()=>AdjustVolume(.1f));
        sensitivity=Text("Sensibilidad",options.transform,"",-75,50,550,45,22);Button("−",options.transform,230,50,65,()=>AdjustSensitivity(-.012f));Button("+",options.transform,315,50,65,()=>AdjustSensitivity(.012f));
        fullscreen=Text("Pantalla",options.transform,"",-75,-35,550,45,22);Button("CAMBIAR",options.transform,270,-35,155,ToggleFullscreen);
        optionsBack=Button("VOLVER",options.transform,0,-140,710,ShowMain);
        confirmation=Rect("Confirmación",frame.transform,0,0,720,420).gameObject;
        Text("Mensaje",confirmation.transform,"¿VOLVER AL MENÚ PRINCIPAL?\n\nSe guardará tu progreso antes de salir.\nPodrás retomarlo con Continuar.",0,65,710,170,25);
        Button("GUARDAR Y VOLVER",confirmation.transform,0,-75,710,ReturnToMenu);
        cancel=Button("CANCELAR",confirmation.transform,0,-160,710,ShowMain);
        ScrapUiTheme.Apply(window);
        window.SetActive(false);
    }
    private void OnDisable(){if(IsOpen){Restore();if(window)window.SetActive(false);}if(createdInput)Destroy(createdInput);}
    private void OnDestroy(){Restore();if(Active==this)Active=null;if(createdInput)Destroy(createdInput);}
}
