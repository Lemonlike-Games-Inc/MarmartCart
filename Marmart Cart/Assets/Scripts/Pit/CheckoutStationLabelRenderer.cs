using Shapes;
using UnityEngine;

/// <summary>
/// Shapes drawer on a checkout station: a bubble label above it in every
/// player's view that says CLOSED, OPENS IN 3 or OPEN, like the rival tag.
/// It shows only while the station is on that player's screen.
/// Sizes are 1920x1080 reference pixels times the UI scale and the 2P/4P factor.
/// </summary>
[DisallowMultipleComponent]
public sealed class CheckoutStationLabelRenderer : ImmediateModeShapeDrawer
{
    private const int MaxCountdownSeconds = 30;

    [Header("References")]
    [Tooltip("Empty: the CheckoutStationFlowController on this object or above it.")]
    [SerializeField] private CheckoutStationFlowController station;

    [Tooltip("Point the label hangs above. Empty: this object.")]
    [SerializeField] private Transform anchor;

    [Header("Text")]
    [SerializeField] private string closedText = "CLOSED";
    [SerializeField] private string openText = "OPEN";
    [Tooltip("{0} is the whole seconds left until the station opens.")]
    [SerializeField] private string countdownFormat = "OPENS IN {0}";
    [Tooltip("Shown while about to open when no countdown is known.")]
    [SerializeField] private string openingSoonText = "OPENS SOON";

    [Header("Closed")]
    [SerializeField] private bool showWhenClosed = true;
    [SerializeField] private Color closedBackgroundColor = new Color(0f, 0f, 0f, 0.6f);
    [SerializeField] private Color closedTextColor = new Color(1f, 1f, 1f, 0.6f);
    [Tooltip("Size of the closed label against the open one.")]
    [Range(0.3f, 1f)]
    [SerializeField] private float closedScale = 0.75f;

    [Header("About To Open")]
    [SerializeField] private Color countdownBackgroundColor = new Color(0f, 0f, 0f, 0.92f);
    [SerializeField] private Color countdownTextColor = new Color(1f, 0.85f, 0.2f, 1f);

    [Header("Open")]
    [SerializeField] private Color openBackgroundColor = new Color(1f, 0.72f, 0.05f, 1f);
    [SerializeField] private Color openTextColor = new Color(0.1f, 0.07f, 0f, 1f);

    [Header("Size")]
    [Tooltip("Shapes text size, on the same scale as the other HUD labels: about 11 per screen pixel of letter height.")]
    [Min(1f)]
    [SerializeField] private float fontSizePixels = 260f;
    [Tooltip("Box width per letter, as a share of the font size. The HUD font has one width for every letter.")]
    [Min(0.001f)]
    [SerializeField] private float letterWidthFactor = 0.052f;
    [SerializeField] private Vector2 paddingPixels = new Vector2(18f, 10f);
    [Min(1f)]
    [SerializeField] private float lineHeightPixels = 28f;
    [Min(0f)]
    [SerializeField] private float cornerRadiusPixels = 14f;

    [Header("Placement")]
    [Tooltip("Height above the anchor that the label hangs from, in world units.")]
    [SerializeField] private float worldHeight = 7f;
    [Tooltip("Extra shift on screen from that point.")]
    [SerializeField] private Vector2 screenOffsetPixels = new Vector2(0f, 40f);

    [Header("Scale")]
    [Min(0.1f)]
    [SerializeField] private float twoPlayerScale = 1f;
    [Min(0.1f)]
    [SerializeField] private float fourPlayerScale = 0.7f;

    [Header("Draw Order")]
    [Tooltip("Ticked: drawn over the cart HUD rings and over the Blackout darkness. Unticked: under both.")]
    [SerializeField] private bool drawOnTop;

    // Same depth values as the other-player marker.
    private const float NearCameraRenderDistance = 0.5f;
    private const float NearClipSafetyPadding = 0.03f;

    private string[] countdownTexts;

    /// <summary>True hides every station label, for example while the pre-round map labels show.</summary>
    public static bool HideAll { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        HideAll = false;
    }

    private void Awake()
    {
        if (station == null) station = GetComponentInParent<CheckoutStationFlowController>(true);
        if (anchor == null) anchor = transform;

        countdownTexts = new string[MaxCountdownSeconds + 1];
        for (int i = 0; i < countdownTexts.Length; i++) countdownTexts[i] = string.Format(countdownFormat, i);
    }

    public override void DrawShapes(Camera cam)
    {
        if (HideAll || cam == null || station == null || anchor == null || countdownTexts == null) return;
        if (!HudShapes.TryGetViewPlayer(cam, out _)) return;

        CheckoutStationState state = station.State;
        if (state == CheckoutStationState.Closed && !showWhenClosed) return;

        Vector3 screen = cam.WorldToScreenPoint(anchor.position + Vector3.up * worldHeight);
        if (screen.z <= 0f || !cam.pixelRect.Contains(new Vector2(screen.x, screen.y))) return;

        string text;
        Color background;
        Color textColor;
        float stateScale = 1f;

        switch (state)
        {
            case CheckoutStationState.Open:
                text = openText;
                background = openBackgroundColor;
                textColor = openTextColor;
                break;

            case CheckoutStationState.Telegraphing:
                text = station.HasOpenCountdown
                    ? countdownTexts[Mathf.Clamp(Mathf.CeilToInt(station.SecondsUntilOpen), 1, MaxCountdownSeconds)]
                    : openingSoonText;
                background = countdownBackgroundColor;
                textColor = countdownTextColor;
                break;

            default:
                text = closedText;
                background = closedBackgroundColor;
                textColor = closedTextColor;
                stateScale = closedScale;
                break;
        }

        if (string.IsNullOrEmpty(text)) return;

        float viewScale = HudShapes.Scale(HudShapes.ViewCount() > 2 ? fourPlayerScale : twoPlayerScale);
        float scale = viewScale * stateScale;
        float depth = HudShapes.RenderDepth(cam, NearCameraRenderDistance, NearClipSafetyPadding);

        Vector2 size = new Vector2(
            text.Length * fontSizePixels * letterWidthFactor + paddingPixels.x * 2f,
            lineHeightPixels + paddingPixels.y * 2f);

        Vector2 centre = (Vector2)screen + screenOffsetPixels * viewScale;

        using (Draw.Command(cam, drawOnTop ? HudShapes.AboveDarknessPass : HudShapes.HudPass))
        {
            HudShapes.ApplyHudDrawState();

            HudShapes.DrawRoundedScreenRectangle(cam, depth, centre, size * scale, cornerRadiusPixels * scale, background);
            HudShapes.DrawCenteredScreenText(cam, depth, centre, text, fontSizePixels * scale, textColor);
        }
    }
}
