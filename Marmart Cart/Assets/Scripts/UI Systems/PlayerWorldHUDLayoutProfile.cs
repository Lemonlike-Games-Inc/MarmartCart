using UnityEngine;

/// <summary>
/// Step 5G.1.2 visual profile - simplified low-speed warning cart/weight icon.
///
/// LOAD now supports:
/// - minimum 10-slot visual baseline;
/// - 20-slot rolling capacity windows;
/// - dynamic capsule thickness;
/// - Pre/Empty/Filled/Overload states;
/// - decade milestone ticks;
/// - moving current-load tick + numeric label;
/// - looping overload pointer;
/// - overload severity gradient.
///
/// HYPE remains the stable background + current fill from Step 5B.
/// </summary>
[CreateAssetMenu(
    menuName = "Marmart Carts/Player HUD/World HUD Layout Profile",
    fileName = "PlayerWorldHUDLayoutProfile"
)]
public class PlayerWorldHUDLayoutProfile : ScriptableObject
{
    #region Pair Placement

    [Header("Pair Placement")]
    [Min(0.01f)]
    [SerializeField] private float masterScale = 1f;

    [Min(0f)]
    [SerializeField] private float horizontalSeparationPixels = 24f;

    [SerializeField] private float verticalOffsetPixels = 0f;

    [Header("2P / 4P")]
    [Tooltip("Size factor with one or two player views.")]
    [Min(0.05f)]
    [SerializeField] private float twoPlayerScaleMultiplier = 1f;

    [Tooltip("Size factor with three or four player views.")]
    [Min(0.05f)]
    [SerializeField] private float fourPlayerScaleMultiplier = 0.85f;

    #endregion

    #region Move Backward Prompt

    [Header("Move Backward Prompt - Group")]
    [Tooltip(
        "Allows the renderer to show the prompt while the player's semantic " +
        "Can Move Backward state is true.")]
    [SerializeField] private bool showMoveBackwardPrompt = true;

    [Tooltip(
        "Group position relative to HUDWorldAnchor in screen pixels. " +
        "Positive X = right, positive Y = up.")]
    [SerializeField]
    private Vector2 moveBackwardPromptOffsetPixels =
        new Vector2(0f, -105f);

    [Tooltip(
        "Uniform scale for the complete prompt. Does not move the group position.")]
    [Min(0.05f)]
    [SerializeField] private float moveBackwardPromptMasterScale = 1f;

    [Header("Move Backward Prompt - Background")]
    [SerializeField]
    private Vector2 moveBackwardPromptBackgroundOffsetPixels =
        Vector2.zero;

    [SerializeField]
    private Vector2 moveBackwardPromptBackgroundSizePixels =
        new Vector2(150f, 38f);

    [Min(0f)]
    [SerializeField] private float moveBackwardPromptCornerRadiusPixels = 10f;

    [SerializeField]
    private Color moveBackwardPromptBackgroundColor =
        new Color(0.05f, 0.06f, 0.08f, 0.86f);

    [Header("Move Backward Prompt - Circle")]
    [Tooltip("Circle position relative to the prompt group center in screen pixels.")]
    [SerializeField]
    private Vector2 moveBackwardPromptCircleOffsetPixels =
        new Vector2(-55f, 0f);

    [Min(0f)]
    [SerializeField] private float moveBackwardPromptCircleRadiusPixels = 15f;

    [SerializeField]
    private Color moveBackwardPromptCircleColor =
        new Color(0.20f, 0.72f, 1f, 1f);

    [Header("Move Backward Prompt - Text")]
    [SerializeField] private string moveBackwardPromptText = "MOVE BACKWARD";

    [SerializeField]
    private Vector2 moveBackwardPromptTextOffsetPixels =
        Vector2.zero;

    [Min(1f)]
    [SerializeField] private float moveBackwardPromptFontSizePixels = 18f;

    [SerializeField] private Color moveBackwardPromptTextColor = Color.white;

    #endregion

    #region Emergency Carts Prompt

    [Header("Emergency Carts Prompt")]
    [Tooltip(
        "Shown while the player can call an Emergency Cart Delivery. It shares the " +
        "Move Backward Prompt's scale, corner radius, background colour, circle " +
        "radius, font size and text colour.")]
    [SerializeField] private bool showEmergencyCartsPrompt = true;

    [Tooltip(
        "Group position relative to HUDWorldAnchor in screen pixels. Keep it " +
        "above the Move Backward Prompt so the two never stack.")]
    [SerializeField]
    private Vector2 emergencyCartsPromptOffsetPixels =
        new Vector2(0f, -96f);

    [SerializeField]
    private Vector2 emergencyCartsPromptBackgroundSizePixels =
        new Vector2(242f, 38f);

    [Tooltip("Circle position relative to the prompt group center. Put it behind the button letter.")]
    [SerializeField]
    private Vector2 emergencyCartsPromptCircleOffsetPixels =
        new Vector2(-97.9f, -0.55f);

    [SerializeField]
    private Color emergencyCartsPromptCircleColor =
        new Color(0.20f, 0.72f, 1f, 1f);

    [SerializeField] private string emergencyCartsPromptText = "X for Emergency Carts";

    [SerializeField]
    private Vector2 emergencyCartsPromptTextOffsetPixels =
        new Vector2(3f, 0f);

    #endregion

    #region Checkout Prompt

    [Header("Checkout Prompt - Group")]
    [Tooltip("Allows the checkout-only prompt to replace the normal player HUD while checkout suppression is active.")]
    [SerializeField] private bool showCheckoutPrompt = true;

    [Tooltip(
        "Group position relative to HUDWorldAnchor in screen pixels. " +
        "Positive X = right, positive Y = up.")]
    [SerializeField]
    private Vector2 checkoutPromptOffsetPixels =
        new Vector2(0f, -105f);

    [Tooltip("Uniform scale for the complete checkout prompt. Does not move the group position.")]
    [Min(0.05f)]
    [SerializeField] private float checkoutPromptMasterScale = 1f;

    [Header("Checkout Prompt - Background")]
    [SerializeField]
    private Vector2 checkoutPromptBackgroundOffsetPixels =
        Vector2.zero;

    [SerializeField]
    private Vector2 checkoutPromptBackgroundSizePixels =
        new Vector2(180f, 42f);

    [Min(0f)]
    [SerializeField] private float checkoutPromptCornerRadiusPixels = 11f;

    [SerializeField]
    private Color checkoutPromptBackgroundColor =
        new Color(0.05f, 0.06f, 0.08f, 0.90f);

    [Header("Checkout Prompt - Circle")]
    [Tooltip("Circle position relative to the checkout prompt group center in screen pixels.")]
    [SerializeField]
    private Vector2 checkoutPromptCircleOffsetPixels =
        new Vector2(-68f, 0f);

    [Min(0f)]
    [SerializeField] private float checkoutPromptCircleRadiusPixels = 16f;

    [SerializeField]
    private Color checkoutPromptCircleColor =
        new Color(1f, 0.72f, 0.10f, 1f);

    [Header("Checkout Prompt - Text")]
    [SerializeField] private string checkoutPromptText = "CHECKING OUT";

    [SerializeField]
    private Vector2 checkoutPromptTextOffsetPixels =
        new Vector2(8f, 0f);

    [Min(1f)]
    [SerializeField] private float checkoutPromptFontSizePixels = 18f;

    [SerializeField] private Color checkoutPromptTextColor = Color.white;

    #endregion

    #region Render Plane

    [Header("Near-Camera Render Plane")]
    [Tooltip(
        "Render the complete world HUD on a fixed plane close to each gameplay camera, " +
        "while preserving the cart HUDWorldAnchor's screen X/Y. " +
        "This lets normal depth testing keep the HUD in front of level geometry without a ZTest override."
    )]
    [SerializeField] private bool useNearCameraRenderPlane = true;

    [Tooltip(
        "Distance in world units from the gameplay camera to the HUD render plane. " +
        "Automatically clamped beyond that camera's Near Clip Plane."
    )]
    [Min(0.01f)]
    [SerializeField] private float nearCameraRenderDistance = 0.5f;

    [Tooltip("Minimum safety distance beyond the camera Near Clip Plane.")]
    [Min(0.001f)]
    [SerializeField] private float nearClipSafetyPadding = 0.03f;

