using UnityEngine;
using UnityEngine.UI;

// Resolution-independent artwork: frames, instruments and keycaps share the same visual language.
[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ScrapHudGraphic : MaskableGraphic
{
    public enum Shape { Frame, Segment, Battery, Gear, Reticle, Diamond, Key, Flashlight, Shield }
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
        float k=Mathf.Min(cut,Mathf.Min(r.width,r.height)*.25f);
        var points=new[]{new Vector2(r.xMin+k,r.yMin),new Vector2(r.xMax-k,r.yMin),new Vector2(r.xMax,r.yMin+k),new Vector2(r.xMax,r.yMax-k),new Vector2(r.xMax-k,r.yMax),new Vector2(r.xMin+k,r.yMax),new Vector2(r.xMin,r.yMax-k),new Vector2(r.xMin,r.yMin+k)};
        var fill=Color.Lerp(ScrapUiTheme.PanelColor(color),ScrapUiTheme.Alpha(ScrapUiTheme.Raised,color.a),interaction*.6f);
        var edge=Color.Lerp(ScrapUiTheme.StrokeColor(outline),ScrapUiTheme.Leaf,interaction*.8f);
        Polygon(vh,points,fill);
        for(int i=0;i<points.Length;i++)Line(vh,points[i],points[(i+1)%points.Length],edge,shape==Shape.Key?1.8f:1.4f);
        if(fill.a>.05f)
        {
            Line(vh,new Vector2(r.xMin+k+2,r.yMax-2),new Vector2(r.xMax-k-2,r.yMax-2),new Color(.8f,.87f,1f,.12f*fill.a),1.5f);
            Line(vh,new Vector2(r.xMin+k+2,r.yMin+2),new Vector2(r.xMax-k-2,r.yMin+2),new Color(0,0,0,.24f*fill.a),3);
        }
        if(details&&shape==Shape.Frame)
            Line(vh,new Vector2(r.xMin+k+7,r.yMax-5),new Vector2(r.xMin+k+40,r.yMax-5),ScrapUiTheme.TextColor(accent),3);
    }
    public static void Polygon(VertexHelper vh, Vector2[] points, Color tint)
    {int start=vh.currentVertCount;foreach(var p in points)vh.AddVert(p,tint,Vector2.zero);for(int i=1;i<points.Length-1;i++)vh.AddTriangle(start,start+i,start+i+1);}
    public static void Line(VertexHelper vh,Vector2 a,Vector2 b,Color tint,float width)
    {var d=b-a;if(d.sqrMagnitude<.00001f)return;var n=new Vector2(-d.y,d.x).normalized*width*.5f;Polygon(vh,new[]{a-n,a+n,b+n,b-n},tint);}
    public static void Stroke(VertexHelper vh,Rect r,Color tint,float width)
    {var p=new[]{new Vector2(r.xMin,r.yMin),new Vector2(r.xMax,r.yMin),new Vector2(r.xMax,r.yMax),new Vector2(r.xMin,r.yMax)};for(int i=0;i<4;i++)Line(vh,p[i],p[(i+1)%4],tint,width);}
}
