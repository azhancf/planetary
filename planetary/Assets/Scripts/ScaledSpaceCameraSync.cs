using UnityEngine;

[RequireComponent(typeof(Camera))]
public class ScaledSpaceCameraSync : MonoBehaviour
{
    [Tooltip("The player's 1:1 Main Camera.")]
    public Camera MainCamera;

    private Camera scaledCam;

    void Awake()
    {
        scaledCam = GetComponent<Camera>();
        if (MainCamera == null)
            MainCamera = Camera.main;
    }

    void LateUpdate()
    {
        if (MainCamera == null)
            return;

        transform.position = Vector3.zero;
        transform.rotation = MainCamera.transform.rotation;
        scaledCam.fieldOfView = MainCamera.fieldOfView;
    }
}