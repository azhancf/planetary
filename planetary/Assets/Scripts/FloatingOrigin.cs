// Based on the Unity Wiki FloatingOrigin script by Peter Stirling
// URL: http://wiki.unity3d.com/index.php/Floating_Origin

using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FloatingOrigin : MonoBehaviour
{
    public static Vector3d OriginPosition { get; private set; }
    public static event Action<Vector3> OnOriginShifted;

    public Transform ReferenceObject;
    public float Threshold = 2000f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticOrigin()
    {
        OriginPosition = Vector3d.zero;
    }

    void Awake()
    {
        OriginPosition = Vector3d.zero;
    }

    void FixedUpdate()
    {
        if (ReferenceObject == null) return;

        Vector3 offset = ReferenceObject.position;
        if (offset.magnitude <= Threshold) return;

        // 1. Save exact double positions of all tracked entities before shifting
        foreach (var entity in WorldEntity.ActiveEntities)
            entity.SyncFromTransform(OriginPosition);

        // 2. Advance the 64-bit origin
        OriginPosition += new Vector3d(offset);

        // 3. Re-place all entities relative to the new origin
        foreach (var entity in WorldEntity.ActiveEntities)
            entity.ApplyToTransform(OriginPosition);

        // 4. Sync PhysX colliders immediately so raycasts/contacts don't lag 1 frame
        Physics.SyncTransforms();

        // 5. Shift trails, particles, and cameras via event
        ShiftVFX(offset);
        OnOriginShifted?.Invoke(offset);
    }

    private void ShiftVFX(Vector3 offset)
    {
        foreach (var trail in FindObjectsByType<TrailRenderer>())
        {
            var positions = new Vector3[trail.positionCount];
            int count = trail.GetPositions(positions);
            for (int i = 0; i < count; i++) positions[i] -= offset;
            trail.SetPositions(positions);
        }

        foreach (var line in FindObjectsByType<LineRenderer>())
        {
            if (!line.useWorldSpace) continue;
            var positions = new Vector3[line.positionCount];
            int count = line.GetPositions(positions);
            for (int i = 0; i < count; i++) positions[i] -= offset;
            line.SetPositions(positions);
        }
    }
}