    #endregion

    #region Load Shell

    [Header("LOAD Meter - Left Shell")]
    [Min(1f)]
    [SerializeField] private float loadRadiusPixels = 82f;

    [Min(1f)]
    [SerializeField] private float loadTrackThicknessPixels = 38f;

    [Range(10f, 300f)]
    [SerializeField] private float loadSpanDegrees = 120f;

    [SerializeField] private float loadCenterAngleDegrees = 180f;

    #endregion

    #region Load Capsules

    [Header("Load Capsule Geometry")]
    [Tooltip("Radial length of each capsule across the Load track.")]
    [Min(1f)]
    [SerializeField] private float loadCapsuleLengthPixels = 15f;

    [Header("Load Visible Range")]
    [Tooltip("Minimum number of capsule positions shown before larger capacity exists.")]
    [Min(1)]
    [SerializeField] private int minimumVisualSlotCount = 10;

    [Tooltip(
        "Rolling window size once capacity exceeds the first page. " +
        "The intended design is 20."
    )]
    [Min(2)]
    [SerializeField] private int loadWindowSize = 20;

    [Header("Dynamic Capsule Thickness - Lerp Milestones")]
    [Min(1f)]
    [SerializeField] private float capsuleThicknessAt10Slots = 12f;

    [Min(1f)]
    [SerializeField] private float capsuleThicknessAt15Slots = 9f;

    [Min(1f)]
    [SerializeField] private float capsuleThicknessAt20Slots = 6f;

    [Header("Load Colors")]
    [SerializeField] private Color loadTrackColor = new Color(0.20f, 0.24f, 0.30f, 0.40f);

    [Tooltip("Subtle placeholder for capacity that has not been earned yet.")]
    [SerializeField] private Color loadPreSlotColor = new Color(0.52f, 0.56f, 0.62f, 0.12f);

    [Tooltip("Earned but unloaded Safe Capacity.")]
    [SerializeField] private Color loadEmptyColor = new Color(0.65f, 0.70f, 0.78f, 0.40f);

    [Tooltip("Loaded non-overload cargo.")]
    [SerializeField] private Color loadFilledColor = new Color(0.10f, 0.92f, 1f, 1f);

    #endregion

    #region Overload

    [Header("Load Overload Severity")]
    [Tooltip(
        "Overall overload amount maps through this Gradient. " +
        "Suggested: yellow-orange -> orange -> red -> deep red."
    )]
    [SerializeField] private Gradient loadOverloadSeverityGradient = CreateDefaultOverloadGradient();

    [Tooltip("Overload amount at which the gradient reaches its final/deepest color.")]
    [Min(1f)]
    [SerializeField] private float overloadAmountForMaximumSeverity = 30f;

    #endregion

    #region Load Ticks

    [Header("Load Milestone Ticks")]
    [SerializeField] private bool showLoadMilestoneTicks = true;

    [Tooltip("Milestone interval. 10 produces 10, 20, 30, 40, ...")]
    [Min(1)]
    [SerializeField] private int loadMilestoneInterval = 10;

    [Min(1f)]
    [SerializeField] private float loadMilestoneTickLengthPixels = 13f;

    [Min(0.5f)]
    [SerializeField] private float loadMilestoneTickThicknessPixels = 2f;

    [SerializeField] private Color loadMilestoneTickColor = new Color(0.82f, 0.86f, 0.92f, 0.65f);

    [Tooltip("Independent text color for the 10 / 20 / 30 / ... milestone labels.")]
    [SerializeField] private Color loadMilestoneTextColor = new Color(0.88f, 0.92f, 1f, 0.90f);

    [Min(1f)]
    [SerializeField] private float loadMilestoneFontSizePixels = 12f;

    [Min(0f)]
    [SerializeField] private float loadMilestoneLabelOffsetPixels = 6f;

    [Header("Current Load Tick")]
    [SerializeField] private bool showCurrentLoadTick = true;

    [Min(1f)]
    [SerializeField] private float currentLoadTickLengthPixels = 19f;

    [Min(0.5f)]
    [SerializeField] private float currentLoadTickThicknessPixels = 3f;

    [SerializeField] private Color currentLoadTickColor = Color.white;

    [Tooltip("Independent text color for the moving Current Load number.")]
    [SerializeField] private Color currentLoadTextColor = new Color(1f, 0.95f, 0.72f, 1f);

    [Min(1f)]
    [SerializeField] private float currentLoadFontSizePixels = 15f;

    [Min(0f)]
    [SerializeField] private float currentLoadLabelOffsetPixels = 8f;


    #endregion

    #region Hype Meter

    [Header("HYPE Meter - Right")]
    [Min(1f)]
    [SerializeField] private float hypeRadiusPixels = 82f;

    [Min(1f)]
    [SerializeField] private float hypeTrackThicknessPixels = 24f;

    [Min(1f)]
    [SerializeField] private float hypeFillThicknessPixels = 14f;

    [Range(10f, 300f)]
    [SerializeField] private float hypeSpanDegrees = 140f;

    [SerializeField] private float hypeCenterAngleDegrees = 0f;

    [Header("Hype Colors")]
    [SerializeField] private Color hypeTrackColor = new Color(0.20f, 0.24f, 0.30f, 0.60f);
    [SerializeField] private Color hypeFillColor = new Color(0.20f, 1f, 0.60f, 1f);

    [Header("Hype Speed Up Flash")]
    [Tooltip(
        "Pulses the current Hype fill between its normal color and the flash " +
        "color while the semantic Is Speeding Up state is true.")]
    [SerializeField] private bool flashHypeFillWhileSpeedingUp = true;

    [SerializeField]
    private Color hypeSpeedupFlashColor =
        new Color(1f, 0.92f, 0.25f, 1f);

    [Tooltip(
        "Complete normal -> flash -> normal color cycles per second while " +
        "Speed Up is active.")]
    [Min(0.01f)]
    [SerializeField] private float hypeSpeedupFlashFrequencyHz = 3f;

    [Header("Hype Spend (Speed Up)")]
    [Tooltip("Hype going out: the whole fill turns this color while Speed Up burns. Also the cost text.")]
    [SerializeField] private Color hypeSpendColor = new Color(1f, 0.82f, 0.15f, 1f);

    [Tooltip("The cost bar, and the color the burning fill softly pulses toward. Keep it close to Hype Spend Color.")]
    [SerializeField] private Color hypeSpendLightColor = new Color(1f, 0.94f, 0.6f, 1f);

    [Tooltip("How far the burning fill pulses toward the light color. 0 = steady, no pulse. Speed: Hype Speedup Flash Frequency Hz.")]
    [Range(0f, 1f)]
    [SerializeField] private float hypeSpendPulseStrength = 0.35f;

    [Tooltip("Seconds the fill takes to fade between its normal color and Hype Spend Color, so quick taps do not flash.")]
    [Min(0f)]
    [SerializeField] private float hypeSpendFadeSeconds = 0.15f;

    [Tooltip("Off: the burning fill flashes between green and Hype Speedup Flash Color instead, as in the VGX build.")]
    [SerializeField] private bool burnInSpendColor = true;

    [Tooltip("Shows the part a fixed cost just took as a bar that drains away. Its timing is on the HypeProfile (Fixed Cost Timeline).")]
    [SerializeField] private bool showHypeCostBar = true;

    [Tooltip("Shows a text for a fixed cost, for example \"SPEED UP!\" over \"-5\". It sinks, where reward texts float up.")]
    [SerializeField] private bool showHypeCostPop = true;

    [SerializeField] private string hypeCostPopSpeedupLabel = "SPEED UP!";

    [Tooltip("Where the cost text starts (its left edge), relative to the central HUDWorldAnchor screen position.")]
    [SerializeField] private Vector2 hypeCostPopStartOffsetPixels = new Vector2(97f, -20f);

    [Tooltip("Text size, relative to the smallest reward text.")]
    [Min(0.05f)]
    [SerializeField] private float hypeCostPopScale = 0.7f;

    [Tooltip("How far the text sinks before it is gone.")]
    [SerializeField] private float hypeCostPopSinkPixels = 34f;

