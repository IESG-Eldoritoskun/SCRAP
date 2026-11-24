using UnityEngine;
using UnityEngine.Rendering.Universal;

public sealed class ScrapRobotPreview : MonoBehaviour
{
    // AssemblyAnimation is already included by the project's renderer masks.
    private const int PreviewLayer=9;
    private const uint PreviewLighting=128;
    private GameObject stage;
    private RenderTexture texture;
    private Animator animator;
    public Animator PreviewAnimator=>animator;
    public void Initialize(UnityEngine.UI.RawImage image,Animator source)
    {
        if(!source)return;
        stage=new GameObject("SCRAP · Estudio del robot");
        stage.transform.position=new Vector3(10000,10000,10000);
        var model=Instantiate(source.gameObject,stage.transform,false);model.name="Robot · Idle";
        model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.Euler(0,180,0);
        foreach(var script in model.GetComponentsInChildren<MonoBehaviour>(true))script.enabled=false;
        foreach(var collider in model.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=PreviewLayer;
        foreach(var renderer in model.GetComponentsInChildren<Renderer>(true)){renderer.enabled=renderer.name!="SCRAP · Brazos primera persona";renderer.renderingLayerMask=PreviewLighting;}
        animator=model.GetComponent<Animator>();animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.applyRootMotion=false;animator.updateMode=AnimatorUpdateMode.UnscaledTime;
        animator.Rebind();animator.SetFloat("Speed",0);animator.SetBool("Grounded",true);animator.SetBool("Crouched",false);animator.Update(0);
        var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        var cameraObject=new GameObject("Cámara de equipamiento",typeof(Camera));cameraObject.transform.SetParent(stage.transform,false);
        var camera=cameraObject.GetComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.015f,.045f,.04f,1);camera.cullingMask=1<<PreviewLayer;camera.nearClipPlane=.05f;camera.farClipPlane=15;camera.fieldOfView=30;
        float distance=bounds.size.y*.5f/Mathf.Tan(15*Mathf.Deg2Rad)*1.13f;
        cameraObject.transform.position=bounds.center+new Vector3(0,0,-distance);cameraObject.transform.LookAt(bounds.center);
        var data=camera.GetUniversalAdditionalCameraData();data.renderPostProcessing=false;data.renderShadows=false;data.volumeLayerMask=0;
        texture=new RenderTexture(640,900,24,RenderTextureFormat.ARGB32);texture.name="SCRAP · Retrato del robot";texture.Create();camera.targetTexture=texture;image.texture=texture;
        Light Lamp(string name,Vector3 position,float intensity,Color color)
        {
            var go=new GameObject(name,typeof(Light));go.transform.SetParent(stage.transform,false);go.transform.position=bounds.center+position;go.transform.LookAt(bounds.center);
            var light=go.GetComponent<Light>();light.type=LightType.Spot;light.spotAngle=65;light.range=12;light.intensity=intensity;light.color=color;light.cullingMask=1<<PreviewLayer;light.renderingLayerMask=(int)PreviewLighting;light.shadows=LightShadows.None;go.AddComponent<UniversalAdditionalLightData>().renderingLayers=(RenderingLayerMask)PreviewLighting;return light;
        }
        Lamp("Luz principal",new Vector3(-1,1,-2),16,new Color(.9f,.96f,1));Lamp("Relleno turquesa",new Vector3(1,.3f,-1.5f),7,new Color(.3f,1,.85f));
        stage.SetActive(false);
    }
    public void SetVisible(bool visible){if(stage)stage.SetActive(visible);}
    private void OnDisable()=>SetVisible(false);
    private void OnDestroy(){if(stage)Destroy(stage);if(texture){texture.Release();Destroy(texture);}}
}
