using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SuitHudUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to the player's PlayerMovement component (auto-found if left empty).")]
    public PlayerMovement Player;

    [Header("Screen Placement (Top-Left)")]
    [Tooltip("Offset from the top-left corner of the Canvas in reference pixels.")]
    public Vector2 TopLeftOffset = new Vector2(185f, -175f);
    public float HudScale = 1.0f;
    [Tooltip("HUD tilt in degrees (0 = straight/level).")]
    public float VisorTiltDegrees = 0f;

    [Header("Colors")]
    public Color O2FillColor = new Color(0.28f, 0.92f, 0.96f, 0.95f);
    public Color FuelInnerColor = new Color(0.22f, 0.88f, 0.42f, 0.95f);
    public Color JetOuterColor = new Color(0.48f, 0.98f, 0.36f, 0.95f);
    public Color TrackBackgroundColor = new Color(0.10f, 0.16f, 0.18f, 0.65f);
    public Color FrameAndTextColor = new Color(0.75f, 0.95f, 0.92f, 0.90f);
    public Color SilhouetteFillColor = new Color(0.75f, 0.18f, 0.16f, 0.85f);
    public Color SilhouetteOutlineColor = new Color(0.88f, 0.98f, 0.96f, 0.95f);

    [Header("O2 Placeholder")]
    [Range(0f, 1f)]
    public float PlaceholderO2Normalized = 0.88f;

    // Arc geometry in standard polar degrees (0 = Right, 90 = Up, 180 = Left, 270 = Down)
    private const float O2StartDeg = 186f;
    private const float O2EndDeg = 104f;

    private const float FuelStartDeg = 262f;
    private const float FuelEndDeg = 366f;

    private const float JetStartDeg = 266f;
    private const float JetEndDeg = 366f;

    // Radii in reference pixels
    private const float InnerArcInnerR = 76f;
    private const float InnerArcOuterR = 104f;
    private const float JetArcInnerR = 114f;
    private const float JetArcOuterR = 126f;
    private const float GuideRingR = 104f;

    private RectTransform hudRoot;
    private GameObject jetGroup;

    private Image o2FillImg;
    private Image fuelFillImg;
    private Image jetFillImg;

    private RectTransform o2PointerPivot;
    private RectTransform fuelPointerPivot;
    private RectTransform jetPointerPivot;

    private TextMeshProUGUI jetPercentText;

    void Start()
    {
        if (Player == null)
            Player = FindAnyObjectByType<PlayerMovement>();

        BuildHud();
    }

    void LateUpdate()
    {
        if (hudRoot == null)
            return;

        // 1. O2 Placeholder
        float o2Norm = Mathf.Clamp01(PlaceholderO2Normalized);
        float o2Span = Mathf.Abs(O2EndDeg - O2StartDeg);
        o2FillImg.fillAmount = o2Norm * (o2Span / 360f);
        float o2TipDeg = Mathf.Lerp(O2StartDeg, O2EndDeg, o2Norm);
        o2PointerPivot.localRotation = Quaternion.Euler(0f, 0f, o2TipDeg);

        if (Player == null)
            return;

        // 2. Inside Green Bar: Permanent Fuel
        float fuelNorm = Player.MaxPermanentFuel > 0f
            ? Mathf.Clamp01(Player.PermanentFuel / Player.MaxPermanentFuel)
            : 0f;
        float fuelSpan = Mathf.Abs(FuelEndDeg - FuelStartDeg);
        fuelFillImg.fillAmount = fuelNorm * (fuelSpan / 360f);
        float fuelTipDeg = Mathf.Lerp(FuelStartDeg, FuelEndDeg, fuelNorm);
        fuelPointerPivot.localRotation = Quaternion.Euler(0f, 0f, fuelTipDeg);

        // 3. Outside Green Bar: Jet Power (hidden in outer space, visible inside a planet's SOI)
        bool showJet = !Player.IsInOuterSpace;
        if (jetGroup != null && jetGroup.activeSelf != showJet)
            jetGroup.SetActive(showJet);

        if (showJet)
        {
            float jetNorm = Player.MaxJetFuel > 0f
                ? Mathf.Clamp01(Player.JetFuel / Player.MaxJetFuel)
                : 0f;
            float jetSpan = Mathf.Abs(JetEndDeg - JetStartDeg);
            jetFillImg.fillAmount = jetNorm * (jetSpan / 360f);
            float jetTipDeg = Mathf.Lerp(JetStartDeg, JetEndDeg, jetNorm);
            jetPointerPivot.localRotation = Quaternion.Euler(0f, 0f, jetTipDeg);

            if (jetPercentText != null)
                jetPercentText.text = $"{(jetNorm * 100f):0.0} %";
        }
    }

    private void BuildHud()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGo = new GameObject("SuitHUDCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        // Root anchored directly to Top-Left of the Canvas
        GameObject rootGo = new GameObject("SuitHudRoot", typeof(RectTransform));
        rootGo.transform.SetParent(canvas.transform, false);
        hudRoot = rootGo.GetComponent<RectTransform>();
        hudRoot.anchorMin = new Vector2(0f, 1f);
        hudRoot.anchorMax = new Vector2(0f, 1f);
        hudRoot.pivot = new Vector2(0.5f, 0.5f);
        hudRoot.anchoredPosition = TopLeftOffset;
        hudRoot.localScale = Vector3.one * HudScale;
        hudRoot.localRotation = Quaternion.Euler(0f, 0f, VisorTiltDegrees);

        // 1. Thin connecting circular guide arcs
        CreateStaticArc(hudRoot, "TopGuideArc", GuideRingR - 1.5f, GuideRingR + 1.5f, 100f, 10f,
            new Color(FrameAndTextColor.r, FrameAndTextColor.g, FrameAndTextColor.b, 0.35f));
        CreateStaticArc(hudRoot, "BottomGuideArc", GuideRingR - 1.5f, GuideRingR + 1.5f, 190f, 258f,
            new Color(FrameAndTextColor.r, FrameAndTextColor.g, FrameAndTextColor.b, 0.35f));

        // 2. O2 Arc (Top-Left, bottom 00 to top 50)
        CreateStaticArc(hudRoot, "O2_Track", InnerArcInnerR, InnerArcOuterR, O2StartDeg, O2EndDeg, TrackBackgroundColor);
        CreateArcOutline(hudRoot, "O2_Border", InnerArcInnerR, InnerArcOuterR, O2StartDeg, O2EndDeg, FrameAndTextColor);
        o2FillImg = CreateRadialFillArc(hudRoot, "O2_Fill", InnerArcInnerR + 2f, InnerArcOuterR - 2f, O2StartDeg, O2EndDeg, true, O2FillColor);
        o2PointerPivot = CreateChevronPointer(hudRoot, "O2_Pointer", InnerArcInnerR - 10f, true);
        CreateTickMarks(hudRoot, "O2_Ticks", InnerArcOuterR + 3f, O2StartDeg, O2EndDeg, 5, new[] { "00", "10", "20", "30", "40", "50" }, 22f);
        CreateLabel(hudRoot, "O2_Label", "O<size=14>2</size>", new Vector2(-84f, -34f), 20f, TextAlignmentOptions.Center);

        // 3. Inside Green Bar: Permanent Fuel (Bottom-Right Inner, bottom 0 to top 5)
        CreateStaticArc(hudRoot, "Fuel_Track", InnerArcInnerR, InnerArcOuterR, FuelStartDeg, FuelEndDeg, TrackBackgroundColor);
        CreateArcOutline(hudRoot, "Fuel_Border", InnerArcInnerR, InnerArcOuterR, FuelStartDeg, FuelEndDeg, FrameAndTextColor);
        fuelFillImg = CreateRadialFillArc(hudRoot, "Fuel_Fill", InnerArcInnerR + 2f, InnerArcOuterR - 2f, FuelStartDeg, FuelEndDeg, false, FuelInnerColor);
        fuelPointerPivot = CreateChevronPointer(hudRoot, "Fuel_Pointer", InnerArcInnerR - 10f, true);
        CreateTickMarks(hudRoot, "Fuel_Ticks", InnerArcOuterR + 2f, FuelStartDeg, FuelEndDeg, 5, new[] { "0", "1", "2", "3", "4", "5" }, 13f);
        CreateLabel(hudRoot, "Fuel_Label", "FUEL", new Vector2(72f, 26f), 20f, TextAlignmentOptions.Center);

        // 4. Outside Green Bar Group: Jet Power (toggled off in outer space)
        jetGroup = new GameObject("JetGroup", typeof(RectTransform));
        jetGroup.transform.SetParent(hudRoot, false);
        RectTransform jetGroupRt = jetGroup.GetComponent<RectTransform>();
        jetGroupRt.sizeDelta = Vector2.zero;
        jetGroupRt.anchoredPosition = Vector2.zero;

        CreateStaticArc(jetGroupRt, "Jet_Track", JetArcInnerR, JetArcOuterR, JetStartDeg, JetEndDeg, TrackBackgroundColor);
        CreateArcOutline(jetGroupRt, "Jet_Border", JetArcInnerR, JetArcOuterR, JetStartDeg, JetEndDeg, FrameAndTextColor);
        jetFillImg = CreateRadialFillArc(jetGroupRt, "Jet_Fill", JetArcInnerR + 1.5f, JetArcOuterR - 1.5f, JetStartDeg, JetEndDeg, false, JetOuterColor);
        jetPointerPivot = CreateChevronPointer(jetGroupRt, "Jet_Pointer", JetArcOuterR + 11f, false);
        jetPercentText = CreateLabel(jetGroupRt, "Jet_Percent", "100.0 %", new Vector2(182f, 12f), 17f, TextAlignmentOptions.Left);

        // 5. Center Astronaut Silhouette
        CreateAstronautSilhouette();
    }

    private Image CreateRadialFillArc(Transform parent, string objName, float innerR, float outerR, float startDeg, float endDeg, bool clockwise, Color color)
    {
        float spanDeg = Mathf.Abs(endDeg - startDeg);
        float spriteStart = clockwise ? (90f - spanDeg) : 90f;
        float spriteEnd = clockwise ? 90f : (90f + spanDeg);

        Sprite arcSprite = GenerateArcSprite(256, innerR, outerR, spriteStart, spriteEnd, 132f);
        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(264f, 264f);
        rt.anchoredPosition = Vector2.zero;
        rt.localRotation = Quaternion.Euler(0f, 0f, startDeg - 90f);

        Image img = go.GetComponent<Image>();
        img.sprite = arcSprite;
        img.color = color;
        img.raycastTarget = false;
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Radial360;
        img.fillOrigin = (int)Image.Origin360.Top;
        img.fillClockwise = clockwise;
        img.fillAmount = spanDeg / 360f;

        return img;
    }

    private void CreateStaticArc(Transform parent, string objName, float innerR, float outerR, float startDeg, float endDeg, Color color)
    {
        Sprite arcSprite = GenerateArcSprite(256, innerR, outerR, startDeg, endDeg, 132f);
        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(264f, 264f);
        rt.anchoredPosition = Vector2.zero;

        Image img = go.GetComponent<Image>();
        img.sprite = arcSprite;
        img.color = color;
        img.raycastTarget = false;
    }

    private void CreateArcOutline(Transform parent, string objName, float innerR, float outerR, float startDeg, float endDeg, Color color)
    {
        CreateStaticArc(parent, objName + "_In", innerR, innerR + 1.5f, startDeg, endDeg, color);
        CreateStaticArc(parent, objName + "_Out", outerR - 1.5f, outerR, startDeg, endDeg, color);
        CreateStaticArc(parent, objName + "_CapA", innerR, outerR, startDeg - 0.8f, startDeg + 0.8f, color);
        CreateStaticArc(parent, objName + "_CapB", innerR, outerR, endDeg - 0.8f, endDeg + 0.8f, color);
    }

    private RectTransform CreateChevronPointer(Transform parent, string objName, float radiusFromCenter, bool pointOutward)
    {
        GameObject pivotGo = new GameObject(objName + "_Pivot", typeof(RectTransform));
        pivotGo.transform.SetParent(parent, false);
        RectTransform pivotRt = pivotGo.GetComponent<RectTransform>();
        pivotRt.sizeDelta = Vector2.zero;
        pivotRt.anchoredPosition = Vector2.zero;

        GameObject arrowGo = new GameObject(objName, typeof(RectTransform), typeof(Image));
        arrowGo.transform.SetParent(pivotRt, false);
        RectTransform arrowRt = arrowGo.GetComponent<RectTransform>();
        arrowRt.sizeDelta = new Vector2(14f, 14f);
        arrowRt.anchoredPosition = new Vector2(radiusFromCenter, 0f);
        arrowRt.localRotation = Quaternion.Euler(0f, 0f, pointOutward ? 0f : 180f);

        Image img = arrowGo.GetComponent<Image>();
        img.sprite = GenerateChevronSprite(32);
        img.color = Color.white;
        img.raycastTarget = false;

        return pivotRt;
    }

    private void CreateTickMarks(Transform parent, string objName, float baseRadius, float startDeg, float endDeg, int majorDivisions, string[] labels, float labelOffset)
    {
        GameObject group = new GameObject(objName, typeof(RectTransform));
        group.transform.SetParent(parent, false);

        int totalSubTicks = majorDivisions * 4;
        for (int i = 0; i <= totalSubTicks; i++)
        {
            float t = (float)i / totalSubTicks;
            float deg = Mathf.Lerp(startDeg, endDeg, t);
            float rad = deg * Mathf.Deg2Rad;
            bool isMajor = (i % 4 == 0);

            float tickLen = isMajor ? 7f : 4f;
            float tickThick = isMajor ? 2.2f : 1.3f;
            float rMid = baseRadius + tickLen * 0.5f;

            GameObject tickGo = new GameObject($"Tick_{i}", typeof(RectTransform), typeof(Image));
            tickGo.transform.SetParent(group.transform, false);
            RectTransform rt = tickGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(tickLen, tickThick);
            rt.anchoredPosition = new Vector2(Mathf.Cos(rad) * rMid, Mathf.Sin(rad) * rMid);
            rt.localRotation = Quaternion.Euler(0f, 0f, deg);

            Image img = tickGo.GetComponent<Image>();
            img.color = new Color(FrameAndTextColor.r, FrameAndTextColor.g, FrameAndTextColor.b, isMajor ? 0.85f : 0.45f);
            img.raycastTarget = false;

            if (isMajor && labels != null)
            {
                int majorIdx = i / 4;
                if (majorIdx < labels.Length)
                {
                    float rText = baseRadius + labelOffset;
                    Vector2 pos = new Vector2(Mathf.Cos(rad) * rText, Mathf.Sin(rad) * rText);
                    TextMeshProUGUI tmp = CreateLabel(group.transform, $"TickLabel_{majorIdx}", labels[majorIdx], pos, 11f, TextAlignmentOptions.Center);
                    tmp.color = new Color(FrameAndTextColor.r, FrameAndTextColor.g, FrameAndTextColor.b, 0.75f);
                    tmp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, deg - 90f);
                }
            }
        }
    }

    private TextMeshProUGUI CreateLabel(Transform parent, string objName, string content, Vector2 anchoredPos, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(110f, 30f);
        rt.anchoredPosition = anchoredPos;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = FrameAndTextColor;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;

        return tmp;
    }

    private void CreateAstronautSilhouette()
    {
        GameObject go = new GameObject("AstronautSilhouette", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(hudRoot, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(96f, 118f);
        rt.anchoredPosition = new Vector2(-6f, -4f);

        Image img = go.GetComponent<Image>();
        img.sprite = GenerateAstronautSprite(128, 156);
        img.color = Color.white;
        img.raycastTarget = false;
    }

    private Sprite GenerateArcSprite(int texSize, float innerR, float outerR, float startDeg, float endDeg, float maxHudRadius)
    {
        Texture2D tex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[texSize * texSize];
        float half = texSize * 0.5f;
        float scale = half / maxHudRadius;

        float rIn = innerR * scale;
        float rOut = outerR * scale;

        float minDeg = Mathf.Min(startDeg, endDeg);
        float maxDeg = Mathf.Max(startDeg, endDeg);
        float midDeg = (minDeg + maxDeg) * 0.5f;
        float halfSpan = (maxDeg - minDeg) * 0.5f;

        for (int y = 0; y < texSize; y++)
        {
            for (int x = 0; x < texSize; x++)
            {
                float dx = (x + 0.5f) - half;
                float dy = (y + 0.5f) - half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                // Radial anti-aliased mask
                float radialAlpha = Mathf.Clamp01(dist - (rIn - 0.75f)) * Mathf.Clamp01((rOut + 0.75f) - dist);
                if (radialAlpha <= 0f)
                {
                    pixels[y * texSize + x] = new Color32(255, 255, 255, 0);
                    continue;
                }

                // Angular anti-aliased mask
                float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                float delta = Mathf.Abs(Mathf.DeltaAngle(ang, midDeg));
                float angFeather = (dist > 1f) ? (0.85f / dist) * Mathf.Rad2Deg : 2f;
                float angAlpha = Mathf.Clamp01((halfSpan + angFeather - delta) / Mathf.Max(0.01f, angFeather));

                byte a = (byte)Mathf.RoundToInt(radialAlpha * angAlpha * 255f);
                pixels[y * texSize + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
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

    private Sprite GenerateAstronautSprite(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[w * h];

        for (int y = 0; y < h; y++)
        {
            float ny = (y + 0.5f) / h * 2f - 1f;
            for (int x = 0; x < w; x++)
            {
                float nx = ((x + 0.5f) / w * 2f - 1f);
                float ax = Mathf.Abs(nx);

                float dHead = Mathf.Sqrt(ax * ax * 1.3f + (ny - 0.58f) * (ny - 0.58f)) - 0.22f;
                float dPack = Mathf.Max(ax - 0.26f, Mathf.Abs(ny - 0.28f) - 0.26f);
                float dTorso = Mathf.Max(ax - 0.21f, Mathf.Abs(ny - 0.16f) - 0.28f);

                float armY = 0.28f - ax * 0.36f;
                float dArms = (ax < 0.82f && ny > -0.15f && ny < 0.38f)
                    ? Mathf.Abs(ny - armY) - Mathf.Lerp(0.11f, 0.055f, ax)
                    : 1f;

                float legCenterX = Mathf.Lerp(0.10f, 0.14f, Mathf.Clamp01((-ny) / 0.85f));
                float dLegs = (ny < -0.08f && ny > -0.86f)
                    ? Mathf.Abs(ax - legCenterX) - Mathf.Lerp(0.085f, 0.055f, (-ny - 0.08f) / 0.78f)
                    : 1f;

                float sdf = Mathf.Min(dHead, Mathf.Min(dPack, Mathf.Min(dTorso, Mathf.Min(dArms, dLegs))));

                if (sdf < -0.025f)
                {
                    pixels[y * w + x] = SilhouetteFillColor;
                }
                else if (sdf < 0.02f)
                {
                    float edgeAlpha = Mathf.Clamp01((0.02f - sdf) / 0.02f);
                    Color c = SilhouetteOutlineColor;
                    c.a *= edgeAlpha;
                    pixels[y * w + x] = c;
                }
                else
                {
                    pixels[y * w + x] = new Color32(0, 0, 0, 0);
                }
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    }
}