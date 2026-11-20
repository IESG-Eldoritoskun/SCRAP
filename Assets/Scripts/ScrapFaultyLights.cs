using System;
using UnityEngine;

/// <summary>Restrained electrical faults on damaged fixtures near the player.</summary>
public sealed class ScrapFaultyLights : MonoBehaviour
{
    [Serializable]
    public sealed class Fixture
    {
        public Light lamp;
        public ParticleSystem sparks;
        [NonSerialized] public float nominalIntensity;
        [NonSerialized] public float timer;
        [NonSerialized] public float flash;
        [NonSerialized] public AudioSource audio;
    }

    [SerializeField] private Fixture[] fixtures = Array.Empty<Fixture>();
    [SerializeField] private Bounds zoneBounds;
    private ScrapFirstPersonPlayer player;

    private void Awake()
    {
        foreach (var fixture in fixtures)
        {
            fixture.audio = ScrapInteractionAudio.Source(fixture.sparks.transform, "Descarga de lampara");
            fixture.nominalIntensity = fixture.lamp.intensity;
            fixture.timer = UnityEngine.Random.Range(2f, 6f);
            fixture.sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void Update()
    {
        if (!player) player = FindFirstObjectByType<ScrapFirstPersonPlayer>();
        if (Time.deltaTime <= 0f) return;
        bool inside = player && player.isActiveAndEnabled && zoneBounds.Contains(player.transform.position);
        foreach (var fixture in fixtures)
        {
            bool nearby = inside && (player.transform.position - fixture.lamp.transform.position).sqrMagnitude < 32f * 32f;
            fixture.flash = Mathf.Max(0f, fixture.flash - Time.deltaTime);
            if (nearby)
            {
                fixture.timer -= Time.deltaTime;
                if (fixture.timer <= 0f)
                {
                    fixture.timer = UnityEngine.Random.Range(3.5f, 8f);
                    fixture.flash = .3f;
                    fixture.sparks.Emit(UnityEngine.Random.Range(12, 23));
                    ScrapInteractionAudio.Spark(fixture.audio);
                }
            }
            float strength = .65f;
            if (nearby && fixture.flash > .22f) strength = 1.2f;
            else if (nearby && fixture.flash > .08f) strength = .08f;
            fixture.lamp.intensity = fixture.nominalIntensity * strength;
        }
    }

    private void OnDisable()
    {
        foreach (var fixture in fixtures)
        {
            if (fixture.audio) fixture.audio.Stop();
            if (fixture.lamp) fixture.lamp.intensity = fixture.nominalIntensity;
            if (fixture.sparks) fixture.sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
