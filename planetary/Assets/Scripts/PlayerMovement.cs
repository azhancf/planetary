using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(WorldEntity))]
public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Child transform at eye level holding the Main Camera.")]
    public Transform CameraPivot;
    [Tooltip("Optional Spotlight for a suit flashlight (toggled with F).")]
    public Light Flashlight;

    [Header("Grounded Movement")]
    public float WalkSpeed = 6f;
    public float GroundAcceleration = 55f;
    public float MaxWalkableSlope = 55f;
    public float JumpSpeed = 6.5f;

    [Header("Directional Thrusters (Permanent Fuel)")]
    public float ThrusterLateralAccel = 12f;
    public float ThrusterVerticalAccel = 14f;
    public float MaxPermanentFuel = 100f;
    public float PermanentFuel = 100f;
    [Tooltip("Permanent fuel units burned per second at full directional input in midair/space.")]
    public float PermanentFuelBurnRate = 2f;

    [Header("Vertical Boost (Jetfuel)")]
    [Tooltip("Extra upward acceleration added while holding Space + Shift in midair.")]
    public float JetBoostAccel = 18f;
    public float MaxJetFuel = 100f;
    public float JetFuel = 100f;
    [Tooltip("Jetfuel units burned per second while holding Space + Shift in midair.")]
    public float JetFuelBurnRate = 35f;
    [Tooltip("Slow jetfuel recovery per second while airborne inside a gravity SOI.")]
    public float JetFuelAirRegenRate = 6f;
    [Tooltip("Fast jetfuel recovery per second while standing on the ground.")]
    public float JetFuelGroundRegenRate = 45f;

    [Header("First-Person Look & Orientation")]
    public float LookSensitivity = 2f;
    public float GravityAlignSpeed = 8f;
    public LayerMask GroundMask = ~0;

    public GravityBody CurrentSOI { get; private set; }
    public bool IsGrounded { get; private set; }
    public bool IsInOuterSpace { get; private set; }

    private Rigidbody rb;
    private CapsuleCollider capsule;
    private Vector3 groundNormal = Vector3.up;
    private float cameraPitch;
    private float jumpGraceTimer;
    private bool jumpQueued;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();

        rb.useGravity = false;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        LockCursor(true);
    }

    void Update()
    {
        HandleCursorLock();
        HandleFlashlight();

        if (ReadSpacePressed())
            jumpQueued = true;

        if (Cursor.lockState == CursorLockMode.Locked)
            HandleLook();
    }

    void FixedUpdate()
    {
        if (jumpGraceTimer > 0f)
            jumpGraceTimer -= Time.fixedDeltaTime;

        Vector3d currentWorldPos = FloatingOrigin.OriginPosition + new Vector3d(rb.position);

        // 1. Check Sphere of Influence
        CurrentSOI = GravityBody.GetDominantBody(currentWorldPos);
        Vector3 gravity = CurrentSOI != null
            ? CurrentSOI.GetGravityAcceleration(currentWorldPos)
            : Vector3.zero;

        IsInOuterSpace = CurrentSOI == null;

        rb.AddForce(gravity, ForceMode.Acceleration);

        // 2. Align upright to gravity when inside an SOI
        if (!IsInOuterSpace && gravity.sqrMagnitude > 0.0001f)
            AlignToGravity(gravity);

        // 3. Ground detection
        CheckGround();

        // 4. Jetfuel regeneration (disabled in outer space)
        UpdateJetFuelRegen();

        // 5. Movement & thrusters
        HandleMovement();

        jumpQueued = false;
    }

    private void AlignToGravity(Vector3 gravity)
    {
        Vector3 targetUp = -gravity.normalized;
        Quaternion alignDelta = Quaternion.FromToRotation(transform.up, targetUp);
        Quaternion targetRot = alignDelta * rb.rotation;

        rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, GravityAlignSpeed * Time.fixedDeltaTime));
    }

    private void CheckGround()
    {
        if (jumpGraceTimer > 0f || IsInOuterSpace)
        {
            IsGrounded = false;
            groundNormal = transform.up;
            return;
        }

        // Start from the capsule's actual world-space center so any Collider Center offset works
        Vector3 worldCenter = transform.TransformPoint(capsule.center);
        float radius = capsule.radius * 0.9f;
        float halfHeight = Mathf.Max(capsule.height * 0.5f, capsule.radius);
        float castDistance = (halfHeight - radius) + 0.15f;

        if (Physics.SphereCast(worldCenter, radius, -transform.up, out RaycastHit hit, castDistance, GroundMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != capsule && Vector3.Angle(transform.up, hit.normal) <= MaxWalkableSlope)
            {
                IsGrounded = true;
                groundNormal = hit.normal;
                return;
            }
        }

        IsGrounded = false;
        groundNormal = transform.up;
    }

    private void UpdateJetFuelRegen()
    {
        if (IsInOuterSpace)
            return;

        // Pause regeneration while actively firing the midair jet boost
        if (!IsGrounded && ReadSpaceHeld() && ReadShiftHeld() && JetFuel > 0f)
            return;

        float regenRate = IsGrounded ? JetFuelGroundRegenRate : JetFuelAirRegenRate;
        JetFuel = Mathf.MoveTowards(JetFuel, MaxJetFuel, regenRate * Time.fixedDeltaTime);
    }

    private void HandleMovement()
    {
        Vector2 moveXZ = ReadMoveXZ();
        bool shiftHeld = ReadShiftHeld();
        bool ctrlHeld = ReadCtrlHeld();
        bool spaceHeld = ReadSpaceHeld();

        if (IsGrounded)
        {
            // Grounded movement: zero permanent fuel spent on WASD, Shift, or Ctrl
            Vector3 desiredDir = (transform.right * moveXZ.x) + (transform.forward * moveXZ.y);
            Vector3 slopeDir = Vector3.ProjectOnPlane(desiredDir, groundNormal).normalized * desiredDir.magnitude;
            Vector3 targetVel = slopeDir * WalkSpeed;

            Vector3 currentVel = rb.linearVelocity;
            Vector3 verticalVel = Vector3.Project(currentVel, transform.up);
            Vector3 lateralVel = currentVel - verticalVel;

            Vector3 newLateral = Vector3.MoveTowards(lateralVel, targetVel, GroundAcceleration * Time.fixedDeltaTime);

            if (jumpQueued)
            {
                verticalVel = transform.up * JumpSpeed;
                IsGrounded = false;
                jumpGraceTimer = 0.2f;
            }

            rb.linearVelocity = newLateral + verticalVel;
        }
        else
        {
            // Midair or Outer Space: WASD + Shift (up) + Ctrl (down) burn Permanent Fuel
            float verticalInput = (shiftHeld ? 1f : 0f) - (ctrlHeld ? 1f : 0f);
            Vector3 rawInput = new Vector3(moveXZ.x, verticalInput, moveXZ.y);
            float inputMag = Mathf.Clamp01(rawInput.magnitude);

            if (inputMag > 0.001f && PermanentFuel > 0f)
            {
                Vector3 thrustVec =
                    (transform.right * (moveXZ.x * ThrusterLateralAccel)) +
                    (transform.forward * (moveXZ.y * ThrusterLateralAccel)) +
                    (transform.up * (verticalInput * ThrusterVerticalAccel));

                rb.AddForce(thrustVec, ForceMode.Acceleration);
                PermanentFuel = Mathf.Max(0f, PermanentFuel - (PermanentFuelBurnRate * inputMag * Time.fixedDeltaTime));
            }

            // Midair extra vertical acceleration while holding Space + Shift (uses Jetfuel; disabled in outer space)
            if (!IsInOuterSpace && spaceHeld && shiftHeld && JetFuel > 0f)
            {
                rb.AddForce(transform.up * JetBoostAccel, ForceMode.Acceleration);
                JetFuel = Mathf.Max(0f, JetFuel - (JetFuelBurnRate * Time.fixedDeltaTime));
            }
        }
    }

    private void HandleLook()
    {
        Vector2 look = ReadLookDelta();

        if (IsInOuterSpace)
        {
            Quaternion yawRot = Quaternion.AngleAxis(look.x * LookSensitivity, Vector3.up);
            Quaternion pitchRot = Quaternion.AngleAxis(-look.y * LookSensitivity, Vector3.right);

            transform.localRotation = transform.localRotation * yawRot * pitchRot;

            if (CameraPivot != null && Mathf.Abs(cameraPitch) > 0.01f)
            {
                cameraPitch = Mathf.Lerp(cameraPitch, 0f, 10f * Time.deltaTime);
                CameraPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
            }
        }
        else
        {
            transform.Rotate(Vector3.up, look.x * LookSensitivity, Space.Self);

            if (CameraPivot != null)
            {
                cameraPitch = Mathf.Clamp(cameraPitch - look.y * LookSensitivity, -90f, 90f);
                CameraPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
            }
        }
    }

    public void RefillPermanentFuel(float amount)
    {
        PermanentFuel = Mathf.Clamp(PermanentFuel + amount, 0f, MaxPermanentFuel);
    }

    private void HandleCursorLock()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            LockCursor(false);
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            LockCursor(true);
#else
        if (Input.GetKeyDown(KeyCode.Escape))
            LockCursor(false);
        else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
            LockCursor(true);
