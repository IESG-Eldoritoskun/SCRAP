using System;
using UnityEngine;

public sealed class ScrapAssemblyMachinery : MonoBehaviour
{
    [Serializable]
    public sealed class Conveyor
    {
        public Transform[] slats;
        public Transform[] rollers;
        public Transform[] boxes;
        public Vector3 direction;
        public float length;
        [NonSerialized] public Vector3[] slatPositions;
        [NonSerialized] public Vector3[] boxPositions;
        [NonSerialized] public Quaternion[] rollerRotations;
    }

    [SerializeField] private Bounds activationBounds;
    [SerializeField] private Conveyor[] conveyors;
    [SerializeField] private Transform[] shoulders;
    [SerializeField] private Transform[] elbows;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField] private Light faultLight;
    private Quaternion[] shoulderRest, elbowRest;
    private ScrapFirstPersonPlayer player;
    private float motionTime, speed, sparkTimer;
    private bool active;
    private AudioSource sparkAudio;
    public Vector3 SoundPosition => conveyors != null && conveyors.Length > 0 && conveyors[0].slats.Length > 0 ? conveyors[0].slats[0].position : transform.position;

    private void Awake()
    {
        if (sparks) sparkAudio = ScrapInteractionAudio.Source(sparks.transform, "Descarga del brazo");
        foreach (var belt in conveyors)
        {
            belt.slatPositions = Array.ConvertAll(belt.slats, t => t.position);
            belt.boxPositions = Array.ConvertAll(belt.boxes, t => t.position);
            belt.rollerRotations = Array.ConvertAll(belt.rollers, t => t.localRotation);
        }
        shoulderRest = Array.ConvertAll(shoulders, t => t.localRotation);
        elbowRest = Array.ConvertAll(elbows, t => t.localRotation);
        if (sparks) sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (faultLight) faultLight.enabled = false;
    }

    private void Update()
    {
        if (!player) player = FindFirstObjectByType<ScrapFirstPersonPlayer>();
        active = player && player.isActiveAndEnabled && activationBounds.Contains(player.transform.position);
        speed = Mathf.MoveTowards(speed, active ? 1f : 0f, Time.deltaTime * .7f);
        if (Time.deltaTime <= 0f) return;
        motionTime += Time.deltaTime * speed;
        if (speed > 0f)
        {
            foreach (var belt in conveyors)
            {
                for (int i = 0; i < belt.slats.Length; i++)
                    belt.slats[i].position = Wrap(belt.slatPositions[i], belt, motionTime * .42f);
                for (int i = 0; i < belt.boxes.Length; i++)
                    belt.boxes[i].position = Wrap(belt.boxPositions[i], belt, motionTime * .42f);
                for (int i = 0; i < belt.rollers.Length; i++)
                    belt.rollers[i].localRotation = belt.rollerRotations[i] * Quaternion.AngleAxis(motionTime * 90f, Vector3.up);
            }
            for (int i = 0; i < shoulders.Length; i++)
            {
                float phase = motionTime * .65f + i * 2f;
                float angle = Mathf.Sin(phase) * 10f;
                float bend = Mathf.Sin(phase + .8f) * 14f;
                if (i == 1)
                {
                    // A stalled drive tries to advance, recoils, then holds.
                    float cycle = Mathf.Repeat(motionTime, 7f);
                    float attempt = Mathf.Clamp01(cycle / 1.5f);
                    angle = cycle < 2f ? attempt * 7f : 7f + Mathf.Sin(motionTime * 32f) * 1.5f;
                    bend = cycle < 2f ? -attempt * 9f : -9f + Mathf.Sin(motionTime * 27f) * 2f;
                }
                shoulders[i].localRotation = shoulderRest[i] * Quaternion.Euler(0f, 0f, angle);
                elbows[i].localRotation = elbowRest[i] * Quaternion.Euler(0f, 0f, bend);
            }
        }
        sparkTimer -= Time.deltaTime;
        if (faultLight) faultLight.enabled = active && sparkTimer > -.12f && sparkTimer <= 0f;
        if (active && sparkTimer < -.12f)
        {
            sparkTimer = UnityEngine.Random.Range(2.5f, 5f);
            if (sparks) sparks.Emit(UnityEngine.Random.Range(14, 25));
            ScrapInteractionAudio.Spark(sparkAudio);
        }
        if (!active && sparks) sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private static Vector3 Wrap(Vector3 position, Conveyor belt, float offset)
    {
        Vector3 start = belt.slatPositions[0];
        float distance = Vector3.Dot(position - start, belt.direction);
        return position + belt.direction * (Mathf.Repeat(distance + offset, belt.length) - distance);
    }

    private void OnDisable()
    {
        if (sparkAudio) sparkAudio.Stop();
        if (sparks) sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (faultLight) faultLight.enabled = false;
    }
}
