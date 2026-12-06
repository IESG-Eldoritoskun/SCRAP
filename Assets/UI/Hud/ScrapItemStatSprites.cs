using System.Globalization;
using TMPro;
using UnityEngine;

internal static class ScrapItemStatSprites
{
    private static TMP_SpriteAsset asset;
    internal static TMP_SpriteAsset Asset => asset ? asset : asset = Resources.Load<TMP_SpriteAsset>("ScrapUI/ItemStatSprites");

    internal static string Icon(string name)
    {
        if (!Asset) return "";
        string style = name == "damage" ? "color=#FFB433" : name == "battery" || name == "efficiency" ? "color=#46D6B8" : "tint=1";
        return "<sprite name=\"" + name + "\" " + style + ">\u00A0";
    }

    internal static string ForKind(ScrapItemKind kind) => Icon(kind switch
    {
        ScrapItemKind.Strength => "strength",
        ScrapItemKind.Speed => "movement",
        ScrapItemKind.Capacity => "battery",
        ScrapItemKind.Efficiency => "efficiency",
        _ => "level"
    });

    internal static string Row(string symbol, string label, string value) =>
        Icon(symbol) + "<b>" + label + "</b>  " + value;

    internal static (string Summary, string Rows) Utility(ScrapUpgradeItem item, ScrapRobotModules modules)
    {
        return item.ability switch
        {
            ScrapAbility.Flashlight => ("Ilumina caminos y rincones oscuros. Pulsa F para encenderla o apagarla.",
                string.Join("\n", Row("range", "Alcance", $"{modules.Range:0.#} m"),
                    Row("battery", "Batería por segundo", modules.DrainPerSecond.ToString("0.###", CultureInfo.GetCultureInfo("es-MX"))))),
            ScrapAbility.JumpAssist => ("Pulsa Espacio para saltar más alto. Si te falta batería, el salto es normal.",
                string.Join("\n", Row("movement", "Altura adicional", "+25 % a +75 % según el nivel"),
                    Row("battery", "Batería base por salto", "2"))),
            ScrapAbility.ElectricPulse => ("Aturde y daña a los drones cercanos. Los robots pesados resisten mejor el aturdimiento.",
                string.Join("\n", Row("damage", "Daño y aturdimiento", "En área"),
                    Row("range", "Radio base", "5 m"), Row("battery", "Batería base por uso", "8"), Row("time", "Recarga base", "7 s"))),
            ScrapAbility.Shield => ("Genera un campo que absorbe los impactos hasta que se agota o expira.",
                string.Join("\n", Row("shield", "Absorción base", "45 puntos"), Row("time", "Duración base", "4 s"),
                    Row("battery", "Batería base por uso", "8"), Row("time", "Recarga base", "12 s"))),
            ScrapAbility.Dash => ("Usa WASD para elegir hacia dónde esquivar. También puedes activar el impulso con Alt.",
                string.Join("\n", Row("movement", "Distancia base", "2.7 m"),
                    Row("battery", "Batería base por uso", "5"), Row("time", "Recarga base", "3.5 s"))),
            ScrapAbility.Camouflage => ("Disimula tu presencia. Disparar te vuelve visible y los ataques de área aún pueden dañarte.",
                string.Join("\n", Row("stealth", "Ocultamiento base", "6 s"),
                    Row("battery", "Batería base por uso", "10"), Row("time", "Recarga base", "18 s"))),
            ScrapAbility.DeployableBarrier => ("Despliega seis paneles sobre suelo plano. Puedes cubrirte y disparar desde detrás.",
                string.Join("\n", Row("shield", "Resistencia base por panel", "45 puntos"), Row("time", "Duración base", "14 s"),
                    Row("battery", "Batería base por uso", "12"), Row("time", "Recarga base", "24 s"))),
            _ => (item.description, "")
        };
    }
}
