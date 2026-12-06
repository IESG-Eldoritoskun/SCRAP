using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Once-per-launch studio presentation. Uses unscaled time and never loads gameplay.</summary>
public sealed class ScrapStudioSplash : MonoBehaviour
{
    [SerializeField] private CanvasGroup screen,content,titleGroup,captionGroup,menuInput;
    [SerializeField] private RectTransform composition;
    [SerializeField] private ScrapStudioMark mark;
    [SerializeField] private TextMeshProUGUI studioName;
    [SerializeField] private UnityEngine.UI.Image accentLine;
    [SerializeField] private AudioSource signature;
    [SerializeField] private string developerName="SCRAP TEAM";
    private static bool presented;
    private bool priorInteraction,priorRaycasts,locked;
    public bool IsPlaying {get;private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()=>presented=false;
    private void Awake()
    {
        IsPlaying=!presented;studioName.text=developerName;
        if(!IsPlaying){gameObject.SetActive(false);return;}
        priorInteraction=menuInput.interactable;priorRaycasts=menuInput.blocksRaycasts;locked=true;
        menuInput.interactable=false;menuInput.blocksRaycasts=false;
        screen.alpha=1;screen.blocksRaycasts=true;content.alpha=titleGroup.alpha=captionGroup.alpha=0;
        mark.Assembly=0;
    }
    public IEnumerator Present()
    {
        if(!IsPlaying)yield break;presented=true;
        float elapsed=0;bool sounded=false;
        while(elapsed<7f)
        {
            elapsed+=Time.unscaledDeltaTime;
            content.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,.7f,elapsed));
            mark.Assembly=Mathf.InverseLerp(.25f,1.6f,elapsed);
            titleGroup.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.05f,1.75f,elapsed));
            captionGroup.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.65f,2.15f,elapsed));
            composition.localScale=Vector3.one*Mathf.Lerp(.94f,1,Mathf.SmoothStep(0,1,elapsed/6.4f));
            var line=accentLine.rectTransform;line.localScale=new Vector3(Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.4f,2.4f,elapsed)),1,1);
            if(!sounded&&elapsed>=1.5f){sounded=true;if(signature&&signature.clip)signature.Play();}
            if(elapsed>.7f&&SkipRequested())break;
            yield return null;
        }
        float from=content.alpha;
        for(float t=0;t<.35f;t+=Time.unscaledDeltaTime){content.alpha=from*(1-Mathf.SmoothStep(0,1,t/.35f));yield return null;}
        // Leave a black screen for MainMenu's existing fade to reveal the menu.
        ReleaseInput();IsPlaying=false;gameObject.SetActive(false);
    }
    private static bool SkipRequested()
    {
        var k=Keyboard.current;var g=Gamepad.current;
        return (k!=null&&(k.spaceKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame||k.escapeKey.wasPressedThisFrame))
            ||(g!=null&&(g.startButton.wasPressedThisFrame||g.buttonSouth.wasPressedThisFrame));
    }
    private void ReleaseInput(){if(!locked)return;if(menuInput){menuInput.interactable=priorInteraction;menuInput.blocksRaycasts=priorRaycasts;}locked=false;}
    private void OnDisable(){ReleaseInput();IsPlaying=false;}
}