    [Header("Hype Fill Animation")]
    [Tooltip(
        "Animate positive Hype changes so the active fill travels toward the new value instead of teleporting. " +
        "Hype decreases remain immediate so Speedup spending and losses stay responsive."
    )]
    [SerializeField] private bool animateHypeGainFill = true;

    [Tooltip(
        "How quickly the displayed Hype fill moves upward for a gain that is not a reward (debug refill, tutorial reset), " +
        "in normalized bar units per second. A reward's fill time is on the HypeProfile. " +
        "Example: 0.75 means a +25% Hype gain takes about 0.33 seconds."
    )]
    [Min(0.01f)]
    [SerializeField] private float hypeGainFillSpeedNormalizedPerSecond = 0.75f;

    [Header("Hype Reward Pop")]
    [Tooltip(
        "Small two-line text that pops at the Hype meter when Hype is paid, for example \"DRIFT!\" over \"+30\": " +
        "it pops at a random tilt, then floats up and fades out. Its timing is on the HypeProfile (Reward Payout Timeline). " +
        "Fields with X and Y: X is for the smallest reward, Y for the biggest (see Amount Range)."
    )]
    [SerializeField] private bool showHypeRewardPop = true;

    [Tooltip("Text before the amount when the Hype came from a drift.")]
    [SerializeField] private string hypeRewardPopDriftLabel = "DRIFT!";

    [Tooltip("Text before the amount when the Hype came from a block (a rival crashed into this player).")]
    [SerializeField] private string hypeRewardPopBlockLabel = "BLOCK!";

    [Tooltip("Text before the amount when the Hype is the refill after a crash into a rival.")]
    [SerializeField] private string hypeRewardPopRevengeLabel = "REVENGE!";

    [Tooltip(
        "Where the text starts (its left edge), relative to the central HUDWorldAnchor screen position. " +
        "Positive X = right, positive Y = up. The default is just inside the Hype ring's outer edge, " +
        "so the text overlaps the ring a little and reads as coming out of it. " +
        "The pop and the tilt grow and turn from this point."
    )]
    [SerializeField] private Vector2 hypeRewardPopStartOffsetPixels = new Vector2(97f, 44f);

    [Tooltip("Each pop is tilted by a random angle up to this many degrees, to the left or to the right.")]
    [Range(0f, 45f)]
    [SerializeField] private float hypeRewardPopMaxTiltDegrees = 12f;

    [Tooltip(
        "Hype amount that counts as the smallest reward (X) and as the biggest reward (Y). " +
        "Size and float distance are mapped between the two."
    )]
    [SerializeField] private Vector2 hypeRewardPopAmountRange = new Vector2(5f, 40f);

    [Tooltip("Font size: X for the smallest reward, Y for the biggest.")]
    [SerializeField] private Vector2 hypeRewardPopFontSizePixels = new Vector2(150f, 240f);

    [Tooltip(
        "How far it floats up before it is gone: X for the smallest reward, Y for the biggest. " +
        "Float speed is this distance over Reward Text Float Seconds on the HypeProfile."
    )]
    [SerializeField] private Vector2 hypeRewardPopRisePixels = new Vector2(34f, 46f);

    [Tooltip(
        "When a new pop appears while an older one is still on screen, the older one moves up by this much " +
        "for each text line of the new pop (a pop has two lines)."
    )]
    [Min(0f)]
    [SerializeField] private float hypeRewardPopStackSpacingPixels = 30f;

    [Tooltip(
        "Space between the label line and the amount line. 0 = the font's normal line spacing, " +
        "negative pulls the two lines together."
    )]
    [SerializeField] private float hypeRewardPopLineSpacing = -20f;

    [Tooltip("Biggest size during the pop. 1 = no overshoot.")]
    [Min(1f)]
    [SerializeField] private float hypeRewardPopPeakScale = 1.5f;

    [SerializeField] private bool hypeRewardPopBold = true;
    [SerializeField] private Color hypeRewardPopTextColor = new Color(0.20f, 1f, 0.57f, 1f);

    [Tooltip("Dark copy drawn behind the text so it reads on bright floors. Alpha 0 = no shadow.")]
    [SerializeField] private Color hypeRewardPopShadowColor = new Color(0.04f, 0.07f, 0.10f, 0.9f);
    [SerializeField] private Vector2 hypeRewardPopShadowOffsetPixels = new Vector2(2f, -2f);

    [Header("Hype Drift SUCCESS Preview")]
    [Tooltip("Thickness of the potential success reward segment.")]
    [Min(1f)]
    [SerializeField] private float hypeRewardPreviewThicknessPixels = 10f;

    [Tooltip(
        "Optional radius offset relative to the main Hype centerline. " +
        "0 keeps it directly on the same bar."
    )]
    [SerializeField] private float hypeRewardPreviewRadiusOffsetPixels = 0f;

    [SerializeField] private Color hypeRewardPreviewColor = new Color(0.42f, 1f, 0.78f, 1f);

    [Header("Hype Drift FAILURE Preview")]
    [Tooltip("Thickness of the potential failure penalty segment.")]
    [Min(1f)]
    [SerializeField] private float hypePenaltyPreviewThicknessPixels = 10f;

    [Tooltip(
        "Optional radius offset relative to the main Hype centerline. " +
        "0 keeps it directly on the same bar."
    )]
    [SerializeField] private float hypePenaltyPreviewRadiusOffsetPixels = 0f;

    [SerializeField] private Color hypePenaltyPreviewColor = new Color(1f, 0.34f, 0.08f, 1f);
    [Header("Hype Burn Warning - Icon")]
    [Tooltip(
        "Group position relative to the central HUDWorldAnchor screen position. " +
        "Positive X = right, positive Y = up."
    )]
    [SerializeField] private Vector2 hypeBurnWarningOffsetPixels = new Vector2(18f, -60f);

    [Tooltip("Uniform scale for the COMPLETE Hype burn warning icon combination. Does not move its group position.")]
    [Min(0.05f)]
    [SerializeField] private float hypeBurnWarningMasterScale = 1f;

    [Header("Hype Burn Warning - Background Circle")]
    [SerializeField] private Vector2 hypeBurnWarningBackgroundOffsetPixels = Vector2.zero;

    [Min(1f)]
    [SerializeField] private float hypeBurnWarningBackgroundRadiusPixels = 22f;

    [SerializeField] private Color hypeBurnWarningBackgroundColor = new Color(0.05f, 0.06f, 0.08f, 0.72f);

    [Tooltip(
        "Fallback unified icon color used only if the burn warning Gradient is unavailable. " +
        "Kept so existing serialized color tuning is preserved."
    )]
    [SerializeField] private Color hypeBurnWarningColor = new Color(1f, 0.55f, 0.12f, 0.95f);

    [Header("Hype Burn Warning - Severity Color")]
    [Tooltip(
        "Maps Current Hype Burn Multiplier to ONE unified color for ring, arrow, and bolt. " +
        "Suggested progression: yellow/orange -> orange -> red -> deep red."
    )]
    [SerializeField] private Gradient hypeBurnWarningColorGradient = CreateDefaultHypeBurnWarningGradient();

    [Tooltip("Multiplier mapped to the LEFT/start of the warning Gradient.")]
    [Min(1f)]
    [SerializeField] private float hypeBurnWarningColorMinMultiplier = 1.5f;

    [Tooltip("Multiplier mapped to the RIGHT/end of the warning Gradient.")]
    [Min(1f)]
    [SerializeField] private float hypeBurnWarningColorMaxMultiplier = 2.5f;

    [Header("Hype Burn Warning - Ring")]
    [Min(1f)]
    [SerializeField] private float hypeBurnWarningRingRadiusPixels = 14f;

    [Min(0.5f)]
    [SerializeField] private float hypeBurnWarningRingThicknessPixels = 3f;

    [Range(1f, 180f)]
    [SerializeField] private float hypeBurnWarningGapDegrees = 90f;

    [Tooltip(
        "Center angle of the missing ring gap in screen-space degrees. " +
        "0 = right, 90 = up, 180 = left, 270 = down."
    )]
    [SerializeField] private float hypeBurnWarningGapCenterDegrees = -45f;

    [Header("Hype Burn Warning - Arrow")]
    [SerializeField] private Vector2 hypeBurnWarningArrowOffsetPixels = new Vector2(12f, -12f);

