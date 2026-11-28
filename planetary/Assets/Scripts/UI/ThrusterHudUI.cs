using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ThrusterHudUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to the player's PlayerMovement component (auto-found if left empty).")]
    public PlayerMovement Player;

    [Header("Screen Placement (Bottom-Left)")]
    public Vector2 ScreenPosition = new Vector2(315f, 165f);
    public float HudScale = 1.0f;

    [Header("Colors")]
    public Color ReticleCyanColor = new Color(0.68f, 0.96f, 0.92f, 0.88f);
    public Color ThrusterArrowColor = new Color(0.96f, 0.76f, 0.36f, 0.96f);

    private const float DiagonalAngleDeg = 36f;
    private const float ArmInnerGap = 14f;
    private const float ArmOuterRadius = 56f;
    private const float ArrowStartRadius = 66f;
    private const int ChevronsPerArrow = 5;
    private const float ChevronSpacing = 11f;
    private const float BoostArrowLateralSpacing = 22f;

    private GameObject rightArmArrow;       // Fires on Right -> pushes Left (A)
    private GameObject leftArmArrow;        // Fires on Left -> pushes Right (D)
    private GameObject backDiagArrow;       // Fires on Lower-Left -> pushes Forward (W)
    private GameObject frontDiagArrow;      // Fires on Upper-Right -> pushes Back (S)
    private GameObject topArmArrow;         // Fires on Top -> pushes Down (Ctrl)
    private GameObject[] bottomArmArrows;   // Fires on Bottom -> pushes Up (Shift = 1 arrow, Space+Shift = 3 arrows)

    void Start()
    {
        if (Player == null)
            Player = FindAnyObjectByType<PlayerMovement>();

        BuildHud();
    }

    void LateUpdate()
    {
        if (Player == null)
            return;

        bool airborne = !Player.IsGrounded;
        bool hasPermFuel = Player.PermanentFuel > 0f;

        bool wHeld = ReadWHeld();
        bool sHeld = ReadSHeld();
        bool aHeld = ReadAHeld();
        bool dHeld = ReadDHeld();
        bool shiftHeld = ReadShiftHeld();
        bool ctrlHeld = ReadCtrlHeld();
        bool spaceHeld = ReadSpaceHeld();

        // Each key drives its thruster independently so opposing keys (A+D or W+S) display both arrows
        bool thrustLeft = airborne && hasPermFuel && aHeld;     // A -> arrow on Right pointing Left
        bool thrustRight = airborne && hasPermFuel && dHeld;    // D -> arrow on Left pointing Right
        bool thrustFwd = airborne && hasPermFuel && wHeld;      // W -> arrow on Back-Left pointing Fwd-Right
        bool thrustBack = airborne && hasPermFuel && sHeld;     // S -> arrow on Fwd-Right pointing Back-Left
        bool thrustDown = airborne && hasPermFuel && ctrlHeld;  // Ctrl -> arrow on Top pointing Down

        bool jetBoosting = Player.IsJetBoosting;
        bool thrustUp = airborne && ((hasPermFuel && shiftHeld) || jetBoosting);

        SetArrowActive(rightArmArrow, thrustLeft);
        SetArrowActive(leftArmArrow, thrustRight);
        SetArrowActive(backDiagArrow, thrustFwd);
        SetArrowActive(frontDiagArrow, thrustBack);
        SetArrowActive(topArmArrow, thrustDown);

        // Normal upward thrust shows 1 center arrow (5 chevrons); jet boost shows all 3 arrows (3 x 5 chevrons)
        SetArrowActive(bottomArmArrows[0], thrustUp);
        SetArrowActive(bottomArmArrows[1], jetBoosting);
        SetArrowActive(bottomArmArrows[2], jetBoosting);
    }

    private void SetArrowActive(GameObject arrowObj, bool active)
    {
        if (arrowObj != null && arrowObj.activeSelf != active)
            arrowObj.SetActive(active);
    }

    private void BuildHud()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGo = new GameObject("ThrusterHUDCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        GameObject retRootGo = new GameObject("ThrusterReticle", typeof(RectTransform));
        retRootGo.transform.SetParent(canvas.transform, false);
        RectTransform retRoot = retRootGo.GetComponent<RectTransform>();
        retRoot.anchorMin = Vector2.zero;
        retRoot.anchorMax = Vector2.zero;
        retRoot.pivot = new Vector2(0.5f, 0.5f);
        retRoot.anchoredPosition = ScreenPosition;
        retRoot.localScale = Vector3.one * HudScale;

        // Dotted perspective ellipses (horizontal XZ plane and vertical YZ plane)
        CreateDottedEllipse(retRoot, "HorizontalPlaneDots", 62f, 22f, 12f, 28);
        CreateDottedEllipse(retRoot, "VerticalPlaneDots", 24f, 62f, -18f, 28);

        // 6 Axis Arms (with small center gap)
        CreateAxisArm(retRoot, "Arm_Up", 90f, ArmInnerGap, ArmOuterRadius);
        CreateAxisArm(retRoot, "Arm_Down", 270f, ArmInnerGap, ArmOuterRadius);
        CreateAxisArm(retRoot, "Arm_Right", 0f, ArmInnerGap, ArmOuterRadius);
        CreateAxisArm(retRoot, "Arm_Left", 180f, ArmInnerGap, ArmOuterRadius);
        CreateAxisArm(retRoot, "Arm_Forward", DiagonalAngleDeg, ArmInnerGap, ArmOuterRadius * 0.75f);
        CreateAxisArm(retRoot, "Arm_Back", 180f + DiagonalAngleDeg, ArmInnerGap, ArmOuterRadius * 0.75f);

        // Each thruster arrow is a train of 5 stacked chevrons
        Sprite chevronSprite = GenerateChevronSprite(32);

        rightArmArrow = CreateChevronArrow(retRoot, "Arrow_LeftMove", chevronSprite, 0f, ArrowStartRadius, 180f, 0f);
        leftArmArrow = CreateChevronArrow(retRoot, "Arrow_RightMove", chevronSprite, 180f, ArrowStartRadius, 0f, 0f);
        backDiagArrow = CreateChevronArrow(retRoot, "Arrow_FwdMove", chevronSprite, 180f + DiagonalAngleDeg, ArrowStartRadius * 0.85f, DiagonalAngleDeg, 0f);
        frontDiagArrow = CreateChevronArrow(retRoot, "Arrow_BackMove", chevronSprite, DiagonalAngleDeg, ArrowStartRadius * 0.85f, 180f + DiagonalAngleDeg, 0f);
        topArmArrow = CreateChevronArrow(retRoot, "Arrow_DownMove", chevronSprite, 90f, ArrowStartRadius, 270f, 0f);

        // Upward thrust: index 0 = center arrow, index 1 = left boost arrow, index 2 = right boost arrow
        bottomArmArrows = new GameObject[3];
        bottomArmArrows[0] = CreateChevronArrow(retRoot, "Arrow_UpMove_Center", chevronSprite, 270f, ArrowStartRadius, 90f, 0f);
        bottomArmArrows[1] = CreateChevronArrow(retRoot, "Arrow_UpMove_Left", chevronSprite, 270f, ArrowStartRadius, 90f, -BoostArrowLateralSpacing);
        bottomArmArrows[2] = CreateChevronArrow(retRoot, "Arrow_UpMove_Right", chevronSprite, 270f, ArrowStartRadius, 90f, BoostArrowLateralSpacing);
    }

    private void CreateAxisArm(Transform parent, string objName, float angleDeg, float startR, float endR)
    {
        float len = endR - startR;
        float midR = (startR + endR) * 0.5f;
        float rad = angleDeg * Mathf.Deg2Rad;

        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(len, 2.4f);
        rt.anchoredPosition = new Vector2(Mathf.Cos(rad) * midR, Mathf.Sin(rad) * midR);
        rt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

        Image img = go.GetComponent<Image>();
        img.color = ReticleCyanColor;
        img.raycastTarget = false;
    }

    private void CreateDottedEllipse(Transform parent, string objName, float radiusX, float radiusY, float tiltDeg, int dotCount)
    {
        GameObject group = new GameObject(objName, typeof(RectTransform));
        group.transform.SetParent(parent, false);
        RectTransform groupRt = group.GetComponent<RectTransform>();
        groupRt.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);

        for (int i = 0; i < dotCount; i++)
        {
            float t = (float)i / dotCount * Mathf.PI * 2f;
            float x = Mathf.Cos(t) * radiusX;
            float y = Mathf.Sin(t) * radiusY;

            float dx = -Mathf.Sin(t) * radiusX;
            float dy = Mathf.Cos(t) * radiusY;
            float tangentDeg = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;

            GameObject dotGo = new GameObject($"Dot_{i}", typeof(RectTransform), typeof(Image));
            dotGo.transform.SetParent(groupRt, false);

            RectTransform rt = dotGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(4.5f, 2f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.localRotation = Quaternion.Euler(0f, 0f, tangentDeg);

            Image img = dotGo.GetComponent<Image>();
            img.color = new Color(ReticleCyanColor.r, ReticleCyanColor.g, ReticleCyanColor.b, 0.72f);
            img.raycastTarget = false;
        }
    }

    private GameObject CreateChevronArrow(Transform parent, string objName, Sprite sprite, float armAngleDeg, float startRadius, float pointAngleDeg, float lateralOffset)
    {
        GameObject arrowContainer = new GameObject(objName, typeof(RectTransform));
        arrowContainer.transform.SetParent(parent, false);

        float armRad = armAngleDeg * Mathf.Deg2Rad;
        Vector2 armDir = new Vector2(Mathf.Cos(armRad), Mathf.Sin(armRad));
        Vector2 perpDir = new Vector2(-armDir.y, armDir.x);

        for (int i = 0; i < ChevronsPerArrow; i++)
        {
            float r = startRadius + (i * ChevronSpacing);
            Vector2 pos = (armDir * r) + (perpDir * lateralOffset);

            GameObject chevGo = new GameObject($"Chevron_{i}", typeof(RectTransform), typeof(Image));
            chevGo.transform.SetParent(arrowContainer.transform, false);

            RectTransform rt = chevGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(18f, 18f);
            rt.anchoredPosition = pos;
            rt.localRotation = Quaternion.Euler(0f, 0f, pointAngleDeg);

            Image img = chevGo.GetComponent<Image>();
            img.sprite = sprite;
            img.color = ThrusterArrowColor;
            img.raycastTarget = false;
        }

        arrowContainer.SetActive(false);
        return arrowContainer;
    }

    private Sprite GenerateChevronSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float outerEdge = 0.85f - Mathf.Abs(ny) * 0.95f;
                float innerNotch = 0.15f - Mathf.Abs(ny) * 0.95f;
                float alpha = Mathf.Clamp01((outerEdge - nx) * 8f) * Mathf.Clamp01((nx - innerNotch) * 8f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    }

    private bool ReadWHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed);
#else
        return Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
#endif
    }

    private bool ReadSHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed);
#else
        return Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
#endif
    }

    private bool ReadAHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed);
#else
        return Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
#endif
    }

    private bool ReadDHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed);
#else
        return Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
#endif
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

    private bool ReadSpaceHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
#else
        return Input.GetKey(KeyCode.Space);
#endif
    }
}