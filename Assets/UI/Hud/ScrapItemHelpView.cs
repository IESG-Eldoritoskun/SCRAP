using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

[DisallowMultipleComponent]
public sealed class ScrapItemHelpView : MonoBehaviour
{
    private ScrapRobotProgression robot;
    private ScrapRobotModules modules;
    private readonly Queue<ScrapUpgradeItem> pending=new Queue<ScrapUpgradeItem>();
    private bool welcomeQueued;
    public const string WelcomeKey="SCRAP.ItemHelp.Welcome.v2";
    private GameObject window, createdInput, previousSelection;
    private TMP_FontAsset font;
    private TextMeshProUGUI heading, title, subtitle, body;
    private ScrapItemIcon icon;
    private UnityEngine.UI.Button close;
    private readonly List<UnityEngine.UI.Button> topics=new List<UnityEngine.UI.Button>();
    private readonly List<ScrapUpgradeItem> examples=new List<ScrapUpgradeItem>();
    private CursorLockMode previousLock;
    private bool previousCursor;
    private string automaticKey;
    private int openedFrame;
    private readonly Color ivory=ScrapUiTheme.Text, teal=ScrapUiTheme.Teal;
    public bool IsOpen => window && window.activeSelf;
    public static string HelpKey(ScrapUpgradeItem item)=>"SCRAP.ItemHelp.v1."+(item.kind==ScrapItemKind.Ability?"Ability."+item.ability:item.kind.ToString());