    [Min(1f)]
    [SerializeField] private float hypeBurnWarningArrowShaftLengthPixels = 11f;

    [Min(0.5f)]
    [SerializeField] private float hypeBurnWarningArrowShaftThicknessPixels = 3f;

    [Min(1f)]
    [SerializeField] private float hypeBurnWarningArrowHeadWidthPixels = 10f;

    [Min(1f)]
    [SerializeField] private float hypeBurnWarningArrowHeadHeightPixels = 8f;

    [Header("Hype Burn Warning - Bolt (Two Triangles)")]
    [SerializeField] private Vector2 hypeBurnWarningBoltOffsetPixels = new Vector2(0f, 0f);

    [Header("Hype Burn Warning - Bolt Triangle A")]
    [SerializeField] private Vector2 hypeBurnWarningBoltTriangleAOffsetPixels = new Vector2(-1f, 5f);

    [Min(1f)]
    [SerializeField] private float hypeBurnWarningBoltTriangleAWidthPixels = 11f;

    [Min(1f)]
    [SerializeField] private float hypeBurnWarningBoltTriangleAHeightPixels = 16f;

    [Tooltip("Horizontal pull on the third point. Larger values make the triangle more obtuse / slanted.")]
    [SerializeField] private float hypeBurnWarningBoltTriangleASkewPixels = 6f;

    [SerializeField] private float hypeBurnWarningBoltTriangleARotationDegrees = -22f;

    [Header("Hype Burn Warning - Bolt Triangle B")]
    [SerializeField] private Vector2 hypeBurnWarningBoltTriangleBOffsetPixels = new Vector2(1f, -6f);

    [Min(1f)]
    [SerializeField] private float hypeBurnWarningBoltTriangleBWidthPixels = 11f;

    [Min(1f)]
    [SerializeField] private float hypeBurnWarningBoltTriangleBHeightPixels = 16f;

    [Tooltip("Horizontal pull on the third point. Larger values make the triangle more obtuse / slanted.")]
    [SerializeField] private float hypeBurnWarningBoltTriangleBSkewPixels = 6f;

    [SerializeField] private float hypeBurnWarningBoltTriangleBRotationDegrees = 158f;

    #endregion

    #region Low Speed Warning - Icon

    [Header("Low Speed Warning - Icon")]
    [Tooltip(
        "Group position relative to the central HUDWorldAnchor screen position. " +
        "Positive X = right, positive Y = up."
    )]
    [SerializeField] private Vector2 lowSpeedWarningOffsetPixels = new Vector2(-18f, -60f);

    [Tooltip("Uniform scale for the COMPLETE low-speed warning icon combination. Does not move its group position.")]
    [Min(0.05f)]
    [SerializeField] private float lowSpeedWarningMasterScale = 1f;

    [Header("Low Speed Warning - Background Circle")]
    [SerializeField] private Vector2 lowSpeedWarningBackgroundOffsetPixels = Vector2.zero;

    [Min(1f)]
    [SerializeField] private float lowSpeedWarningBackgroundRadiusPixels = 24f;

    [SerializeField] private Color lowSpeedWarningBackgroundColor = new Color(0.05f, 0.06f, 0.08f, 0.72f);

    [Tooltip(
        "Fallback unified icon color used only if the low-speed warning Gradient is unavailable."
    )]
    [SerializeField] private Color lowSpeedWarningColor = new Color(1f, 0.55f, 0.12f, 0.95f);

    [Header("Low Speed Warning - Severity Color")]
    [Tooltip(
        "Maps normalized speed penalty to one unified icon color. " +
        "Suggested progression: yellow/orange -> orange -> red -> deep red."
    )]
    [SerializeField] private Gradient lowSpeedWarningColorGradient = CreateDefaultLowSpeedWarningGradient();

    [Tooltip("Normalized penalty mapped to the LEFT/start of the warning Gradient.")]
    [Range(0f, 1f)]
    [SerializeField] private float lowSpeedWarningColorMinPenalty = 0.05f;

    [Tooltip("Normalized penalty mapped to the RIGHT/end of the warning Gradient.")]
    [Range(0f, 1f)]
    [SerializeField] private float lowSpeedWarningColorMaxPenalty = 0.50f;

    [Header("Low Speed Warning - Group Offsets")]
    [SerializeField] private Vector2 lowSpeedWarningCartOffsetPixels = new Vector2(0f, 0f);
    [SerializeField] private Vector2 lowSpeedWarningWeightOffsetPixels = new Vector2(0f, 10f);
    [SerializeField] private Vector2 lowSpeedWarningArrowOffsetPixels = new Vector2(16f, -4f);

    [Header("Low Speed Warning - Cart")]
    [Min(0.5f)]
    [SerializeField] private float lowSpeedWarningCartStrokeThicknessPixels = 3f;

    [Header("Low Speed Warning - Cart Basket Corners")]
    [SerializeField] private Vector2 lowSpeedWarningCartBasketTopLeftOffsetPixels = new Vector2(-12f, 11f);
    [SerializeField] private Vector2 lowSpeedWarningCartBasketTopRightOffsetPixels = new Vector2(12f, 11f);
    [SerializeField] private Vector2 lowSpeedWarningCartBasketBottomRightOffsetPixels = new Vector2(9f, -1f);
    [SerializeField] private Vector2 lowSpeedWarningCartBasketBottomLeftOffsetPixels = new Vector2(-9f, -1f);

    [Header("Low Speed Warning - Cart Handle Segments")]
    [SerializeField] private Vector2 lowSpeedWarningCartHandleJointOffsetPixels = new Vector2(-15f, 11f);
    [SerializeField] private Vector2 lowSpeedWarningCartHandleEndOffsetPixels = new Vector2(-18f, 15f);

    [Header("Low Speed Warning - Cart Wheels")]
    [SerializeField] private Vector2 lowSpeedWarningCartLeftWheelOffsetPixels = new Vector2(-7f, -12f);
    [SerializeField] private Vector2 lowSpeedWarningCartRightWheelOffsetPixels = new Vector2(11f, -12f);
    [SerializeField] private float lowSpeedWarningCartWheelRadiusPixels = 4f;

    [Header("Low Speed Warning - Cart Base Two Segments")]
    [SerializeField] private Vector2 lowSpeedWarningCartBaseLeftEndOffsetPixels = new Vector2(-9f, -1f);
    [SerializeField] private Vector2 lowSpeedWarningCartBaseMidOffsetPixels = new Vector2(-13f, -7f);
    [SerializeField] private Vector2 lowSpeedWarningCartBaseRightEndOffsetPixels = new Vector2(16f, -7f);

    [Header("Low Speed Warning - Weight")]
    [Min(1f)]
    [SerializeField] private float lowSpeedWarningWeightTopWidthPixels = 10f;

    [Min(1f)]
    [SerializeField] private float lowSpeedWarningWeightBottomWidthPixels = 14f;

    [Min(1f)]
    [SerializeField] private float lowSpeedWarningWeightBodyHeightPixels = 10f;

    [SerializeField] private Vector2 lowSpeedWarningWeightRingOffsetPixels = new Vector2(0f, 8f);
    [Min(1f)]
    [SerializeField] private float lowSpeedWarningWeightRingRadiusPixels = 3f;

    [Min(0.5f)]
    [SerializeField] private float lowSpeedWarningWeightRingThicknessPixels = 2.5f;

    [Header("Low Speed Warning - Arrow")]
    [Min(1f)]
    [SerializeField] private float lowSpeedWarningArrowShaftLengthPixels = 10f;

    [Min(0.5f)]
    [SerializeField] private float lowSpeedWarningArrowShaftThicknessPixels = 3f;

    [Min(1f)]
    [SerializeField] private float lowSpeedWarningArrowHeadWidthPixels = 9f;

    [Min(1f)]
    [SerializeField] private float lowSpeedWarningArrowHeadHeightPixels = 7f;

    #endregion


    #region Public API

    // Pixel getters return authored 1920x1080 values times masterScale (and a
    // group's own scale). PlayerWorldHUDRenderer multiplies them by UiScale and
    // the 2P/4P factor; nothing here changes at runtime.

    public float MasterScale => masterScale;

