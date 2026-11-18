using UnityEngine;

public sealed class ScrapServiceRobot : MonoBehaviour
{
    public Transform visual;
    public Transform label;
    public bool hover;
    private Vector3 rest;
    private Quaternion rotation;
    private ScrapFirstPersonPlayer player;
    private void Start(){if(visual){rest=visual.localPosition;rotation=visual.localRotation;}player=FindAnyObjectByType<ScrapFirstPersonPlayer>();}
    private void Update()
    {
        if(visual){visual.localPosition=rest+Vector3.up*(hover?Mathf.Sin(Time.time*1.2f)*.045f:0);visual.localRotation=rotation*Quaternion.Euler(0,Mathf.Sin(Time.time*.35f)*8,0);}
        if(label&&Camera.main)
        {
            label.rotation=Quaternion.LookRotation(label.position-Camera.main.transform.position);
            label.gameObject.SetActive(!player||Vector3.Distance(player.transform.position,transform.position)<10);
        }
    }
}
