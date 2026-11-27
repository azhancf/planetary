using UnityEngine;

public class ScaledSpaceObject : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The real 1:1 WorldEntity representing this planet, moon, or star.")]
    public WorldEntity TargetEntity;

    [Tooltip("Optional 1:1 visual mesh root to enable only when the player enters local range.")]
    public GameObject LocalVisualRoot;

    [Header("Scale Settings")]
    [Tooltip("World meters per 1 scaled-space unit (100,000 = 1 unit per 100 km).")]
    public double ScaleFactor = 100000.0;

    [Tooltip("Real-world radius of the body in meters.")]
    public double RealRadiusMeters = 6371000.0;

    [Tooltip("Distance in meters where the 1:1 local visual mesh activates.")]
    public double LocalRenderDistance = 40000.0;

    [Tooltip("Hide the scaled proxy once closer than this distance so it never pokes through 1:1 terrain.")]
    public double ProxyCutoffDistance = 15000.0;

    private Renderer[] scaledRenderers;

    void Awake()
    {
        scaledRenderers = GetComponentsInChildren<Renderer>(true);
        gameObject.layer = LayerMask.NameToLayer("ScaledSpace");
    }

    void LateUpdate()
    {
        if (TargetEntity == null)
            return;

        // 1. Compute exact 64-bit offset from the current floating origin
        Vector3d relPos = TargetEntity.WorldPosition - FloatingOrigin.OriginPosition;
        double dist = relPos.Magnitude;

        // 2. Place and scale the proxy inside ScaledSpaceCamera's safe range
        transform.position = new Vector3(
            (float)(relPos.x / ScaleFactor),
            (float)(relPos.y / ScaleFactor),
            (float)(relPos.z / ScaleFactor)
        );
        transform.rotation = TargetEntity.transform.rotation;

        // Default Unity sphere has diameter 1 (radius 0.5), so diameter = 2 * RealRadiusMeters
        float scaledDiameter = (float)((RealRadiusMeters * 2.0) / ScaleFactor);
        transform.localScale = Vector3.one * scaledDiameter;

        // 3. Hand off cleanly between Scaled Space and 1:1 Local Space
        bool showProxy = dist > ProxyCutoffDistance;
        for (int i = 0; i < scaledRenderers.Length; i++)
            scaledRenderers[i].enabled = showProxy;

        if (LocalVisualRoot != null)
            LocalVisualRoot.SetActive(dist <= LocalRenderDistance);
    }
}