    /// <summary>2P/4P size factor for the active view count (PlayerViewService).</summary>
    public float GetModeScale(int activePlayerCount) =>
        activePlayerCount >= 3 ? fourPlayerScaleMultiplier : twoPlayerScaleMultiplier;

    public float HorizontalSeparationPixels => horizontalSeparationPixels * masterScale;
    public float VerticalOffsetPixels => verticalOffsetPixels * masterScale;

    private float EffectiveMoveBackwardPromptScale =>
        masterScale *
        Mathf.Max(0.05f, moveBackwardPromptMasterScale);

    public bool ShowMoveBackwardPrompt => showMoveBackwardPrompt;
    public Vector2 MoveBackwardPromptOffsetPixels =>
        moveBackwardPromptOffsetPixels * masterScale;
    public float MoveBackwardPromptMasterScale => moveBackwardPromptMasterScale;
    public Vector2 MoveBackwardPromptBackgroundOffsetPixels =>
        moveBackwardPromptBackgroundOffsetPixels * EffectiveMoveBackwardPromptScale;
    public Vector2 MoveBackwardPromptBackgroundSizePixels =>
        moveBackwardPromptBackgroundSizePixels * EffectiveMoveBackwardPromptScale;
    public float MoveBackwardPromptCornerRadiusPixels =>
        moveBackwardPromptCornerRadiusPixels * EffectiveMoveBackwardPromptScale;
    public Color MoveBackwardPromptBackgroundColor => moveBackwardPromptBackgroundColor;
    public Vector2 MoveBackwardPromptCircleOffsetPixels =>
        moveBackwardPromptCircleOffsetPixels * EffectiveMoveBackwardPromptScale;
    public float MoveBackwardPromptCircleRadiusPixels =>
        moveBackwardPromptCircleRadiusPixels * EffectiveMoveBackwardPromptScale;
    public Color MoveBackwardPromptCircleColor => moveBackwardPromptCircleColor;
    public string MoveBackwardPromptText => moveBackwardPromptText;
    public Vector2 MoveBackwardPromptTextOffsetPixels =>
        moveBackwardPromptTextOffsetPixels * EffectiveMoveBackwardPromptScale;
    public float MoveBackwardPromptFontSizePixels =>
        moveBackwardPromptFontSizePixels * EffectiveMoveBackwardPromptScale;
    public Color MoveBackwardPromptTextColor => moveBackwardPromptTextColor;

    public bool ShowEmergencyCartsPrompt => showEmergencyCartsPrompt;
    public Vector2 EmergencyCartsPromptOffsetPixels =>
        emergencyCartsPromptOffsetPixels * masterScale;
    public Vector2 EmergencyCartsPromptBackgroundSizePixels =>
        emergencyCartsPromptBackgroundSizePixels * EffectiveMoveBackwardPromptScale;
    public Vector2 EmergencyCartsPromptCircleOffsetPixels =>
        emergencyCartsPromptCircleOffsetPixels * EffectiveMoveBackwardPromptScale;
    public Color EmergencyCartsPromptCircleColor => emergencyCartsPromptCircleColor;
    public string EmergencyCartsPromptText => emergencyCartsPromptText;
    public Vector2 EmergencyCartsPromptTextOffsetPixels =>
        emergencyCartsPromptTextOffsetPixels * EffectiveMoveBackwardPromptScale;

    private float EffectiveCheckoutPromptScale =>
        masterScale *
        Mathf.Max(0.05f, checkoutPromptMasterScale);

    public bool ShowCheckoutPrompt => showCheckoutPrompt;
    public Vector2 CheckoutPromptOffsetPixels =>
        checkoutPromptOffsetPixels * masterScale;
    public float CheckoutPromptMasterScale => checkoutPromptMasterScale;
    public Vector2 CheckoutPromptBackgroundOffsetPixels =>
        checkoutPromptBackgroundOffsetPixels * EffectiveCheckoutPromptScale;
    public Vector2 CheckoutPromptBackgroundSizePixels =>
        checkoutPromptBackgroundSizePixels * EffectiveCheckoutPromptScale;
    public float CheckoutPromptCornerRadiusPixels =>
        checkoutPromptCornerRadiusPixels * EffectiveCheckoutPromptScale;
    public Color CheckoutPromptBackgroundColor => checkoutPromptBackgroundColor;
    public Vector2 CheckoutPromptCircleOffsetPixels =>
        checkoutPromptCircleOffsetPixels * EffectiveCheckoutPromptScale;
    public float CheckoutPromptCircleRadiusPixels =>
        checkoutPromptCircleRadiusPixels * EffectiveCheckoutPromptScale;
    public Color CheckoutPromptCircleColor => checkoutPromptCircleColor;
    public string CheckoutPromptText => checkoutPromptText;
    public Vector2 CheckoutPromptTextOffsetPixels =>
        checkoutPromptTextOffsetPixels * EffectiveCheckoutPromptScale;
    public float CheckoutPromptFontSizePixels =>
        checkoutPromptFontSizePixels * EffectiveCheckoutPromptScale;
    public Color CheckoutPromptTextColor => checkoutPromptTextColor;

    public bool UseNearCameraRenderPlane => useNearCameraRenderPlane;
    public float NearCameraRenderDistance => nearCameraRenderDistance;
    public float NearClipSafetyPadding => nearClipSafetyPadding;

    public float LoadRadiusPixels => loadRadiusPixels * masterScale;
    public float LoadTrackThicknessPixels => loadTrackThicknessPixels * masterScale;
    public float LoadSpanDegrees => loadSpanDegrees;
    public float LoadCenterAngleDegrees => loadCenterAngleDegrees;
    public float LoadCapsuleLengthPixels => loadCapsuleLengthPixels * masterScale;

    public int MinimumVisualSlotCount => minimumVisualSlotCount;
    public int LoadWindowSize => loadWindowSize;

    public float CapsuleThicknessAt10Slots => capsuleThicknessAt10Slots * masterScale;
    public float CapsuleThicknessAt15Slots => capsuleThicknessAt15Slots * masterScale;
    public float CapsuleThicknessAt20Slots => capsuleThicknessAt20Slots * masterScale;

    public Color LoadTrackColor => loadTrackColor;
    public Color LoadPreSlotColor => loadPreSlotColor;
    public Color LoadEmptyColor => loadEmptyColor;
    public Color LoadFilledColor => loadFilledColor;

    public Gradient LoadOverloadSeverityGradient => loadOverloadSeverityGradient;
    public float OverloadAmountForMaximumSeverity => overloadAmountForMaximumSeverity;

    public bool ShowLoadMilestoneTicks => showLoadMilestoneTicks;
    public int LoadMilestoneInterval => loadMilestoneInterval;
    public float LoadMilestoneTickLengthPixels => loadMilestoneTickLengthPixels * masterScale;
    public float LoadMilestoneTickThicknessPixels => loadMilestoneTickThicknessPixels * masterScale;
    public Color LoadMilestoneTickColor => loadMilestoneTickColor;
    public Color LoadMilestoneTextColor => loadMilestoneTextColor;
    public float LoadMilestoneFontSizePixels => loadMilestoneFontSizePixels * masterScale;
    public float LoadMilestoneLabelOffsetPixels => loadMilestoneLabelOffsetPixels * masterScale;

    public bool ShowCurrentLoadTick => showCurrentLoadTick;
    public float CurrentLoadTickLengthPixels => currentLoadTickLengthPixels * masterScale;
    public float CurrentLoadTickThicknessPixels => currentLoadTickThicknessPixels * masterScale;
    public Color CurrentLoadTickColor => currentLoadTickColor;
    public Color CurrentLoadTextColor => currentLoadTextColor;
    public float CurrentLoadFontSizePixels => currentLoadFontSizePixels * masterScale;
    public float CurrentLoadLabelOffsetPixels => currentLoadLabelOffsetPixels * masterScale;

