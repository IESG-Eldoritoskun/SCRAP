using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public sealed class ScrapWorldMapView : MonoBehaviour
{
    private GameObject window;
    private GameObject createdEventSystem;
    private ScrapRobotModules modules;
    private TextMeshProUGUI energy;
    private TextMeshProUGUI objective;
    private readonly Color ivory = ScrapUiTheme.Text;
    private readonly Color teal = ScrapUiTheme.Leaf;
    private TMP_FontAsset font;
    private readonly System.Collections.Generic.List<TextMeshProUGUI> sectorLabels=new System.Collections.Generic.List<TextMeshProUGUI>();

    public void Show(bool open)
    {
        if (!window && open) Build();
        if (window) window.SetActive(open);
        if (open && !EventSystem.current)
        {
            createdEventSystem = new GameObject("SCRAP · Entrada mapa", typeof(EventSystem), typeof(InputSystemUIInputModule));
            createdEventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        if (!open && createdEventSystem) Destroy(createdEventSystem);
    }

    private void Update()
    {
        if (window && window.activeSelf && modules)
        {
            energy.text = "ENERGÍA DISPONIBLE\n<size=38>" + (modules.GetComponent<ScrapBattery>().Fraction*100).ToString("0") + "%</size>";
            if(objective&&ScrapWorkshopStory.Active)
            {
                var goal=ScrapWorkshopStory.Active.Guidance;
                objective.text="<color=#EBC784>OBJETIVO ACTUAL</color>\n<b>"+goal.Title+"</b>\n"+goal.Destination+"\n\n"+goal.Instructions+(goal.Track?"\n<size=14>La distancia es directa; sigue los caminos.</size>":"");
            }
            var world=ScrapHybridWorld.Active;
            if(world)for(int i=0;i<sectorLabels.Count&&i<world.sites.Length;i++)sectorLabels[i].text=world.IsDiscovered(world.sites[i].id)?world.sites[i].label:"SECTOR "+(i+1).ToString("00");
        }
    }

    private RectTransform Rect(string name, Transform parent, float x,float y,float w,float h)
    {
        var go=new GameObject(name,typeof(RectTransform));
        var r=(RectTransform)go.transform; r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
        r.anchoredPosition=new Vector2(x,y); r.sizeDelta=new Vector2(w,h); return r;
    }

    private TextMeshProUGUI Label(string name,Transform parent,string value,float x,float y,float w,float h,float size)
    {
        var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font;t.fontSize=size;t.text=value;t.color=ivory;t.raycastTarget=false;
        t.alignment=TextAlignmentOptions.MidlineLeft;return t;
    }

    private void Build()
    {
        modules=GetComponent<ScrapRobotModules>();
        var hud=FindAnyObjectByType<ScrapBatteryHud>();
        var sample=hud?hud.GetComponentInChildren<TextMeshProUGUI>(true):null;
        font=sample?sample.font:TMP_Settings.defaultFontAsset;
        window=new GameObject("SCRAP · Mapa general",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));
        window.transform.SetParent(transform,false);
        var canvas=window.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=60;
        var scaler=window.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        var back=window.AddComponent<UnityEngine.UI.Image>();back.color=ScrapUiTheme.Alpha(ScrapUiTheme.Panel, .99f);
        var frame=Rect("Marco",window.transform,0,0,1440,900).gameObject.AddComponent<ScrapHudGraphic>();
        frame.shape=ScrapHudGraphic.Shape.Frame;frame.cut=24;frame.color=ScrapUiTheme.Alpha(ScrapUiTheme.Panel, 1);frame.outline=ivory;frame.accent=teal;frame.raycastTarget=false;
        Label("Título",frame.transform,"MAPA / COMPLEJO INDUSTRIAL",-80,382,1160,60,32);
        Label("Norte",frame.transform,"N ↑",-350,323,660,34,18).color=teal;
        var mapRect=Rect("Plano",frame.transform,-350,-25,660,660);
        var map=mapRect.gameObject.AddComponent<ScrapMinimap>();map.player=transform;map.worldOverview=true;map.raycastTarget=false;
        var mapFrame=Rect("Borde plano",frame.transform,-350,-25,672,672).gameObject.AddComponent<ScrapHudGraphic>();mapFrame.shape=ScrapHudGraphic.Shape.Frame;mapFrame.color=Color.clear;mapFrame.outline=ScrapUiTheme.Alpha(ScrapUiTheme.Muted, .5f);mapFrame.accent=teal;mapFrame.raycastTarget=false;
        float span=ScrapHybridWorld.Active?ScrapHybridWorld.MapSpan:520;
        Vector3 center=ScrapHybridWorld.Active?ScrapHybridWorld.MapCenter:new Vector3(210,0,-25);
        TextMeshProUGUI Zone(string text,float x,float z,float size=14){var t=Label(text,mapRect,text,(x-center.x)*660/span,(z-center.z)*660/span+17,180,26,size);t.alignment=TextAlignmentOptions.Center;return t;}
        Zone("01 / TALLER",18.4f,0);Zone("02 / ENSAMBLAJE",200,90);Zone("03 / RECICLAJE",196,-150);Zone("04 / NÚCLEO",420,0);
        if(ScrapHybridWorld.Active)foreach(var site in ScrapHybridWorld.Active.sites)sectorLabels.Add(Zone(site.label,site.position.x,site.position.z,12));
        Label("Leyenda",frame.transform,"LECTURA DEL MAPA",355,280,510,46,23).color=teal;
        Label("Símbolos",frame.transform,"<color=#33DEBF>▲  TU POSICIÓN Y ORIENTACIÓN</color>\n\n<color=#33DEBF>□  ESTACIÓN DE RECARGA</color>\n\n<color=#FFAA20><>  OBJETIVO ACTUAL</color>\n\n<>  SECTOR EXPLORABLE",355,145,510,235,20);
        energy=Label("Batería",frame.transform,"",355,-30,510,105,20);energy.color=teal;
        objective=Label("Objetivo",frame.transform,"PLANIFICA TU RECORRIDO\n\nComprueba la batería antes de viajar.\nBusca una recarga cerca de tu ruta.",355,-207,510,220,19);
        Label("Pie",frame.transform,"M / ESC · Cerrar mapa     |     I · Inventario     |     TAB · Módulos",-50,-400,1250,34,18);
        var close=Rect("Cerrar",frame.transform,610,382,100,44);var graphic=close.gameObject.AddComponent<ScrapHudGraphic>();graphic.shape=ScrapHudGraphic.Shape.Key;graphic.color=new Color(.03f,.10f,.09f);graphic.outline=teal;graphic.accent=teal;
        var button=close.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=graphic;button.onClick.AddListener(()=>modules.SetMapOpen(false));
        Label("Texto",close,"CERRAR",0,0,90,40,16).alignment=TextAlignmentOptions.Center;
        ScrapUiTheme.Apply(window);
    }

    private void OnDisable(){if(window)window.SetActive(false);if(createdEventSystem)Destroy(createdEventSystem);}
}
