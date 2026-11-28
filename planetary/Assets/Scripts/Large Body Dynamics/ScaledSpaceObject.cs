using System;
using UnityEngine;

public class ScaledSpaceObject : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The real 1:1 WorldEntity representing this planet, moon, or star.")]
    public WorldEntity TargetEntity;

    [Tooltip("Optional 1:1 visual mesh root to enable only when the player enters local range.")]
    public GameObject LocalVisualRoot;

    [Tooltip("Optional reference to Main Camera (falls back to Camera.main if left empty).")]
    public Camera ViewerCamera;

    [Header("Scale Settings")]
    [Tooltip("World meters per 1 scaled-space unit (1,000,000 = 1 unit per 1,000 km).")]
    private double ScaleFactor = 1000000.0;

    [Tooltip("Altitude above the surface in meters where the 1:1 local visual mesh activates.")]
    public double LocalRenderDistance = 40000.0;

    [Tooltip("Hide the scaled proxy once surface altitude is at or below this distance in meters.")]
    public double ProxyCutoffDistance = 39900.0;

    private Renderer[] scaledRenderers;

    void Awake()
    {
        scaledRenderers = GetComponentsInChildren<Renderer>(true);
        int scaledLayer = LayerMask.NameToLayer("ScaledSpace");
        if (scaledLayer != -1)
        {
            gameObject.layer = scaledLayer;
        }
    }

    void Start()
    {
        if (ViewerCamera == null)
            ViewerCamera = Camera.main;

        ValidateDistances();
    }

    private void ValidateDistances()
    {
        if (ProxyCutoffDistance > LocalRenderDistance)
        {
            enabled = false;
            throw new InvalidOperationException(
                $"[{name}] ProxyCutoffDistance ({ProxyCutoffDistance}m) cannot be greater than LocalRenderDistance ({LocalRenderDistance}m)."
            );
        }

        if (ViewerCamera != null && LocalRenderDistance > ViewerCamera.farClipPlane)
        {
            enabled = false;
            throw new InvalidOperationException(
                $"[{name}] LocalRenderDistance ({LocalRenderDistance}m) cannot be greater than ViewerCamera '{ViewerCamera.name}' far clip plane ({ViewerCamera.farClipPlane}m)."
            );
        }

        if (TargetEntity != null && LocalRenderDistance > TargetEntity.LocalTransformRange)
        {
            enabled = false;
            throw new InvalidOperationException(
                $"[{name}] LocalRenderDistance ({LocalRenderDistance}m) cannot be greater than TargetEntity '{TargetEntity.name}' LocalTransformRange ({TargetEntity.LocalTransformRange}m)."
            );
        }
    }

    void LateUpdate()
    {
        if (TargetEntity == null)
            return;

        if (ViewerCamera == null)
            ViewerCamera = Camera.main;

        // 1. Account for both the FloatingOrigin and the camera's sub-threshold local offset
        Vector3 camLocalOffset = ViewerCamera != null ? ViewerCamera.transform.position : Vector3.zero;
        Vector3d viewerWorldPos = FloatingOrigin.OriginPosition + new Vector3d(camLocalOffset);

        double radius = TargetEntity.SurfaceRadius;
        Vector3d relPos = TargetEntity.WorldPosition - viewerWorldPos;
        double centerDist = relPos.Magnitude;
        double surfaceAltitude = Math.Max(0.0, centerDist - radius);

        // 2. Place and scale the proxy relative to ScaledSpaceCamera at (0, 0, 0)
        transform.position = new Vector3(
            (float)(relPos.x / ScaleFactor),
            (float)(relPos.y / ScaleFactor),
            (float)(relPos.z / ScaleFactor)
        );
        transform.rotation = TargetEntity.transform.rotation;

        // Default Unity sphere has diameter 1 (radius 0.5), so diameter = 2 * SurfaceRadius
        float scaledDiameter = (float)((radius * 2.0) / ScaleFactor);
        transform.localScale = Vector3.one * scaledDiameter;

        // 3. Hand off between Scaled Space proxy and 1:1 Local Space visuals based on surface altitude
        bool showProxy = surfaceAltitude > ProxyCutoffDistance;
        for (int i = 0; i < scaledRenderers.Length; i++)
            scaledRenderers[i].enabled = showProxy;

        if (LocalVisualRoot != null)
        {
            bool showLocal = surfaceAltitude <= LocalRenderDistance;
            if (LocalVisualRoot.activeSelf != showLocal)
                LocalVisualRoot.SetActive(showLocal);
        }
    }
}