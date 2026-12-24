using Shapes;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Draws the HUD at each player's own cart: the Hype ring, the overweight icon
/// at its start, the Hype text pops and the button prompts.
///
/// OVERWEIGHT:
/// - the icon shows while overload slows this player down; its color and number
///   of arrows show how much.
///
/// HYPE:
/// - positive Hype gains animate the active fill toward the new value;
/// - Hype decreases remain immediate for responsive spending/loss feedback.
/// - the current fill fades to the spend color, with a soft pulse, while Speed Up is active.
/// - a Hype reward pops a short text ("DRIFT!" over "+30") together with its light preview bar;
///   when it is paid, the fill runs up into the bar while the text floats up and fades out.
///   All of its timing is on the HypeProfile (Reward Payout Timeline).
/// - a fixed Hype cost (Speed Up start) shows the part it took as a bar that drains away, with a
///   text that sinks. Its timing is on the HypeProfile (Fixed Cost Timeline).
///
/// CONTROL PROMPTS:
/// - backward-movement availability draws a profile-authored rounded prompt;
/// - visibility comes only from the local player's semantic HUD state.
/// </summary>
[DisallowMultipleComponent]
public class PlayerWorldHUDRenderer : ImmediateModeShapeDrawer
{
    #region References

    [Header("References")]
    [SerializeField] private PlayerWorldHUDSystem hudSystem;
    [SerializeField] private PlayerWorldHUDStateSystem stateSystem;
    [SerializeField] private PlayerWorldHUDLayoutProfile layoutProfile;

    [Tooltip(
        "Optional semantic feature toggles. If left unassigned, supported HUD channels default to visible."
    )]
    [SerializeField] private PlayerWorldHUDFeatureProfile featureProfile;

    #endregion

    #region Visibility

    [Header("Visibility")]
    [SerializeField] private bool drawingEnabled = true;
    [SerializeField] private bool skipWhenBehindCamera = true;

    #endregion

    #region Visual Runtime

    private readonly float[] displayedHypeNormalized = new float[4];
    private readonly bool[] hypeFillInitialized = new bool[4];
    private readonly float[] hypeSpendBlend = new float[4]; // 0 = normal fill color, 1 = spend color

    // The part of a paid reward the fill has not shown yet. It shrinks to 0 over FillSeconds.
    private struct HypeRewardFill
    {
        public float Gap;          // normalized meter amount when the fill started
        public float StartTime;    // unscaled time
        public float FillSeconds;
    }

    private readonly HypeRewardFill[] hypeRewardFills = new HypeRewardFill[4];

    // The last fixed Hype cost of each player: the bar that drains, and its text.
    private struct HypeCost
    {
        public float Gap;          // normalized meter amount when the cost was taken
        public float StartTime;    // unscaled time
        public HypeProfile Timeline;
        public string Text;        // null = no text
        public float TextStartTime;
        public float TiltDegrees;
    }

    private readonly HypeCost[] hypeCosts = new HypeCost[4];

    // Hype reward pops ("DRIFT!" over "+30"). A fixed pool, a few slots per player.
    private struct HypeRewardPop
    {
        public string Text;        // null = free slot
        public int RewardId;
        public HypeProfile Timeline;
        public float StartTime;    // unscaled time
        public float FloatStartTime; // unscaled time; infinity until the reward is paid
        public float Strength01;   // 0 = smallest reward, 1 = biggest
        public float TiltDegrees;
        public int StackLines;     // text lines of the pops that started after this one: it sits that much higher
    }

    private const int HypeRewardPopsPerPlayer = 3;
    private const int PopOutlineCopies = 8;

    private readonly HypeRewardPop[] hypeRewardPops =
        new HypeRewardPop[PlayerWorldHUDStateSystem.MaxPlayerSlots * HypeRewardPopsPerPlayer];

    private readonly OverweightIcon overweightIcon = new OverweightIcon();

    #endregion

    #region Mode Adaptation

    // UiScale times the profile's 2P/4P factor for the camera being drawn.
    // Every profile pixel value is multiplied by it.
    private float drawScale = 1f;

    // Hud Pass, or Above Darkness Pass when the rings are set On Top in the dark (DarknessHudRules).
    private RenderPassEvent drawPass = HudShapes.HudPass;

    #endregion

    #region Unity

    private void Awake()
    {
        if (hudSystem == null) hudSystem = FindFirstObjectByType<PlayerWorldHUDSystem>();
        if (stateSystem == null) stateSystem = FindFirstObjectByType<PlayerWorldHUDStateSystem>();
    }

    public override void OnEnable()
    {
        base.OnEnable();
        if (stateSystem != null)
        {
            stateSystem.OnHypeRewardStarted += HandleHypeRewardStarted;
            stateSystem.OnHypeRewardPaid += HandleHypeRewardPaid;
            stateSystem.OnHypeCostPaid += HandleHypeCostPaid;
        }
    }