#endif
    }

    private void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void HandleFlashlight()
    {
        if (Flashlight == null) return;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            Flashlight.enabled = !Flashlight.enabled;
#else
        if (Input.GetKeyDown(KeyCode.F))
            Flashlight.enabled = !Flashlight.enabled;
#endif
    }

    private Vector2 ReadMoveXZ()
    {
        Vector2 dir = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed) dir.y += 1f;
            if (kb.sKey.isPressed) dir.y -= 1f;
            if (kb.dKey.isPressed) dir.x += 1f;
            if (kb.aKey.isPressed) dir.x -= 1f;
        }
#else
        dir.x = Input.GetAxisRaw("Horizontal");
        dir.y = Input.GetAxisRaw("Vertical");
#endif
        return Vector2.ClampMagnitude(dir, 1f);
    }

    private bool ReadShiftHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
#else
        return Input.GetKey(KeyCode.LeftShift);
#endif
    }

    private bool ReadCtrlHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;
#else
        return Input.GetKey(KeyCode.LeftControl);
#endif
    }

    private bool ReadSpacePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    private bool ReadSpaceHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
#else
        return Input.GetKey(KeyCode.Space);
#endif
    }

    private Vector2 ReadLookDelta()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
            return Mouse.current.delta.ReadValue() * 0.1f;
        return Vector2.zero;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
    }
}