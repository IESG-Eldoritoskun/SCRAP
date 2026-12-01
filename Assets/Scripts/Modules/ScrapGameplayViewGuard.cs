using UnityEngine;

/// <summary>Keep one gameplay listener/camera when a menu temporarily disables the movement component.</summary>
[DefaultExecutionOrder(1000)]
public sealed class ScrapGameplayViewGuard : MonoBehaviour
{
    public Camera gameplayCamera;
    private AudioListener listener;
    private void Awake() { if (gameplayCamera) listener = gameplayCamera.GetComponent<AudioListener>(); }
    private void LateUpdate()
    {
        if (!gameplayCamera || !listener || !gameplayCamera.gameObject.activeInHierarchy) return;
        if (FindAnyObjectByType<ScrapMainMenu>()) return;
        foreach (var other in FindObjectsByType<AudioListener>()) if (other != listener && other.enabled) other.enabled = false;
        foreach (var other in FindObjectsByType<Camera>())
            if (other != gameplayCamera && other.enabled && !other.targetTexture) other.enabled = false;
        gameplayCamera.enabled = listener.enabled = true;
    }
}
