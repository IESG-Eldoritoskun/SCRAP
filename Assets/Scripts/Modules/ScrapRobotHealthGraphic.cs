using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>World-space HUD artwork: clipped frame and reusable segmented integrity gauge.</summary>
public sealed class ScrapRobotHealthGraphic : MonoBehaviour
{
    private readonly List<Vector3> vertices = new List<Vector3>(256);
    private readonly List<Color> colors = new List<Color>(256);
    private readonly List<int> triangles = new List<int>(512);
    private Mesh frame, gauge;
    private Material material;
    private Color accent;
    private float lastDraw = -100f, lastHealth = -1f, lastDamage = -1f;
    private const int Segments = 18;
    public float HealthFraction { get; private set; }
    public float DamageFraction { get; private set; }

    public void Initialize(Color tint, bool boss)
    {
        accent = tint;
        material = new Material(Shader.Find("Sprites/Default")) { name="SCRAP · Ficha HUD", hideFlags=HideFlags.DontSave };
        frame = Surface("Marco recortado", .025f);
        gauge = Surface("Integridad segmentada", 0);
        gauge.MarkDynamic();
        Begin();
        var contour = new[] { new Vector2(-1.28f,-.29f),new Vector2(-1.17f,-.40f),new Vector2(1.17f,-.40f),
            new Vector2(1.28f,-.29f),new Vector2(1.28f,.29f),new Vector2(1.17f,.40f),new Vector2(-1.17f,.40f),new Vector2(-1.28f,.29f) };
        Polygon(contour, ScrapUiTheme.Alpha(ScrapUiTheme.Panel,.96f));
        Color metal = boss ? ScrapUiTheme.Amber : ScrapUiTheme.Border;
        for(int i=0;i<contour.Length;i++) Line(contour[i],contour[(i+1)%contour.Length],metal,.017f);
        Line(contour[5],contour[4],ScrapUiTheme.Alpha(ScrapUiTheme.Text,.35f),.007f);
        Rect(-1.17f,.19f,1.17f,.205f,ScrapUiTheme.Alpha(ScrapUiTheme.Border,.45f));
        Rect(-1.17f,.355f,-.78f,.37f,accent);
        Line(new Vector2(-1.28f,.13f),new Vector2(-1.28f,-.18f),accent,.028f);
        // Small recognition diamond, with an open centre like the objective markers in the HUD.
        var diamond=new[]{new Vector2(-1.11f,.305f),new Vector2(-1.065f,.26f),new Vector2(-1.11f,.215f),new Vector2(-1.155f,.26f)};
        for(int i=0;i<4;i++)Line(diamond[i],diamond[(i+1)%4],accent,.009f);
        for(int i=0;i<Segments;i++) Segment(i,ScrapUiTheme.Surface);
        for(int i=0;i<3;i++)
        {
            float x=.94f+i*.065f;
            Polygon(new[]{new Vector2(x,-.39f),new Vector2(x+.025f,-.39f),new Vector2(x+.080f,-.335f),new Vector2(x+.055f,-.335f)},accent);
        }
        End(frame);
        SetHealth(1,1,false);
    }

    private Mesh Surface(string name,float depth)
    {
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(transform,false);go.transform.localPosition=Vector3.forward*depth;
        var mesh=new Mesh{name=name,hideFlags=HideFlags.DontSave};go.GetComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        renderer.sortingOrder = name == "Integridad segmentada" ? 11 : 10;
        return mesh;
    }

    public void SetHealth(float current,float trail,bool critical)
    {
        HealthFraction=Mathf.Clamp01(current);DamageFraction=Mathf.Clamp(trail,HealthFraction,1);
        if(Mathf.Abs(HealthFraction-lastHealth)<.001f && Mathf.Abs(DamageFraction-lastDamage)<.001f && (!critical || Time.time-lastDraw<.05f))return;
        lastHealth=HealthFraction;lastDamage=DamageFraction;lastDraw=Time.time;
        Begin();
        Color tint=critical?Color.Lerp(accent,ScrapUiTheme.Amber,.35f+.25f*Mathf.Sin(Time.time*5)):accent;
        for(int i=0;i<Segments;i++)
        {
            float behind=Mathf.Clamp01(DamageFraction*Segments-i);
            float ahead=Mathf.Clamp01(HealthFraction*Segments-i);
            if(behind>ahead+.01f)Segment(i,ScrapUiTheme.Alpha(ScrapUiTheme.Amber,behind*.8f));
            if(ahead>0)Segment(i,ScrapUiTheme.Alpha(tint,ahead));
        }
        End(gauge);
    }

    private void Segment(int index,Color color)
    {
        if(QualitySettings.activeColorSpace==ColorSpace.Linear)color=color.linear;
        float width=2.34f/Segments,x=-1.17f+index*width;
        int start=vertices.Count;
        vertices.Add(new Vector3(x,-.19f,0));vertices.Add(new Vector3(x+width-.034f,-.19f,0));
        vertices.Add(new Vector3(x+width-.008f,-.09f,0));vertices.Add(new Vector3(x+.026f,-.09f,0));
        for(int i=0;i<4;i++)colors.Add(color);
        triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
        triangles.Add(start);triangles.Add(start+2);triangles.Add(start+3);
    }
    private void Begin(){vertices.Clear();colors.Clear();triangles.Clear();}
    private void End(Mesh mesh)
    {
        mesh.Clear();mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
    }
    private void Polygon(Vector2[] points,Color color)
    {
        if(QualitySettings.activeColorSpace==ColorSpace.Linear)color=color.linear;
        int start=vertices.Count;
        foreach(var point in points){vertices.Add(point);colors.Add(color);}
        for(int i=1;i<points.Length-1;i++){triangles.Add(start);triangles.Add(start+i);triangles.Add(start+i+1);}
    }
    private void Rect(float left,float bottom,float right,float top,Color color)
        =>Polygon(new[]{new Vector2(left,bottom),new Vector2(right,bottom),new Vector2(right,top),new Vector2(left,top)},color);
    private void Line(Vector2 from,Vector2 to,Color color,float width)
    {
        Vector2 delta=to-from,normal=new Vector2(-delta.y,delta.x).normalized*width*.5f;
        Polygon(new[]{from-normal,from+normal,to+normal,to-normal},color);
    }
    private void OnDestroy(){if(frame)Destroy(frame);if(gauge)Destroy(gauge);if(material)Destroy(material);}
}
