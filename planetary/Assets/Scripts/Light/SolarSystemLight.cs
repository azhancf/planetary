using UnityEngine;

[RequireComponent(typeof(Light))]
public class SolarSystemLight : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The Sun's WorldEntity component.")]
    public WorldEntity SunEntity;
    [Tooltip("Reference point for lighting direction and distance (usually Player or Main Camera).")]
    public Transform Viewer;

    [Header("Solar Brightness & Attenuation")]
    [Tooltip("Light intensity at ReferenceDistance (e.g., Earth's orbital distance).")]
    public float ReferenceIntensity = 2.6f;
    [Tooltip("Distance in meters where ReferenceIntensity applies (e.g., 149,600,000,000 for 1 AU, or your system's main planet orbit).")]
    public double ReferenceDistance = 10000000.0;
    public float MinIntensity = 0.08f;
    public float MaxIntensity = 6.0f;
    public Color SunlightColor = new Color(1.0f, 0.95f, 0.88f);

    [Header("Planetary Eclipse / Night-Side Occlusion")]
    [Tooltip("Layers that represent solid planets/moons capable of blocking the sun beyond shadow distance.")]
    public LayerMask PlanetOccluderMask;

    private Light dirLight;

    void Awake()
    {
        dirLight = GetComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.color = SunlightColor;
    }

    void LateUpdate()
    {
        if (SunEntity == null || Viewer == null)
            return;

        Vector3d viewerWorldPos = FloatingOrigin.OriginPosition + new Vector3d(Viewer.position);
        Vector3d toViewer = viewerWorldPos - SunEntity.WorldPosition;
        double dist = toViewer.Magnitude;

        if (dist < 1.0)
            return;

        // 1. Aim directional light strictly along the Sun -> Viewer vector
        Vector3 lightDir = new Vector3(
            (float)(toViewer.x / dist),
            (float)(toViewer.y / dist),
            (float)(toViewer.z / dist)
        );
        transform.rotation = Quaternion.LookRotation(lightDir, Vector3.up);

        // 2. Inverse-square brightness falloff clamped to playable range
        double ratio = ReferenceDistance / dist;
        float targetIntensity = Mathf.Clamp((float)(ReferenceIntensity * ratio * ratio), MinIntensity, MaxIntensity);

        

        dirLight.intensity = Mathf.Lerp(dirLight.intensity, targetIntensity, 12f * Time.deltaTime);
    }
}