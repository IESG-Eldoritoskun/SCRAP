using System;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Shared low-poly meshes, instanced by species and distance. No per-plant GameObjects.</summary>
[ExecuteAlways]
public sealed class ScrapInstancedForest : MonoBehaviour
{
    [Serializable] public struct Plant { public Vector3 position;public float yaw,scale;public int prototype; }
    public Mesh[] meshes,distantMeshes;
    public Material material;
    public Plant[] plants=Array.Empty<Plant>();
    public Bounds bounds;
    public int treePrototypeCount=5;
    public float treeDistance=320,plantDistance=85;
    public bool horizon;
    private sealed class Batch { public Mesh mesh;public Matrix4x4[] matrices;public int count;public bool shadows; }
    private Batch[] batches;
    private Matrix4x4[] authoredMatrices;
    private int[][] species;
    private ScrapFirstPersonPlayer player;
    private Camera playerView;
    private static readonly Plane[] planes=new Plane[6];
    private static Camera planesCamera;
    private static int planesFrame=-1;
    private static Matrix4x4 planesMatrix;
    private static readonly ProfilerMarker cullMarker=new ProfilerMarker("SCRAP.Forest.CullAndBatch");
    private static readonly ProfilerMarker drawMarker=new ProfilerMarker("SCRAP.Forest.Draw");
    private float nextUpdate;
    private Vector3 lastPosition=Vector3.one*99999;
    private bool lastVisible;
    private void Initialize()
    {
        int n=meshes.Length;var counts=new int[n];authoredMatrices=new Matrix4x4[plants.Length];
        for(int i=0;i<plants.Length;i++)
        {
            var p=plants[i];if(p.prototype>=0&&p.prototype<n)counts[p.prototype]++;
            authoredMatrices[i]=Matrix4x4.TRS(p.position,Quaternion.Euler(0,p.yaw,0),Vector3.one*p.scale);
        }
        batches=new Batch[n*2];species=new int[n][];
        for(int i=0;i<n;i++)
        {
            species[i]=new int[counts[i]];
            batches[i]=new Batch{mesh=meshes[i],matrices=new Matrix4x4[counts[i]],shadows=i<treePrototypeCount&&!horizon};
            batches[i+n]=new Batch{mesh=distantMeshes!=null&&i<distantMeshes.Length&&distantMeshes[i]?distantMeshes[i]:meshes[i],matrices=new Matrix4x4[counts[i]]};
            counts[i]=0;
        }
        for(int i=0;i<plants.Length;i++){int kind=plants[i].prototype;if(kind>=0&&kind<n)species[kind][counts[kind]++]=i;}
    }
    private void OnEnable(){nextUpdate=0;lastPosition=Vector3.one*99999;}
    private void OnValidate(){batches=null;authoredMatrices=null;species=null;nextUpdate=0;}
    private void LateUpdate()
    {
        if(!material||meshes==null||meshes.Length==0)return;
        Vector3 position;Camera view;
#if UNITY_EDITOR
        if(!Application.isPlaying){var sceneView=UnityEditor.SceneView.lastActiveSceneView;if(!sceneView)return;view=sceneView.camera;position=view.transform.position;}
        else
#endif
        {if(!player)player=FindAnyObjectByType<ScrapFirstPersonPlayer>();if(!player)return;position=player.transform.position;if(!playerView)playerView=player.GetComponentInChildren<Camera>();view=playerView;}
        bool visible=true;
        if(view)
        {
            var matrix=view.projectionMatrix*view.worldToCameraMatrix;
            if(planesCamera!=view||planesFrame!=Time.frameCount||planesMatrix!=matrix)
            {GeometryUtility.CalculateFrustumPlanes(view,planes);planesCamera=view;planesFrame=Time.frameCount;planesMatrix=matrix;}
            visible=GeometryUtility.TestPlanesAABB(planes,bounds);
        }
        float nearest=bounds.SqrDistance(position);
        if(!visible&&(horizon||nearest>75*75))return;
        if(nearest>Mathf.Max(treeDistance,plantDistance)*Mathf.Max(treeDistance,plantDistance))return;
        if(batches==null)Initialize();
        if(nextUpdate==0||visible!=lastVisible||(Time.unscaledTime>=nextUpdate&&(position-lastPosition).sqrMagnitude>1))
        {
            using(cullMarker.Auto())
            {
                nextUpdate=Time.unscaledTime+.35f;lastPosition=position;lastVisible=visible;
                foreach(var batch in batches)batch.count=0;
                for(int kind=0;kind<species.Length;kind++)
                {
                    bool tree=kind<treePrototypeCount;float range=tree?treeDistance:plantDistance;
                    if(!visible){if(!tree)continue;range=Mathf.Min(range,75);}
                    if(nearest>range*range)continue;
                    float detail=tree?75:kind==5?24:kind==6?16:18;
                    foreach(int index in species[kind])
                    {
                        var plant=plants[index];float distance=(plant.position-position).sqrMagnitude;if(distance>range*range)continue;
                        float highRange=tree?detail:detail*Mathf.Max(.8f,plant.scale);
                        bool far=tree?(horizon||distance>highRange*highRange):distance>highRange*highRange;
                        var batch=batches[kind+(far?meshes.Length:0)];batch.matrices[batch.count++]=authoredMatrices[index];
                    }
                }
            }
        }
        using(drawMarker.Auto())foreach(var batch in batches)
        {
            if(batch.count==0||!batch.mesh||(!visible&&!batch.shadows))continue;
            var parameters=new RenderParams(material){worldBounds=bounds,shadowCastingMode=batch.shadows?(visible?ShadowCastingMode.On:ShadowCastingMode.ShadowsOnly):ShadowCastingMode.Off,receiveShadows=true,renderingLayerMask=3};
            Graphics.RenderMeshInstanced(parameters,batch.mesh,0,batch.matrices,batch.count);
        }
    }
}
