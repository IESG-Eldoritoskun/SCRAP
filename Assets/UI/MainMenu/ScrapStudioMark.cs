using UnityEngine;
using UnityEngine.UI;

/// <summary>Faceted studio emblem assembled from four moving scrap plates.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ScrapStudioMark : MaskableGraphic
{
    private float assembly=1;
    public float Assembly { get=>assembly; set { assembly=Mathf.Clamp01(value);SetVerticesDirty(); } }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();float s=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)/200f;
        var center=rectTransform.rect.center;
        Plate(vh,new[]{new Vector2(-74,30),new Vector2(-28,70),new Vector2(-14,48),new Vector2(-46,16),new Vector2(-46,-30),new Vector2(-74,-16)},new Vector2(-110,28),-30,0,ScrapUiTheme.Leaf,s,center);
        Plate(vh,new[]{new Vector2(-18,76),new Vector2(28,76),new Vector2(74,32),new Vector2(50,14),new Vector2(18,46),new Vector2(-6,46)},new Vector2(55,100),36,.12f,ScrapUiTheme.Text,s,center);
        Plate(vh,new[]{new Vector2(74,14),new Vector2(74,-30),new Vector2(24,-76),new Vector2(8,-48),new Vector2(46,-14),new Vector2(46,0)},new Vector2(100,-55),-25,.24f,ScrapUiTheme.Teal,s,center);
        Plate(vh,new[]{new Vector2(4,-76),new Vector2(-28,-76),new Vector2(-74,-34),new Vector2(-48,-14),new Vector2(-18,-46),new Vector2(-10,-46)},new Vector2(-60,-100),28,.36f,ScrapUiTheme.Surface,s,center);
        float core=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,assembly));
        ScrapHudGraphic.Polygon(vh,new[]{center+new Vector2(0,20)*s*core,center+new Vector2(17,0)*s*core,center+new Vector2(0,-20)*s*core,center+new Vector2(-17,0)*s*core},ScrapUiTheme.Alpha(ScrapUiTheme.Amber,core));
    }
    private void Plate(VertexHelper vh,Vector2[] polygon,Vector2 offset,float angle,float delay,Color tint,float scale,Vector2 center)
    {
        float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(delay,1,assembly));
        float radians=angle*(1-t)*Mathf.Deg2Rad;float cos=Mathf.Cos(radians),sin=Mathf.Sin(radians);
        for(int i=0;i<polygon.Length;i++){var p=polygon[i];polygon[i]=center+(new Vector2(p.x*cos-p.y*sin,p.x*sin+p.y*cos)+offset*(1-t))*scale;}
        tint.a=t;ScrapHudGraphic.Polygon(vh,polygon,tint);
        var edge=ScrapUiTheme.Alpha(Color.white,.14f*t);
        ScrapHudGraphic.Line(vh,polygon[0],polygon[1],edge,2*scale);
    }
}
