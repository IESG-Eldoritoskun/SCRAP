using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ScrapRobotProgression : MonoBehaviour
{
    [Serializable] public sealed class Stack { public ScrapUpgradeItem item; public int count; }
    [SerializeField] private ScrapUpgradeItem[] catalog;
    [SerializeField] private List<Stack> inventory=new List<Stack>();
    private readonly List<ScrapAbility> equipped=new List<ScrapAbility>();
    private readonly int[] levels={1,1,1,1,1,1,1,1,1,1,1};
    private float strength, speed, capacity, efficiency;
    private int failures;
    public event Action Changed;
    public event Action<ScrapUpgradeItem> ItemAcquired;
    public event Action<ScrapUpgradeItem,bool> InstallAttempted;
    public IReadOnlyList<ScrapUpgradeItem> Catalog => catalog;
    public IReadOnlyList<Stack> Inventory => inventory;
    public IReadOnlyList<ScrapAbility> Equipped => equipped;
    public float StrengthMultiplier => 1+strength/100;
    public float SpeedMultiplier => 1+speed/100;
    public float CapacityBonus => capacity;
    public float EnergyMultiplier => 1-efficiency/100;
    public float Efficiency => efficiency;
    public string Feedback { get; private set; }="Recupera piezas para mejorar el robot.";
    public int Level(ScrapAbility ability)=>levels[(int)ability];
    public bool IsEquipped(ScrapAbility ability)=>equipped.Contains(ability);
    public static string AbilityName(ScrapAbility ability) => new[]{"Linterna","Salto asistido","Pulso eléctrico","Escudo personal","Impulsor evasivo","Cañón de chatarra","Rifle de arco","Emisor de energía","Carabina láser","Camuflaje óptico","Barrera desplegable"}[(int)ability];
    public ScrapSaveData.Progress ExportProgress()
    {
        var state=new ScrapSaveData.Progress{strength=strength,speed=speed,capacity=capacity,efficiency=efficiency,failures=failures,levels=(int[])levels.Clone(),equipped=equipped.ConvertAll(a=>(int)a).ToArray()};
        foreach(var stack in inventory)if(stack.item&&stack.count>0)state.inventory.Add(new ScrapSaveData.Item{ id=stack.item.id,count=stack.count });
        return state;
    }
    public void ImportProgress(ScrapSaveData.Progress state)
    {
        inventory.Clear();equipped.Clear();strength=Mathf.Clamp(state.strength,0,100);speed=Mathf.Clamp(state.speed,0,50);capacity=Mathf.Clamp(state.capacity,0,100);efficiency=Mathf.Clamp(state.efficiency,0,50);failures=Mathf.Max(0,state.failures);
        for(int i=0;i<levels.Length;i++)levels[i]=state.levels!=null&&i<state.levels.Length?Mathf.Clamp(state.levels[i],1,5):1;
        foreach(var entry in state.inventory){var item=Array.Find(catalog,x=>x&&x.id==entry.id);if(item&&entry.count>0)inventory.Add(new Stack{item=item,count=entry.count});}
        foreach(int value in state.equipped)if(value>=0&&value<levels.Length&&equipped.Count<2&&Owns((ScrapAbility)value)&&!equipped.Contains((ScrapAbility)value))equipped.Add((ScrapAbility)value);
        Changed?.Invoke();
    }
    public int Count(ScrapUpgradeItem item) { var s=inventory.Find(x=>x.item==item);return s==null?0:s.count; }
    public bool Owns(ScrapAbility ability)=>inventory.Exists(s=>s.item&&s.item.kind==ScrapItemKind.Ability&&s.item.ability==ability&&s.count>0);
    public ScrapUpgradeItem Find(ScrapItemKind kind,ScrapRarity rarity)=>Array.Find(catalog,x=>x&&x.kind==kind&&x.rarity==rarity);
    public void Add(ScrapUpgradeItem item,int count=1)
    {
        if(!item||count<1)return;
        if(item.kind==ScrapItemKind.Ability&&Owns(item.ability)) { Feedback="Esta habilidad ya está recuperada.";return; }
        var stack=inventory.Find(s=>s.item==item);if(stack==null){stack=new Stack{item=item};inventory.Add(stack);}stack.count+=count;
        Feedback="RECUPERADO · "+item.displayName;Changed?.Invoke();
        ItemAcquired?.Invoke(item);
    }
    public void RegisterFlashlight()
    {
        if(Owns(ScrapAbility.Flashlight))return;
        var item=Array.Find(catalog,x=>x&&x.kind==ScrapItemKind.Ability&&x.ability==ScrapAbility.Flashlight);Add(item);
    }
    public List<Stack> ExtractCarriedLoot()
    {
        var dropped = new List<Stack>();
        foreach (var stack in inventory)
        {
            if (!stack.item || stack.count <= 0) continue;
            int retained = stack.item.kind == ScrapItemKind.Ability && IsEquipped(stack.item.ability) ? 1 : 0;
            int count = stack.count - retained;
            if (count > 0) dropped.Add(new Stack { item = stack.item, count = count });
            stack.count = retained;
        }
        inventory.RemoveAll(s => !s.item || s.count <= 0);
        if (dropped.Count > 0) { Feedback = "BOTÍN PERDIDO · Regresa al lugar del fallo para recuperarlo."; Changed?.Invoke(); }
        return dropped;
    }

    public void RestoreLoot(IReadOnlyList<Stack> loot)
    {
        foreach (var entry in loot)
        {
            if (!entry.item || entry.count <= 0) continue;
            var stack = inventory.Find(s => s.item == entry.item);
            if (stack == null) { stack = new Stack { item = entry.item }; inventory.Add(stack); }
            stack.count += entry.count;
        }
        Feedback = "BOTÍN RECUPERADO · Tus objetos han vuelto al inventario.";
        Changed?.Invoke();
        // These are recovered objects, so do not repeat acquisition tutorials.
    }
    public float Chance(ScrapUpgradeItem item)=>Mathf.Min(.95f,item.SuccessChance+failures*.1f);
    public bool CanUse(ScrapUpgradeItem item,ScrapAbility target)
    {
        if(!item||Count(item)<1||item.kind==ScrapItemKind.Ability)return false;
        switch(item.kind){case ScrapItemKind.Strength:return strength<100;case ScrapItemKind.Speed:return speed<50;case ScrapItemKind.Capacity:return capacity<100;case ScrapItemKind.Efficiency:return efficiency<50;default:return Owns(target)&&Level(target)<5;}
    }
    public bool TryInstall(ScrapUpgradeItem item,ScrapAbility target)
    {
        if(!CanUse(item,target)){Feedback="Sin piezas, límite alcanzado o habilidad no recuperada.";Changed?.Invoke();return false;}
        // One roll and one consumed piece per attempt; existing upgrades are never removed.
        inventory.Find(s=>s.item==item).count--;
        bool success=UnityEngine.Random.value<Chance(item);
        if(success)
        {
            failures=0;
            switch(item.kind){case ScrapItemKind.Strength:strength=Mathf.Min(100,strength+item.bonus);break;case ScrapItemKind.Speed:speed=Mathf.Min(50,speed+item.bonus);break;case ScrapItemKind.Capacity:capacity=Mathf.Min(100,capacity+item.bonus);break;case ScrapItemKind.Efficiency:efficiency=Mathf.Min(50,efficiency+item.bonus);break;case ScrapItemKind.AbilityCore:levels[(int)target]++;break;}
            Feedback="INSTALACIÓN EXITOSA · "+item.BonusText;
        }
        else {failures++;Feedback="INSTALACIÓN FALLIDA · Pieza consumida. +10 puntos de probabilidad al próximo intento (máx. 95 %).";}
        Changed?.Invoke();InstallAttempted?.Invoke(item,success);ScrapInterfaceAudio.Play(success?ScrapInterfaceAudio.Cue.Success:ScrapInterfaceAudio.Cue.Denied);return success;
    }
    public bool ToggleAbility(ScrapAbility ability)
    {
        if(!Owns(ability))return false;
        if(equipped.Contains(ability))equipped.Remove(ability);
        else {if(equipped.Count>=2){Feedback="Dos módulos equipados. Retira uno para cambiarlo.";Changed?.Invoke();return false;}equipped.Add(ability);}
        Feedback=IsEquipped(ability)?"HABILIDAD EQUIPADA":"HABILIDAD RETIRADA · Conservada en inventario";Changed?.Invoke();return true;
    }
    public void SetFlashlightLevel(int level){levels[0]=Mathf.Clamp(level,1,5);Changed?.Invoke();}
    public bool TryJumpBoost(out float multiplier)
    {
        multiplier=1;if(!IsEquipped(ScrapAbility.JumpAssist))return false;
        var battery=GetComponent<ScrapBattery>();if(!battery.TrySpend(2*EnergyMultiplier))return false;
        multiplier=1.25f+.125f*(Level(ScrapAbility.JumpAssist)-1);return true;
    }
}
