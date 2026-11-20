using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public sealed class ScrapPushCrate : MonoBehaviour
{
    private Rigidbody body;
    private BoxCollider box;
    private Vector3 start;
    private Vector3 lastSafePosition;
    private Vector3 pushDirection;
    private Vector3 horizontalVelocity;
    private float pushStrength=1;
    private float lastPushTime = float.NegativeInfinity;
    private readonly RaycastHit[] groundHits = new RaycastHit[8];
    private readonly RaycastHit[] obstacleHits = new RaycastHit[24];
    public int RecoveryCount { get; private set; }
    public Rigidbody Body => body;
    private void Awake()
    {
        body = GetComponent<Rigidbody>(); box = GetComponent<BoxCollider>();
        // A guided heavy object cannot bounce off the CharacterController or fall through tiny floor seams.
        body.isKinematic = true;
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        start = lastSafePosition = body.position;
    }
    public void Push(Vector3 direction,float strength=1f)
    {
        direction.y = 0;
        if (direction.sqrMagnitude < .001f) return;
        // CharacterController callbacks run on render frames; consume the request in the physics loop.
        pushDirection = direction.normalized;
        pushStrength=Mathf.Clamp(strength,1,2);
        lastPushTime = Time.time;
        body.WakeUp();
    }
    public void ResetCrate()
    {
        MoveTo(start);
    }
    public void RestorePosition(Vector3 position)=>MoveTo(position);
    private void MoveTo(Vector3 position)
    {
        lastPushTime = float.NegativeInfinity;
        pushDirection = Vector3.zero;
        horizontalVelocity = Vector3.zero;
        body.position = position;
        // Synchronize the interpolated visual pose too, so resets do not display a one-frame return.
        transform.position = position;
        body.WakeUp();
    }
    private bool Supported(Vector3 displacement, out float floorHeight)
    {
        var bounds = box.bounds;
        floorHeight = float.NegativeInfinity;
        for (int corner = 0; corner < 4; corner++)
        {
            var origin = new Vector3(bounds.center.x + bounds.extents.x * .8f * ((corner & 1) == 0 ? -1 : 1),
                bounds.min.y + .2f, bounds.center.z + bounds.extents.z * .8f * ((corner & 2) == 0 ? -1 : 1)) + displacement;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, .45f, ~0, QueryTriggerInteraction.Ignore);
            bool supported = false;
            for (int i = 0; i < count; i++)
                if (groundHits[i].rigidbody != body && groundHits[i].normal.y > .7f
                    && !(groundHits[i].collider is CharacterController))
                { supported = true; floorHeight = Mathf.Max(floorHeight, groundHits[i].point.y); }
            if (!supported) return false;
        }
        return true;
    }
    private void FixedUpdate()
    {
        if (body.position.y < lastSafePosition.y - 3f)
        {
            RecoveryCount++;
            MoveTo(lastSafePosition);
            return;
        }
        var target = Time.time - lastPushTime < .15f ? pushDirection * 1.65f * Mathf.Lerp(1,1.5f,pushStrength-1) : Vector3.zero;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, target, 12f * Time.fixedDeltaTime);
        var displacement = horizontalVelocity * Time.fixedDeltaTime;
        var bounds = box.bounds;
        float distance = displacement.magnitude;
        if (distance > .0001f)
        {
            var direction = displacement / distance;
            var extents = Vector3.Max(bounds.extents - Vector3.one * .025f, Vector3.one * .01f);
            int count = Physics.BoxCastNonAlloc(bounds.center, extents, direction, obstacleHits,
                Quaternion.identity, distance + .03f, ~0, QueryTriggerInteraction.Ignore);
            for (int i=0;i<count;i++)
                if (obstacleHits[i].rigidbody != body)
                    distance = Mathf.Min(distance, Mathf.Max(0, obstacleHits[i].distance - .03f));
            displacement = direction * distance;
        }
        if (!Supported(displacement, out float floor)) { horizontalVelocity = Vector3.zero; return; }
        // Follow only small height changes; stop at unsupported edges instead of teleporting to the spawn point.
        displacement.y = floor + .005f - bounds.min.y;
        body.MovePosition(body.position + displacement);
        lastSafePosition = body.position;
    }
}
