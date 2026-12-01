using UnityEngine;

/// <summary>Local water drawdown; the story/save state owns puzzle completion.</summary>
public sealed class ScrapRecyclingPumpPresentation : MonoBehaviour
{
    public Transform[] waterSurfaces = System.Array.Empty<Transform>();
    public float drawdown = .02f;
    public float seconds = 5f;
    private Vector3[] rest;
    private float progress;
    private bool initialized;

    private void Awake()
    {
        rest = new Vector3[waterSurfaces.Length];
        for (int i = 0; i < rest.Length; i++) if (waterSurfaces[i]) rest[i] = waterSurfaces[i].localPosition;
    }

    private void Update()
    {
        var story = ScrapWorkshopStory.Active;
        if (!story || !ScrapSaveSystem.Active || !ScrapSaveSystem.Active.IsReady) return;
        float target = story.RecyclingPumped ? 1 : 0;
        // Loaded completed saves show the settled level, without replaying the event.
        if (!initialized) { progress = target; initialized = true; }
        progress = Mathf.MoveTowards(progress, target, Time.deltaTime / Mathf.Max(.1f, seconds));
        float depth = Mathf.SmoothStep(0, drawdown, progress);
        for (int i = 0; i < rest.Length; i++) if (waterSurfaces[i]) waterSurfaces[i].localPosition = rest[i] - Vector3.up * depth;
    }
}
