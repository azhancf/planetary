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

    [Tooltip("Real-world radius of the body in meters.")]
    public double RealRadiusMeters = 6371000.0;

    [Tooltip("Distance in meters where the 1:1 local visual mesh activates.")]
    public double LocalRenderDistance = 40000.0;

    [Tooltip("Hide the scaled proxy once closer than or equal to this distance.")]
    public double ProxyCutoffDistance = 40000.0;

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

    void LateUpdate()
    {
        if (TargetEntity == null)
            return;

        if (ViewerCamera == null)
            ViewerCamera = Camera.main;

        // 1. Account for both the FloatingOrigin and the camera's sub-threshold local offset
        Vector3 camLocalOffset = ViewerCamera != null ? ViewerCamera.transform.position : Vector3.zero;
        Vector3d viewerWorldPos = FloatingOrigin.OriginPosition + new Vector3d(camLocalOffset);

        Vector3d relPos = TargetEntity.WorldPosition - viewerWorldPos;
        double dist = relPos.Magnitude;

        // 2. Place and scale the proxy relative to ScaledSpaceCamera at (0, 0, 0)
        transform.position = new Vector3(
            (float)(relPos.x / ScaleFactor),
            (float)(relPos.y / ScaleFactor),
            (float)(relPos.z / ScaleFactor)
        );
        transform.rotation = TargetEntity.transform.rotation;

        // Default Unity sphere has diameter 1 (radius 0.5), so diameter = 2 * RealRadiusMeters
        float scaledDiameter = (float)((RealRadiusMeters * 2.0) / ScaleFactor);
        transform.localScale = Vector3.one * scaledDiameter;

        // 3. Hand off between Scaled Space proxy and 1:1 Local Space visuals
        bool showProxy = dist > ProxyCutoffDistance;
        for (int i = 0; i < scaledRenderers.Length; i++)
            scaledRenderers[i].enabled = showProxy;

        if (LocalVisualRoot != null)
        {
            bool showLocal = dist <= LocalRenderDistance;
            if (LocalVisualRoot.activeSelf != showLocal)
                LocalVisualRoot.SetActive(showLocal);
        }
    }
}