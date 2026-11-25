using UnityEngine;
using UnityEngine.UI;

// Row-major indices in the approved SCRAP proposal 01 artwork.
public static class ScrapIconAtlas
{
    private static Texture2D texture;
    public static Texture2D Texture => texture ? texture : texture = Resources.Load<Texture2D>("UI/ScrapIcons01");

    public static int Item(ScrapUpgradeItem item)
    {
        if (!item) return -1;
        switch (item.kind)
        {
            case ScrapItemKind.Strength: return 2;
            case ScrapItemKind.Speed: return 3;
            case ScrapItemKind.Capacity: return 0;
            case ScrapItemKind.Efficiency: return 4;
            case ScrapItemKind.AbilityCore: return 5;
            case ScrapItemKind.Ability:
                switch (item.ability)
                {
                    case ScrapAbility.Flashlight: return 6;
                    case ScrapAbility.JumpAssist: return 7;
                    case ScrapAbility.ElectricPulse: return 10;
                    case ScrapAbility.Shield: return 8;
                    case ScrapAbility.DeployableBarrier: return 8;
                    case ScrapAbility.Dash: return 3;
                    case ScrapAbility.Camouflage: return 9;
                    default: return 11;
                }
            default: return -1;
        }
    }

    public static int Hud(ScrapHudGraphic.Shape shape)
    {
        switch (shape)
        {
            case ScrapHudGraphic.Shape.Battery: return 0;
            case ScrapHudGraphic.Shape.Shield: return 1;
            case ScrapHudGraphic.Shape.Flashlight: return 6;
            default: return -1;
        }
    }

    public static void Draw(VertexHelper vh, Rect rect, int index, float alpha)
    {
        vh.Clear();
        float size = Mathf.Min(rect.width, rect.height);
        Vector2 min = rect.center - Vector2.one * size * .5f;
        // Half-texel inset prevents adjacent cells bleeding through bilinear filtering.
        float inset = Texture ? .5f / Texture.width : 0;
        float u = (index % 4) * .25f, v = (3 - index / 4) * .25f;
        var tint = new Color(1, 1, 1, alpha);
        vh.AddVert(min, tint, new Vector2(u + inset, v + inset));
        vh.AddVert(min + Vector2.up * size, tint, new Vector2(u + inset, v + .25f - inset));
        vh.AddVert(min + Vector2.one * size, tint, new Vector2(u + .25f - inset, v + .25f - inset));
        vh.AddVert(min + Vector2.right * size, tint, new Vector2(u + .25f - inset, v + inset));
        vh.AddTriangle(0, 1, 2); vh.AddTriangle(2, 3, 0);
    }
}
