using System.Collections.Generic;
using UnityEngine;

/// <summary>Shared short effects; clips are loaded once, sources belong to their scene.</summary>
public static class ScrapInteractionAudio
{
    private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    public static AudioClip Clip(string name)
    {
        if (!clips.TryGetValue(name, out var clip))
        {
            clip = Resources.Load<AudioClip>("ScrapAudio/Interactions/" + name);
            clips[name] = clip;
        }
        return clip;
    }
    public static AudioSource Source(Transform host, string label, bool spatial = true)
    {
        var child = new GameObject(label);
        child.transform.SetParent(host, false);
        var source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = spatial ? 1f : 0f;
        source.dopplerLevel = 0f;
        source.minDistance = 2f;
        source.maxDistance = 22f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.priority = 100;
        return source;
    }
    public static void Spark(AudioSource source)
    {
        if (!source) return;
        source.pitch = Random.Range(.94f, 1.06f);
        source.PlayOneShot(Clip("spark_0" + Random.Range(0, 3)), .25f);
    }
}
