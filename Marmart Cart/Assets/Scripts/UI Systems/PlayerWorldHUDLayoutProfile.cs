using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Look and placement of the HUD at a player's own cart: the Hype ring, the
/// overweight icon at its start, the Hype text pops and the button prompts.
/// Sizes are in 1920x1080 reference pixels.
/// </summary>
[CreateAssetMenu(
    menuName = "Marmart Carts/Player HUD/World HUD Layout Profile",
    fileName = "PlayerWorldHUDLayoutProfile"
)]
public class PlayerWorldHUDLayoutProfile : ScriptableObject
{
    private const int OverweightLevels = 3;

    #region Pair Placement

    [Header("Placement")]
    [Min(0.01f)]
    [SerializeField] private float masterScale = 1f;

    [Tooltip("How far the Hype ring sits to the right of the cart.")]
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

    [Tooltip("Outline around the pop texts, so they read on every floor. Alpha 0 = no outline.")]
    [FormerlySerializedAs("hypeRewardPopShadowColor")]
    [SerializeField] private Color hypeRewardPopOutlineColor = new Color(0.04f, 0.07f, 0.10f, 1f);

    [Min(0f)]
    [SerializeField] private float hypeRewardPopOutlinePixels = 1.8f;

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

    #endregion

    #region Overweight Icon

    [Header("Overweight Icon")]
    [Tooltip(
        "A cart that carries a weight. It shows while overload slows this player down. It sits on the curve of the " +
        "Hype ring, just before the start of the ring. This is the gap between the two."
    )]
    [SerializeField] private float overweightIconGapPixels = 2f;

    [Tooltip("With the rim. The rim has the color and the width of the Hype ring's background.")]
    [Min(1f)]
    [SerializeField] private float overweightIconRadiusPixels = 28f;

    [Tooltip("Color of the disc with one, two and three arrows.")]
    [SerializeField] private Color[] overweightIconColors =
    {
        new Color(1f, 0.80f, 0.24f, 1f),
        new Color(1f, 0.60f, 0.12f, 1f),
        new Color(1f, 0.33f, 0.20f, 1f)
    };

    [Tooltip("Color of the cart, the weight and the arrows.")]
    [SerializeField] private Color overweightIconInkColor = new Color(0.10f, 0.13f, 0.17f, 1f);

    [Tooltip("Slowdown at which the second arrow shows. 0.15 = 15% slower.")]
    [Range(0f, 1f)]
    [SerializeField] private float overweightSecondArrowAt = 0.15f;

    [Tooltip("Slowdown at which the third arrow shows. 0.35 = 35% slower.")]
    [Range(0f, 1f)]
    [SerializeField] private float overweightThirdArrowAt = 0.35f;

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
    public Color HypeRewardPopOutlineColor => hypeRewardPopOutlineColor;
    public float HypeRewardPopOutlinePixels => hypeRewardPopOutlinePixels * masterScale;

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

    #endregion

    #region Overweight Icon Helpers

    /// <summary>Center of the icon relative to the HUDWorldAnchor: on the curve of the Hype ring, before its start.</summary>
    public Vector2 OverweightIconPositionPixels
    {
        get
        {
            // The ring has a round end, so its background starts half its thickness earlier.
            float distance = hypeTrackThicknessPixels * 0.5f + overweightIconGapPixels + overweightIconRadiusPixels;
            float ringStart = (hypeCenterAngleDegrees - hypeSpanDegrees * 0.5f) * Mathf.Deg2Rad;
            float angle = ringStart - 2f * Mathf.Asin(Mathf.Clamp01(distance / (2f * hypeRadiusPixels)));

            Vector2 center = new Vector2(HorizontalSeparationPixels, VerticalOffsetPixels);
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * HypeRadiusPixels;
        }
    }

    /// <summary>Width of the background around the fill, the same on the Hype ring and on the icon.</summary>
    public float HypeRimPixels => (HypeTrackThicknessPixels - HypeFillThicknessPixels) * 0.5f;

    public float OverweightIconRadiusPixels => overweightIconRadiusPixels * masterScale;
    public Color OverweightIconInkColor => overweightIconInkColor;

    /// <summary>Number of arrows, 1 to 3. Slowdown: 0 = normal speed, 1 = standing still.</summary>
    public int GetOverweightLevel(float slowdown) =>
        slowdown >= overweightThirdArrowAt ? 3 : slowdown >= overweightSecondArrowAt ? 2 : 1;

    public Color GetOverweightIconColor(int level) => overweightIconColors[Mathf.Clamp(level, 1, OverweightLevels) - 1];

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

        hypeSpanDegrees = Mathf.Clamp(hypeSpanDegrees, 10f, 300f);

        overweightThirdArrowAt = Mathf.Max(overweightSecondArrowAt, overweightThirdArrowAt);

        if (overweightIconColors == null || overweightIconColors.Length != OverweightLevels)
        {
            System.Array.Resize(ref overweightIconColors, OverweightLevels);
        }
    }

    #endregion
}
