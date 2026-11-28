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
    [Tooltip("Slow jetfuel recovery per second while airborne.")]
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
    public Vector3 CurrentGravity { get; private set; }
    public bool IsJetBoosting { get; private set; }

    private Rigidbody rb;
    private CapsuleCollider capsule;
    private Vector3 groundNormal = Vector3.up;
    private float cameraPitch;
    private float jumpGraceTimer;
    private bool jumpQueued;
    private bool wasInOuterSpace;
    private bool jetBoostDepleted;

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

        CurrentGravity = gravity;
        IsInOuterSpace = CurrentSOI == null;

        // Seamless SOI exit: transfer local cameraPitch into 6DOF body rotation so the view doesn't snap
        if (IsInOuterSpace && !wasInOuterSpace)
        {
            if (Mathf.Abs(cameraPitch) > 0.001f)
            {
                Quaternion pitchRot = Quaternion.Euler(cameraPitch, 0f, 0f);
                Quaternion newRot = transform.rotation * pitchRot;
                transform.rotation = newRot;
                rb.rotation = newRot;
                cameraPitch = 0f;
                if (CameraPivot != null)
                    CameraPivot.localRotation = Quaternion.identity;
            }
        }
        wasInOuterSpace = IsInOuterSpace;

        rb.AddForce(gravity, ForceMode.Acceleration);

        // 2. Align upright to gravity when inside an SOI while preserving world-space look direction
        if (!IsInOuterSpace && gravity.sqrMagnitude > 0.0001f)
            AlignToGravity(gravity);

        // 3. Ground detection
        CheckGround();

        // 4. Movement & thrusters (run before regeneration so emptying the tank stops boost immediately)
        HandleMovement();

        // 5. Jetfuel regeneration
        UpdateJetFuelRegen();

        jumpQueued = false;
    }

    private void AlignToGravity(Vector3 gravity)
    {
        Vector3 worldLookDir = CameraPivot != null ? CameraPivot.forward : transform.forward;

        Vector3 targetUp = -gravity.normalized;
        Quaternion alignDelta = Quaternion.FromToRotation(transform.up, targetUp);
        Quaternion targetRot = alignDelta * transform.rotation;
        Quaternion steppedRot = Quaternion.Slerp(transform.rotation, targetRot, GravityAlignSpeed * Time.fixedDeltaTime);

        Vector3 newUp = steppedRot * Vector3.up;

        Vector3 flatForward = Vector3.ProjectOnPlane(worldLookDir, newUp);
        if (flatForward.sqrMagnitude < 0.0001f)
            flatForward = Vector3.ProjectOnPlane(steppedRot * Vector3.forward, newUp);
        if (flatForward.sqrMagnitude < 0.0001f)
            flatForward = Vector3.ProjectOnPlane(steppedRot * Vector3.up, newUp);
        flatForward.Normalize();

        Quaternion finalRot = Quaternion.LookRotation(flatForward, newUp);
        rb.MoveRotation(finalRot);

        if (CameraPivot != null)
        {
            float sinPitch = Mathf.Clamp(-Vector3.Dot(worldLookDir.normalized, newUp), -0.9999f, 0.9999f);
            cameraPitch = Mathf.Clamp(Mathf.Asin(sinPitch) * Mathf.Rad2Deg, -89.5f, 89.5f);
            CameraPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }
    }

    private void CheckGround()
    {
        if (jumpGraceTimer > 0f || IsInOuterSpace)
        {
            IsGrounded = false;
            groundNormal = transform.up;
            return;
        }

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
        // Pause regeneration only while actively firing the jet boost
        if (IsJetBoosting)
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

        // Lock out jet boost when empty; only re-arm once Space has been physically released
        if (JetFuel <= 0f)
            jetBoostDepleted = true;
        else if (!spaceHeld)
            jetBoostDepleted = false;

        if (IsGrounded)
        {
            IsJetBoosting = false;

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

            IsJetBoosting = !IsInOuterSpace && !jetBoostDepleted && spaceHeld && shiftHeld && JetFuel > 0f;
            if (IsJetBoosting)
            {
                rb.AddForce(transform.up * JetBoostAccel, ForceMode.Acceleration);
                JetFuel = Mathf.Max(0f, JetFuel - (JetFuelBurnRate * Time.fixedDeltaTime));

                if (JetFuel <= 0f)
                {
                    JetFuel = 0f;
                    jetBoostDepleted = true;
                    IsJetBoosting = false;
                }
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

            if (CameraPivot != null && Mathf.Abs(cameraPitch) > 0.001f)
            {
                cameraPitch = 0f;
                CameraPivot.localRotation = Quaternion.identity;
            }
        }
        else
        {
            transform.Rotate(Vector3.up, look.x * LookSensitivity, Space.Self);

            if (CameraPivot != null)
            {
                cameraPitch = Mathf.Clamp(cameraPitch - look.y * LookSensitivity, -89.5f, 89.5f);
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