    public override void OnDisable()
    {
        base.OnDisable();
        if (stateSystem != null)
        {
            stateSystem.OnHypeRewardStarted -= HandleHypeRewardStarted;
            stateSystem.OnHypeRewardPaid -= HandleHypeRewardPaid;
            stateSystem.OnHypeCostPaid -= HandleHypeCostPaid;
        }
        System.Array.Clear(hypeRewardPops, 0, hypeRewardPops.Length);
        System.Array.Clear(hypeRewardFills, 0, hypeRewardFills.Length);
        System.Array.Clear(hypeCosts, 0, hypeCosts.Length);
    }

    private void OnDestroy()
    {
        overweightIcon.Dispose();
    }

    public override void DrawShapes(Camera cam)
    {
        if (!drawingEnabled) return;
        if (cam == null || hudSystem == null || layoutProfile == null) return;

        if (!HudShapes.TryGetViewPlayer(cam, out int playerIndex)) return;
        bool showHype = PlayerHudVisibility.IsShown(playerIndex, PlayerHudPart.HypeMeter);
        bool showOverweight = PlayerHudVisibility.IsShown(playerIndex, PlayerHudPart.OverweightIcon);
        bool showPrompts = PlayerHudVisibility.IsShown(playerIndex, PlayerHudPart.CartPrompts);

        if (!showHype && !showOverweight && !showPrompts) return;
        if (!HudShapes.TryGetDarknessPass(playerIndex, DarknessHudElement.PlayerRings, out drawPass)) return;

        // During checkout the normal meters are suppressed and only the checkout prompt draws.
        bool checkoutPromptOnly = hudSystem.TryGetCheckoutAnchor(playerIndex, out Transform hudAnchor);

        if (!checkoutPromptOnly && !hudSystem.TryGetRenderableAnchor(playerIndex, out hudAnchor)) return;

        // The REAL cart anchor determines only where the HUD belongs on-screen.
        Vector3 anchorScreen = cam.WorldToScreenPoint(hudAnchor.position);
        if (skipWhenBehindCamera && anchorScreen.z <= 0f) return;

        drawScale = HudShapes.Scale(layoutProfile.GetModeScale(HudShapes.ViewCount()));

        // Optionally reconstruct that same screen X/Y on a fixed plane close to
        // this gameplay camera. The HUD still tracks the cart visually, but it
        // no longer physically intersects shelves, the cart, or the ground.
        Vector3 renderAnchorWorld = hudAnchor.position;

        if (layoutProfile.UseNearCameraRenderPlane)
        {
            anchorScreen.z = HudShapes.RenderDepth(
                cam,
                layoutProfile.NearCameraRenderDistance,
                layoutProfile.NearClipSafetyPadding
            );

            renderAnchorWorld = cam.ScreenToWorldPoint(anchorScreen);
        }

        if (checkoutPromptOnly)
        {
            if (showPrompts) DrawCheckoutPrompt(cam, renderAnchorWorld);
            return;
        }

        PlayerWorldHUDState hudState = null;

        float hypeNormalized = 0f;

        if (stateSystem != null &&
            stateSystem.TryGetState(playerIndex, out hudState) &&
            hudState != null)
        {
            hypeNormalized = hudState.HypeNormalized;
        }

        Vector2 hypeCenterOffset = new Vector2(
            (layoutProfile.HorizontalSeparationPixels * drawScale),
            (layoutProfile.VerticalOffsetPixels * drawScale)
        );

        Vector3 hypeCenterWorld = ScreenOffsetToWorld(
            cam,
            renderAnchorWorld,
            hypeCenterOffset
        );

        Quaternion screenPlaneRotation = cam.transform.rotation;

        if (showHype)
        {
            using (Draw.Command(cam, drawPass))
            {
                HudShapes.ApplyHudDrawState();

                // This command contains only the Hype arc primitives.
                DrawHypeMeter(
                    cam,
                    hypeCenterWorld,
                    screenPlaneRotation,
                    hypeNormalized,
                    hudState,
                    playerIndex
                );
            }
        }

        if (showOverweight) DrawOverweightIcon(cam, renderAnchorWorld, hudState);
        if (showPrompts) DrawMoveBackwardPrompt(cam, renderAnchorWorld, hudState);
        if (showPrompts) DrawEmergencyCartsPrompt(cam, renderAnchorWorld, hudState);
        if (showHype) DrawHypeRewardPops(cam, renderAnchorWorld, playerIndex);
        if (showHype) DrawHypeCostPop(cam, renderAnchorWorld, playerIndex);
    }

    #endregion

    #region Checkout Prompt

