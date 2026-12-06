using UnityEngine;
using UnityEngine.UI;

// Resolution-independent artwork: frames, instruments and keycaps share the same visual language.
[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ScrapHudGraphic : MaskableGraphic
{
    public enum Shape { Frame, Segment, Battery, Gear, Reticle, Diamond, Key, Flashlight, Shield, MaintenancePlate, Meter, AimDot, WaypointArrow }
    public Shape shape;
    public Color outline = new Color(.82f,.77f,.57f,1);
    public Color accent = new Color(.1f,.85f,.72f,1);
    public float cut = 15f;
    public bool details = true;
    [System.NonSerialized] public float interaction;
    public override Texture mainTexture => ScrapIconAtlas.Hud(shape) >= 0 && ScrapIconAtlas.Texture ? ScrapIconAtlas.Texture : base.mainTexture;
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); var r=rectTransform.rect;
        int iconIndex = ScrapIconAtlas.Hud(shape);
        if (iconIndex >= 0 && ScrapIconAtlas.Texture) { ScrapIconAtlas.Draw(vh, r, iconIndex, color.a); return; }
        if (shape == Shape.Meter)
        {
            if (r.width > 0 && r.height > 0)
            {
                float slope = Mathf.Min(r.width * .25f, 6);
                Polygon(vh, new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax - slope, r.yMin),
                    new Vector2(r.xMax, r.yMax), new Vector2(r.xMin + slope, r.yMax) }, color);
            }
            return;
        }
        if (shape == Shape.WaypointArrow)
        {
            Vector2 Point(float x, float y) => r.center + new Vector2(x * r.width, y * r.height);
            var tip = Point(0, .46f);
            var left = Point(-.4f, -.32f);
            var right = Point(.4f, -.32f);
            var notch = Point(0, -.15f);
            Polygon(vh, new[] { left, notch, tip }, color);
            Polygon(vh, new[] { notch, right, tip }, Color.Lerp(color, Color.black, .18f));
            return;
        }
        if (shape == Shape.AimDot)
        {
            DrawAimReticle(vh, r.center, Mathf.Min(r.width, r.height) / 34f);
            return;
        }
        if(shape==Shape.Shield)
        {
            var c=r.center;float s=Mathf.Min(r.width,r.height)/100f;
            Vector2 P(float x,float y)=>c+new Vector2(x,y)*s;
            var shield=new[]{P(-37,35),P(0,46),P(37,35),P(31,-12),P(0,-45),P(-31,-12)};
            Polygon(vh,shield,new Color(accent.r,accent.g,accent.b,.12f));
            for(int i=0;i<shield.Length;i++)Line(vh,shield[i],shield[(i+1)%shield.Length],outline,1.8f);
            Line(vh,P(-18,0),P(18,0),accent,4);Line(vh,P(0,-18),P(0,18),accent,4);return;
        }
        if(shape==Shape.Flashlight)
        {
            var c=r.center;float s=Mathf.Min(r.width,r.height)/100f;
            Vector2 P(float x,float y)=>c+new Vector2(x,y)*s;
            var body=new[]{P(-40,-12),P(-12,-12),P(1,-24),P(8,-24),P(8,24),P(1,24),P(-12,12),P(-40,12)};
            Polygon(vh,body,new Color(.06f,.18f,.17f,.9f));for(int i=0;i<body.Length;i++)Line(vh,body[i],body[(i+1)%body.Length],outline,1.7f);
            Line(vh,P(3,-20),P(3,20),accent,3);Line(vh,P(-31,-11),P(-31,11),outline,1.2f);
            Polygon(vh,new[]{P(13,-18),P(46,-34),P(46,34),P(13,18)},new Color(accent.r,accent.g,accent.b,.1f));
            Line(vh,P(15,-17),P(46,-32),accent,1.3f);Line(vh,P(15,0),P(46,0),accent,1.3f);Line(vh,P(15,17),P(46,32),accent,1.3f);return;
        }
        if(shape==Shape.Segment) { Polygon(vh,new[]{new Vector2(r.xMin,r.yMin),new Vector2(r.xMax-9,r.yMin),new Vector2(r.xMax,r.yMax),new Vector2(r.xMin+9,r.yMax)},color);return; }
        if(shape==Shape.Reticle) { var c=r.center;Line(vh,c+Vector2.left*10,c+Vector2.left*23,outline,1.5f);Line(vh,c+Vector2.right*10,c+Vector2.right*23,outline,1.5f);Line(vh,c+Vector2.up*10,c+Vector2.up*23,outline,1.5f);Line(vh,c+Vector2.down*10,c+Vector2.down*23,outline,1.5f);return; }
        if(shape==Shape.Diamond){var c=r.center;float s=r.width*.45f;var p=new[]{c+Vector2.up*s,c+Vector2.right*s,c+Vector2.down*s,c+Vector2.left*s};for(int i=0;i<4;i++)Line(vh,p[i],p[(i+1)%4],outline,2.5f);return;}
        if(shape==Shape.Gear){var c=r.center;float radius=r.width*.46f;for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;float ra=radius*(i%4<2?1:.8f),rb=radius*((i+1)%4<2?1:.8f);Line(vh,c+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*ra,c+new Vector2(Mathf.Sin(b),Mathf.Cos(b))*rb,outline,2);}return;}
        if(shape==Shape.Battery){float x=r.xMin+r.width*.18f,w=r.width*.64f;var box=new Rect(x,r.yMin+2,w,r.height-8);Stroke(vh,box,outline,1.6f);Line(vh,new Vector2(x+w*.3f,r.yMax-2),new Vector2(x+w*.7f,r.yMax-2),outline,3);var c=r.center;Polygon(vh,new[]{c+new Vector2(4,15),c+new Vector2(-9,-3),c+new Vector2(0,-3),c+new Vector2(-4,-17),c+new Vector2(10,4),c+new Vector2(1,4)},accent);return;}
        DrawPlate(vh, r);
    }

    private void DrawAimReticle(VertexHelper vh, Vector2 center, float scale)
    {
        var shadow = new Color(.025f, .03f, .035f, .92f);
        for (int i = 0; i < 4; i++)
        {
            // Four short sight marks leave the center clear around the diamond.
            float angle = i * Mathf.PI * .5f;
            var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var inner = center + axis * (8f * scale);
            var outer = center + axis * (14f * scale);
            Line(vh, inner - axis * scale, outer + axis * scale, shadow, 4.6f * scale);
            Line(vh, inner, outer, outline, 2.1f * scale);
        }

        void Diamond(float radius, Color tint)
        {
            float size = radius * scale;
            Polygon(vh, new[] { center + Vector2.up * size, center + Vector2.right * size,
                center + Vector2.down * size, center + Vector2.left * size }, tint);
        }

        Diamond(4.8f, shadow);
        Diamond(3.1f, accent);
    }

    private void DrawPlate(VertexHelper vh, Rect bounds)
    {
        float smallSide = Mathf.Min(bounds.width, bounds.height);
        if (smallSide <= 0) return;
        bool key = shape == Shape.Key;
        float bevel = Mathf.Clamp(shape == Shape.MaintenancePlate ? 15 : cut, 0, smallSide * .25f);
        float rim = Mathf.Min(key ? 2 : 4, smallSide * .13f);
        var fill = Color.Lerp(ScrapUiTheme.PanelColor(color), ScrapUiTheme.Alpha(ScrapUiTheme.Raised, color.a), interaction * .65f);
        var edge = Color.Lerp(ScrapUiTheme.StrokeColor(outline), ScrapUiTheme.Amber, interaction * .92f);
        var outer = BeveledCorners(bounds, bevel);
        if (fill.a <= .025f)
        {
            for (int i = 0; i < outer.Length; i++) Line(vh, outer[i], outer[(i + 1) % outer.Length], edge, rim);
            return;
        }

        var inner = Rect.MinMaxRect(bounds.xMin + rim, bounds.yMin + rim, bounds.xMax - rim, bounds.yMax - rim);
        var face = BeveledCorners(inner, Mathf.Max(0, bevel - rim * .75f));
        Polygon(vh, face, fill);
        for (int i = 0; i < outer.Length; i++)
        {
            int next = (i + 1) % outer.Length;
            Polygon(vh, new[] { outer[i], outer[next], face[next], face[i] }, edge);
        }
        Line(vh, outer[5], outer[4], new Color(.86f, .82f, .71f, .46f * edge.a), Mathf.Min(1.5f, rim * .55f));
        Line(vh, outer[0], outer[1], new Color(0, 0, 0, .45f * edge.a), Mathf.Min(2f, rim * .75f));
        if ((!key && details) || interaction > .05f)
        {
            var start = face[6] + Vector2.right * 2;
            float height = Mathf.Min(18, Mathf.Max(0, face[6].y - face[7].y - 2));
            Color mark = Color.Lerp(ScrapUiTheme.TextColor(accent), ScrapUiTheme.Amber, interaction);
            Line(vh, start, start + Vector2.down * height, mark, Mathf.Min(3, rim * 1.5f));
        }
    }
    private static Vector2[] BeveledCorners(Rect r, float bevel)
    {
        return new[] { new Vector2(r.xMin + bevel, r.yMin), new Vector2(r.xMax - bevel, r.yMin),
            new Vector2(r.xMax, r.yMin + bevel), new Vector2(r.xMax, r.yMax - bevel),
            new Vector2(r.xMax - bevel, r.yMax), new Vector2(r.xMin + bevel, r.yMax),
            new Vector2(r.xMin, r.yMax - bevel), new Vector2(r.xMin, r.yMin + bevel) };
    }

    public static void Polygon(VertexHelper vh, Vector2[] points, Color tint)
    {int start=vh.currentVertCount;foreach(var p in points)vh.AddVert(p,tint,Vector2.zero);for(int i=1;i<points.Length-1;i++)vh.AddTriangle(start,start+i,start+i+1);}
    public static void Line(VertexHelper vh,Vector2 a,Vector2 b,Color tint,float width)
    {var d=b-a;if(d.sqrMagnitude<.00001f)return;var n=new Vector2(-d.y,d.x).normalized*width*.5f;Polygon(vh,new[]{a-n,a+n,b+n,b-n},tint);}
    public static void Stroke(VertexHelper vh,Rect r,Color tint,float width)
    {var p=new[]{new Vector2(r.xMin,r.yMin),new Vector2(r.xMax,r.yMin),new Vector2(r.xMax,r.yMax),new Vector2(r.xMin,r.yMax)};for(int i=0;i<4;i++)Line(vh,p[i],p[(i+1)%4],tint,width);}
}
