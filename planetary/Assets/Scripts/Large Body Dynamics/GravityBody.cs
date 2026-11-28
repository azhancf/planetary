using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(WorldEntity))]
public class GravityBody : MonoBehaviour
{
    public static readonly List<GravityBody> ActiveBodies = new();

    [Header("Gravity & SOI (Meters)")]
    [Tooltip("Gravitational acceleration at SurfaceRadius in m/s² (e.g., 9.81 for Earth, 0.0005 for a comet).")]
    public double SurfaceGravity = 9.81;

    [Tooltip("Authoritative radius of the body in meters (used for gravity, local transform range, and scaled-space proxies).")]
    public double SurfaceRadius = 6371000.0;

    [Tooltip("Sphere of Influence radius in meters. Gravity only applies inside this distance.")]
    public double SOIRadius = 924000000.0;

    public WorldEntity Entity { get; private set; }

    void Awake()
    {
        Entity = GetComponent<WorldEntity>();
    }

    void OnEnable() => ActiveBodies.Add(this);
    void OnDisable() => ActiveBodies.Remove(this);

    /// <summary>
    /// Returns the innermost GravityBody whose SOI contains worldPos, or null in deep space.
    /// </summary>
    public static GravityBody GetDominantBody(Vector3d worldPos)
    {
        GravityBody dominant = null;
        double smallestSOI = double.MaxValue;

        for (int i = 0; i < ActiveBodies.Count; i++)
        {
            GravityBody body = ActiveBodies[i];
            if (body == null || body.Entity == null) continue;

            Vector3d offset = body.Entity.WorldPosition - worldPos;
            double dist = offset.Magnitude;

            if (dist <= body.SOIRadius && body.SOIRadius < smallestSOI)
            {
                smallestSOI = body.SOIRadius;
                dominant = body;
            }
        }

        return dominant;
    }

    /// <summary>
    /// Computes inverse-square gravitational acceleration vector (m/s²) at worldPos.
    /// </summary>
    public Vector3 GetGravityAcceleration(Vector3d worldPos)
    {
        Vector3d toCenter = Entity.WorldPosition - worldPos;
        double dist = toCenter.Magnitude;

        if (dist <= 0.001 || dist > SOIRadius)
            return Vector3.zero;

        // Clamp minimum distance to SurfaceRadius so sub-surface tunneling doesn't cause infinite force
        double effectiveDist = Math.Max(dist, SurfaceRadius * 0.1);
        double accelMag = SurfaceGravity * Math.Pow(SurfaceRadius / effectiveDist, 2.0);

        Vector3 dir = new Vector3(
            (float)(toCenter.x / dist),
            (float)(toCenter.y / dist),
            (float)(toCenter.z / dist)
        );

        return dir * (float)accelMag;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.7f, 1f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, (float)SOIRadius);
    }
}