    public float HypeRadiusPixels => hypeRadiusPixels * masterScale;
    public float HypeTrackThicknessPixels => hypeTrackThicknessPixels * masterScale;
    public float HypeFillThicknessPixels => hypeFillThicknessPixels * masterScale;
    public float HypeSpanDegrees => hypeSpanDegrees;
    public float HypeCenterAngleDegrees => hypeCenterAngleDegrees;
    public Color HypeTrackColor => hypeTrackColor;
    public Color HypeFillColor => hypeFillColor;
    public bool FlashHypeFillWhileSpeedingUp => flashHypeFillWhileSpeedingUp;
    public Color HypeSpeedupFlashColor => hypeSpeedupFlashColor;
    public bool BurnInSpendColor => burnInSpendColor;
    public Color HypeSpendColor => hypeSpendColor;
    public Color HypeSpendLightColor => hypeSpendLightColor;
    public float HypeSpendPulseStrength => hypeSpendPulseStrength;
    public float HypeSpendFadeSeconds => hypeSpendFadeSeconds;
    public bool ShowHypeCostBar => showHypeCostBar;
    public bool ShowHypeCostPop => showHypeCostPop;
    public string HypeCostPopSpeedupLabel => hypeCostPopSpeedupLabel;
    public Vector2 HypeCostPopStartOffsetPixels => hypeCostPopStartOffsetPixels * masterScale;
    public float HypeCostPopFontSizePixels => GetHypeRewardPopFontSizePixels(0f) * hypeCostPopScale;
    public float HypeCostPopSinkPixels => hypeCostPopSinkPixels * masterScale;
    public float HypeSpeedupFlashFrequencyHz =>
        Mathf.Max(0.01f, hypeSpeedupFlashFrequencyHz);
    public bool AnimateHypeGainFill => animateHypeGainFill;
    public float HypeGainFillSpeedNormalizedPerSecond => hypeGainFillSpeedNormalizedPerSecond;

    public bool ShowHypeRewardPop => showHypeRewardPop;
    public Vector2 HypeRewardPopStartOffsetPixels => hypeRewardPopStartOffsetPixels * masterScale;
    public float HypeRewardPopMaxTiltDegrees => hypeRewardPopMaxTiltDegrees;
    public float HypeRewardPopStackSpacingPixels => hypeRewardPopStackSpacingPixels * masterScale;
    public float HypeRewardPopLineSpacing => hypeRewardPopLineSpacing;
    public float HypeRewardPopPeakScale => Mathf.Max(1f, hypeRewardPopPeakScale);
    public bool HypeRewardPopBold => hypeRewardPopBold;
    public Color HypeRewardPopTextColor => hypeRewardPopTextColor;
    public Color HypeRewardPopShadowColor => hypeRewardPopShadowColor;
    public Vector2 HypeRewardPopShadowOffsetPixels => hypeRewardPopShadowOffsetPixels * masterScale;

    /// <summary>Text before the amount for this reward source.</summary>
    public string GetHypeRewardPopLabel(PlayerHypeRewardSource source)
    {
        switch (source)
        {
            case PlayerHypeRewardSource.Block: return hypeRewardPopBlockLabel;
            case PlayerHypeRewardSource.Revenge: return hypeRewardPopRevengeLabel;
            default: return hypeRewardPopDriftLabel;
        }
    }

    /// <summary>0 for the smallest reward of the Amount Range, 1 for the biggest.</summary>
    public float GetHypeRewardPopStrength(float hypeAmount) =>
        Mathf.InverseLerp(hypeRewardPopAmountRange.x, hypeRewardPopAmountRange.y, hypeAmount);

    // strength01: GetHypeRewardPopStrength.
    public float GetHypeRewardPopFontSizePixels(float strength01) =>
        Mathf.Lerp(hypeRewardPopFontSizePixels.x, hypeRewardPopFontSizePixels.y, strength01) * masterScale;

    public float GetHypeRewardPopRisePixels(float strength01) =>
        Mathf.Lerp(hypeRewardPopRisePixels.x, hypeRewardPopRisePixels.y, strength01) * masterScale;

    public float HypeRewardPreviewThicknessPixels => hypeRewardPreviewThicknessPixels * masterScale;
    public float HypeRewardPreviewRadiusOffsetPixels => hypeRewardPreviewRadiusOffsetPixels * masterScale;
    public Color HypeRewardPreviewColor => hypeRewardPreviewColor;

    public float HypePenaltyPreviewThicknessPixels => hypePenaltyPreviewThicknessPixels * masterScale;
    public float HypePenaltyPreviewRadiusOffsetPixels => hypePenaltyPreviewRadiusOffsetPixels * masterScale;
    public Color HypePenaltyPreviewColor => hypePenaltyPreviewColor;

    public Vector2 HypeBurnWarningOffsetPixels => hypeBurnWarningOffsetPixels * masterScale;
    public float HypeBurnWarningMasterScale => hypeBurnWarningMasterScale;
    public Vector2 HypeBurnWarningBackgroundOffsetPixels => hypeBurnWarningBackgroundOffsetPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningBackgroundRadiusPixels => hypeBurnWarningBackgroundRadiusPixels * masterScale * hypeBurnWarningMasterScale;
    public Color HypeBurnWarningBackgroundColor => hypeBurnWarningBackgroundColor;
    public Color HypeBurnWarningColor => hypeBurnWarningColor;
    public float HypeBurnWarningColorMinMultiplier => hypeBurnWarningColorMinMultiplier;
    public float HypeBurnWarningColorMaxMultiplier => hypeBurnWarningColorMaxMultiplier;
    public float HypeBurnWarningRingRadiusPixels => hypeBurnWarningRingRadiusPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningRingThicknessPixels => hypeBurnWarningRingThicknessPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningGapDegrees => hypeBurnWarningGapDegrees;
    public float HypeBurnWarningGapCenterDegrees => hypeBurnWarningGapCenterDegrees;
    public Vector2 HypeBurnWarningArrowOffsetPixels => hypeBurnWarningArrowOffsetPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningArrowShaftLengthPixels => hypeBurnWarningArrowShaftLengthPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningArrowShaftThicknessPixels => hypeBurnWarningArrowShaftThicknessPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningArrowHeadWidthPixels => hypeBurnWarningArrowHeadWidthPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningArrowHeadHeightPixels => hypeBurnWarningArrowHeadHeightPixels * masterScale * hypeBurnWarningMasterScale;
    public Vector2 HypeBurnWarningBoltOffsetPixels => hypeBurnWarningBoltOffsetPixels * masterScale * hypeBurnWarningMasterScale;
    public Vector2 HypeBurnWarningBoltTriangleAOffsetPixels => hypeBurnWarningBoltTriangleAOffsetPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningBoltTriangleAWidthPixels => hypeBurnWarningBoltTriangleAWidthPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningBoltTriangleAHeightPixels => hypeBurnWarningBoltTriangleAHeightPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningBoltTriangleASkewPixels => hypeBurnWarningBoltTriangleASkewPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningBoltTriangleARotationDegrees => hypeBurnWarningBoltTriangleARotationDegrees;
    public Vector2 HypeBurnWarningBoltTriangleBOffsetPixels => hypeBurnWarningBoltTriangleBOffsetPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningBoltTriangleBWidthPixels => hypeBurnWarningBoltTriangleBWidthPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningBoltTriangleBHeightPixels => hypeBurnWarningBoltTriangleBHeightPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningBoltTriangleBSkewPixels => hypeBurnWarningBoltTriangleBSkewPixels * masterScale * hypeBurnWarningMasterScale;
    public float HypeBurnWarningBoltTriangleBRotationDegrees => hypeBurnWarningBoltTriangleBRotationDegrees;

