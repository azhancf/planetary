using System.Collections.Generic;
using UnityEngine;

public class WorldEntity : MonoBehaviour
{
    public static readonly List<WorldEntity> ActiveEntities = new();

    public Vector3d WorldPosition;

    void OnEnable() => ActiveEntities.Add(this);
    void OnDisable() => ActiveEntities.Remove(this);

    void Start()
    {
        SyncFromTransform(FloatingOrigin.OriginPosition);
    }

    // Call this before shifting to capture physics/transform movement since the last shift
    public void SyncFromTransform(Vector3d currentOrigin)
    {
        WorldPosition = currentOrigin + new Vector3d(transform.position);
    }

    // Call this after shifting OriginPosition
    public void ApplyToTransform(Vector3d newOrigin)
    {
        transform.position = (Vector3)(WorldPosition - newOrigin);
    }
}