using UnityEngine;

/// <summary>Scene-owned banks: continuous fire reuses particles instead of allocating effects.</summary>
public sealed class ScrapImpactDirector : MonoBehaviour
{
    public GameObject metalImpact,solidImpact,shutdownImpact;
    private GameObject root;
    private readonly GameObject[,] bank=new GameObject[3,4];
    private readonly float[,] remaining=new float[3,4];
    private readonly int[] cursor=new int[3];
    private float kick;
    private ScrapRobotModules modules;
    public Quaternion ViewRotation=>modules&&modules.BlocksGameplayInput?Quaternion.identity:Quaternion.Euler(-kick*.23f,Mathf.Sin(Time.time*71)*kick*.12f,Mathf.Sin(Time.time*47)*kick*.14f);
    public Vector3 ViewOffset=>modules&&modules.BlocksGameplayInput?Vector3.zero:new Vector3(Mathf.Sin(Time.time*53),Mathf.Cos(Time.time*61),0)*kick*.004f;
    private void Start()
    {
        modules=GetComponent<ScrapRobotModules>();root=new GameObject("SCRAP · Banco de impactos");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,gameObject.scene);
        var prefabs=new[]{metalImpact,solidImpact,shutdownImpact};
        for(int type=0;type<3;type++)for(int n=0;n<4;n++)
        {
            if(!prefabs[type])continue;var go=Instantiate(prefabs[type],root.transform);go.SetActive(false);bank[type,n]=go;
        }
        ScrapCombatFeedback.Prepare(gameObject.scene);
    }
    public void Punch(float amount){kick=Mathf.Min(1,kick+amount);}
    public void Impact(Vector3 position,Vector3 normal,bool metal,bool destroyed)
    {
        int type=destroyed?2:metal?0:1,index=cursor[type]++%4;var go=bank[type,index];if(!go)return;
        foreach(var ps in go.GetComponentsInChildren<ParticleSystem>())ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        go.transform.SetPositionAndRotation(position+normal*.025f,normal.sqrMagnitude>.01f?Quaternion.LookRotation(normal):Quaternion.identity);
        go.SetActive(true);foreach(var ps in go.GetComponentsInChildren<ParticleSystem>())ps.Play(false);
        remaining[type,index]=destroyed?1.1f:.8f;
    }
    private void Update()
    {
        if(Time.deltaTime<=0)return;kick=Mathf.MoveTowards(kick,0,Time.deltaTime*7);
        for(int type=0;type<3;type++)for(int n=0;n<4;n++)if(remaining[type,n]>0)
        {
            remaining[type,n]-=Time.deltaTime;if(remaining[type,n]<=0&&bank[type,n])bank[type,n].SetActive(false);
        }
    }
    private void OnDestroy(){if(root)Destroy(root);ScrapCombatFeedback.Shutdown();}
}
