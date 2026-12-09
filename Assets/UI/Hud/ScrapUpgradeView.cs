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
    private TextMeshProUGUI characteristics;
    private ScrapItemModelPreview itemModels;
    private UnityEngine.UI.Graphic[] panelGraphics;
    private UnityEngine.UI.Button action;
    private readonly List<Cell> cells=new List<Cell>();
    private readonly List<UnityEngine.UI.Button> filters=new List<UnityEngine.UI.Button>();
    private UnityEngine.UI.Button usableTab, equipmentTab;
    private TextMeshProUGUI inputHint;
    private static readonly string[] UsableFilters = { "Todos", "Mejoras", "Núcleos", "Fuerza", "Velocidad", "Batería", "Eficiencia" };
    private static readonly string[] EquipmentFilters = { "Todos", "Armas", "Módulos" };
    private bool equipmentItems;
    private ScrapUpgradeItem selected;
    private ScrapAbility target;
    private int page, filter;
    private bool armed;
    private readonly Color ivory=ScrapUiTheme.Text, teal=ScrapUiTheme.Teal, muted=ScrapUiTheme.Muted;
    private const int InventoryColumns = 4;
    private const int PageSize = 16;
    public void Show(bool open,bool inventory)
    {
        if(!window&&open)Build();if(!window)return;
        window.SetActive(open);armed=false;
        inventoryArea.SetActive(inventory);equipmentArea.SetActive(!inventory);stats.gameObject.SetActive(inventory);
        robotPreview.SetVisible(open&&!inventory);
        if(open)
        {
            heading.text=inventory?"Inventario":"Equipamiento del robot";
            if(!EventSystem.current){input=new GameObject("SCRAP · Entrada mejoras",typeof(EventSystem),typeof(InputSystemUIInputModule));input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
            Refresh();
            var first = inventory ? cells.FirstOrDefault(c=>c.button.interactable) : abilityCards.FirstOrDefault(c=>c.button.interactable);
            if(first!=null)first.button.Select(); else (inventory?usableTab:equipmentTab).Select();
        }
        else if (input)
        {
            input.SetActive(false);
            Destroy(input);
            input = null;
        }
    }
    private RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var go=new GameObject(name,typeof(RectTransform));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
    }
    private TextMeshProUGUI Text(string name,Transform parent,string value,float x,float y,float w,float h,float size=20)
    {
        var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=size;t.text=value;t.color=ivory;t.raycastTarget=false;t.alignment=TextAlignmentOptions.MidlineLeft;t.gameObject.AddComponent<ScrapInputHintText>();return t;
    }
    private UnityEngine.UI.Button Button(string name,Transform parent,string value,float x,float y,float w,float h,UnityEngine.Events.UnityAction callback)
    {
        var r=Rect(name,parent,x,y,w,h);var g=r.gameObject.AddComponent<ScrapHudGraphic>();g.shape=ScrapHudGraphic.Shape.Frame;g.cut=9;g.color=ScrapUiTheme.Alpha(ScrapUiTheme.Surface, 1);g.outline=ScrapUiTheme.Alpha(ScrapUiTheme.Muted, .45f);g.accent=teal;g.details=false;
        var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=g;b.transition=UnityEngine.UI.Selectable.Transition.None;b.onClick.AddListener(callback);
        if(!string.IsNullOrEmpty(value))Text("Label",r,value,0,0,w-18,h,w>=300?27:22).alignment=TextAlignmentOptions.Center;return b;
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
        ScrapUiTheme.ConfigureScale(window.GetComponent<UnityEngine.UI.CanvasScaler>());
        window.AddComponent<UnityEngine.UI.Image>().color=ScrapUiTheme.Alpha(ScrapUiTheme.Backdrop, .90f);
        var frame=Rect("Marco",window.transform,0,0,1740,940).gameObject.AddComponent<ScrapHudGraphic>();frame.shape=ScrapHudGraphic.Shape.Frame;frame.cut=24;frame.color=ScrapUiTheme.Panel;frame.outline=ScrapUiTheme.Border;frame.accent=ScrapUiTheme.Amber;frame.raycastTarget=false;
        var root=frame.transform;
        heading=Text("Título",root,"",-180,410,1280,70,48);
        Button("Ayuda de objetos",root,"Ayuda",570,410,170,56,()=>GetComponent<ScrapItemHelpView>().ShowManual(selected));
        Button("Cerrar",root,"Cerrar",750,410,150,56,()=>modules.SetPanelOpen(false));
        stats=Text("Estado",root,"Elige un objeto para ver qué hace.",-295,356,1070,40,24);stats.color=muted;
        Rule(root,0,328,1640,1);Rule(root,253,-25,1,680);
        categoryText=Text("Cantidad de objetos",root,"",-760,301,145,40,23);
        categoryText.alignment=TextAlignmentOptions.Center;
        categoryText.color=teal;
        usableTab=Button("Objetos utilizables",root,"Objetos utilizables",-446,302,414,44,()=>ChooseSection(false));
        equipmentTab=Button("Armas y equipo",root,"Armas y equipo",-4,302,414,44,()=>ChooseSection(true));
        for (int i=0;i<UsableFilters.Length;i++)
        {
            int index=i;
            filters.Add(Button("Filtro "+(i+1),root,UsableFilters[i],-760,250-i*66,140,52,()=>ChooseFilter(index)));
        }
        for(int i=0;i<PageSize;i++)
        {
            int index=i;var b=Button("Casilla "+i,root,"",-552+(i%InventoryColumns)*224,205-(i/InventoryColumns)*153,206,138,()=>Select(index));
            var cell=new Cell{button=b,frame=b.GetComponent<ScrapHudGraphic>()};
            cell.model=Rect("Modelo del objeto",b.transform,0,27,75,75).gameObject.AddComponent<UnityEngine.UI.RawImage>();cell.model.raycastTarget=false;
            cell.rarityStripe=Rect("Color de rareza",b.transform,0,66,182,3).gameObject.AddComponent<UnityEngine.UI.Image>();cell.rarityStripe.raycastTarget=false;
            cell.name=Text("Nombre",b.transform,"",0,-23,186,52,23);cell.name.alignment=TextAlignmentOptions.Center;cell.name.enableAutoSizing=true;cell.name.fontSizeMin=19;cell.name.fontSizeMax=23;
            cell.quantity=Text("Cantidad",b.transform,"",57,49,65,31,22);cell.quantity.alignment=TextAlignmentOptions.Right;
            cell.rarity=Text("Rareza",b.transform,"",0,-55,178,24,18);cell.rarity.alignment=TextAlignmentOptions.Center;
            cell.equipped=Text("Equipada",b.transform,"",-45,49,92,31,16);cell.equipped.color=teal;cells.Add(cell);
        }
        slots=Text("Habilidades equipadas",root,"",-245,-360,870,47,22);slots.color=teal;
        Button("Anterior",root,"Anterior",-590,-406,145,48,()=>ChangePage(-1));
        pageText=Text("Página",root,"",-250,-406,460,45,22);pageText.alignment=TextAlignmentOptions.Center;pageText.color=muted;
        Button("Siguiente",root,"Siguiente",140,-406,145,48,()=>ChangePage(1));
        selectedName=Text("Objeto seleccionado",root,"",490,293,430,60,36);selectedName.enableAutoSizing=true;selectedName.fontSizeMin=27;selectedName.fontSizeMax=36;
        selectedRarity=Text("Rareza seleccionada",root,"",490,240,430,36,22);
        preview=Rect("Vista ampliada",root,757,267,96,88).gameObject.AddComponent<UnityEngine.UI.RawImage>();preview.raycastTarget=false;
        description=Text("Descripción",root,"",540,114,530,192,24);description.alignment=TextAlignmentOptions.TopLeft;description.lineSpacing=7;
        characteristics=Text("Características",root,"",540,11,530,156,24);
        characteristics.alignment=TextAlignmentOptions.TopLeft;characteristics.lineSpacing=9;
        bonus=Text("Bonificación",root,"",540,-18,530,37,25);bonus.color=teal;
        risk=Text("Probabilidad",root,"",540,-117,530,126,22);
        characteristics.spriteAsset=bonus.spriteAsset=risk.spriteAsset=ScrapItemStatSprites.Asset;
        targetRow=Rect("Destino del núcleo",root,540,-218,530,42).gameObject;
        Button("Elegir destino",targetRow.transform,"Cambiar módulo de destino",0,0,530,44,CycleTarget);
        action=Button("Aplicar",root,"Elige un objeto",540,-283,530,64,Act);actionText=action.GetComponentInChildren<TextMeshProUGUI>();
        feedback=Text("Resultado",root,"",540,-368,530,76,22);feedback.color=teal;
        inputHint=Text("Ayuda",root,"",0,-447,1640,32,22);inputHint.color=muted;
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
        ScrapUiTheme.UseBodyText(description);
        ScrapUiTheme.UseBodyText(characteristics);
    }
    private void BuildEquipment(Transform root)
    {
        equipmentArea = Rect("Equipamiento", root, 0, 0, 1740, 940).gameObject;
        var area = equipmentArea.transform;
        var stage = Rect("Placa del robot", area, -492, 10, 630, 682).gameObject.AddComponent<ScrapHudGraphic>();
        stage.shape = ScrapHudGraphic.Shape.Frame;
        stage.color = ScrapUiTheme.Surface;
        stage.outline = ScrapUiTheme.Border;
        stage.details = stage.raycastTarget = false;

        Text("Modelo título", area, "Tu robot", -492, 306, 548, 50, 31).alignment = TextAlignmentOptions.Center;
        var portrait = Rect("Retrato del robot", area, -492, 59, 372, 434).gameObject.AddComponent<UnityEngine.UI.RawImage>();
        portrait.raycastTarget = false;
        robotPreview = gameObject.AddComponent<ScrapRobotPreview>();
        robotPreview.Initialize(portrait, GetComponentInChildren<Animator>());
        Text("Ranuras título", area, "Espacios equipados", -492, -186, 540, 39, 27).alignment = TextAlignmentOptions.Center;
        for (int i = 0; i < 2; i++)
        {
            int slot = i;
            var button = Button("Espacio " + (i + 1), area, "", i == 0 ? -638 : -346, -260, 272, 108, () => RemoveSlot(slot));
            var cell = new Cell { button = button, frame = button.GetComponent<ScrapHudGraphic>() };
            cell.model = Rect("Modelo del objeto", button.transform, -90, 0, 70, 70).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            cell.model.raycastTarget = false;
            cell.rarityStripe = Rect("Color de rareza", button.transform, 0, 51, 236, 3).gameObject.AddComponent<UnityEngine.UI.Image>();
            cell.rarityStripe.raycastTarget = false;
            cell.name = Text("Nombre", button.transform, "", 40, 13, 174, 60, 23);
            cell.name.enableAutoSizing = true;
            cell.name.fontSizeMin = 20;
            cell.name.fontSizeMax = 23;
            cell.rarity = Text("Rareza", button.transform, "", 40, -30, 174, 34, 19);
            abilitySlots.Add(cell);
        }

        var statsPanel = Rect("Placa de estadísticas", area, 361, 254, 900, 180).gameObject.AddComponent<ScrapHudGraphic>();
        statsPanel.shape = ScrapHudGraphic.Shape.Frame;
        statsPanel.color = ScrapUiTheme.Surface;
        statsPanel.outline = ScrapUiTheme.Border;
        statsPanel.details = statsPanel.raycastTarget = false;
        Text("Estadísticas título", area, "Estado del robot", 365, 302, 840, 38, 30);
        equipmentStats = EquipmentStat(area, "Fuerza", 20);
        equipmentSpeed = EquipmentStat(area, "Velocidad", 240);
        equipmentBattery = EquipmentStat(area, "Batería", 460);
        equipmentEfficiency = EquipmentStat(area, "Eficiencia", 680);

        Text("Habilidades título", area, "Módulos de habilidad", 361, 115, 900, 49, 34);
        foreach (ScrapAbility ability in System.Enum.GetValues(typeof(ScrapAbility)))
        {
            var captured = ability;
            int index = abilityCards.Count;
            var button = Button("Módulo " + ability, area, "", 132 + (index % 2) * 456, 53 - (index / 2) * 75, 430, 62, () => Toggle(captured));
            var cell = new Cell { button = button, frame = button.GetComponent<ScrapHudGraphic>() };
            cell.model = Rect("Modelo del objeto", button.transform, -172, 0, 54, 54).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            cell.model.raycastTarget = false;
            cell.name = Text("Label", button.transform, "", 31, 12, 328, 29, 25);
            cell.rarity = Text("Rareza y estado", button.transform, "", 31, -15, 328, 25, 19);
            abilityCards.Add(cell);
        }
        equipmentFeedback = Text("Aviso equipamiento", area, "", 361, -369, 900, 34, 22);
        equipmentFeedback.color = teal;
        Button("Abrir inventario", area, "Abrir inventario", 575, -416, 470, 52, () => modules.SetInventoryOpen(true));
    }

    private TextMeshProUGUI EquipmentStat(Transform parent, string caption, float x)
    {
        Text(caption + " etiqueta", parent, caption, x, 251, 170, 29, 23).color = muted;
        return Text(caption + " valor", parent, "", x, 205, 170, 52, 36);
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
            cell.name.alignment = occupied ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            cell.name.rectTransform.anchoredPosition = new Vector2(occupied ? 40 : 0, occupied ? 13 : 0);
            if(!occupied){cell.name.text="Espacio "+(i+1)+"\nVacío";cell.frame.accent=muted;cell.frame.SetVerticesDirty();continue;}
            var ability=robot.Equipped[i];var item=robot.Catalog.First(a=>a&&a.kind==ScrapItemKind.Ability&&a.ability==ability);
            cell.model.texture=itemModels.GetTexture(item);cell.model.color=Color.white;cell.rarityStripe.color=item.Tint;cell.rarity.text="Nv. "+robot.Level(ability)+" · Retirar";cell.rarity.color=muted;cell.frame.outline=item.Tint;cell.frame.accent=item.Tint;cell.frame.SetVerticesDirty();cell.name.text=ScrapRobotProgression.AbilityName(ability);
        }
        for(int i=0;i<abilityCards.Count;i++)
        {
            var ability=(ScrapAbility)i;bool owned=robot.Owns(ability);var cell=abilityCards[i];cell.button.interactable=owned;
            var item=robot.Catalog.FirstOrDefault(a=>a&&a.kind==ScrapItemKind.Ability&&a.ability==ability);
            cell.model.gameObject.SetActive(owned&&item);cell.model.texture=owned?itemModels.GetTexture(item):null;
            cell.name.text=ScrapRobotProgression.AbilityName(ability);cell.name.color=owned?ivory:muted;
            bool equipped = robot.IsEquipped(ability);
            cell.rarity.text=owned?(equipped?"Equipado":"Listo para equipar"):"Por encontrar";
            cell.rarity.color=equipped?teal:muted;cell.frame.outline=owned?item.Tint:new Color(muted.r,muted.g,muted.b,.25f);cell.frame.accent=owned?item.Tint:muted;cell.frame.SetVerticesDirty();
        }
    }
    private void ChooseSection(bool equipable)
    {
        if (equipmentItems == equipable) return;
        equipmentItems = equipable;
        ChooseFilter(0);
    }

    private void ChooseFilter(int index)
    {
        filter = index;
        page = 0;
        selected = null;
        armed = false;
        Refresh();
    }

    private bool Matches(ScrapUpgradeItem item)
    {
        bool ability = item.kind == ScrapItemKind.Ability;
        if (equipmentItems != ability) return false;
        if (equipmentItems)
        {
            if (filter == 0) return true;
            bool weapon = ScrapCombatAbilities.TryGetWeaponStats(item.ability, out _);
            return filter == 1 ? weapon : !weapon;
        }
        return filter switch
        {
            1 => item.kind <= ScrapItemKind.Efficiency,
            2 => item.kind == ScrapItemKind.AbilityCore,
            3 => item.kind == ScrapItemKind.Strength,
            4 => item.kind == ScrapItemKind.Speed,
            5 => item.kind == ScrapItemKind.Capacity,
            6 => item.kind == ScrapItemKind.Efficiency,
            _ => true
        };
    }
    private List<ScrapRobotProgression.Stack> Items()=>robot.Inventory.Where(s=>s.item&&s.count>0&&Matches(s.item)).OrderBy(s=>s.item.kind).ThenByDescending(s=>s.item.rarity).ToList();
    private void ChangePage(int direction)
    {
        int nextPage = Mathf.Clamp(page + direction, 0, Mathf.Max(0, (Items().Count - 1) / PageSize));
        if (nextPage == page) return;
        page = nextPage;
        selected = null;
        armed = false;
        Refresh();
    }
    private void Select(int index){var items=Items();int i=page*PageSize+index;if(i<items.Count){selected=items[i].item;armed=false;Refresh();}}
    private void Act()
    {
        if(!selected)return;
        if(selected.kind==ScrapItemKind.Ability){if(selected.ability==ScrapAbility.Flashlight)modules.ToggleEquipped();else robot.ToggleAbility(selected.ability);}
        else if(!armed){armed=true;Refresh();return;}
        else {armed=false;robot.TryInstall(selected,target);}
        Refresh();
    }
    private void Update()
    {
        if(!window||!window.activeSelf)return;
        UpdateStats();
        if(ScrapInput.UsingGamepad && !modules.HelpOpen && Application.isFocused)
        {
            var pad=UnityEngine.InputSystem.Gamepad.current;
            if(pad!=null && pad.leftShoulder.wasPressedThisFrame)ChangePage(-1);
            if(pad!=null && pad.rightShoulder.wasPressedThisFrame)ChangePage(1);
            // A keeps its normal select/submit behavior; Y activates the displayed item.
            if(pad!=null && pad.buttonNorth.wasPressedThisFrame && action.IsActive() && action.IsInteractable())Act();
        }
    }
    private void LateUpdate()
    {
        if(!window||!window.activeSelf||panelGraphics==null)return;
        // The animated portrait renders to a texture; keep the screen Canvas batches
        // current when URP switches between the portrait and the gameplay camera.
        foreach(var graphic in panelGraphics)if(graphic&&graphic.isActiveAndEnabled)graphic.SetAllDirty();
    }
    private void UpdateStats()
    {
        inputHint.text=ScrapInput.UsingGamepad
            ? "Stick / cruceta: seleccionar · A: confirmar · Y: usar / equipar · LB / RB: página · X: equipo · View: inventario · B: cerrar"
            : "I  Inventario      ·      Tab  Equipamiento      ·      L  Misiones      ·      Esc  Cerrar";
        UpdateEquipment();
        slots.text=equipmentItems ? "Espacios usados: "+robot.Equipped.Count+" de 2"+
            (robot.Equipped.Count==0?"":"  ·  "+string.Join("  /  ",robot.Equipped.Select(ScrapRobotProgression.AbilityName)))
            : "Las piezas se consumen al intentar instalarlas.";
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
            cell.equipped.text=item.kind==ScrapItemKind.Ability&&robot.IsEquipped(item.ability)?"Equipada":"";
            cell.rarityStripe.color=item.Tint;cell.frame.outline=item.Tint;cell.frame.accent=active?teal:item.Tint;cell.frame.details=active;cell.frame.color=Color.Lerp(ScrapUiTheme.Alpha(ScrapUiTheme.Surface, 1),item.Tint,active?.16f:.055f);cell.frame.SetVerticesDirty();
        }
        var labels = equipmentItems ? EquipmentFilters : UsableFilters;
        for (int i=0;i<filters.Count;i++)
        {
            var button = filters[i];
            button.gameObject.SetActive(i < labels.Length);
            if (i >= labels.Length) continue;
            button.GetComponentInChildren<TextMeshProUGUI>().text = labels[i];
            Highlight(button, i == filter);
        }
        Highlight(usableTab, !equipmentItems);
        Highlight(equipmentTab, equipmentItems);
        stats.text = equipmentItems ? "Equipa armas y módulos en los espacios del robot." :
            "Instala mejoras y núcleos con las piezas que recuperes.";
        int count=items.Sum(s=>s.count);
        categoryText.text=count+(count==1?" objeto":" objetos");
        pageText.text="Página "+(page+1)+" de "+Mathf.Max(1,(items.Count+PageSize-1)/PageSize);
        feedback.text=robot.Feedback;
        preview.gameObject.SetActive(selected);targetRow.SetActive(selected&&selected.kind==ScrapItemKind.AbilityCore);
        bool ability=selected&&selected.kind==ScrapItemKind.Ability;
        characteristics.gameObject.SetActive(selected);
        description.rectTransform.anchoredPosition=new Vector2(540,selected?157:114);
        description.rectTransform.sizeDelta=new Vector2(530,selected?106:192);
        bonus.rectTransform.anchoredPosition=new Vector2(540,ability?-91:-18);
        risk.rectTransform.anchoredPosition=new Vector2(540,ability?-174:-117);
        risk.rectTransform.sizeDelta=new Vector2(530,ability?108:126);
        if(!selected){selectedName.text=equipmentItems?"Sin equipo en esta categoría":"Sin objetos en esta categoría";selectedRarity.text="";description.text=equipmentItems?"Recupera armas y módulos durante la exploración.":"Pulsa E junto a una pieza para recogerla.";characteristics.text=bonus.text=risk.text="";action.interactable=false;actionText.text="Elige un objeto";return;}
        int quantity = robot.Count(selected);
        selectedName.text=selected.displayName;selectedRarity.text=selected.RarityName+"  ·  "+quantity+(quantity==1?" disponible":" disponibles");selectedRarity.color=selected.Tint;
        preview.texture=itemModels.GetTexture(selected);preview.color=preview.texture?Color.white:Color.clear;
        bool isWeapon = ScrapWeaponGuide.TryCreate(selected, robot, out var weapon);
        var (summary, rows) = isWeapon ? (weapon.Summary, weapon.InventoryStats)
            : ability ? ScrapItemStatSprites.Utility(selected, modules) : (selected.description, "");
        description.text = summary;
        characteristics.text = rows;
        bonus.text=ability?ScrapItemStatSprites.ForKind(selected.kind)+"Nivel "+robot.Level(selected.ability)+" de 5":"";
        if(ability)
        {
            risk.text = isWeapon
                ? "Clic izquierdo para disparar.\nMantén clic derecho para apuntar.\nAbre Ayuda para ver todos los controles."
                : "Ocupa uno de tus dos espacios. Puedes retirarla cuando quieras.";
            action.interactable=robot.Owns(selected.ability);
            bool equipped = robot.IsEquipped(selected.ability);
            actionText.text = isWeapon ? (equipped ? "Retirar arma" : "Equipar arma") : (equipped ? "Retirar habilidad" : "Equipar habilidad");
        }
        else
        {
            characteristics.text=ScrapItemStatSprites.ForKind(selected.kind)+selected.BonusText+"\n"+
                ScrapItemStatSprites.Row("chance","Probabilidad de éxito",(robot.Chance(selected)*100).ToString("0")+" %");
            risk.text=(selected.kind==ScrapItemKind.AbilityCore?"Destino: "+ScrapRobotProgression.AbilityName(target)+"\n":"")+"Usa una pieza, incluso si falla.";
            action.interactable=robot.CanUse(selected,target);actionText.text=armed?"Confirmar instalación":selected.kind==ScrapItemKind.AbilityCore?"Instalar núcleo":"Instalar mejora";
        }
    }
    private void Highlight(UnityEngine.UI.Button button, bool active)
    {
        var frame = button.GetComponent<ScrapHudGraphic>();
        frame.outline = active ? teal : ScrapUiTheme.Alpha(muted, .3f);
        frame.color = active ? ScrapUiTheme.Raised : ScrapUiTheme.Surface;
        button.GetComponentInChildren<TextMeshProUGUI>().color = active ? teal : ivory;
        frame.SetVerticesDirty();
    }

    private void OnDestroy(){if(robot)robot.Changed-=Refresh;if(input)Destroy(input);}
}
