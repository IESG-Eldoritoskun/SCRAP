using UnityEngine;

public enum ScrapItemKind { Strength, Speed, Capacity, Efficiency, Ability, AbilityCore }
public enum ScrapRarity { Common, Uncommon, Rare, Epic, Legendary }
public enum ScrapAbility { Flashlight, JumpAssist, ElectricPulse, Shield, Dash, ScrapCannon, ArcRifle, EnergyGun, LaserCarbine, Camouflage, DeployableBarrier }

[CreateAssetMenu(menuName="SCRAP/Objeto de mejora")]
public sealed class ScrapUpgradeItem : ScriptableObject
{
    public string id;
    public string displayName;
    [TextArea] public string description;
    public ScrapItemKind kind;
    public ScrapRarity rarity;
    public ScrapAbility ability;
    [Min(0)] public float bonus;
    [Tooltip("Modelo visual utilizado en el inventario.")] public GameObject inventoryModel;
    public float SuccessChance => Mathf.Min(.95f, .60f + (int)rarity * .10f);
    public string RarityName => new[]{"COMÚN","POCO COMÚN","RARA","ÉPICA","LEGENDARIA"}[(int)rarity];
    public Color Tint => RarityColor(rarity);
    public static Color RarityColor(ScrapRarity value)
    {
        switch(value)
        {
            case ScrapRarity.Uncommon:return new Color(.28f,.82f,.49f);
            case ScrapRarity.Rare:return new Color(.28f,.66f,1);
            case ScrapRarity.Epic:return new Color(.74f,.43f,.98f);
            case ScrapRarity.Legendary:return new Color(1,.70f,.24f);
            default:return new Color(.76f,.80f,.78f);
        }
    }
    public string BonusText => kind==ScrapItemKind.Capacity ? "+"+bonus.ToString("0.#")+" unidades de capacidad" : kind==ScrapItemKind.AbilityCore ? "+1 nivel de habilidad" : kind==ScrapItemKind.Ability ? "Habilidad equipable" : "+"+bonus.ToString("0.#")+" % "+(kind==ScrapItemKind.Strength?"fuerza":kind==ScrapItemKind.Speed?"velocidad":"ahorro energético");
}
