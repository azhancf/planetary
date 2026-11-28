using System.Collections.Generic;
using UnityEngine;

public class WorldEntity : MonoBehaviour
{
    public static readonly List<WorldEntity> ActiveEntities = new();

    [Tooltip("Authoritative 64-bit coordinates in meters.")]
    public Vector3d WorldPosition;

    [Tooltip("Check this for stars, planets, moons, and 64-bit orbital bodies whose WorldPosition is driven by double math rather than Unity's Transform/Rigidbody.")]
    public bool IsCelestialBody = false;

    [Tooltip("Celestial bodies beyond this distance keep Transform.position parked at (0,0,0) to avoid 32-bit float warnings and PhysX broadphase issues.")]
    public double LocalTransformRange = 100000.0;

    void OnEnable() => ActiveEntities.Add(this);
    void OnDisable() => ActiveEntities.Remove(this);

    void Start()
    {
        if (IsCelestialBody)
        {
            // Preserve the Inspector/script 64-bit WorldPosition and position the Transform relative to it
            ApplyToTransform(FloatingOrigin.OriginPosition);
        }
        else
        {
            // Capture the initial 1:1 scene placement into 64-bit coordinates
            SyncFromTransform(FloatingOrigin.OriginPosition);
        }
    }

    // Called by FloatingOrigin BEFORE shifting OriginPosition
    public void SyncFromTransform(Vector3d currentOrigin)
    {
        // Never overwrite 64-bit driven bodies from their 32-bit Transform
        if (IsCelestialBody) return;

        WorldPosition = currentOrigin + new Vector3d(transform.position);
    }

    // Called by FloatingOrigin AFTER shifting OriginPosition
    public void ApplyToTransform(Vector3d newOrigin)
    {
        Vector3d rel = WorldPosition - newOrigin;

        if (IsCelestialBody && rel.Magnitude > LocalTransformRange)
        {
            transform.position = Vector3.zero;
            return;
        }

        transform.position = new Vector3((float)rel.x, (float)rel.y, (float)rel.z);
    }

    // Convenience helper for CelestialOrbit / OrbitalBody64 after updating WorldPosition
    public void SyncTransformToOrigin()
    {
        ApplyToTransform(FloatingOrigin.OriginPosition);
    }
}