    public Vector2 LowSpeedWarningOffsetPixels => lowSpeedWarningOffsetPixels * masterScale;
    public float LowSpeedWarningMasterScale => lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningBackgroundOffsetPixels => lowSpeedWarningBackgroundOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public float LowSpeedWarningBackgroundRadiusPixels => lowSpeedWarningBackgroundRadiusPixels * masterScale * lowSpeedWarningMasterScale;
    public Color LowSpeedWarningBackgroundColor => lowSpeedWarningBackgroundColor;
    public Color LowSpeedWarningColor => lowSpeedWarningColor;
    public float LowSpeedWarningColorMinPenalty => lowSpeedWarningColorMinPenalty;
    public float LowSpeedWarningColorMaxPenalty => lowSpeedWarningColorMaxPenalty;
    public Vector2 LowSpeedWarningCartOffsetPixels => lowSpeedWarningCartOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningWeightOffsetPixels => lowSpeedWarningWeightOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningArrowOffsetPixels => lowSpeedWarningArrowOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public float LowSpeedWarningCartStrokeThicknessPixels => lowSpeedWarningCartStrokeThicknessPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningCartBasketTopLeftOffsetPixels => lowSpeedWarningCartBasketTopLeftOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningCartBasketTopRightOffsetPixels => lowSpeedWarningCartBasketTopRightOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningCartBasketBottomRightOffsetPixels => lowSpeedWarningCartBasketBottomRightOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningCartBasketBottomLeftOffsetPixels => lowSpeedWarningCartBasketBottomLeftOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningCartHandleJointOffsetPixels => lowSpeedWarningCartHandleJointOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningCartHandleEndOffsetPixels => lowSpeedWarningCartHandleEndOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningCartLeftWheelOffsetPixels => lowSpeedWarningCartLeftWheelOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningCartRightWheelOffsetPixels => lowSpeedWarningCartRightWheelOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public float LowSpeedWarningCartWheelRadiusPixels => lowSpeedWarningCartWheelRadiusPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningCartBaseLeftEndOffsetPixels => lowSpeedWarningCartBaseLeftEndOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningCartBaseMidOffsetPixels => lowSpeedWarningCartBaseMidOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningCartBaseRightEndOffsetPixels => lowSpeedWarningCartBaseRightEndOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public float LowSpeedWarningWeightTopWidthPixels => lowSpeedWarningWeightTopWidthPixels * masterScale * lowSpeedWarningMasterScale;
    public float LowSpeedWarningWeightBottomWidthPixels => lowSpeedWarningWeightBottomWidthPixels * masterScale * lowSpeedWarningMasterScale;
    public float LowSpeedWarningWeightBodyHeightPixels => lowSpeedWarningWeightBodyHeightPixels * masterScale * lowSpeedWarningMasterScale;
    public Vector2 LowSpeedWarningWeightRingOffsetPixels => lowSpeedWarningWeightRingOffsetPixels * masterScale * lowSpeedWarningMasterScale;
    public float LowSpeedWarningWeightRingRadiusPixels => lowSpeedWarningWeightRingRadiusPixels * masterScale * lowSpeedWarningMasterScale;
    public float LowSpeedWarningWeightRingThicknessPixels => lowSpeedWarningWeightRingThicknessPixels * masterScale * lowSpeedWarningMasterScale;
    public float LowSpeedWarningArrowShaftLengthPixels => lowSpeedWarningArrowShaftLengthPixels * masterScale * lowSpeedWarningMasterScale;
    public float LowSpeedWarningArrowShaftThicknessPixels => lowSpeedWarningArrowShaftThicknessPixels * masterScale * lowSpeedWarningMasterScale;
    public float LowSpeedWarningArrowHeadWidthPixels => lowSpeedWarningArrowHeadWidthPixels * masterScale * lowSpeedWarningMasterScale;
    public float LowSpeedWarningArrowHeadHeightPixels => lowSpeedWarningArrowHeadHeightPixels * masterScale * lowSpeedWarningMasterScale;

    #endregion

    #region Load Helpers

    public float GetLoadCapsuleThicknessPixels(int visibleSlotCount)
    {
        int count = Mathf.Clamp(
            visibleSlotCount,
            minimumVisualSlotCount,
            loadWindowSize
        );

        if (count <= 10)
        {
            return CapsuleThicknessAt10Slots;
        }

        if (count <= 15)
        {
            float t = Mathf.InverseLerp(10f, 15f, count);

            return Mathf.Lerp(
                CapsuleThicknessAt10Slots,
                CapsuleThicknessAt15Slots,
                t
            );
        }

        float upperT = Mathf.InverseLerp(15f, 20f, count);

        return Mathf.Lerp(
            CapsuleThicknessAt15Slots,
            CapsuleThicknessAt20Slots,
            upperT
        );
    }

    public Color GetLoadOverloadColor(float overloadAmount)
    {
        if (loadOverloadSeverityGradient == null)
        {
            return new Color(1f, 0.18f, 0.04f, 1f);
        }

        float t = overloadAmountForMaximumSeverity > 0f
            ? Mathf.Clamp01(overloadAmount / overloadAmountForMaximumSeverity)
            : 1f;

        return loadOverloadSeverityGradient.Evaluate(t);
    }


    public Color GetHypeBurnWarningColor(float burnMultiplier)
    {
        if (hypeBurnWarningColorGradient == null)
        {
            return hypeBurnWarningColor;
        }

        float minMultiplier = hypeBurnWarningColorMinMultiplier;
        float maxMultiplier = Mathf.Max(minMultiplier + 0.0001f, hypeBurnWarningColorMaxMultiplier);
        float t = Mathf.InverseLerp(minMultiplier, maxMultiplier, burnMultiplier);

        return hypeBurnWarningColorGradient.Evaluate(t);
    }

    public Color GetLowSpeedWarningColor(float penaltyNormalized)
    {
        if (lowSpeedWarningColorGradient == null)
        {
            return lowSpeedWarningColor;
        }

        float minPenalty = lowSpeedWarningColorMinPenalty;
        float maxPenalty = Mathf.Max(minPenalty + 0.0001f, lowSpeedWarningColorMaxPenalty);
        float t = Mathf.InverseLerp(minPenalty, maxPenalty, Mathf.Clamp01(penaltyNormalized));

        return lowSpeedWarningColorGradient.Evaluate(t);
    }

    #endregion

    #region Validation

