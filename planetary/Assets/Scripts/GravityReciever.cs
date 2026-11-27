using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(WorldEntity))]
public class GravityReceiver : MonoBehaviour
{
    [Header("Orientation Alignment")]
    [Tooltip("When true, rotates the object's local 'up' axis to oppose gravity (useful for characters, landers, or rovers; disable for tumbling debris/props).")]
    public bool AlignUprightToGravity = false;
    public float GravityAlignSpeed = 8f;

    [Header("Collision Safety")]
    [Tooltip("Prevents fast-falling objects from tunneling through spherical bodies.")]
    public bool EnforceContinuousCollision = true;

    public GravityBody CurrentSOI { get; private set; }
    public Vector3 GravityAcceleration { get; private set; }
    public bool IsInOuterSpace => CurrentSOI == null;

    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;

        if (EnforceContinuousCollision && !rb.isKinematic)
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    void FixedUpdate()
    {
        if (rb.isKinematic)
            return;

        Vector3d currentWorldPos = FloatingOrigin.OriginPosition + new Vector3d(rb.position);

        // 1. Query the innermost Sphere of Influence containing this object
        CurrentSOI = GravityBody.GetDominantBody(currentWorldPos);
        GravityAcceleration = CurrentSOI != null
            ? CurrentSOI.GetGravityAcceleration(currentWorldPos)
            : Vector3.zero;

        // 2. Apply gravitational acceleration
        if (GravityAcceleration.sqrMagnitude > 0f)
            rb.AddForce(GravityAcceleration, ForceMode.Acceleration);

        // 3. Optionally align upright to the local gravity vector
        if (AlignUprightToGravity && !IsInOuterSpace && GravityAcceleration.sqrMagnitude > 0.0001f)
            AlignToGravity(GravityAcceleration);
    }

    private void AlignToGravity(Vector3 gravity)
    {
        Vector3 targetUp = -gravity.normalized;
        Quaternion alignDelta = Quaternion.FromToRotation(transform.up, targetUp);
        Quaternion targetRot = alignDelta * rb.rotation;

        rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, GravityAlignSpeed * Time.fixedDeltaTime));
    }
}