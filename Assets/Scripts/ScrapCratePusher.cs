using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class ScrapCratePusher : MonoBehaviour
{
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.normal.y > .5f) return;
        var direction = new Vector3(hit.moveDirection.x, 0, hit.moveDirection.z);
        // Contact separation and gravity must never pull the crate back toward the player.
        if (direction.sqrMagnitude < .001f || Vector3.Dot(direction.normalized, hit.normal) > -.2f) return;
        var crate = hit.collider.GetComponentInParent<ScrapPushCrate>();
        if (crate) { var stats=GetComponent<ScrapRobotProgression>();crate.Push(direction,stats?stats.StrengthMultiplier:1f); }
    }
}