    private void OnValidate()
    {
        masterScale = Mathf.Max(0.01f, masterScale);
        horizontalSeparationPixels = Mathf.Max(0f, horizontalSeparationPixels);

        moveBackwardPromptMasterScale =
            Mathf.Max(0.05f, moveBackwardPromptMasterScale);

        moveBackwardPromptBackgroundSizePixels.x =
            Mathf.Max(1f, moveBackwardPromptBackgroundSizePixels.x);

        moveBackwardPromptBackgroundSizePixels.y =
            Mathf.Max(1f, moveBackwardPromptBackgroundSizePixels.y);

        moveBackwardPromptCornerRadiusPixels =
            Mathf.Clamp(
                moveBackwardPromptCornerRadiusPixels,
                0f,
                Mathf.Min(
                    moveBackwardPromptBackgroundSizePixels.x,
                    moveBackwardPromptBackgroundSizePixels.y
                ) * 0.5f
            );

        moveBackwardPromptFontSizePixels =
            Mathf.Max(1f, moveBackwardPromptFontSizePixels);

        moveBackwardPromptCircleRadiusPixels =
            Mathf.Max(0f, moveBackwardPromptCircleRadiusPixels);

        checkoutPromptMasterScale =
            Mathf.Max(0.05f, checkoutPromptMasterScale);

        checkoutPromptBackgroundSizePixels.x =
            Mathf.Max(1f, checkoutPromptBackgroundSizePixels.x);

        checkoutPromptBackgroundSizePixels.y =
            Mathf.Max(1f, checkoutPromptBackgroundSizePixels.y);

        checkoutPromptCornerRadiusPixels =
            Mathf.Clamp(
                checkoutPromptCornerRadiusPixels,
                0f,
                Mathf.Min(
                    checkoutPromptBackgroundSizePixels.x,
                    checkoutPromptBackgroundSizePixels.y
                ) * 0.5f
            );

        checkoutPromptCircleRadiusPixels =
            Mathf.Max(0f, checkoutPromptCircleRadiusPixels);

        checkoutPromptFontSizePixels =
            Mathf.Max(1f, checkoutPromptFontSizePixels);

        nearCameraRenderDistance = Mathf.Max(0.01f, nearCameraRenderDistance);
        nearClipSafetyPadding = Mathf.Max(0.001f, nearClipSafetyPadding);

        loadRadiusPixels = Mathf.Max(1f, loadRadiusPixels);
        loadTrackThicknessPixels = Mathf.Max(1f, loadTrackThicknessPixels);
        loadSpanDegrees = Mathf.Clamp(loadSpanDegrees, 10f, 300f);
        loadCapsuleLengthPixels = Mathf.Max(1f, loadCapsuleLengthPixels);

        minimumVisualSlotCount = Mathf.Max(1, minimumVisualSlotCount);
        loadWindowSize = Mathf.Max(minimumVisualSlotCount, loadWindowSize);

        capsuleThicknessAt10Slots = Mathf.Clamp(capsuleThicknessAt10Slots, 1f, loadTrackThicknessPixels);
        capsuleThicknessAt15Slots = Mathf.Clamp(capsuleThicknessAt15Slots, 1f, loadTrackThicknessPixels);
        capsuleThicknessAt20Slots = Mathf.Clamp(capsuleThicknessAt20Slots, 1f, loadTrackThicknessPixels);

        overloadAmountForMaximumSeverity = Mathf.Max(1f, overloadAmountForMaximumSeverity);

        loadMilestoneInterval = Mathf.Max(1, loadMilestoneInterval);
        loadMilestoneTickLengthPixels = Mathf.Max(1f, loadMilestoneTickLengthPixels);
        loadMilestoneTickThicknessPixels = Mathf.Max(0.5f, loadMilestoneTickThicknessPixels);
        loadMilestoneFontSizePixels = Mathf.Max(1f, loadMilestoneFontSizePixels);
        loadMilestoneLabelOffsetPixels = Mathf.Max(0f, loadMilestoneLabelOffsetPixels);

        currentLoadTickLengthPixels = Mathf.Max(1f, currentLoadTickLengthPixels);
        currentLoadTickThicknessPixels = Mathf.Max(0.5f, currentLoadTickThicknessPixels);
        currentLoadFontSizePixels = Mathf.Max(1f, currentLoadFontSizePixels);
        currentLoadLabelOffsetPixels = Mathf.Max(0f, currentLoadLabelOffsetPixels);

        hypeRadiusPixels = Mathf.Max(1f, hypeRadiusPixels);
        hypeTrackThicknessPixels = Mathf.Max(1f, hypeTrackThicknessPixels);
        hypeFillThicknessPixels = Mathf.Clamp(
            hypeFillThicknessPixels,
            1f,
            hypeTrackThicknessPixels
        );
        hypeSpeedupFlashFrequencyHz =
            Mathf.Max(0.01f, hypeSpeedupFlashFrequencyHz);
        hypeGainFillSpeedNormalizedPerSecond = Mathf.Max(0.01f, hypeGainFillSpeedNormalizedPerSecond);

        hypeRewardPreviewThicknessPixels = Mathf.Max(1f, hypeRewardPreviewThicknessPixels);
        hypePenaltyPreviewThicknessPixels = Mathf.Max(1f, hypePenaltyPreviewThicknessPixels);
        hypeBurnWarningMasterScale = Mathf.Max(0.05f, hypeBurnWarningMasterScale);
        hypeBurnWarningBackgroundRadiusPixels = Mathf.Max(1f, hypeBurnWarningBackgroundRadiusPixels);
        hypeBurnWarningRingRadiusPixels = Mathf.Max(1f, hypeBurnWarningRingRadiusPixels);
        hypeBurnWarningRingThicknessPixels = Mathf.Max(0.5f, hypeBurnWarningRingThicknessPixels);
        hypeBurnWarningArrowShaftLengthPixels = Mathf.Max(1f, hypeBurnWarningArrowShaftLengthPixels);
        hypeBurnWarningArrowShaftThicknessPixels = Mathf.Max(0.5f, hypeBurnWarningArrowShaftThicknessPixels);
        hypeBurnWarningArrowHeadWidthPixels = Mathf.Max(1f, hypeBurnWarningArrowHeadWidthPixels);
        hypeBurnWarningArrowHeadHeightPixels = Mathf.Max(1f, hypeBurnWarningArrowHeadHeightPixels);
        hypeBurnWarningBoltTriangleAWidthPixels = Mathf.Max(1f, hypeBurnWarningBoltTriangleAWidthPixels);
        hypeBurnWarningBoltTriangleAHeightPixels = Mathf.Max(1f, hypeBurnWarningBoltTriangleAHeightPixels);
        hypeBurnWarningBoltTriangleBWidthPixels = Mathf.Max(1f, hypeBurnWarningBoltTriangleBWidthPixels);
        hypeBurnWarningBoltTriangleBHeightPixels = Mathf.Max(1f, hypeBurnWarningBoltTriangleBHeightPixels);
        hypeBurnWarningGapDegrees = Mathf.Clamp(hypeBurnWarningGapDegrees, 1f, 180f);
        hypeBurnWarningColorMinMultiplier = Mathf.Max(1f, hypeBurnWarningColorMinMultiplier);
        hypeBurnWarningColorMaxMultiplier = Mathf.Max(hypeBurnWarningColorMinMultiplier + 0.01f, hypeBurnWarningColorMaxMultiplier);

        lowSpeedWarningMasterScale = Mathf.Max(0.05f, lowSpeedWarningMasterScale);
        lowSpeedWarningBackgroundRadiusPixels = Mathf.Max(1f, lowSpeedWarningBackgroundRadiusPixels);
        lowSpeedWarningColorMinPenalty = Mathf.Clamp(lowSpeedWarningColorMinPenalty, 0f, 0.99f);
        lowSpeedWarningColorMaxPenalty = Mathf.Clamp(lowSpeedWarningColorMaxPenalty, lowSpeedWarningColorMinPenalty + 0.01f, 1f);
        lowSpeedWarningCartStrokeThicknessPixels = Mathf.Max(0.5f, lowSpeedWarningCartStrokeThicknessPixels);
        lowSpeedWarningCartWheelRadiusPixels = Mathf.Max(1f, lowSpeedWarningCartWheelRadiusPixels);
        lowSpeedWarningWeightTopWidthPixels = Mathf.Max(1f, lowSpeedWarningWeightTopWidthPixels);
        lowSpeedWarningWeightBottomWidthPixels = Mathf.Max(1f, lowSpeedWarningWeightBottomWidthPixels);
        lowSpeedWarningWeightBodyHeightPixels = Mathf.Max(1f, lowSpeedWarningWeightBodyHeightPixels);
        lowSpeedWarningWeightRingRadiusPixels = Mathf.Max(1f, lowSpeedWarningWeightRingRadiusPixels);
        lowSpeedWarningWeightRingThicknessPixels = Mathf.Max(0.5f, lowSpeedWarningWeightRingThicknessPixels);
        lowSpeedWarningArrowShaftLengthPixels = Mathf.Max(1f, lowSpeedWarningArrowShaftLengthPixels);
        lowSpeedWarningArrowShaftThicknessPixels = Mathf.Max(0.5f, lowSpeedWarningArrowShaftThicknessPixels);
        lowSpeedWarningArrowHeadWidthPixels = Mathf.Max(1f, lowSpeedWarningArrowHeadWidthPixels);
        lowSpeedWarningArrowHeadHeightPixels = Mathf.Max(1f, lowSpeedWarningArrowHeadHeightPixels);

        hypeSpanDegrees = Mathf.Clamp(hypeSpanDegrees, 10f, 300f);
    }

    #endregion

    #region Defaults

    private static Gradient CreateDefaultOverloadGradient()
    {
        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.68f, 0.05f), 0f),
                new GradientColorKey(new Color(1f, 0.36f, 0.02f), 0.33f),
                new GradientColorKey(new Color(1f, 0.10f, 0.02f), 0.67f),
                new GradientColorKey(new Color(0.55f, 0.01f, 0.01f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f)
            }
        );

        return gradient;
    }

    private static Gradient CreateDefaultHypeBurnWarningGradient()
    {
        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.72f, 0.08f), 0f),
                new GradientColorKey(new Color(1f, 0.42f, 0.03f), 0.35f),
                new GradientColorKey(new Color(1f, 0.12f, 0.02f), 0.72f),
                new GradientColorKey(new Color(0.58f, 0.015f, 0.015f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f)
            }
        );

        return gradient;
    }

    private static Gradient CreateDefaultLowSpeedWarningGradient()
    {
        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.72f, 0.08f), 0f),
                new GradientColorKey(new Color(1f, 0.46f, 0.03f), 0.35f),
                new GradientColorKey(new Color(1f, 0.14f, 0.02f), 0.72f),
                new GradientColorKey(new Color(0.58f, 0.015f, 0.015f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f)
            }
        );

        return gradient;
    }

    #endregion
}
