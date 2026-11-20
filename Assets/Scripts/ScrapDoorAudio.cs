using UnityEngine;

/// <summary>Motor follows actual gate movement, including pauses and reversals.</summary>
[DisallowMultipleComponent]
public sealed class ScrapDoorAudio : MonoBehaviour
{
    private AudioSource motor, details;
    private int direction;
    private void Awake()
    {
        motor = ScrapInteractionAudio.Source(transform, "Motor del porton");
        motor.clip = ScrapInteractionAudio.Clip("door_motor");
        motor.loop = true;
        motor.volume = .16f;
        details = ScrapInteractionAudio.Source(transform, "Mecanismo del porton");
    }
    public void SetMotion(float previous, float current)
    {
        int next = Mathf.Abs(current - previous) > .000001f ? (current > previous ? 1 : -1) : 0;
        if (next == direction) return;
        if (next != 0)
        {
            motor.pitch = next > 0 ? 1f : .92f;
            if (!motor.isPlaying) motor.Play();
            details.PlayOneShot(ScrapInteractionAudio.Clip(next > 0 ? "door_open" : "door_close"), .3f);
        }
        else
        {
            motor.Stop();
            if (current <= .001f || current >= .999f)
                details.PlayOneShot(ScrapInteractionAudio.Clip("door_stop"), .3f);
        }
        direction = next;
    }
    private void OnDisable()
    {
        if (motor) motor.Stop();
        if (details) details.Stop();
        direction = 0;
    }
}
