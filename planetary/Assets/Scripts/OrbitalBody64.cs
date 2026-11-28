using UnityEngine;

[RequireComponent(typeof(WorldEntity))]
public class OrbitalBody64 : MonoBehaviour
{
    public Vector3d Velocity;
    public GravityBody[] GravitySources;

    private WorldEntity entity;
    private Vector3d currentAcceleration;

    void Awake()
    {
        entity = GetComponent<WorldEntity>();
    }

    void Start()
    {
        currentAcceleration = ComputeGravityAcceleration(entity.WorldPosition);
    }

    void FixedUpdate()
    {
        double dt = Time.fixedDeltaTime;

        // 1. Advance position using current acceleration
        Vector3d nextPos = entity.WorldPosition + Velocity * dt + 0.5 * currentAcceleration * (dt * dt);

        // 2. Compute new gravity at the updated 64-bit position
        Vector3d nextAccel = ComputeGravityAcceleration(nextPos);

        // 3. Complete Velocity Verlet step
        StepVerlet(ref entity.WorldPosition, ref Velocity, currentAcceleration, nextAccel, dt);
        currentAcceleration = nextAccel;

        entity.SyncTransformToOrigin();
    }

    private void StepVerlet(ref Vector3d pos, ref Vector3d vel, Vector3d accel, Vector3d nextAccel, double dt)
    {
        pos += vel * dt + 0.5 * accel * (dt * dt);
        vel += 0.5 * (accel + nextAccel) * dt;
    }

    private Vector3d ComputeGravityAcceleration(Vector3d worldPos)
    {
        Vector3d totalAccel = Vector3d.zero;
        if (GravitySources == null) return totalAccel;

        foreach (var body in GravitySources)
        {
            if (body == null) continue;
            WorldEntity bodyEntity = body.GetComponent<WorldEntity>();
            if (bodyEntity == null) continue;

            Vector3d toBody = bodyEntity.WorldPosition - worldPos;
            double dist = toBody.Magnitude;
            if (dist <= 1.0 || dist > body.SOIRadius) continue;

            // g = g_surface * (R / r)^2
            double ratio = body.SurfaceRadius / dist;
            double accelMag = body.SurfaceGravity * ratio * ratio;
            totalAccel += (toBody / dist) * accelMag;
        }
        return totalAccel;
    }
}