    private void Awake()
    {
        robot=GetComponent<ScrapRobotProgression>();modules=GetComponent<ScrapRobotModules>();
        // A player who already read an earlier component guide has completed the welcome.
        if(PlayerPrefs.GetInt(WelcomeKey,0)==0&&robot.Catalog.Any(i=>i&&PlayerPrefs.GetInt(HelpKey(i),0)!=0))
        {PlayerPrefs.SetInt(WelcomeKey,1);PlayerPrefs.Save();}
        robot.ItemAcquired+=OnAcquired;
    }
    private void OnAcquired(ScrapUpgradeItem item)
    {
        if(PlayerPrefs.GetInt(WelcomeKey,0)!=0||welcomeQueued)return;
        welcomeQueued=true;
        pending.Enqueue(item);
    }
    private void LateUpdate()
    {
        if(!ScrapWorkshopStory.BlocksInput&&!IsOpen&&pending.Count>0)
        {
            var item=pending.Dequeue();automaticKey=WelcomeKey;Open(item,true);
        }
    }
    private void Update()
    {
        if(IsOpen&&Time.frameCount>openedFrame&&ScrapInput.Available&&ScrapInput.Pressed(UnityEngine.InputSystem.Key.Escape))Dismiss();
    }
    public void ShowManual(ScrapUpgradeItem item)
    {
        if(IsOpen)return;
        automaticKey=null;
        Open(item?item:robot.Catalog.FirstOrDefault(i=>i),false);
    }
    private void Open(ScrapUpgradeItem item,bool first)
    {
        if(!window)Build();
        previousLock=Cursor.lockState;previousCursor=Cursor.visible;
        previousSelection=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
        if(!EventSystem.current){createdInput=new GameObject("SCRAP · Entrada ayuda",typeof(EventSystem),typeof(InputSystemUIInputModule));createdInput.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
        window.SetActive(true);openedFrame=Time.frameCount;
        if(first){PlayerPrefs.SetInt(WelcomeKey,1);PlayerPrefs.Save();}
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;modules.NotifyHelpChanged();
        heading.text=first?"Cómo usar tu nuevo objeto":"Ayuda de objetos";
        close.GetComponentInChildren<TextMeshProUGUI>().text=first?"Entendido":"Volver";
        Display(item);close.Select();
    }
    public void Dismiss()
    {
        if(!IsOpen)return;
        if(!string.IsNullOrEmpty(automaticKey))
        {
            PlayerPrefs.SetInt(automaticKey,1);PlayerPrefs.Save();automaticKey=null;
        }
        window.SetActive(false);modules.NotifyHelpChanged();
        Cursor.lockState=modules.PanelOpen?CursorLockMode.None:previousLock;Cursor.visible=modules.PanelOpen||previousCursor;
        if(EventSystem.current)EventSystem.current.SetSelectedGameObject(previousSelection&&previousSelection.activeInHierarchy?previousSelection:null);
        if(createdInput)Destroy(createdInput);
    }
    private RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var go=new GameObject(name,typeof(RectTransform));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
    }
    private TextMeshProUGUI Text(string name,Transform parent,string value,float x,float y,float w,float h,float size)
    {
        var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=ivory;t.raycastTarget=false;t.alignment=TextAlignmentOptions.MidlineLeft;t.gameObject.AddComponent<ScrapInputHintText>();return t;
    }
    private UnityEngine.UI.Button Button(string name,Transform parent,float x,float y,float w,float h,UnityEngine.Events.UnityAction callback)
    {
        var r=Rect(name,parent,x,y,w,h);var g=r.gameObject.AddComponent<ScrapHudGraphic>();g.shape=ScrapHudGraphic.Shape.Key;g.color=ScrapUiTheme.Alpha(ScrapUiTheme.Surface, 1);g.outline=ivory;g.accent=teal;g.details=false;
        var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=g;b.onClick.AddListener(callback);Text("Texto",r,name,0,0,w-24,h,h>=52?28:22).alignment=TextAlignmentOptions.Center;return b;
    }
    private void Build()
    {
        var hud=FindAnyObjectByType<ScrapBatteryHud>();font=hud.GetComponentInChildren<TextMeshProUGUI>(true).font;
        window=new GameObject("SCRAP · Ayuda de objetos",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));window.transform.SetParent(transform,false);
        var canvas=window.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
        ScrapUiTheme.ConfigureScale(window.GetComponent<UnityEngine.UI.CanvasScaler>());
        window.AddComponent<UnityEngine.UI.Image>().color=ScrapUiTheme.Alpha(ScrapUiTheme.Backdrop, .78f);
        var frame=Rect("Ficha",window.transform,0,0,1550,900).gameObject.AddComponent<ScrapHudGraphic>();frame.shape=ScrapHudGraphic.Shape.Frame;frame.cut=24;frame.color=ScrapUiTheme.Panel;frame.outline=ScrapUiTheme.Border;frame.accent=ScrapUiTheme.Amber;frame.raycastTarget=false;
        heading=Text("Encabezado",frame.transform,"",0,371,1430,66,46);
        icon=Rect("Icono",frame.transform,-470,263,100,100).gameObject.AddComponent<ScrapItemIcon>();icon.raycastTarget=false;
        title=Text("Título",frame.transform,"",278,266,874,58,38);
        subtitle=Text("Subtítulo",frame.transform,"",278,211,874,38,24);subtitle.color=teal;
        body=Text("Contenido",frame.transform,"",278,-70,874,500,25);body.alignment=TextAlignmentOptions.TopLeft;body.lineSpacing=9;
        body.spriteAsset=ScrapItemStatSprites.Asset;
        string[] names={"Fuerza","Velocidad","Batería","Eficiencia","Núcleo universal","Linterna","Salto asistido","Pulso eléctrico","Escudo","Impulsor evasivo","Cañón de chatarra","Rifle de arco","Emisor de energía","Carabina láser","Camuflaje óptico","Barrera desplegable"};
        for(int n=0;n<names.Length;n++)
        {
            int index=n;var example=n<5?robot.Catalog.FirstOrDefault(i=>i&&i.kind==(n==4?ScrapItemKind.AbilityCore:(ScrapItemKind)n)&&i.rarity==ScrapRarity.Common):robot.Catalog.FirstOrDefault(i=>i&&i.kind==ScrapItemKind.Ability&&i.ability==(ScrapAbility)(n-5));
            examples.Add(example);topics.Add(Button(names[n],frame.transform,-602+(n/8)*264,164-(n%8)*59,250,47,()=>Display(examples[index])));
        }
        Text("Volver a consultar",frame.transform,"Puedes abrir esta guía desde Inventario o Equipamiento.\nEsc  Cerrar",-95,-373,1000,72,22);
        close=Button("Entendido",frame.transform,580,-373,235,62,Dismiss);
        ScrapUiTheme.Apply(window);
        ScrapUiTheme.UseBodyText(body);
    }
    private void Display(ScrapUpgradeItem item)
    {
        if(!item)return;
        icon.item=item;icon.color=item.Tint;icon.SetVerticesDirty();title.text=item.kind==ScrapItemKind.Ability?item.displayName:item.kind==ScrapItemKind.AbilityCore?"Núcleo universal":new[]{"Fuerza / Actuadores","Velocidad / Servomotores","Capacidad / Celdas","Eficiencia / Circuitos"}[(int)item.kind];
        if (ScrapWeaponGuide.TryCreate(item, robot, out var weapon))
        {
            subtitle.text = "Nivel " + robot.Level(item.ability) + " de 5  ·  Equípala desde I o Tab";
            body.text = weapon.HelpText;
        }
        else
        {
            subtitle.text=item.kind==ScrapItemKind.Ability?"Habilidad · ocupa uno de tus dos espacios":"Consumible · mejora permanente durante la partida";
            body.text = ItemHelp(item);
        }
        for(int i=0;i<topics.Count;i++){bool active=examples[i]&&(examples[i].kind==item.kind&&(item.kind!=ScrapItemKind.Ability||examples[i].ability==item.ability));var g=topics[i].GetComponent<ScrapHudGraphic>();g.outline=active?teal:ivory;g.SetVerticesDirty();}
    }

    private string ItemHelp(ScrapUpgradeItem item)
    {
        if (item.kind == ScrapItemKind.Ability)
        {
            var details = ScrapItemStatSprites.Utility(item, modules);
            string controls = item.ability switch
            {
                ScrapAbility.Flashlight => "Pulsa F para encender o apagar la linterna.",
                ScrapAbility.JumpAssist => "Pulsa Espacio estando de pie y en el suelo.",
                _ => "Usa Q para el primer espacio y C para el segundo."
            };
            string improvement = item.ability == ScrapAbility.DeployableBarrier
                ? "Cada nivel con un núcleo añade 2 s y 10 puntos por panel."
                : "Usa un núcleo universal para subir de nivel la habilidad.";
            return "<b>Qué hace</b>\n" + details.Summary + "\n\n" + details.Rows +
                "\n\n<b>Cómo usarlo</b>\nEquípalo desde I o Tab. " + controls +
                "\n\n<b>Cómo mejorarlo</b>\n" + improvement;
        }

        string content;
        switch(item.kind)
        {
            case ScrapItemKind.Strength:content="<b>PARA QUÉ SIRVE</b>\nMejora la rapidez al empujar cajas. La placa de presión sigue funcionando igual.\n\n<b>CÓMO USARLO</b>\nI → selecciona el actuador → Preparar instalación → Confirmar intento. No ocupa espacios de habilidades.";break;
            case ScrapItemKind.Speed:content="<b>PARA QUÉ SIRVE</b>\nAumenta la velocidad al caminar, correr y moverte agachado.\n\n<b>CÓMO USARLO</b>\nSelecciona el servomotor en I y confirma la instalación. La bonificación se acumula hasta +50 %. No ocupa espacios de habilidades.";break;
            case ScrapItemKind.Capacity:content="<b>PARA QUÉ SIRVE</b>\nAmplía la capacidad máxima de batería, hasta 200 unidades.\n\n<b>CÓMO USARLO</b>\nInstala la celda desde I. Después busca una estación y pulsa E para recargar: la capacidad adicional no llega llena.";break;
            case ScrapItemKind.Efficiency:content="<b>PARA QUÉ SIRVE</b>\nReduce el gasto al desplazarte y usar habilidades, hasta un 50 % de ahorro. Los costes fijos de abrir atajos se mantienen.\n\n<b>CÓMO USARLO</b>\nSelecciona el circuito en I y confirma su instalación. Se aplica automáticamente al acertar.";break;
            case ScrapItemKind.AbilityCore:content="<b>PARA QUÉ SIRVE</b>\nSube un nivel de una habilidad recuperada, hasta nivel 5. Es el mismo consumible para todas las habilidades.\n\n<b>CÓMO USARLO</b>\nI → núcleo → pulsa Cambiar módulo destino y elige la habilidad → revisa probabilidad → Preparar → Confirmar. La habilidad debe estar recuperada; no necesita estar equipada.";break;
            default:return item.description;
        }
        content=content.Insert(content.IndexOf('\n')+1,ScrapItemStatSprites.ForKind(item.kind));
        content+="\n\n<b>RIESGO DE INSTALACIÓN</b>\n"+ScrapItemStatSprites.Icon("chance")+"Éxito por rareza: 60 / 70 / 80 / 90 / 95 %. Se consume una pieza incluso al fallar. Cada fallo añade 10 puntos al siguiente intento (máx. 95 %). Las mejoras anteriores se conservan.";
        return content.Replace("PARA QUÉ SIRVE","Qué hace")
            .Replace("CÓMO USARLO","Cómo usarlo")
            .Replace("RIESGO DE INSTALACIÓN","Qué pasa si falla");
    }
    private void OnDisable()
    {
        if(!IsOpen)return;window.SetActive(false);Cursor.lockState=previousLock;Cursor.visible=previousCursor;
        if(createdInput)Destroy(createdInput);
    }
    private void OnDestroy(){if(robot)robot.ItemAcquired-=OnAcquired;if(createdInput)Destroy(createdInput);}
}