    private void DrawCheckoutPrompt(
        Camera cam,
        Vector3 renderAnchorWorld)
    {
        if (!layoutProfile.ShowCheckoutPrompt) return;

        Vector3 anchorScreen =
            cam.WorldToScreenPoint(
                renderAnchorWorld
            );

        Vector2 groupCenter =
            new Vector2(
                anchorScreen.x,
                anchorScreen.y
            ) +
            (layoutProfile.CheckoutPromptOffsetPixels * drawScale);

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            HudShapes.DrawRoundedScreenRectangle(
                cam,
                anchorScreen.z,
                groupCenter + (layoutProfile.CheckoutPromptBackgroundOffsetPixels * drawScale),
                (layoutProfile.CheckoutPromptBackgroundSizePixels * drawScale),
                (layoutProfile.CheckoutPromptCornerRadiusPixels * drawScale),
                layoutProfile.CheckoutPromptBackgroundColor
            );
        }

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawPromptCircle(
                cam,
                anchorScreen.z,
                groupCenter + (layoutProfile.CheckoutPromptCircleOffsetPixels * drawScale),
                (layoutProfile.CheckoutPromptCircleRadiusPixels * drawScale),
                layoutProfile.CheckoutPromptCircleColor
            );
        }

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            HudShapes.DrawCenteredScreenText(
                cam,
                anchorScreen.z,
                groupCenter + (layoutProfile.CheckoutPromptTextOffsetPixels * drawScale),
                layoutProfile.CheckoutPromptText,
                (layoutProfile.CheckoutPromptFontSizePixels * drawScale),
                layoutProfile.CheckoutPromptTextColor
            );
        }
    }

    #endregion

    #region Move Backward Prompt

    private void DrawMoveBackwardPrompt(
        Camera cam,
        Vector3 renderAnchorWorld,
        PlayerWorldHUDState state)
    {
        if (state == null ||
            !state.CanMoveBackward ||
            !layoutProfile.ShowMoveBackwardPrompt)
        {
            return;
        }

        Vector3 anchorScreen =
            cam.WorldToScreenPoint(
                renderAnchorWorld
            );

        Vector2 groupCenter =
            new Vector2(
                anchorScreen.x,
                anchorScreen.y
            ) +
            (layoutProfile.MoveBackwardPromptOffsetPixels * drawScale);

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            HudShapes.DrawRoundedScreenRectangle(
                cam,
                anchorScreen.z,
                groupCenter + (layoutProfile.MoveBackwardPromptBackgroundOffsetPixels * drawScale),
                (layoutProfile.MoveBackwardPromptBackgroundSizePixels * drawScale),
                (layoutProfile.MoveBackwardPromptCornerRadiusPixels * drawScale),
                layoutProfile.MoveBackwardPromptBackgroundColor
            );
        }

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawPromptCircle(
                cam,
                anchorScreen.z,
                groupCenter + (layoutProfile.MoveBackwardPromptCircleOffsetPixels * drawScale),
                (layoutProfile.MoveBackwardPromptCircleRadiusPixels * drawScale),
                layoutProfile.MoveBackwardPromptCircleColor
            );
        }

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            HudShapes.DrawCenteredScreenText(
                cam,
                anchorScreen.z,
                groupCenter + (layoutProfile.MoveBackwardPromptTextOffsetPixels * drawScale),
                layoutProfile.MoveBackwardPromptText,
                (layoutProfile.MoveBackwardPromptFontSizePixels * drawScale),
                layoutProfile.MoveBackwardPromptTextColor
            );
        }
    }

    // Same look as the Move Backward Prompt; only its place, width, circle and text differ.
    private void DrawEmergencyCartsPrompt(
        Camera cam,
        Vector3 renderAnchorWorld,
        PlayerWorldHUDState state)
    {
        if (state == null ||
            !state.CanCallEmergencyCarts ||
            !layoutProfile.ShowEmergencyCartsPrompt)
        {
            return;
        }

        Vector3 anchorScreen =
            cam.WorldToScreenPoint(
                renderAnchorWorld
            );

        Vector2 groupCenter =
            new Vector2(
                anchorScreen.x,
                anchorScreen.y
            ) +
            (layoutProfile.EmergencyCartsPromptOffsetPixels * drawScale);

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            HudShapes.DrawRoundedScreenRectangle(
                cam,
                anchorScreen.z,
                groupCenter,
                (layoutProfile.EmergencyCartsPromptBackgroundSizePixels * drawScale),
                (layoutProfile.MoveBackwardPromptCornerRadiusPixels * drawScale),
                layoutProfile.MoveBackwardPromptBackgroundColor
            );
        }

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawPromptCircle(
                cam,
                anchorScreen.z,
                groupCenter + (layoutProfile.EmergencyCartsPromptCircleOffsetPixels * drawScale),
                (layoutProfile.MoveBackwardPromptCircleRadiusPixels * drawScale),
                layoutProfile.EmergencyCartsPromptCircleColor
            );
        }

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            HudShapes.DrawCenteredScreenText(
                cam,
                anchorScreen.z,
                groupCenter + (layoutProfile.EmergencyCartsPromptTextOffsetPixels * drawScale),
                layoutProfile.EmergencyCartsPromptText,
                (layoutProfile.MoveBackwardPromptFontSizePixels * drawScale),
                layoutProfile.MoveBackwardPromptTextColor
            );
        }
    }

    private void DrawPromptCircle(
        Camera cam,
        float screenDepth,
        Vector2 centerScreen,
        float radiusPixels,
        Color color)
    {
        if (radiusPixels <= 0f) return;

        Draw.Disc(
            HudShapes.ScreenToWorld(
                cam,
                centerScreen,
                screenDepth
            ),
            cam.transform.rotation,
            radiusPixels,
            color
        );
    }

    #endregion

    #region Hype Meter

    private void DrawHypeMeter(
        Camera cam,
        Vector3 centerWorld,
        Quaternion rotation,
        float normalizedValue,
        PlayerWorldHUDState state,
        int playerIndex)
    {
        float actualValue = Mathf.Clamp01(normalizedValue);

        normalizedValue = GetDisplayedHypeNormalized(
            playerIndex,
            normalizedValue
        );
        // 1. Background track.
        DrawFullRoundedArc(
            cam,
            centerWorld,
            rotation,
            (layoutProfile.HypeRadiusPixels * drawScale),
            (layoutProfile.HypeTrackThicknessPixels * drawScale),
            layoutProfile.HypeCenterAngleDegrees,
            layoutProfile.HypeSpanDegrees,
            layoutProfile.HypeTrackColor
        );

        float currentValue =
            Mathf.Clamp01(
                normalizedValue
            );

        float halfSpan =
            layoutProfile.HypeSpanDegrees * 0.5f;

        float bottomDegrees =
            layoutProfile.HypeCenterAngleDegrees -
            halfSpan;

        float topDegrees =
            layoutProfile.HypeCenterAngleDegrees +
            halfSpan;

        float currentDegrees =
            Mathf.Lerp(
                bottomDegrees,
                topDegrees,
                currentValue
            );

        bool showReward =
            state != null &&
            (featureProfile == null ||
             featureProfile.ShowDriftRewardPreview);

        bool showPenalty =
            state != null &&
            (featureProfile == null ||
             featureProfile.ShowDriftPenaltyPreview);

        // 2. SUCCESS REWARD PREVIEW FIRST.
        //
        // It intentionally sits UNDER the active Hype meter and penalty.
        // This hides the reward segment's inner rounded start cap under
        // the current Hype fill, giving us a cleaner continuous junction.
        //
        // It stays up after the payout until the animated fill has caught up
        // with the real value, so the fill visibly runs into the light bar.
        if (showReward)
        {
            float projectedSuccess =
                state.DriftRewardPreviewActive
                    ? Mathf.Clamp01(
                        state.ProjectedHypeAfterDriftRewardNormalized
                    )
                    : actualValue;

            if (projectedSuccess > currentValue)
            {
                float rewardEndDegrees =
                    Mathf.Lerp(
                        bottomDegrees,
                        topDegrees,
                        projectedSuccess
                    );

                DrawRoundedArcSection(
                    cam,
                    centerWorld,
                    rotation,
                    (layoutProfile.HypeRadiusPixels * drawScale) +
                    (layoutProfile.HypeRewardPreviewRadiusOffsetPixels * drawScale),
                    (layoutProfile.HypeRewardPreviewThicknessPixels * drawScale),
                    currentDegrees,
                    rewardEndDegrees,
                    layoutProfile.HypeRewardPreviewColor
                );
            }
        }

        // FIXED COST: the part just taken, above the fill. Also under the fill, for a clean junction.
        float costGap = layoutProfile.ShowHypeCostBar ? GetHypeCostGap(playerIndex - 1) : 0f;

        if (costGap > 0f)
        {
            DrawRoundedArcSection(
                cam,
                centerWorld,
                rotation,
                (layoutProfile.HypeRadiusPixels * drawScale),
                (layoutProfile.HypeFillThicknessPixels * drawScale),
                currentDegrees,
                Mathf.Lerp(bottomDegrees, topDegrees, Mathf.Clamp01(currentValue + costGap)),
                layoutProfile.HypeSpendLightColor
            );
        }

        // 3. CURRENT HYPE OVER THE REWARD PREVIEW.
        if (currentValue > 0f)
        {
            Color currentFillColor =
                GetCurrentHypeFillColor(
                    state,
                    playerIndex - 1
                );

            DrawRoundedArcSection(
                cam,
                centerWorld,
                rotation,
                (layoutProfile.HypeRadiusPixels * drawScale),
                (layoutProfile.HypeFillThicknessPixels * drawScale),
                bottomDegrees,
                currentDegrees,
                currentFillColor
            );
        }

        // 4. FAILURE PENALTY LAST.
        //
        // It overlays the portion of CURRENT Hype that would actually be
        // lost if the drift fails.
        if (showPenalty &&
            state.DriftPenaltyPreviewActive)
        {
            float projectedFailure =
                Mathf.Clamp01(
                    state.ProjectedHypeAfterDriftPenaltyNormalized
                );

            if (projectedFailure < currentValue)
            {
                float penaltyStartDegrees =
                    Mathf.Lerp(
                        bottomDegrees,
                        topDegrees,
                        projectedFailure
                    );

                DrawRoundedArcSection(
                    cam,
                    centerWorld,
                    rotation,
                    (layoutProfile.HypeRadiusPixels * drawScale) +
                    (layoutProfile.HypePenaltyPreviewRadiusOffsetPixels * drawScale),
                    (layoutProfile.HypePenaltyPreviewThicknessPixels * drawScale),
                    penaltyStartDegrees,
                    currentDegrees,
                    layoutProfile.HypePenaltyPreviewColor
                );
            }
        }
    }

    private Color GetCurrentHypeFillColor(
        PlayerWorldHUDState state,
        int slot)
    {
        Color normalColor =
            layoutProfile.HypeFillColor;

        if (layoutProfile.BurnInSpendColor)
        {
            return GetSpendFillColor(
                state,
                slot,
                normalColor
            );
        }

        if (state == null ||
            !state.IsSpeedingUp ||
            !layoutProfile.FlashHypeFillWhileSpeedingUp)
        {
            return normalColor;
        }

        float phaseRadians =
            Time.unscaledTime *
            layoutProfile.HypeSpeedupFlashFrequencyHz *
            Mathf.PI *
            2f;

        // Smooth cosine pulse: 0 = normal color, 1 = flash color.
        float flashBlend =
            0.5f -
            0.5f * Mathf.Cos(phaseRadians);

        return Color.Lerp(
            normalColor,
            layoutProfile.HypeSpeedupFlashColor,
            flashBlend
        );
    }

    private Color GetSpendFillColor(
        PlayerWorldHUDState state,
        int slot,
        Color normalColor)
    {
        if (slot < 0 || slot >= hypeSpendBlend.Length) return normalColor;

        float target = state != null && state.IsSpeedingUp ? 1f : 0f;
        float fadeSeconds = layoutProfile.HypeSpendFadeSeconds;

        hypeSpendBlend[slot] = fadeSeconds > 0f
            ? Mathf.MoveTowards(hypeSpendBlend[slot], target, Time.unscaledDeltaTime / fadeSeconds)
            : target;

        if (hypeSpendBlend[slot] <= 0f) return normalColor;

        float pulse =
            0.5f -
            0.5f * Mathf.Cos(Time.unscaledTime * layoutProfile.HypeSpeedupFlashFrequencyHz * Mathf.PI * 2f);

        Color spendColor = Color.Lerp(
            layoutProfile.HypeSpendColor,
            layoutProfile.HypeSpendLightColor,
            pulse * layoutProfile.HypeSpendPulseStrength
        );

        return Color.Lerp(normalColor, spendColor, hypeSpendBlend[slot]);
    }

    private float GetDisplayedHypeNormalized(
        int playerIndex,
        float targetNormalized)
    {
        targetNormalized = Mathf.Clamp01(targetNormalized);

        // playerIndex is 1..4; the arrays are 0-based.
        int slot = playerIndex - 1;

        if (slot < 0 ||
            slot >= displayedHypeNormalized.Length)
        {
            return targetNormalized;
        }

        if (!layoutProfile.AnimateHypeGainFill)
        {
            displayedHypeNormalized[slot] = targetNormalized;
            hypeFillInitialized[slot] = true;
            return targetNormalized;
        }

        if (!hypeFillInitialized[slot])
        {
            displayedHypeNormalized[slot] = targetNormalized;
            hypeFillInitialized[slot] = true;
            return targetNormalized;
        }

        float rewardGap = GetHypeRewardFillGap(slot);

        if (rewardGap > 0f)
        {
            // Measured back from the real value, so regeneration and spending during the fill still show.
            displayedHypeNormalized[slot] = Mathf.Max(0f, targetNormalized - rewardGap);
            return displayedHypeNormalized[slot];
        }

        float displayed = displayedHypeNormalized[slot];

        // Loss/spending is intentionally immediate. This keeps Hype burn,
        // failed actions, and other reductions responsive and truthful.
        if (targetNormalized <= displayed)
        {
            displayed = targetNormalized;
        }
        else
        {
            displayed = Mathf.MoveTowards(
                displayed,
                targetNormalized,
                layoutProfile.HypeGainFillSpeedNormalizedPerSecond * Time.unscaledDeltaTime
            );
        }

        displayedHypeNormalized[slot] = displayed;
        return displayed;
    }

    private float GetHypeRewardFillGap(int slot)
    {
        HypeRewardFill fill = hypeRewardFills[slot];

        float elapsed = Time.unscaledTime - fill.StartTime;
        if (fill.Gap <= 0f || elapsed >= fill.FillSeconds) return 0f;

        return fill.Gap * (1f - Mathf.SmoothStep(0f, 1f, elapsed / fill.FillSeconds));
    }

    #endregion

    #region Hype Reward Pop

    // Step 2 of the payout timeline: the fill starts, and this reward's text lets go.
    private void HandleHypeRewardPaid(
        int playerIndex,
        int rewardId,
        float addedNormalized,
        HypeProfile timeline)
    {
        int slot = playerIndex - 1;
        if (slot < 0 || slot >= hypeRewardFills.Length) return;

        if (addedNormalized > 0f)
        {
            // A reward paid during another one's fill takes over what is left of it.
            hypeRewardFills[slot] = new HypeRewardFill
            {
                Gap = GetHypeRewardFillGap(slot) + addedNormalized,
                StartTime = Time.unscaledTime,
                FillSeconds = timeline.rewardFillSeconds
            };
        }

        int first = slot * HypeRewardPopsPerPlayer;

        for (int i = first; i < first + HypeRewardPopsPerPlayer; i++)
        {
            if (hypeRewardPops[i].Text != null && hypeRewardPops[i].RewardId == rewardId)
            {
                hypeRewardPops[i].FloatStartTime = Time.unscaledTime;
            }
        }
    }

    // Step 1: the text pops in with the light preview bar and holds until the reward is paid.
    private void HandleHypeRewardStarted(
        int playerIndex,
        int rewardId,
        float amount,
        PlayerHypeRewardSource source,
        HypeProfile timeline)
    {
        StartHypeRewardPop(playerIndex, rewardId, amount, source, timeline, float.PositiveInfinity);
    }

    private void StartHypeRewardPop(
        int playerIndex,
        int rewardId,
        float amount,
        PlayerHypeRewardSource source,
        HypeProfile timeline,
        float floatStartTime)
    {
        if (layoutProfile == null || !layoutProfile.ShowHypeRewardPop) return;

        int first = (playerIndex - 1) * HypeRewardPopsPerPlayer;
        if (first < 0 || first + HypeRewardPopsPerPlayer > hypeRewardPops.Length) return;

        int shownAmount = Mathf.RoundToInt(amount);
        if (shownAmount < 1) return;

        // A free slot, or else the oldest one of this player.
        int slot = first;

        for (int i = first; i < first + HypeRewardPopsPerPlayer; i++)
        {
            if (hypeRewardPops[i].Text == null)
            {
                slot = i;
                break;
            }

            if (hypeRewardPops[i].StartTime < hypeRewardPops[slot].StartTime) slot = i;
        }

        // Two lines, the label over the amount, so the text stays compact.
        string label = layoutProfile.GetHypeRewardPopLabel(source);
        bool hasLabel = !string.IsNullOrWhiteSpace(label);
        int lineCount = hasLabel ? 2 : 1;
        float maxTilt = layoutProfile.HypeRewardPopMaxTiltDegrees;

        // Pops still on screen make room for the new one.
        for (int i = first; i < first + HypeRewardPopsPerPlayer; i++)
        {
            if (i != slot && hypeRewardPops[i].Text != null) hypeRewardPops[i].StackLines += lineCount;
        }

        hypeRewardPops[slot] = new HypeRewardPop
        {
            Text = hasLabel ? $"{label}\n+{shownAmount}" : $"+{shownAmount}",
            RewardId = rewardId,
            Timeline = timeline,
            StartTime = Time.unscaledTime,
            FloatStartTime = floatStartTime,
            Strength01 = layoutProfile.GetHypeRewardPopStrength(amount),
            TiltDegrees = UnityEngine.Random.Range(-maxTilt, maxTilt)
        };
    }

    private void DrawHypeRewardPops(
        Camera cam,
        Vector3 renderAnchorWorld,
        int playerIndex)
    {
        if (!layoutProfile.ShowHypeRewardPop) return;

        int first = (playerIndex - 1) * HypeRewardPopsPerPlayer;
        if (first < 0 || first + HypeRewardPopsPerPlayer > hypeRewardPops.Length) return;

        float now = Time.unscaledTime;
        Vector3 anchorScreen = cam.WorldToScreenPoint(renderAnchorWorld);

        Vector2 startScreen =
            new Vector2(anchorScreen.x, anchorScreen.y) +
            (layoutProfile.HypeRewardPopStartOffsetPixels * drawScale);

        for (int i = first; i < first + HypeRewardPopsPerPlayer; i++)
        {
            HypeRewardPop pop = hypeRewardPops[i];
            if (pop.Text == null) continue;

            float float01 = Mathf.Clamp01((now - pop.FloatStartTime) / Mathf.Max(0.05f, pop.Timeline.rewardTextFloatSeconds));

            if (float01 >= 1f)
            {
                hypeRewardPops[i].Text = null;
                continue;
            }

            DrawHypeRewardPop(cam, anchorScreen.z, startScreen, pop, now - pop.StartTime, float01);
        }
    }

    private void DrawHypeRewardPop(
        Camera cam,
        float depth,
        Vector2 startScreen,
        HypeRewardPop pop,
        float elapsed,
        float float01)
    {
        // Ease out: it leaves quickly and slows down as it fades.
        float risePixels =
            layoutProfile.GetHypeRewardPopRisePixels(pop.Strength01) * drawScale *
            (1f - (1f - float01) * (1f - float01));

        float alpha =
            1f - Mathf.InverseLerp(pop.Timeline.rewardTextFadeStart, 1f, float01);

        float fontSizePixels =
            layoutProfile.GetHypeRewardPopFontSizePixels(pop.Strength01) * drawScale *
            GetHypeRewardPopScale(elapsed, pop.Timeline.rewardTextPopInSeconds, layoutProfile.HypeRewardPopPeakScale);

        if (alpha <= 0f || fontSizePixels <= 0.01f) return;

        float stackPixels = pop.StackLines * layoutProfile.HypeRewardPopStackSpacingPixels * drawScale;

        DrawHypePopText(
            cam,
            depth,
            startScreen + new Vector2(0f, risePixels + stackPixels),
            pop.Text,
            pop.TiltDegrees,
            fontSizePixels,
            layoutProfile.HypeRewardPopTextColor,
            alpha
        );
    }

    // One left-aligned pop text with its outline, for rewards and costs.
    private void DrawHypePopText(
        Camera cam,
        float depth,
        Vector2 textScreen,
        string text,
        float tiltDegrees,
        float fontSizePixels,
        Color textColor,
        float alpha)
    {
        Vector3 textWorld = HudShapes.ScreenToWorld(cam, textScreen, depth);
        Quaternion rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, tiltDegrees);

        Color outlineColor = layoutProfile.HypeRewardPopOutlineColor;
        float outlinePixels = layoutProfile.HypeRewardPopOutlinePixels * drawScale;
        textColor.a *= alpha;
        outlineColor.a *= alpha;

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            Draw.FontSize = HudShapes.PixelsToWorldSize(cam, textWorld, fontSizePixels);
            Draw.TextLineSpacing = layoutProfile.HypeRewardPopLineSpacing;
            if (layoutProfile.HypeRewardPopBold) Draw.FontStyle = TMPro.FontStyles.Bold;

            // Shapes text has no outline of its own, so dark copies around the text make one.
            if (outlineColor.a > 0f && outlinePixels > 0f)
            {
                Draw.Color = outlineColor;

                for (int i = 0; i < PopOutlineCopies; i++)
                {
                    Vector2 offset = HudShapes.Rotate(new Vector2(outlinePixels, 0f), i * Mathf.PI * 2f / PopOutlineCopies);
                    Draw.Text(HudShapes.ScreenToWorld(cam, textScreen + offset, depth), rotation, text, TextAlign.Left);
                }
            }

            // Left-aligned: the text starts on the Hype ring, so the pop and the tilt come out of it.
            Draw.Color = textColor;
            Draw.Text(textWorld, rotation, text, TextAlign.Left);
        }
    }

    // Grows quickly to the peak size, then settles to 1.
    private static float GetHypeRewardPopScale(
        float elapsed,
        float popSeconds,
        float peakScale)
    {
        const float PeakAt = 0.4f;
        const float StartScale = 0.3f;

        if (popSeconds <= 0f || elapsed >= popSeconds) return 1f;

        float t = elapsed / popSeconds;

        if (t < PeakAt)
        {
            float up = t / PeakAt;
            return Mathf.Lerp(StartScale, peakScale, 1f - (1f - up) * (1f - up));
        }

        return Mathf.Lerp(peakScale, 1f, Mathf.SmoothStep(0f, 1f, (t - PeakAt) / (1f - PeakAt)));
    }

    [ContextMenu("Test Hype Reward Pop: Small")]
    private void TestHypeRewardPopSmall() => TestHypeRewardPop(5f, PlayerHypeRewardSource.Drift);

    [ContextMenu("Test Hype Reward Pop: Big")]
    private void TestHypeRewardPopBig() => TestHypeRewardPop(40f, PlayerHypeRewardSource.Drift);

    [ContextMenu("Test Hype Reward Pop: Block")]
    private void TestHypeRewardPopBlock() => TestHypeRewardPop(50f, PlayerHypeRewardSource.Block);

    [ContextMenu("Test Hype Reward Pop: Revenge")]
    private void TestHypeRewardPopRevenge() => TestHypeRewardPop(50f, PlayerHypeRewardSource.Revenge);

    // Play Mode only. Shows a pop for every player without changing anyone's Hype.
    private void TestHypeRewardPop(float amount, PlayerHypeRewardSource source)
    {
        if (!Application.isPlaying) return;

        HypeProfile timeline = HypeProfile.Fallback;

        for (int player = 1; player <= PlayerWorldHUDStateSystem.MaxPlayerSlots; player++)
        {
            StartHypeRewardPop(player, 0, amount, source, timeline, Time.unscaledTime + timeline.rewardPreviewSeconds);
        }
    }

    #endregion

    #region Hype Cost

    private void HandleHypeCostPaid(
        int playerIndex,
        float amount,
        float takenNormalized,
        HypeProfile timeline)
    {
        int slot = playerIndex - 1;
        if (slot < 0 || slot >= hypeCosts.Length) return;

        // A cost taken while the last bar still drains adds to it.
        float gap = GetHypeCostGap(slot) + takenNormalized;

        hypeCosts[slot].Gap = gap;
        hypeCosts[slot].StartTime = Time.unscaledTime;
        hypeCosts[slot].Timeline = timeline;

        int shownAmount = Mathf.RoundToInt(amount);
        if (layoutProfile == null || !layoutProfile.ShowHypeCostPop || shownAmount < 1) return;

        string label = layoutProfile.HypeCostPopSpeedupLabel;
        float maxTilt = layoutProfile.HypeRewardPopMaxTiltDegrees;

        // One text per player: quick taps replace it instead of stacking.
        hypeCosts[slot].Text = string.IsNullOrWhiteSpace(label) ? $"-{shownAmount}" : $"{label}\n-{shownAmount}";
        hypeCosts[slot].TextStartTime = Time.unscaledTime;
        hypeCosts[slot].TiltDegrees = UnityEngine.Random.Range(-maxTilt, maxTilt);
    }

    // Full while the bar holds, then down to 0 over the drain time.
    private float GetHypeCostGap(int slot)
    {
        if (slot < 0 || slot >= hypeCosts.Length) return 0f;

        HypeCost cost = hypeCosts[slot];
        if (cost.Gap <= 0f || cost.Timeline == null) return 0f;

        float draining = Time.unscaledTime - cost.StartTime - cost.Timeline.costHoldSeconds;

        if (draining <= 0f) return cost.Gap;
        if (draining >= cost.Timeline.costDrainSeconds) return 0f;

        return cost.Gap * (1f - draining / cost.Timeline.costDrainSeconds);
    }

    private void DrawHypeCostPop(
        Camera cam,
        Vector3 renderAnchorWorld,
        int playerIndex)
    {
        int slot = playerIndex - 1;
        if (!layoutProfile.ShowHypeCostPop || slot < 0 || slot >= hypeCosts.Length) return;

        HypeCost cost = hypeCosts[slot];
        if (cost.Text == null) return;

        HypeProfile timeline = cost.Timeline;
        float elapsed = Time.unscaledTime - cost.TextStartTime;
        float sink01 = Mathf.Clamp01((elapsed - timeline.costHoldSeconds) / Mathf.Max(0.05f, timeline.costTextFloatSeconds));

        if (sink01 >= 1f)
        {
            hypeCosts[slot].Text = null;
            return;
        }

        float alpha = 1f - Mathf.InverseLerp(timeline.costTextFadeStart, 1f, sink01);

        float fontSizePixels =
            layoutProfile.HypeCostPopFontSizePixels * drawScale *
            GetHypeRewardPopScale(elapsed, timeline.costTextPopInSeconds, layoutProfile.HypeRewardPopPeakScale);

        if (alpha <= 0f || fontSizePixels <= 0.01f) return;

        float sinkPixels = layoutProfile.HypeCostPopSinkPixels * drawScale * (1f - (1f - sink01) * (1f - sink01));
        Vector3 anchorScreen = cam.WorldToScreenPoint(renderAnchorWorld);

        Vector2 textScreen =
            new Vector2(anchorScreen.x, anchorScreen.y) +
            (layoutProfile.HypeCostPopStartOffsetPixels * drawScale) +
            new Vector2(0f, -sinkPixels);

        DrawHypePopText(
            cam,
            anchorScreen.z,
            textScreen,
            cost.Text,
            cost.TiltDegrees,
            fontSizePixels,
            layoutProfile.HypeSpendColor,
            alpha
        );
    }

    #endregion

    #region Overweight Icon

    private void DrawOverweightIcon(
        Camera cam,
        Vector3 renderAnchorWorld,
        PlayerWorldHUDState state)
    {
        if (state == null || !state.HasMaxSpeedPenalty) return;
        if (featureProfile != null && !featureProfile.ShowOverloadSpeedWarning) return;

        int level = layoutProfile.GetOverweightLevel(state.MaxSpeedPenaltyNormalized);
        Vector3 anchorScreen = cam.WorldToScreenPoint(renderAnchorWorld);

        Vector2 center =
            (Vector2)anchorScreen +
            layoutProfile.OverweightIconPositionPixels * drawScale;

        overweightIcon.Draw(
            cam,
            drawPass,
            anchorScreen.z,
            center,
            layoutProfile.OverweightIconRadiusPixels * drawScale,
            layoutProfile.HypeRimPixels * drawScale,
            level,
            layoutProfile.HypeTrackColor,
            layoutProfile.GetOverweightIconColor(level),
            layoutProfile.OverweightIconInkColor
        );
    }

    #endregion

    #region Rounded Arc Drawing

    private void DrawFullRoundedArc(
        Camera cam,
        Vector3 centerWorld,
        Quaternion rotation,
        float radiusPixels,
        float thicknessPixels,
        float centerAngleDegrees,
        float spanDegrees,
        Color color)
    {
        float halfSpan =
            spanDegrees * 0.5f;

        DrawRoundedArcSection(
            cam,
            centerWorld,
            rotation,
            radiusPixels,
            thicknessPixels,
            centerAngleDegrees - halfSpan,
            centerAngleDegrees + halfSpan,
            color
        );
    }

    private void DrawRoundedArcSection(
        Camera cam,
        Vector3 centerWorld,
        Quaternion rotation,
        float radiusPixels,
        float thicknessPixels,
        float startDegrees,
        float endDegrees,
        Color color)
    {
        if (thicknessPixels <= 0f) return;
        if (Mathf.Approximately(startDegrees, endDegrees)) return;

        float startRadians =
            startDegrees * Mathf.Deg2Rad;

        float endRadians =
            endDegrees * Mathf.Deg2Rad;

        // Use Shapes' NATIVE rounded arc end caps.
        //
        // Previously we drew:
        //     Arc + separate half-disc at each endpoint
        //
        // Even though the half-disc only covered the outward half, its
        // anti-aliased edge still touched the arc's anti-aliased edge.
        // With transparent blending that could produce a faint seam.
        //
        // Native ArcEndCap.Round keeps the body + rounded cap inside ONE
        // Shapes arc primitive, so there is no transparent primitive overlap.
        Draw.Arc(
            centerWorld,
            rotation,
            radiusPixels,
            thicknessPixels,
            startRadians,
            endRadians,
            ArcEndCap.Round,
            color
        );
    }

    #endregion

    #region Helpers

    private Vector3 ScreenOffsetToWorld(
        Camera cam,
        Vector3 anchorWorld,
        Vector2 pixelOffset)
    {
        Vector3 screenPoint =
            cam.WorldToScreenPoint(anchorWorld);

        screenPoint.x += pixelOffset.x;
        screenPoint.y += pixelOffset.y;

        return cam.ScreenToWorldPoint(
            screenPoint
        );
    }

    #endregion
}
