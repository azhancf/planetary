using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GravityHudUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to the player's PlayerMovement component (auto-found if left empty).")]
    public PlayerMovement Player;

    [Header("Screen Placement (Bottom-Left)")]
    public Vector2 ScreenPosition = new Vector2(165f, 245f);
    public float HudScale = 1.0f;

    [Header("Appearance & Reference")]
    public Color TextColor = new Color(0.75f, 0.96f, 0.93f, 0.92f);
    [Tooltip("Acceleration in m/s² that equals 1.0x gravity.")]
    public float EarthGravity = 9.81f;

    private TextMeshProUGUI gravityValueText;

    void Start()
    {
        if (Player == null)
            Player = FindAnyObjectByType<PlayerMovement>();

        BuildHud();
    }

    void LateUpdate()
    {
        if (Player == null || gravityValueText == null)
            return;

        float gMultiple = EarthGravity > 0.001f
            ? Player.CurrentGravity.magnitude / EarthGravity
            : 0f;

        gravityValueText.text = $"{gMultiple:0.0}x";
    }

    private void BuildHud()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGo = new GameObject("GravityHUDCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        GameObject gravRootGo = new GameObject("GravityIndicator", typeof(RectTransform));
        gravRootGo.transform.SetParent(canvas.transform, false);
        RectTransform gravRoot = gravRootGo.GetComponent<RectTransform>();
        gravRoot.anchorMin = Vector2.zero;
        gravRoot.anchorMax = Vector2.zero;
        gravRoot.pivot = new Vector2(0.5f, 0.5f);
        gravRoot.anchoredPosition = ScreenPosition;
        gravRoot.localScale = Vector3.one * HudScale;

        TextMeshProUGUI titleTmp = CreateText(gravRoot, "GravityTitle", "GRAVITY", new Vector2(0f, 22f), 19f);
        titleTmp.characterSpacing = 4f;

        gravityValueText = CreateText(gravRoot, "GravityValue", "0.0x", new Vector2(0f, -10f), 30f);
        gravityValueText.characterSpacing = 2f;
    }

    private TextMeshProUGUI CreateText(Transform parent, string objName, string content, Vector2 anchoredPos, float fontSize)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(180f, 38f);
        rt.anchoredPosition = anchoredPos;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = TextColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        return tmp;
    }
}