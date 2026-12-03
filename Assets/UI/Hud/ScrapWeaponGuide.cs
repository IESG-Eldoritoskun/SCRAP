using System.Globalization;
using static ScrapItemStatSprites;

internal readonly struct ScrapWeaponGuide
{
    private static readonly CultureInfo NumberCulture = CultureInfo.GetCultureInfo("es-MX");
    private readonly string summary, damage, range, energy, delay;

    private ScrapWeaponGuide(string summary, ScrapCombatAbilities.WeaponStats stats, int level, float energyMultiplier)
    {
        this.summary = summary;
        damage = Format(stats.DamageAtLevel(level));
        range = Format(stats.Range) + " m";
        energy = Format(stats.Energy * energyMultiplier);
        delay = Format(ScrapCombatAbilities.DelayAtLevel(stats.Delay, level)) + " s";
    }

    internal string Summary => summary;

    internal string InventoryStats => string.Join("\n",
        Row("damage", "Daño", damage),
        Row("range", "Alcance", range),
        Row("battery", "Batería por tiro", energy),
        Row("time", "Pausa entre tiros", delay));

    internal string HelpText =>
        "<b>Qué hace</b>\n" + summary + "\n\n" +
        "<b>Datos de cada disparo</b>\n" +
        Row("damage", "Daño antes del blindaje", damage) + "\n" +
        Row("range", "Alcance", range) + "\n" +
        Row("battery", "Batería por tiro", energy) + "\n" +
        Row("time", "Pausa entre tiros", delay) + "\n\n" +
        "<b>Cómo usarla</b>\n" +
        "• Clic izquierdo para disparar. Mantén clic derecho para apuntar.\n" +
        "• Q dispara desde el primer espacio. C, desde el segundo.\n\n" +
        "<b>Mejoras</b>  Los núcleos aumentan el daño y acortan la pausa.";

    internal static bool TryCreate(ScrapUpgradeItem item, ScrapRobotProgression robot, out ScrapWeaponGuide guide)
    {
        if (item.kind != ScrapItemKind.Ability || !ScrapCombatAbilities.TryGetWeaponStats(item.ability, out var stats))
        {
            guide = default;
            return false;
        }

        string summary = item.ability switch
        {
            ScrapAbility.ScrapCannon => "Un disparo fuerte a distancia media. Aprovecha cuando el robot pesado se recupera de un ataque.",
            ScrapAbility.ArcRifle => "Disparos rápidos con un gasto moderado de batería. Útil cuando necesitas disparar varias veces seguidas.",
            ScrapAbility.EnergyGun => "El disparo más potente y de mayor alcance. Cada tiro requiere más batería.",
            ScrapAbility.LaserCarbine => "Dispara muy rápido y gasta poca batería por tiro. Las ráfagas cortas ayudan a reservar energía.",
            _ => item.description
        };
        guide = new ScrapWeaponGuide(summary, stats, robot.Level(item.ability), robot.EnergyMultiplier);
        return true;
    }

    private static string Format(float value) => value.ToString("0.###", NumberCulture);
}
