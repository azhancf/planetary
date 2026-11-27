using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class TestPlayerMovement : MonoBehaviour
{
    public float MoveSpeed = 25f;
    public float BoostMultiplier = 10f;
    public float LookSensitivity = 2f;

    private Rigidbody rb;
    private float yaw;
    private float pitch;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x;
    }

    void Update()
    {
        HandleMouseLook();
    }

    void FixedUpdate()
    {
        Vector3 input = ReadMovementInput();
        float speed = MoveSpeed * (IsBoosting() ? BoostMultiplier : 1f);
        Vector3 displacement = transform.TransformDirection(input) * (speed * Time.fixedDeltaTime);

        if (rb != null && !rb.isKinematic)
            rb.MovePosition(rb.position + displacement);
        else
            transform.position += displacement;
    }

    private void HandleMouseLook()
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue() * (LookSensitivity * 0.1f);
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -89f, 89f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
#else
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxis("Mouse X") * LookSensitivity;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * LookSensitivity, -89f, 89f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
#endif
    }

    private Vector3 ReadMovementInput()
    {
        Vector3 dir = Vector3.zero;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) dir.z += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) dir.z -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir.x -= 1f;
            if (kb.spaceKey.isPressed || kb.eKey.isPressed) dir.y += 1f;
            if (kb.leftCtrlKey.isPressed || kb.qKey.isPressed) dir.y -= 1f;
        }
#else
        dir.x = Input.GetAxisRaw("Horizontal");
        dir.z = Input.GetAxisRaw("Vertical");
        if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.E)) dir.y += 1f;
        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.Q)) dir.y -= 1f;
#endif
        return Vector3.ClampMagnitude(dir, 1f);
    }

    private bool IsBoosting()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
#else
        return Input.GetKey(KeyCode.LeftShift);
#endif
    }
}