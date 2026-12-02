using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Shared low-poly meshes, instanced by species and distance. No per-plant GameObjects.</summary>
[ExecuteAlways]
public sealed class ScrapInstancedForest : MonoBehaviour
{
    [Serializable] public struct Plant
    {
        public Vector3 position;
        public float yaw, scale;
        public int prototype;
    }
    public Mesh[] meshes, distantMeshes;
    public Material material;
    public Plant[] plants = Array.Empty<Plant>();
    public Bounds bounds;
    public int treePrototypeCount=5;
    public float treeDistance=320, plantDistance=85;
    public bool horizon;
    private sealed class Batch { public Mesh mesh;public Matrix4x4[] matrices;public int count;public bool shadows; }
    private Batch[] batches;
    private ScrapFirstPersonPlayer player;
    private Camera playerView;
    private static readonly Plane[] horizonPlanes=new Plane[6];
    private static Camera planesCamera;
    private static int planesFrame=-1;
    private static Matrix4x4 planesMatrix;
    private float nextUpdate;
    private Vector3 lastPosition=Vector3.one*99999;
    private void Initialize()
    {
        int n=meshes.Length;var counts=new int[n];
        foreach(var plant in plants)if(plant.prototype>=0&&plant.prototype<n)counts[plant.prototype]++;
        batches=new Batch[n*2];
        for(int i=0;i<n;i++)
        {
            batches[i]=new Batch{mesh=meshes[i],matrices=new Matrix4x4[counts[i]],shadows=i<treePrototypeCount&&!horizon};
            batches[i+n]=new Batch{mesh=distantMeshes[i],matrices=new Matrix4x4[counts[i]]};
        }
    }
    private void OnEnable(){nextUpdate=0;lastPosition=Vector3.one*99999;}
    private void LateUpdate()
    {
        if(!material||meshes==null||meshes.Length==0)return;
        if(batches==null)Initialize();
        Vector3 position;Camera view;
#if UNITY_EDITOR
        if(!Application.isPlaying)
        {var sceneView=UnityEditor.SceneView.lastActiveSceneView;if(!sceneView)return;view=sceneView.camera;position=view.transform.position;}
        else
#endif
        {if(!player)player=FindAnyObjectByType<ScrapFirstPersonPlayer>();if(!player)return;position=player.transform.position;if(!playerView)playerView=player.GetComponentInChildren<Camera>();view=playerView;}
        if(horizon&&view)
        {
            var matrix=view.projectionMatrix*view.worldToCameraMatrix;
            if(planesCamera!=view||planesFrame!=Time.frameCount||planesMatrix!=matrix)
            {GeometryUtility.CalculateFrustumPlanes(view,horizonPlanes);planesCamera=view;planesFrame=Time.frameCount;planesMatrix=matrix;}
            if(!GeometryUtility.TestPlanesAABB(horizonPlanes,bounds))return;
        }
        if(Time.unscaledTime>=nextUpdate && ((position-lastPosition).sqrMagnitude>4 || nextUpdate==0))
        {
            nextUpdate=Time.unscaledTime+.35f;lastPosition=position;
            foreach(var batch in batches)batch.count=0;
            foreach(var plant in plants)
            {
                float distance=(plant.position-position).sqrMagnitude;
                bool tree=plant.prototype<treePrototypeCount;
                float range=tree?treeDistance:plantDistance;
                if(distance>range*range)continue;
                int index=plant.prototype+((tree&&(horizon||distance>75*75))?meshes.Length:0);
                var batch=batches[index];
                batch.matrices[batch.count++]=Matrix4x4.TRS(plant.position,Quaternion.Euler(0,plant.yaw,0),Vector3.one*plant.scale);
            }
        }
        foreach(var batch in batches)
        {
            if(batch.count==0||!batch.mesh)continue;
            var parameters=new RenderParams(material){worldBounds=bounds,shadowCastingMode=batch.shadows?ShadowCastingMode.On:ShadowCastingMode.Off,
                receiveShadows=true,renderingLayerMask=3};
            // Each authored cell stays below the instancing limit for any one prototype.
            Graphics.RenderMeshInstanced(parameters,batch.mesh,0,batch.matrices,batch.count);
        }
    }
}
