using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Warns before the decorative terrain and returns the player without changing progression.</summary>
[DefaultExecutionOrder(400)]
[DisallowMultipleComponent]
public sealed class ScrapWorldBoundary : MonoBehaviour
{
    public Terrain terrain;
    public ScrapHybridWorld world;
    [Min(1)] public float warningDistance=25;
    [Min(1)] public float returnDelay=5;
    [Min(30)] public float safeDistance=55;
    public bool IsWarning { get; private set; }
    public float Remaining { get; private set; }
    public int ReturnCount { get; private set; }
    public Vector3 LastReturnPoint { get; private set; }
    private ScrapFirstPersonPlayer player;
    private CharacterController controller;
    private ScrapRobotModules modules;
    private ScrapRobotIntegrity integrity;
    private Vector3 lastSafePosition;
    private bool hasSafePosition;
    private float rememberAt, returnedUntil;
    private GameObject panel;
    private TextMeshProUGUI title, description;
    private Image progress;
    private ScrapHudGraphic frame;

    public float DistanceToEdge(Vector3 point)
    {
        var origin=terrain.transform.position;var size=terrain.terrainData.size;
        return Mathf.Min(point.x-origin.x,origin.x+size.x-point.x,point.z-origin.z,origin.z+size.z-point.z);
    }
    private void Update()
    {
        if(!terrain||!world)return;
        if(!player)
        {
            player=FindAnyObjectByType<ScrapFirstPersonPlayer>();if(!player)return;
            controller=player.GetComponent<CharacterController>();modules=player.GetComponent<ScrapRobotModules>();integrity=player.GetComponent<ScrapRobotIntegrity>();
        }
        if(!player.enabled || (integrity&&integrity.IsDead) || !ScrapSaveSystem.Active || !ScrapSaveSystem.Active.IsReady)
        {CancelWarning();return;}
        if(Time.timeScale<=0 || (modules&&modules.BlocksGameplayInput))
        {if(panel)panel.SetActive(false);return;}
        float distance=DistanceToEdge(player.transform.position);
        if(distance>=safeDistance && controller.isGrounded && !player.IsCrouched && Time.time>=rememberAt)
        {lastSafePosition=player.transform.position+Vector3.up*.04f;hasSafePosition=true;rememberAt=Time.time+.5f;}
        if(distance>=warningDistance)
        {
            IsWarning=false;Remaining=returnDelay;
            if(Time.time<returnedUntil)Show(true);else if(panel)panel.SetActive(false);
            return;
        }
        if(!IsWarning)
        {IsWarning=true;Remaining=returnDelay;returnedUntil=0;ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Denied);}
        Remaining=Mathf.Max(0,Remaining-Time.deltaTime);
        // A dash, an old save or a teleport cannot bypass the playable rectangle.
        if(distance<=0 || Remaining<=0)
        {if(ReturnToSafety())return;Remaining=.5f;}
        Show(false);
    }
    private void CancelWarning()
    {IsWarning=false;Remaining=returnDelay;returnedUntil=0;if(panel)panel.SetActive(false);}
    private bool ClearStandingSpace(Vector3 feet)
    {
        float radius=Mathf.Max(.2f,controller.radius*.95f);
        float height=Mathf.Max(1.9f,controller.height);
        return !Physics.CheckCapsule(feet+Vector3.up*(radius+.06f),feet+Vector3.up*(height-radius),radius,~0,QueryTriggerInteraction.Ignore);
    }
    private bool FindReturnPoint(out Vector3 point)
    {
        if(hasSafePosition && DistanceToEdge(lastSafePosition)>=safeDistance && ClearStandingSpace(lastSafePosition))
        {point=lastSafePosition;return true;}
        point=default;float nearest=float.PositiveInfinity;bool found=false;
        foreach(var route in world.routes)foreach(var road in route.points)
        {
            if(DistanceToEdge(road)<safeDistance+5)continue;
            float distance=(road-player.transform.position).sqrMagnitude;if(distance>=nearest)continue;
            var candidate=road;candidate.y=terrain.SampleHeight(candidate)+terrain.transform.position.y;
            if(!Physics.Raycast(candidate+Vector3.up*3,Vector3.down,out var floor,8,~0,QueryTriggerInteraction.Ignore)||floor.normal.y<.65f)continue;
            candidate=floor.point+Vector3.up*.12f;if(!ClearStandingSpace(candidate))continue;
            nearest=distance;point=candidate;found=true;
        }
        return found;
    }
    private bool ReturnToSafety()
    {
        if(!FindReturnPoint(out var point))return false;
        var center=terrain.transform.position+terrain.terrainData.size*.5f;
        var forward=center-point;forward.y=0;
        player.ResetAfterReboot(point,forward.sqrMagnitude>1?Quaternion.LookRotation(forward):player.transform.rotation);
        Physics.SyncTransforms();LastReturnPoint=point;ReturnCount++;
        lastSafePosition=point;hasSafePosition=true;IsWarning=false;Remaining=returnDelay;returnedUntil=Time.time+3;
        ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Back);
        Show(true);ScrapSaveSystem.Active.SaveNow();return true;
    }
    private static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
    {
        var go=new GameObject(name,typeof(RectTransform));var rect=(RectTransform)go.transform;rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=size;rect.anchoredPosition=position;return rect;
    }
    private TextMeshProUGUI Text(string name,Vector2 size,Vector2 position,float fontSize,TMP_FontAsset font)
    {
        var text=Rect(name,panel.transform,size,position).gameObject.AddComponent<TextMeshProUGUI>();
        text.font=font;text.fontSize=fontSize;text.alignment=TextAlignmentOptions.Center;text.color=ScrapUiTheme.Text;text.raycastTarget=false;return text;
    }
    private void BuildView()
    {
        var root=new GameObject("SCRAP · Aviso de límite",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));root.transform.SetParent(transform,false);
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=35;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        var rect=Rect("Advertencia de exploración",root.transform,new Vector2(510,116),new Vector2(0,-145));rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);panel=rect.gameObject;
        frame=panel.AddComponent<ScrapHudGraphic>();frame.shape=ScrapHudGraphic.Shape.Frame;frame.color=ScrapUiTheme.Alpha(ScrapUiTheme.Panel,.9f);frame.cut=10;frame.raycastTarget=false;
        title=Text("Título",new Vector2(480,30),new Vector2(0,31),23,ScrapUiTheme.Heading);
        description=Text("Indicaciones",new Vector2(480,48),new Vector2(0,-8),17,ScrapUiTheme.Body);
        progress=Rect("Tiempo restante",panel.transform,new Vector2(462,4),new Vector2(0,-45)).gameObject.AddComponent<Image>();
        progress.raycastTarget=false;
    }
    private void Show(bool returned)
    {
        if(!panel)BuildView();panel.SetActive(true);
        var color=returned?ScrapUiTheme.Teal:ScrapUiTheme.Amber;title.color=frame.accent=frame.outline=color;frame.SetVerticesDirty();
        title.text=returned?"REGRESO A ZONA SEGURA":"LÍMITE DEL SECTOR";
        description.text=returned?"Has vuelto al área explorable.\nTu equipo y botín se conservan.":"Regresa a la zona explorada.\nRetorno automático en "+Mathf.CeilToInt(Remaining)+" s";
        progress.color=color;progress.rectTransform.sizeDelta=new Vector2(462*(returned?1:Remaining/returnDelay),4);
    }
    private void OnDisable(){if(panel)panel.SetActive(false);IsWarning=false;Remaining=returnDelay;}
}
