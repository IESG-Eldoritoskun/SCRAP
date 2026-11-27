using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public sealed class ScrapUpgradeView : MonoBehaviour
{
    private sealed class Cell
    {
        public UnityEngine.UI.Button button;
        public ScrapHudGraphic frame;
        public UnityEngine.UI.RawImage model;
        public UnityEngine.UI.Image rarityStripe;
        public TextMeshProUGUI name, quantity, rarity, equipped;
    }
    private ScrapRobotModules modules;
    private ScrapRobotProgression robot;
    private GameObject window, input, targetRow;
    private GameObject inventoryArea,equipmentArea;
    private ScrapRobotPreview robotPreview;
    private TextMeshProUGUI equipmentStats,equipmentSpeed,equipmentBattery,equipmentEfficiency,equipmentFeedback;
    private readonly List<Cell> abilitySlots=new List<Cell>();
    private readonly List<Cell> abilityCards=new List<Cell>();
    private TMP_FontAsset font;
    private TextMeshProUGUI heading, stats, slots, selectedName, selectedRarity, description, bonus, risk, feedback, actionText, pageText, categoryText;
    private UnityEngine.UI.RawImage preview;
    private ScrapItemModelPreview itemModels;
    private UnityEngine.UI.Graphic[] panelGraphics;
    private UnityEngine.UI.Button action;
    private readonly List<Cell> cells=new List<Cell>();
    private readonly List<UnityEngine.UI.Button> filters=new List<UnityEngine.UI.Button>();
    private ScrapUpgradeItem selected;
    private ScrapAbility target;
    private int page, filter;
    private bool armed;
    private readonly Color ivory=ScrapUiTheme.Text, teal=ScrapUiTheme.Leaf, muted=ScrapUiTheme.Muted;
    private const int PageSize=20;
    public void Show(bool open,bool inventory)
    {
        if(!window&&open)Build();if(!window)return;
        window.SetActive(open);armed=false;
        inventoryArea.SetActive(inventory);equipmentArea.SetActive(!inventory);stats.gameObject.SetActive(inventory);
        robotPreview.SetVisible(open&&!inventory);
        if(open)
        {
            heading.text=inventory?"Inventario / Componentes":"Robot / Equipamiento";
            if(!EventSystem.current){input=new GameObject("SCRAP · Entrada mejoras",typeof(EventSystem),typeof(InputSystemUIInputModule));input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
            Refresh();
        }
        else if(input)Destroy(input);
    }
    private RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var go=new GameObject(name,typeof(RectTransform));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
    }
    private TextMeshProUGUI Text(string name,Transform parent,string value,float x,float y,float w,float h,float size=20)
    {
        var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=size;t.text=value;t.color=ivory;t.raycastTarget=false;t.alignment=TextAlignmentOptions.MidlineLeft;return t;
    }
    private UnityEngine.UI.Button Button(string name,Transform parent,string value,float x,float y,float w,float h,UnityEngine.Events.UnityAction callback)
    {
        var r=Rect(name,parent,x,y,w,h);var g=r.gameObject.AddComponent<ScrapHudGraphic>();g.shape=ScrapHudGraphic.Shape.Frame;g.cut=9;g.color=ScrapUiTheme.Alpha(ScrapUiTheme.Surface, 1);g.outline=ScrapUiTheme.Alpha(ScrapUiTheme.Muted, .45f);g.accent=teal;g.details=false;
        var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=g;b.transition=UnityEngine.UI.Selectable.Transition.None;b.onClick.AddListener(callback);
        if(!string.IsNullOrEmpty(value))Text("Label",r,value,0,0,w-18,h,17).alignment=TextAlignmentOptions.Center;return b;
    }
    private void Rule(Transform parent,float x,float y,float w,float h)
    {
        var image=Rect("Separador",parent,x,y,w,h).gameObject.AddComponent<UnityEngine.UI.Image>();image.color=ScrapUiTheme.Alpha(ScrapUiTheme.Muted, .2f);image.raycastTarget=false;
    }
    private void Build()
    {
        modules=GetComponent<ScrapRobotModules>();robot=GetComponent<ScrapRobotProgression>();
        itemModels=gameObject.AddComponent<ScrapItemModelPreview>();
        var hud=FindAnyObjectByType<ScrapBatteryHud>();font=hud.GetComponentInChildren<TextMeshProUGUI>(true).font;
        window=new GameObject("SCRAP · Inventario visual",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));window.transform.SetParent(transform,false);
        var c=window.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=70;
        var sc=window.GetComponent<UnityEngine.UI.CanvasScaler>();sc.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1920,1080);sc.matchWidthOrHeight=.5f;
        window.AddComponent<UnityEngine.UI.Image>().color=ScrapUiTheme.Alpha(ScrapUiTheme.Panel, 1);
        var frame=Rect("Marco",window.transform,0,0,1740,940).gameObject.AddComponent<ScrapHudGraphic>();frame.shape=ScrapHudGraphic.Shape.Frame;frame.cut=24;frame.color=ScrapUiTheme.Alpha(ScrapUiTheme.Panel, 1);frame.outline=ivory;frame.accent=teal;frame.raycastTarget=false;
        var root=frame.transform;
        heading=Text("Título",root,"",-180,412,1280,55,30);
        Button("Ayuda de objetos",root,"?  AYUDA",570,412,170,46,()=>GetComponent<ScrapItemHelpView>().ShowManual(selected));
        Button("Cerrar",root,"CERRAR",750,412,150,46,()=>modules.SetPanelOpen(false));
        stats=Text("Estado",root,"",-295,358,1070,40,17);stats.color=muted;
        Rule(root,0,328,1640,1);Rule(root,253,-25,1,680);
        categoryText=Text("Categoría",root,"",-245,300,870,36,18);categoryText.color=teal;
        string[] names={"TODOS","HABILIDADES","MEJORAS","NÚCLEOS","FUERZA","VELOCIDAD","BATERÍA","EFICIENCIA"};
        for(int i=0;i<names.Length;i++){int f=i;filters.Add(Button(names[i],root,names[i],-760,250-i*66,140,52,()=>{filter=f;page=0;selected=null;armed=false;Refresh();}));}
        for(int i=0;i<PageSize;i++)
        {
            int index=i;var b=Button("Casilla "+i,root,"",-590+(i%5)*170,205-(i/5)*153,160,144,()=>Select(index));
            var cell=new Cell{button=b,frame=b.GetComponent<ScrapHudGraphic>()};
            cell.model=Rect("Modelo del objeto",b.transform,0,17,100,100).gameObject.AddComponent<UnityEngine.UI.RawImage>();cell.model.raycastTarget=false;
            cell.rarityStripe=Rect("Color de rareza",b.transform,0,70,140,3).gameObject.AddComponent<UnityEngine.UI.Image>();cell.rarityStripe.raycastTarget=false;
            cell.name=Text("Nombre",b.transform,"",0,-33,148,34,14);cell.name.alignment=TextAlignmentOptions.Center;cell.name.enableAutoSizing=true;cell.name.fontSizeMin=14;cell.name.fontSizeMax=14;
            cell.quantity=Text("Cantidad",b.transform,"",42,55,62,23,16);cell.quantity.alignment=TextAlignmentOptions.Right;
            cell.rarity=Text("Rareza",b.transform,"",0,-62,142,20,14);cell.rarity.alignment=TextAlignmentOptions.Center;
            cell.equipped=Text("Equipada",b.transform,"",-22,55,100,23,10);cell.equipped.color=teal;cells.Add(cell);
        }
        slots=Text("Habilidades equipadas",root,"",-250,-367,900,55,17);slots.color=teal;
        Button("Anterior",root,"<",-630,-414,76,38,()=>{page=Mathf.Max(0,page-1);armed=false;Refresh();});
        pageText=Text("Página",root,"",-250,-414,560,34,16);pageText.alignment=TextAlignmentOptions.Center;pageText.color=muted;
        Button("Siguiente",root,">",130,-414,76,38,()=>{page=Mathf.Min(Mathf.Max(0,(Items().Count-1)/PageSize),page+1);armed=false;Refresh();});
        selectedName=Text("Objeto seleccionado",root,"",540,296,530,46,25);selectedName.enableAutoSizing=true;selectedName.fontSizeMin=18;selectedName.fontSizeMax=25;
        selectedRarity=Text("Rareza seleccionada",root,"",540,261,530,26,15);
        preview=Rect("Vista ampliada",root,540,165,180,180).gameObject.AddComponent<UnityEngine.UI.RawImage>();preview.raycastTarget=false;
        description=Text("Descripción",root,"",540,5,530,132,19);
        bonus=Text("Bonificación",root,"",540,-88,530,38,22);bonus.color=teal;
        risk=Text("Probabilidad",root,"",540,-151,530,74,17);
        targetRow=Rect("Destino del núcleo",root,540,-218,530,42).gameObject;
        Button("Elegir destino",targetRow.transform,"CAMBIAR MÓDULO DESTINO >",0,0,530,40,CycleTarget);
        action=Button("Aplicar",root,"SELECCIONA UN OBJETO",540,-283,530,56,Act);actionText=action.GetComponentInChildren<TextMeshProUGUI>();
        feedback=Text("Resultado",root,"",540,-370,530,100,17);feedback.color=teal;
        Text("Ayuda",root,"I · Inventario     TAB · Mejoras     M · Mapa     ESC · Cerrar",0,-450,1640,28,15).color=muted;
        inventoryArea=Rect("Inventario",root,0,0,1740,940).gameObject;
        foreach(var child in root.Cast<Transform>().ToArray())
        {
            if(child==inventoryArea.transform||new[]{"Título","Ayuda de objetos","Cerrar","Estado","Ayuda"}.Contains(child.name))continue;
            if(child.name=="Separador"&&Mathf.Approximately(((RectTransform)child).anchoredPosition.y,328))continue;
            child.SetParent(inventoryArea.transform,false);
        }
        BuildEquipment(root);
        panelGraphics=window.GetComponentsInChildren<UnityEngine.UI.Graphic>(true);
        robot.Changed+=Refresh;
        ScrapUiTheme.Apply(window);
    }
    private void BuildEquipment(Transform root)
    {
        equipmentArea=Rect("Equipamiento",root,0,0,1740,940).gameObject;
        var area=equipmentArea.transform;
        var stage=Rect("Placa del robot",area,-420,-30,500,660).gameObject.AddComponent<ScrapHudGraphic>();
        stage.shape=ScrapHudGraphic.Shape.Frame;stage.color=ScrapUiTheme.Alpha(ScrapUiTheme.Surface,.8f);stage.outline=ScrapUiTheme.Alpha(ScrapUiTheme.Border,.4f);stage.details=false;stage.raycastTarget=false;
        var statsPanel=Rect("Placa de estadísticas",area,440,175,650,270).gameObject.AddComponent<ScrapHudGraphic>();
        statsPanel.shape=ScrapHudGraphic.Shape.Frame;statsPanel.color=ScrapUiTheme.Alpha(ScrapUiTheme.Surface,.65f);statsPanel.outline=ScrapUiTheme.Alpha(ScrapUiTheme.Border,.35f);statsPanel.details=false;statsPanel.raycastTarget=false;
        Text("Modelo título",area,"UNIDAD SCRAP",-420,276,470,40,24).alignment=TextAlignmentOptions.Center;
        var portrait=Rect("Retrato del robot",area,-420,-55,406,570).gameObject.AddComponent<UnityEngine.UI.RawImage>();portrait.raycastTarget=false;
        robotPreview=gameObject.AddComponent<ScrapRobotPreview>();robotPreview.Initialize(portrait,GetComponentInChildren<Animator>());
        Text("Ranuras título",area,"DOS ESPACIOS / CUALQUIER HABILIDAD",-420,-376,760,36,18).alignment=TextAlignmentOptions.Center;
        for(int i=0;i<2;i++)
        {
            int slot=i;var b=Button("Espacio "+(i+1),area,"",i==0?-740:-100,45,150,170,()=>RemoveSlot(slot));
            var cell=new Cell{button=b,frame=b.GetComponent<ScrapHudGraphic>()};
            cell.model=Rect("Modelo del objeto",b.transform,0,29,100,100).gameObject.AddComponent<UnityEngine.UI.RawImage>();cell.model.raycastTarget=false;
            cell.rarityStripe=Rect("Color de rareza",b.transform,0,81,130,3).gameObject.AddComponent<UnityEngine.UI.Image>();cell.rarityStripe.raycastTarget=false;
            cell.name=Text("Nombre",b.transform,"",0,-38,140,38,14);cell.name.alignment=TextAlignmentOptions.Center;cell.name.enableAutoSizing=true;cell.name.fontSizeMin=14;cell.name.fontSizeMax=14;
            cell.rarity=Text("Rareza",b.transform,"",0,-72,138,22,14);cell.rarity.alignment=TextAlignmentOptions.Center;abilitySlots.Add(cell);
        }
        Text("Estadísticas título",area,"Estadísticas del robot",440,275,600,40,25).color=teal;
        Text("Fuerza etiqueta",area,"FUERZA",275,225,270,22,16).color=muted;
        equipmentStats=Text("Fuerza valor",area,"",275,195,270,40,30);
        Text("Fuerza detalle",area,"Empuje de cajas",275,164,270,20,15).color=muted;
        Text("Velocidad etiqueta",area,"VELOCIDAD",595,225,270,22,16).color=muted;
        equipmentSpeed=Text("Velocidad valor",area,"",595,195,270,40,30);
        Text("Velocidad detalle",area,"Desplazamiento",595,164,270,20,15).color=muted;
        Text("Batería etiqueta",area,"BATERÍA",275,125,270,22,16).color=muted;
        equipmentBattery=Text("Batería valor",area,"",275,95,270,40,30);
        Text("Batería detalle",area,"Energía disponible",275,64,270,20,15).color=muted;
        Text("Eficiencia etiqueta",area,"EFICIENCIA",595,125,270,22,16).color=muted;
        equipmentEfficiency=Text("Eficiencia valor",area,"",595,95,270,40,30);
        Text("Eficiencia detalle",area,"Ahorro de energía",595,64,270,20,15).color=muted;
        Text("Habilidades título",area,"Módulos de habilidad",440,0,610,40,24).color=teal;
        foreach(ScrapAbility ability in System.Enum.GetValues(typeof(ScrapAbility)))
        {
            var captured=ability;
            var button=Button("Módulo "+ability,area,"",290+(abilityCards.Count%2)*300,-65-(abilityCards.Count/2)*56,290,54,()=>Toggle(captured));
            var cell=new Cell{button=button,frame=button.GetComponent<ScrapHudGraphic>()};
            cell.model=Rect("Modelo del objeto",button.transform,-115,0,52,52).gameObject.AddComponent<UnityEngine.UI.RawImage>();cell.model.raycastTarget=false;
            cell.name=Text("Label",button.transform,"",29,9,218,28,13);cell.name.enableAutoSizing=true;cell.name.fontSizeMin=10;cell.name.fontSizeMax=13;
            cell.rarity=Text("Rareza y estado",button.transform,"",29,-15,218,20,10);abilityCards.Add(cell);
        }
        equipmentFeedback=Text("Aviso equipamiento",area,"",440,-390,610,24,15);equipmentFeedback.color=teal;
        Button("Abrir inventario",area,"I / INVENTARIO Y MEJORAS",440,-424,610,38,()=>modules.SetInventoryOpen(true));
    }
    private void CycleTarget(){var owned=robot.Catalog.Where(i=>i&&i.kind==ScrapItemKind.Ability&&robot.Owns(i.ability)).Select(i=>i.ability).Distinct().ToArray();if(owned.Length==0)return;target=owned[(System.Array.IndexOf(owned,target)+1)%owned.Length];armed=false;Refresh();}
    private void Toggle(ScrapAbility ability)
    {if(ability==ScrapAbility.Flashlight)modules.ToggleEquipped();else robot.ToggleAbility(ability);Refresh();}
    private void RemoveSlot(int slot)
    {if(slot<robot.Equipped.Count)Toggle(robot.Equipped[slot]);}
    private void UpdateEquipment()
    {
        if(!equipmentStats)return;
        var battery=GetComponent<ScrapBattery>();
        equipmentStats.text=(robot.StrengthMultiplier*100).ToString("0.#")+" %";
        equipmentSpeed.text=(robot.SpeedMultiplier*100).ToString("0.#")+" %";
        equipmentBattery.text=battery.Energy.ToString("0")+" / "+battery.Capacity.ToString("0.#");
        equipmentEfficiency.text=robot.Efficiency.ToString("0.#")+" %";
        equipmentFeedback.text=robot.Feedback;
        for(int i=0;i<abilitySlots.Count;i++)
        {
            var cell=abilitySlots[i];bool occupied=i<robot.Equipped.Count;cell.button.interactable=occupied;cell.model.gameObject.SetActive(occupied);cell.rarityStripe.gameObject.SetActive(occupied);cell.rarity.text="";
            cell.frame.outline=occupied?teal:muted;
            if(!occupied){cell.name.text="ESPACIO "+(i+1)+"\nVACÍO";cell.frame.accent=muted;cell.frame.SetVerticesDirty();continue;}
            var ability=robot.Equipped[i];var item=robot.Catalog.First(a=>a&&a.kind==ScrapItemKind.Ability&&a.ability==ability);
            cell.model.texture=itemModels.GetTexture(item);cell.model.color=Color.white;cell.rarityStripe.color=item.Tint;cell.rarity.text=item.RarityName;cell.rarity.color=item.Tint;cell.frame.outline=item.Tint;cell.frame.accent=item.Tint;cell.frame.SetVerticesDirty();cell.name.text=ScrapRobotProgression.AbilityName(ability).ToUpperInvariant()+"\nNv. "+robot.Level(ability)+" · RETIRAR";
        }
        for(int i=0;i<abilityCards.Count;i++)
        {
            var ability=(ScrapAbility)i;bool owned=robot.Owns(ability);var cell=abilityCards[i];cell.button.interactable=owned;
            var item=robot.Catalog.FirstOrDefault(a=>a&&a.kind==ScrapItemKind.Ability&&a.ability==ability);
            cell.model.gameObject.SetActive(owned&&item);cell.model.texture=owned?itemModels.GetTexture(item):null;
            cell.name.text=ScrapRobotProgression.AbilityName(ability);cell.name.color=owned?ivory:muted;
            cell.rarity.text=owned?item.RarityName+" · "+(robot.IsEquipped(ability)?"Equipado":"Nv. "+robot.Level(ability)):"No recuperado";
            cell.rarity.color=owned?item.Tint:muted;cell.frame.outline=owned?item.Tint:new Color(muted.r,muted.g,muted.b,.25f);cell.frame.accent=owned?item.Tint:muted;cell.frame.SetVerticesDirty();
        }
    }
    private bool Matches(ScrapUpgradeItem item)
    {
        switch(filter){case 1:return item.kind==ScrapItemKind.Ability;case 2:return item.kind<=ScrapItemKind.Efficiency;case 3:return item.kind==ScrapItemKind.AbilityCore;case 4:return item.kind==ScrapItemKind.Strength;case 5:return item.kind==ScrapItemKind.Speed;case 6:return item.kind==ScrapItemKind.Capacity;case 7:return item.kind==ScrapItemKind.Efficiency;default:return true;}
    }
    private List<ScrapRobotProgression.Stack> Items()=>robot.Inventory.Where(s=>s.item&&s.count>0&&Matches(s.item)).OrderBy(s=>s.item.kind).ThenByDescending(s=>s.item.rarity).ToList();
    private void Select(int index){var items=Items();int i=page*PageSize+index;if(i<items.Count){selected=items[i].item;armed=false;Refresh();}}
    private void Act()
    {
        if(!selected)return;
        if(selected.kind==ScrapItemKind.Ability){if(selected.ability==ScrapAbility.Flashlight)modules.ToggleEquipped();else robot.ToggleAbility(selected.ability);}
        else if(!armed){armed=true;Refresh();return;}
        else {armed=false;robot.TryInstall(selected,target);}
        Refresh();
    }
    private void Update(){if(window&&window.activeSelf)UpdateStats();}
    private void LateUpdate()
    {
        if(!window||!window.activeSelf||panelGraphics==null)return;
        // The animated portrait renders to a texture; keep the screen Canvas batches
        // current when URP switches between the portrait and the gameplay camera.
        foreach(var graphic in panelGraphics)if(graphic&&graphic.isActiveAndEnabled)graphic.SetAllDirty();
    }
    private void UpdateStats()
    {
        UpdateEquipment();
        var b=GetComponent<ScrapBattery>();
        stats.text="FUERZA "+(robot.StrengthMultiplier*100).ToString("0.#")+" %    /    VELOCIDAD "+(robot.SpeedMultiplier*100).ToString("0.#")+" %    /    BATERÍA "+b.Energy.ToString("0")+"/"+b.Capacity.ToString("0.#")+"    /    EFICIENCIA "+robot.Efficiency.ToString("0.#")+" %";
        slots.text="HABILIDADES "+robot.Equipped.Count+" / 2   ·   "+(robot.Equipped.Count==0?"Sin módulos equipados":string.Join("   |   ",robot.Equipped.Select(a=>ScrapRobotProgression.AbilityName(a)+" · Nv. "+robot.Level(a))));
    }
    private void Refresh()
    {
        if(!window)return;UpdateStats();var items=Items();page=Mathf.Clamp(page,0,Mathf.Max(0,(items.Count-1)/PageSize));
        if(!selected||!items.Any(s=>s.item==selected)){selected=items.Count>0?items[page*PageSize].item:null;armed=false;}
        for(int i=0;i<PageSize;i++)
        {
            int n=page*PageSize+i;var cell=cells[i];bool populated=n<items.Count;
            cell.button.interactable=populated;cell.model.gameObject.SetActive(populated);cell.rarityStripe.gameObject.SetActive(populated);cell.quantity.text=cell.name.text=cell.rarity.text=cell.equipped.text="";
            cell.frame.outline=ScrapUiTheme.Alpha(ScrapUiTheme.Muted, populated?.28f:.10f);cell.frame.color=ScrapUiTheme.Alpha(ScrapUiTheme.Surface, populated?1:.4f);cell.frame.details=false;
            if(!populated)continue;
            var stack=items[n];var item=stack.item;bool active=selected==item;
            cell.model.texture=itemModels.GetTexture(item);cell.model.color=cell.model.texture?Color.white:Color.clear;
            cell.name.text=item.displayName;cell.quantity.text="×"+stack.count;cell.rarity.text=item.RarityName;cell.rarity.color=item.Tint;
            cell.equipped.text=item.kind==ScrapItemKind.Ability&&robot.IsEquipped(item.ability)?"EQUIPADA":"";
            cell.rarityStripe.color=item.Tint;cell.frame.outline=item.Tint;cell.frame.accent=active?teal:item.Tint;cell.frame.details=active;cell.frame.color=Color.Lerp(ScrapUiTheme.Alpha(ScrapUiTheme.Surface, 1),item.Tint,active?.16f:.055f);cell.frame.SetVerticesDirty();
        }
        for(int i=0;i<filters.Count;i++){var g=filters[i].GetComponent<ScrapHudGraphic>();g.outline=i==filter?teal:ScrapUiTheme.Alpha(ScrapUiTheme.Muted, .3f);filters[i].GetComponentInChildren<TextMeshProUGUI>().color=i==filter?teal:ivory;g.SetVerticesDirty();}
        int count=items.Sum(s=>s.count);categoryText.text=new[]{"TODOS LOS OBJETOS","HABILIDADES EQUIPABLES","MEJORAS PERMANENTES","NÚCLEOS UNIVERSALES","FUERZA","VELOCIDAD","CAPACIDAD DE BATERÍA","EFICIENCIA"}[filter]+"   /   "+count+" UNIDADES";
        pageText.text="PÁGINA "+(page+1)+" / "+Mathf.Max(1,(items.Count+PageSize-1)/PageSize)+"    ·    ORDEN: TIPO / RAREZA";
        feedback.text=robot.Feedback;
        preview.gameObject.SetActive(selected);targetRow.SetActive(selected&&selected.kind==ScrapItemKind.AbilityCore);
        if(!selected){selectedName.text=filter==0?"INVENTARIO VACÍO":"SIN OBJETOS EN ESTA CATEGORÍA";selectedRarity.text="";description.text="Recoge componentes en la fábrica con E. Selecciona una casilla para ver su función y sus características.";bonus.text=risk.text="";action.interactable=false;actionText.text="SELECCIONA UN OBJETO";return;}
        bool ability=selected.kind==ScrapItemKind.Ability;
        selectedName.text=selected.displayName;selectedRarity.text=selected.RarityName+"   /   "+robot.Count(selected)+" DISPONIBLES";selectedRarity.color=selected.Tint;
        preview.texture=itemModels.GetTexture(selected);preview.color=preview.texture?Color.white:Color.clear;
        description.text=selected.description;
        bonus.text=ability?"NIVEL "+robot.Level(selected.ability)+" / 5":selected.BonusText;
        if(ability)
        {
            risk.text="Equipar y retirar es seguro. Ocupa 1 de los 2 espacios.\nMejora esta habilidad con núcleos universales.";
            action.interactable=robot.Owns(selected.ability);actionText.text=robot.IsEquipped(selected.ability)?"RETIRAR / CONSERVAR EN INVENTARIO":"EQUIPAR HABILIDAD";
        }
        else
        {
            risk.text="ÉXITO "+(robot.Chance(selected)*100).ToString("0")+" %"+(selected.kind==ScrapItemKind.AbilityCore?" · "+ScrapRobotProgression.AbilityName(target).ToUpperInvariant():"")+"\nConsume 1 pieza también al fallar.\n"+(armed?"Confirma para realizar el intento.":"Las mejoras previas se conservan.");
            action.interactable=robot.CanUse(selected,target);actionText.text=armed?"CONFIRMAR INTENTO":"PREPARAR INSTALACIÓN";
        }
    }
    private void OnDestroy(){if(robot)robot.Changed-=Refresh;if(input)Destroy(input);}
}
