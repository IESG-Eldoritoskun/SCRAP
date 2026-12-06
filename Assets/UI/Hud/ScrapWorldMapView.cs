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
    private readonly Color teal = ScrapUiTheme.Teal;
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
        if (!open && createdEventSystem)
        {
            createdEventSystem.SetActive(false);
            Destroy(createdEventSystem);
            createdEventSystem = null;
        }
    }

    private void Update()
    {
        if (window && window.activeSelf && modules)
        {
            energy.text = "Batería disponible\n<size=42>" + (modules.GetComponent<ScrapBattery>().Fraction*100).ToString("0") + " %</size>";
            if(objective&&ScrapWorkshopStory.Active)
            {
                var goal = ScrapMissionJournal.Guidance(ScrapWorkshopStory.Active, transform.position);
                objective.text="<color=#FFB433>Objetivo actual</color>\n<size=28><b>"+ScrapMaintenanceHud.SentenceCase(goal.Title)+"</b></size>\n"+goal.Destination+"\n\n"+goal.Instructions;
            }
            var world=ScrapHybridWorld.Active;
            if(world)for(int i=0;i<sectorLabels.Count&&i<world.sites.Length;i++)sectorLabels[i].text=world.IsDiscovered(world.sites[i].id)?ScrapMaintenanceHud.SentenceCase(world.sites[i].label):"Sector "+(i+1).ToString("00");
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
        ScrapUiTheme.ConfigureScale(window.GetComponent<UnityEngine.UI.CanvasScaler>());
        var back=window.AddComponent<UnityEngine.UI.Image>();back.color=ScrapUiTheme.Alpha(ScrapUiTheme.Backdrop, .92f);
        var frame=Rect("Marco",window.transform,0,0,1440,900).gameObject.AddComponent<ScrapHudGraphic>();
        frame.shape=ScrapHudGraphic.Shape.Frame;frame.cut=24;frame.color=ScrapUiTheme.Panel;frame.outline=ScrapUiTheme.Border;frame.accent=ScrapUiTheme.Amber;frame.raycastTarget=false;
        Label("Título",frame.transform,"Mapa del complejo",-80,380,1160,62,47);
        Label("Norte",frame.transform,"N ↑",-350,321,660,34,24).color=teal;
        var mapRect=Rect("Plano",frame.transform,-350,-25,660,660);
        var map=mapRect.gameObject.AddComponent<ScrapMinimap>();map.player=transform;map.worldOverview=true;map.raycastTarget=false;
        var mapFrame=Rect("Borde plano",frame.transform,-350,-25,672,672).gameObject.AddComponent<ScrapHudGraphic>();mapFrame.shape=ScrapHudGraphic.Shape.Frame;mapFrame.color=Color.clear;mapFrame.outline=ScrapUiTheme.Alpha(ScrapUiTheme.Muted, .5f);mapFrame.accent=teal;mapFrame.raycastTarget=false;
        float span=ScrapHybridWorld.Active?ScrapHybridWorld.MapSpan:520;
        Vector3 center=ScrapHybridWorld.Active?ScrapHybridWorld.MapCenter:new Vector3(210,0,-25);
        TextMeshProUGUI Zone(string text,float x,float z,float size=19){var t=Label(text,mapRect,text,(x-center.x)*660/span,(z-center.z)*660/span+22,222,43,size);t.alignment=TextAlignmentOptions.Center;return t;}
        Zone("Taller",18.4f,0);Zone("Ensamblaje",200,90);Zone("Reciclaje",196,-150);Zone("Núcleo",420,0);
        if(ScrapHybridWorld.Active)foreach(var site in ScrapHybridWorld.Active.sites)sectorLabels.Add(Zone(site.label,site.position.x,site.position.z,17));
        Label("Leyenda",frame.transform,"Símbolos del mapa",355,290,510,46,29).color=teal;
        var legend = new[] { "Tu posición", "Estación de recarga", "Objetivo actual", "Sector explorable" };
        for (int i = 0; i < legend.Length; i++)
        {
            float y = 228 - i * 35;
            Label(legend[i], frame.transform, legend[i], 376, y, 480, 31, 24);
            if (i < 2)
            {
                var symbol = Label("Símbolo", frame.transform, i == 0 ? "▲" : "□", 112, y, 25, 31, 24);
                symbol.color = teal;
            }
            else
            {
                var symbol = Rect("Rombo", frame.transform, 112, y, 17, 17).gameObject.AddComponent<ScrapHudGraphic>();
                symbol.shape = ScrapHudGraphic.Shape.Diamond;
                symbol.outline = i == 2 ? ScrapUiTheme.Amber : ScrapUiTheme.Text;
                symbol.raycastTarget = false;
            }
        }
        energy=Label("Batería",frame.transform,"",355,34,510,98,24);energy.color=teal;
        objective=Label("Objetivo",frame.transform,"Antes de viajar, revisa tu batería y ubica una estación de recarga.",355,-180,510,282,23);
        Label("Pie",frame.transform,"M / Esc  Cerrar mapa      ·      I  Inventario      ·      Tab  Equipamiento",-50,-400,1250,36,22);
        var close=Rect("Cerrar",frame.transform,610,382,100,44);var graphic=close.gameObject.AddComponent<ScrapHudGraphic>();graphic.shape=ScrapHudGraphic.Shape.Key;graphic.color=ScrapUiTheme.Surface;graphic.outline=ScrapUiTheme.Border;graphic.accent=ScrapUiTheme.Amber;
        var button=close.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=graphic;button.onClick.AddListener(()=>modules.SetMapOpen(false));
        Label("Texto",close,"Cerrar",0,0,90,40,22).alignment=TextAlignmentOptions.Center;
        ScrapUiTheme.Apply(window);
        ScrapUiTheme.UseBodyText(objective);
    }

    private void OnDisable(){if(window)window.SetActive(false);if(createdEventSystem)Destroy(createdEventSystem);}
}
