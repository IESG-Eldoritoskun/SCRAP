using UnityEngine;

/// <summary>Crossfades the four interior themes at the building boundaries.</summary>
[DisallowMultipleComponent]
public sealed class ScrapZoneMusic : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float musicVolume = .14f;
    [SerializeField, Min(.1f)] private float fadeSeconds = 3f;
    private readonly Bounds[] zones =
    {
        new Bounds(new Vector3(18.4f, 3f, 6f), new Vector3(16.8f, 16f, 34.8f)),
        new Bounds(new Vector3(200f, 3f, 83f), new Vector3(24.8f, 16f, 42.8f)),
        new Bounds(new Vector3(196f, 3f, -150f), new Vector3(36.8f, 16f, 34.8f)),
        new Bounds(new Vector3(420f, 3f, 1.41f), new Vector3(36.8f, 16f, 36.8f))
    };
    private readonly Bounds startingBay = new Bounds(new Vector3(5.4f, 3f, 0f), new Vector3(10.8f, 16f, 12.8f));
    private AudioSource[] tracks;
    private ScrapFirstPersonPlayer player;
    private ScrapRobotIntegrity integrity;
    private ScrapBattery battery;
    private int currentZone = -1;
    private bool paused;
    private float checkTimer;

    private void Awake()
    {
        player = GetComponent<ScrapFirstPersonPlayer>();
        integrity=GetComponent<ScrapRobotIntegrity>();battery=GetComponent<ScrapBattery>();
        string[] names = { "Taller", "Ensamblaje", "Reciclaje", "Nucleo", "Exterior" };
        tracks = new AudioSource[names.Length];
        for (int i = 0; i < tracks.Length; i++)
        {
            var child = new GameObject("Musica - " + names[i]);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.clip = Resources.Load<AudioClip>("ScrapAudio/Score/" + names[i]);
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.priority = 160;
            tracks[i] = source;
        }
    }

    private bool Inside(int zone, Vector3 point, float margin)
    {
        if(zone>=zones.Length)return false;
        var bounds = zones[zone];
        bounds.Expand(margin * 2f);
        if (bounds.Contains(point)) return true;
        var bay = startingBay;
        bay.Expand(margin * 2f);
        return zone == 0 && bay.Contains(point);
    }

    private void Update()
    {
        bool shouldPause = !player || !player.isActiveAndEnabled || Time.timeScale <= 0f || !Application.isFocused;
        if (shouldPause != paused)
        {
            paused = shouldPause;
            foreach (var source in tracks)
                if (paused) source.Pause(); else source.UnPause();
        }
        if (paused) return;
        checkTimer -= Time.deltaTime;
        if (checkTimer <= 0f)
        {
            checkTimer = .2f;
            if (currentZone < 0 || !Inside(currentZone, transform.position, .6f))
            {
                currentZone = -1;
                for (int i = 0; i < zones.Length; i++)
                    if (Inside(i, transform.position, 0f)) { currentZone = i; break; }
            }
        }
        bool damaged=integrity&&integrity.RecentlyDamaged||battery&&battery.RecentlyDamaged;
        for (int i = 0; i < tracks.Length; i++)
        {
            var source = tracks[i];
            int active=currentZone<0?4:currentZone;
            float target = i == active ? musicVolume*.65f*ScrapInterfaceAudio.MusicGain*(damaged?.55f:1f) : 0f;
            if (target > 0f && !source.isPlaying && source.clip) source.Play();
            source.volume = Mathf.MoveTowards(source.volume, target, Time.deltaTime * musicVolume / fadeSeconds);
            if (target == 0f && source.volume <= 0f && source.isPlaying) source.Stop();
        }
    }

    private void OnDisable()
    {
        currentZone = -1;
        checkTimer = 0f;
        paused = false;
        if (tracks == null) return;
        foreach (var source in tracks)
        {
            if (!source) continue;
            source.Stop();
            source.volume = 0f;
        }
    }

    private void OnDestroy()
    {
        if (tracks == null) return;
        foreach (var source in tracks)
            if (source) Destroy(source.gameObject);
    }
}
