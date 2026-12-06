using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class ScrapMinimap : MaskableGraphic
{
    public Transform player;
    public bool worldOverview;
    private struct Footprint { public Bounds bounds; public bool floor; public bool wall; }
    private readonly List<Footprint> footprints=new List<Footprint>();
    private readonly HashSet<UnityEngine.SceneManagement.Scene> scannedScenes=new HashSet<UnityEngine.SceneManagement.Scene>();
    private float nextRefresh;
    private int hybridRevision = -1;
    public int FootprintCount => footprints.Count;
    private void Update()
    {
        if(!player){var p=FindAnyObjectByType<ScrapFirstPersonPlayer>();if(p)player=p.transform;}
        if(Time.unscaledTime<nextRefresh)return;nextRefresh=Time.unscaledTime+.1f;
        var hybrid=ScrapHybridWorld.Active;
        if(hybrid && hybrid.Revision!=hybridRevision){hybridRevision=hybrid.Revision;footprints.Clear();scannedScenes.Clear();}
        // Additive loading can finish after this Canvas has enabled.
        for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if(!scene.isLoaded||!scannedScenes.Add(scene))continue;
            foreach(var root in scene.GetRootGameObjects())foreach(var col in root.GetComponentsInChildren<BoxCollider>(true))
            {
                var variant=col.GetComponentInParent<ScrapHybridVariant>();
                if(variant && hybrid && !hybrid.IsSelected(variant))continue;
                if(!col.gameObject.activeInHierarchy)continue;
                if(!col.enabled||col.isTrigger||col.GetComponentInParent<ScrapPushCrate>())continue;
                var b=col.bounds;if(b.size.x<.3f||b.size.z<.3f)continue;
                var n=col.name.ToLowerInvariant();
                if(n.Contains("roof")||n.Contains("ceiling")||n.Contains("cubierta")||n.Contains("techo")||n.Contains("overhead"))continue;
                bool floor=b.size.y<.5f&&(b.size.x>2||b.size.z>2);
                bool wall=b.size.y>2&&(b.size.x<1||b.size.z<1);
                footprints.Add(new Footprint{bounds=b,floor=floor,wall=wall});
            }
        }
        SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if(!player)return;var r=rectTransform.rect;
        Vector3 center=player.position;float span=65;
        if((center.x > -2f && center.x < 29f && center.z > -13f && center.z < 25f)){center=new Vector3(14f,0,6f);span=42;}
        else if(center.x > 186f && center.x < 214f && center.z > 60f && center.z < 106f){center=new Vector3(200,0,83);span=48;}
        else if(center.x > 176f && center.x < 216f && center.z > -169f && center.z < -131f){center=new Vector3(196,0,-150);span=48;}
        else if(Vector2.Distance(new Vector2(center.x,center.z),new Vector2(420,0))<24){center=new Vector3(420,0,1.41f);span=52;}
        if(worldOverview){center=ScrapHybridWorld.Active?ScrapHybridWorld.MapCenter:new Vector3(210,0,-25);span=ScrapHybridWorld.Active?ScrapHybridWorld.MapSpan:520;}
        Vector2 Map(Vector3 p)=>r.center+new Vector2(p.x-center.x,p.z-center.z)*(r.width/span);
        Color grid=ScrapUiTheme.Alpha(ScrapUiTheme.Border,.18f);
        var hybrid=ScrapHybridWorld.Active;
        if(hybrid)foreach(var route in hybrid.routes)for(int k=1;k<route.points.Length;k++)
        {
            var a=Map(route.points[k-1]);var b=Map(route.points[k]);
            if(r.Contains(a)&&r.Contains(b))ScrapHudGraphic.Line(vh,a,b,ScrapUiTheme.Alpha(ScrapUiTheme.Muted,.5f),worldOverview?2:5);
        }
        for(int i=0;i<=8;i++){float x=Mathf.Lerp(r.xMin,r.xMax,i/8f),y=Mathf.Lerp(r.yMin,r.yMax,i/8f);ScrapHudGraphic.Line(vh,new Vector2(x,r.yMin),new Vector2(x,r.yMax),grid,.6f);ScrapHudGraphic.Line(vh,new Vector2(r.xMin,y),new Vector2(r.xMax,y),grid,.6f);}
        foreach(var f in footprints)
        {
            if(worldOverview && !f.floor && !f.wall)continue;
            var lo=Map(f.bounds.min);var hi=Map(f.bounds.max);
            if(hi.x<r.xMin||lo.x>r.xMax||hi.y<r.yMin||lo.y>r.yMax)continue;
            lo=Vector2.Max(lo,r.min);hi=Vector2.Min(hi,r.max);var box=Rect.MinMaxRect(lo.x,lo.y,hi.x,hi.y);
            var tint=f.floor?ScrapUiTheme.Alpha(ScrapUiTheme.Raised,.4f):ScrapUiTheme.Alpha(ScrapUiTheme.Muted,.13f);
            ScrapHudGraphic.Polygon(vh,new[]{lo,new Vector2(hi.x,lo.y),hi,new Vector2(lo.x,hi.y)},tint);
            if(!f.floor)ScrapHudGraphic.Stroke(vh,box,f.wall?ScrapUiTheme.Alpha(ScrapUiTheme.Text,.85f):ScrapUiTheme.Alpha(ScrapUiTheme.Muted,.35f),f.wall?1.5f:.7f);
        }
        void Marker(Vector3 position,Color tint,float size,bool diamond){var p=Map(position);if(!r.Contains(p))return;if(diamond){var a=new[]{p+Vector2.up*size,p+Vector2.right*size,p+Vector2.down*size,p+Vector2.left*size};for(int i=0;i<4;i++)ScrapHudGraphic.Line(vh,a[i],a[(i+1)%4],tint,2);}else{ScrapHudGraphic.Stroke(vh,new Rect(p.x-size,p.y-size,size*2,size*2),tint,1.5f);}}
        foreach(var station in ScrapChargingStation.ActiveStations)if(station)Marker(station.transform.position,new Color(.1f,.9f,.75f),4,false);
        if(hybrid)foreach(var site in hybrid.sites)Marker(site.position,hybrid.IsDiscovered(site.id)?ScrapUiTheme.Leaf:ScrapUiTheme.Muted,worldOverview?5:6,true);
        foreach(var cache in ScrapLostLoot.Active)if(cache&&cache.Quantity>0)Marker(cache.transform.position,cache.IsReward?new Color(.4f,.7f,1):new Color(1f,.45f,.16f),cache.IsReward?5:7,!cache.IsReward);
        var tutorial=ScrapWorkshopTutorial.Active;
        var modules=player.GetComponent<ScrapRobotModules>();
        if(ScrapWorkshopStory.Active)
        {
            var goal = ScrapMissionJournal.Guidance(ScrapWorkshopStory.Active, player.position);
            if(goal.Track)
            {
                var target=Map(goal.Position);
                if(r.Contains(target))Marker(goal.Position,ScrapUiTheme.Amber,7,true);
                else
                {
                    Vector2 tip=ObjectiveEdge(r,Map(player.position),target,11,out var direction);
                    var arrowSide=new Vector2(-direction.y,direction.x);
                    ScrapHudGraphic.Polygon(vh,new[]{tip+direction*6,tip-direction*5+arrowSide*5,tip-direction*5-arrowSide*5},ScrapUiTheme.Amber);
                }
            }
        }
        else if(modules&&!modules.Owned)Marker(modules.PickupPosition,new Color(1,.64f,.08f),7,true);
        else if(tutorial&&!tutorial.Unlocked)Marker(new Vector3(22.1f,.1f,0),new Color(1,.64f,.08f),7,true);
        else Marker(new Vector3(26.5f,2.2f,0),new Color(1,.64f,.08f),6,true);
        var pp=Map(player.position);if(!r.Contains(pp))return;
        float aRad=-player.eulerAngles.y*Mathf.Deg2Rad;
        Vector2 Rot(Vector2 p)=>new Vector2(p.x*Mathf.Cos(aRad)-p.y*Mathf.Sin(aRad),p.x*Mathf.Sin(aRad)+p.y*Mathf.Cos(aRad));
        var forward=Rot(Vector2.up);var side=Rot(Vector2.right);
        // Clip the vision cone to the map rectangle; it is only an orientation aid.
        Vector2 Clip(Vector2 p)=>Vector2.Min(Vector2.Max(p,r.min),r.max);
        ScrapHudGraphic.Polygon(vh,new[]{pp,Clip(pp+forward*58+side*28),Clip(pp+forward*58-side*28)},new Color(.08f,.8f,.7f,.12f));
        ScrapHudGraphic.Polygon(vh,new[]{pp+forward*9,pp-forward*6+side*6,pp-forward*3,pp-forward*6-side*6},new Color(.1f,1,.82f));
    }
    public static Vector2 ObjectiveEdge(Rect rect,Vector2 origin,Vector2 target,float inset,out Vector2 direction)
    {
        var lo=rect.min+Vector2.one*inset;var hi=rect.max-Vector2.one*inset;
        origin=Vector2.Min(Vector2.Max(origin,lo),hi);
        direction=(target-origin).normalized;
        if(direction.sqrMagnitude<.001f)direction=Vector2.up;
        float tx=Mathf.Abs(direction.x)>.0001f?((direction.x>0?hi.x:lo.x)-origin.x)/direction.x:float.PositiveInfinity;
        float ty=Mathf.Abs(direction.y)>.0001f?((direction.y>0?hi.y:lo.y)-origin.y)/direction.y:float.PositiveInfinity;
        return origin+direction*Mathf.Max(0,Mathf.Min(tx,ty));
    }
}
