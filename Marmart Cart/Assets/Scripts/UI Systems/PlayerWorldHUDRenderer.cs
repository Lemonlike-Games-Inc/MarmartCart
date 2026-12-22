using Shapes;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Step 5G.1.2 renderer - simplified low-speed warning cart/weight icon.
///
///
/// LOAD normal mode:
/// - 1..20 uses the original growing bar;
/// - 21 starts a new 21..40 rolling window;
/// - 41 starts 41..60, etc.;
/// - Pre-Slots represent future capacity inside the current window;
/// - decade milestone ticks show 10/20/30/40/...;
/// - current tick always shows the true Current Load.
///
/// LOAD overload mode:
/// - overload never creates extra visible slots;
/// - overload first consumes ANY unused Pre-Slots in the current visual window;
/// - this works for the 10-slot baseline AND rolling windows such as 21..40;
/// - after Pre-Slots are exhausted, additional overload replaces loaded safe
///   capsules from the top downward;
/// - once the whole visible window is red, the pointer loops top -> bottom.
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

    private readonly HypeRewardPop[] hypeRewardPops =
        new HypeRewardPop[PlayerWorldHUDStateSystem.MaxPlayerSlots * HypeRewardPopsPerPlayer];

    // Reuse immutable local-space meshes across player cameras. Camera motion
    // changes Draw.Matrix, never the path vertices already queued for rendering.
    private PolygonPath filledTrianglePath;
    private PolygonPath weightBodyPath;
    private float weightTopWidthRatio;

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
        filledTrianglePath?.Dispose();
        weightBodyPath?.Dispose();
        filledTrianglePath = null;
        weightBodyPath = null;
    }

    public override void DrawShapes(Camera cam)
    {
        if (!drawingEnabled) return;
        if (cam == null || hudSystem == null || layoutProfile == null) return;

        if (!HudShapes.TryGetViewPlayer(cam, out int playerIndex)) return;
        bool showHype = PlayerHudVisibility.IsShown(playerIndex, PlayerHudPart.HypeMeter);
        bool showCargo = PlayerHudVisibility.IsShown(playerIndex, PlayerHudPart.CargoMeter);
        bool showPrompts = PlayerHudVisibility.IsShown(playerIndex, PlayerHudPart.CartPrompts);

        if (!showHype && !showCargo && !showPrompts) return;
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
        int safeCapacityCount = 0;
        int currentLoadCount = 0;
        int overloadCount = 0;

        if (stateSystem != null &&
            stateSystem.TryGetState(playerIndex, out hudState) &&
            hudState != null)
        {
            hypeNormalized = hudState.HypeNormalized;
            safeCapacityCount = Mathf.Max(0, Mathf.RoundToInt(hudState.SafeCapacity));
            currentLoadCount = Mathf.Max(0, Mathf.RoundToInt(hudState.CurrentLoad));

            overloadCount = Mathf.Max(
                0,
                Mathf.Max(
                    Mathf.RoundToInt(hudState.OverloadAmount),
                    currentLoadCount - safeCapacityCount
                )
            );
        }

        Vector2 loadCenterOffset = new Vector2(
            -(layoutProfile.HorizontalSeparationPixels * drawScale),
            (layoutProfile.VerticalOffsetPixels * drawScale)
        );

        Vector2 hypeCenterOffset = new Vector2(
            (layoutProfile.HorizontalSeparationPixels * drawScale),
            (layoutProfile.VerticalOffsetPixels * drawScale)
        );

        Vector3 loadCenterWorld = ScreenOffsetToWorld(
            cam,
            renderAnchorWorld,
            loadCenterOffset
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

        // These groups own their command scopes. Do not wrap them in another
        // command: each pass isolates a primitive type and resets Shapes state.
        if (showCargo)
        {
            DrawLoadMeter(
                cam,
                loadCenterWorld,
                screenPlaneRotation,
                safeCapacityCount,
                currentLoadCount,
                overloadCount
            );
        }

        if (showHype) DrawHypeBurnWarningIcon(cam, renderAnchorWorld, hudState);
        if (showCargo) DrawLowSpeedWarningIcon(cam, renderAnchorWorld, hudState);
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

    #region Load Meter

    private void DrawLoadMeter(
        Camera cam,
        Vector3 centerWorld,
        Quaternion rotation,
        int safeCapacityCount,
        int currentLoadCount,
        int overloadCount)
    {
        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawFullRoundedArc(
                cam,
                centerWorld,
                rotation,
                (layoutProfile.LoadRadiusPixels * drawScale),
                (layoutProfile.LoadTrackThicknessPixels * drawScale),
                layoutProfile.LoadCenterAngleDegrees,
                layoutProfile.LoadSpanDegrees,
                layoutProfile.LoadTrackColor
            );
        }

        bool overloaded = overloadCount > 0;

        // IMPORTANT:
        // The visual window is ALWAYS chosen from Safe Capacity exactly as it
        // would be immediately before overload begins. Entering overload must
        // never change the page/window by itself.
        GetLoadWindow(
            safeCapacityCount,
            out int windowBase,
            out int visibleSlotCount,
            out int safeSlotsInWindow
        );

        float capsuleThickness = layoutProfile.GetLoadCapsuleThicknessPixels(
            visibleSlotCount
        ) * drawScale;

        float capsuleLength = (layoutProfile.LoadCapsuleLengthPixels * drawScale);
        float halfSpan = layoutProfile.LoadSpanDegrees * 0.5f;

        float bottomDegrees =
            layoutProfile.LoadCenterAngleDegrees + halfSpan;

        float topDegrees =
            layoutProfile.LoadCenterAngleDegrees - halfSpan;

        Vector3 centerScreen =
            cam.WorldToScreenPoint(centerWorld);

        Color overloadColor =
            layoutProfile.GetLoadOverloadColor(overloadCount);

        int safeLoadedTotal =
            Mathf.Min(currentLoadCount, safeCapacityCount);

        int safeLoadedInWindow = Mathf.Clamp(
            safeLoadedTotal - windowBase,
            0,
            safeSlotsInWindow
        );

        int preSlotsInWindow = Mathf.Max(
            0,
            visibleSlotCount - safeSlotsInWindow
        );

        // UNIVERSAL overload rule:
        //
        // 1) Red overload capsules first append into whatever Pre-Slots still
        //    exist in the CURRENT visual window.
        //
        //    Examples:
        //      Safe=4  in baseline 1..10  -> overload starts at slot 5.
        //      Safe=33 in window 21..40   -> overload starts at slot 34.
        //
        // 2) Once those Pre-Slots are exhausted, further overload starts
        //    replacing already-loaded safe capsules from the top downward.
        //
        // 3) Once every visible capsule is red, only the pointer loops.
        int appendedOverloadCount = overloaded
            ? Mathf.Min(overloadCount, preSlotsInWindow)
            : 0;

        int replacementOverloadCount = overloaded
            ? Mathf.Min(
                Mathf.Max(0, overloadCount - preSlotsInWindow),
                safeLoadedInWindow
            )
            : 0;

        int remainingFilledSafeCount = Mathf.Max(
            0,
            safeLoadedInWindow - replacementOverloadCount
        );

        // Capsule lines stay together, before the separate tick/text passes.
        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            for (int i = 0; i < visibleSlotCount; i++)
            {
                float angleDegrees = GetSlotAngleDegrees(
                    i,
                    visibleSlotCount,
                    bottomDegrees,
                    topDegrees
                );

                Color capsuleColor;

                if (!overloaded)
                {
                    if (i >= safeSlotsInWindow)
                    {
                        capsuleColor = layoutProfile.LoadPreSlotColor;
                    }
                    else if (i < safeLoadedInWindow)
                    {
                        capsuleColor = layoutProfile.LoadFilledColor;
                    }
                    else
                    {
                        capsuleColor = layoutProfile.LoadEmptyColor;
                    }
                }
                else if (i < safeSlotsInWindow)
                {
                    // Safe-capacity region.
                    if (i < remainingFilledSafeCount)
                    {
                        capsuleColor = layoutProfile.LoadFilledColor;
                    }
                    else if (i < safeLoadedInWindow)
                    {
                        capsuleColor = overloadColor;
                    }
                    else
                    {
                        capsuleColor = layoutProfile.LoadEmptyColor;
                    }
                }
                else
                {
                    // Pre-Slot region. Overload occupies these from bottom->top,
                    // exactly like the next load capsules would have appeared.
                    int preSlotIndex = i - safeSlotsInWindow;

                    capsuleColor = preSlotIndex < appendedOverloadCount
                        ? overloadColor
                        : layoutProfile.LoadPreSlotColor;
                }

                DrawRadialCapsule(
                    cam,
                    centerScreen,
                    angleDegrees * Mathf.Deg2Rad,
                    (layoutProfile.LoadRadiusPixels * drawScale),
                    capsuleLength,
                    capsuleThickness,
                    capsuleColor
                );
            }
        }

        DrawLoadMilestoneTicks(
            cam,
            centerWorld,
            rotation,
            centerScreen,
            windowBase,
            visibleSlotCount,
            bottomDegrees,
            topDegrees,
            currentLoadCount,
            overloaded
        );

        DrawCurrentLoadTick(
            cam,
            centerWorld,
            rotation,
            centerScreen,
            windowBase,
            visibleSlotCount,
            safeSlotsInWindow,
            safeLoadedInWindow,
            preSlotsInWindow,
            bottomDegrees,
            topDegrees,
            currentLoadCount,
            overloadCount,
            overloadColor
        );
    }

    /// <summary>
    /// The load window is based ONLY on Safe Capacity.
    /// Overload never changes pages by itself.
    ///
    /// Safe 0..10:
    ///     base 0, visible 10
    ///
    /// Safe 11..20:
    ///     base 0, visible = Safe
    ///
    /// Safe 21:
    ///     base 20, visible 20, safe-in-window 1, Pre-Slots 22..40
    ///
    /// Safe 33:
    ///     base 20, visible 20, safe-in-window 13, Pre-Slots 34..40
    ///
    /// Safe 40:
    ///     base 20, visible 20, safe-in-window 20
    ///
    /// Safe 41:
    ///     base 40, visible 20, safe-in-window 1, Pre-Slots 42..60
    /// </summary>
    private void GetLoadWindow(
        int safeCapacityCount,
        out int windowBase,
        out int visibleSlotCount,
        out int safeSlotsInWindow)
    {
        int minimum = layoutProfile.MinimumVisualSlotCount;
        int windowSize = layoutProfile.LoadWindowSize;

        if (safeCapacityCount <= windowSize)
        {
            windowBase = 0;

            visibleSlotCount = Mathf.Clamp(
                Mathf.Max(safeCapacityCount, minimum),
                minimum,
                windowSize
            );

            safeSlotsInWindow = Mathf.Clamp(
                safeCapacityCount,
                0,
                visibleSlotCount
            );

            return;
        }

        windowBase =
            ((safeCapacityCount - 1) / windowSize) * windowSize;

        visibleSlotCount = windowSize;

        safeSlotsInWindow = Mathf.Clamp(
            safeCapacityCount - windowBase,
            0,
            windowSize
        );
    }

    private void DrawRadialCapsule(
        Camera cam,
        Vector3 centerScreen,
        float angleRadians,
        float radiusPixels,
        float lengthPixels,
        float thicknessPixels,
        Color color)
    {
        Vector2 radial =
            ShapesMath.AngToDir(angleRadians);

        Vector2 capsuleCenter =
            new Vector2(
                centerScreen.x + radial.x * radiusPixels,
                centerScreen.y + radial.y * radiusPixels
            );

        Vector2 halfRadial =
            radial * (lengthPixels * 0.5f);

        Vector3 screenA =
            new Vector3(
                capsuleCenter.x - halfRadial.x,
                capsuleCenter.y - halfRadial.y,
                centerScreen.z
            );

        Vector3 screenB =
            new Vector3(
                capsuleCenter.x + halfRadial.x,
                capsuleCenter.y + halfRadial.y,
                centerScreen.z
            );

        Draw.Line(
            cam.ScreenToWorldPoint(screenA),
            cam.ScreenToWorldPoint(screenB),
            thicknessPixels,
            color
        );
    }

    #endregion

    #region Load Ticks

    private void DrawLoadMilestoneTicks(
        Camera cam,
        Vector3 centerWorld,
        Quaternion rotation,
        Vector3 centerScreen,
        int windowBase,
        int visibleSlotCount,
        float bottomDegrees,
        float topDegrees,
        int currentLoadCount,
        bool overloaded)
    {
        if (!layoutProfile.ShowLoadMilestoneTicks) return;

        int firstValue = windowBase + 1;
        int lastValue = windowBase + visibleSlotCount;
        int interval = layoutProfile.LoadMilestoneInterval;

        int firstMilestone =
            Mathf.CeilToInt(firstValue / (float)interval) * interval;

        for (
            int milestone = firstMilestone;
            milestone <= lastValue;
            milestone += interval)
        {
            // If current pointer already sits at exactly this non-overload
            // value, let the brighter current tick own that location.
            if (!overloaded && milestone == currentLoadCount)
            {
                continue;
            }

            int localIndex =
                milestone - windowBase - 1;

            if (localIndex < 0 ||
                localIndex >= visibleSlotCount)
            {
                continue;
            }

            float angleDegrees =
                GetSlotAngleDegrees(
                    localIndex,
                    visibleSlotCount,
                    bottomDegrees,
                    topDegrees
                );

            DrawLoadTickAndLabel(
                cam,
                centerWorld,
                rotation,
                centerScreen,
                angleDegrees,
                (layoutProfile.LoadMilestoneTickLengthPixels * drawScale),
                (layoutProfile.LoadMilestoneTickThicknessPixels * drawScale),
                layoutProfile.LoadMilestoneTickColor,
                layoutProfile.LoadMilestoneTextColor,
                (layoutProfile.LoadMilestoneFontSizePixels * drawScale),
                (layoutProfile.LoadMilestoneLabelOffsetPixels * drawScale),
                milestone.ToString()
            );
        }
    }

    private void DrawCurrentLoadTick(
        Camera cam,
        Vector3 centerWorld,
        Quaternion rotation,
        Vector3 centerScreen,
        int windowBase,
        int visibleSlotCount,
        int safeSlotsInWindow,
        int safeLoadedInWindow,
        int preSlotsInWindow,
        float bottomDegrees,
        float topDegrees,
        int currentLoadCount,
        int overloadCount,
        Color overloadColor)
    {
        if (!layoutProfile.ShowCurrentLoadTick) return;

        int pointerIndex;

        if (overloadCount > 0)
        {
            if (overloadCount <= preSlotsInWindow && preSlotsInWindow > 0)
            {
                // Overload is still filling available Pre-Slots.
                // Follow the newest appended overload capsule.
                pointerIndex =
                    safeSlotsInWindow +
                    overloadCount -
                    1;
            }
            else
            {
                int replacementStep =
                    overloadCount - preSlotsInWindow;

                if (replacementStep > 0 &&
                    replacementStep <= safeLoadedInWindow)
                {
                    // Pre-Slots are full. Continue by walking backward through
                    // the loaded safe capsules from top -> bottom.
                    pointerIndex =
                        safeLoadedInWindow -
                        replacementStep;
                }
                else
                {
                    // The whole meaningful visible load region is already red.
                    // Preserve the existing repeating warning behavior.
                    int coveredVisibleCount =
                        preSlotsInWindow +
                        safeLoadedInWindow;

                    int beyondCovered = Mathf.Max(
                        1,
                        overloadCount - coveredVisibleCount
                    );

                    int loopPosition =
                        (beyondCovered - 1) % visibleSlotCount;

                    pointerIndex =
                        visibleSlotCount - 1 - loopPosition;
                }
            }
        }
        else if (currentLoadCount <= 0)
        {
            pointerIndex = 0;
        }
        else
        {
            int localValue =
                currentLoadCount - windowBase;

            pointerIndex = Mathf.Clamp(
                localValue - 1,
                0,
                visibleSlotCount - 1
            );
        }

        pointerIndex = Mathf.Clamp(
            pointerIndex,
            0,
            visibleSlotCount - 1
        );

        float angleDegrees =
            GetSlotAngleDegrees(
                pointerIndex,
                visibleSlotCount,
                bottomDegrees,
                topDegrees
            );

        Color tickColor =
            overloadCount > 0
                ? overloadColor
                : layoutProfile.CurrentLoadTickColor;

        DrawLoadTickAndLabel(
            cam,
            centerWorld,
            rotation,
            centerScreen,
            angleDegrees,
            (layoutProfile.CurrentLoadTickLengthPixels * drawScale),
            (layoutProfile.CurrentLoadTickThicknessPixels * drawScale),
            tickColor,
            layoutProfile.CurrentLoadTextColor,
            (layoutProfile.CurrentLoadFontSizePixels * drawScale),
            (layoutProfile.CurrentLoadLabelOffsetPixels * drawScale),
            currentLoadCount.ToString()
        );
    }

    private void DrawLoadTickAndLabel(
        Camera cam,
        Vector3 centerWorld,
        Quaternion rotation,
        Vector3 centerScreen,
        float angleDegrees,
        float tickLengthPixels,
        float tickThicknessPixels,
        Color tickColor,
        Color textColor,
        float fontSizePixels,
        float labelOffsetPixels,
        string label)
    {
        float angleRadians =
            angleDegrees * Mathf.Deg2Rad;

        Vector2 radial =
            ShapesMath.AngToDir(angleRadians);

        float outerRadius =
            (layoutProfile.LoadRadiusPixels * drawScale) +
            (layoutProfile.LoadTrackThicknessPixels * drawScale) * 0.5f;

        Vector2 tickStartScreen =
            new Vector2(
                centerScreen.x + radial.x * outerRadius,
                centerScreen.y + radial.y * outerRadius
            );

        Vector2 tickEndScreen =
            tickStartScreen +
            radial * tickLengthPixels;

        Vector3 startScreen3 =
            new Vector3(
                tickStartScreen.x,
                tickStartScreen.y,
                centerScreen.z
            );

        Vector3 endScreen3 =
            new Vector3(
                tickEndScreen.x,
                tickEndScreen.y,
                centerScreen.z
            );

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            Draw.Line(
                cam.ScreenToWorldPoint(startScreen3),
                cam.ScreenToWorldPoint(endScreen3),
                tickThicknessPixels,
                tickColor
            );
        }

        Vector2 labelScreen =
            tickEndScreen +
            radial * labelOffsetPixels;

        Vector3 labelScreen3 =
            new Vector3(
                labelScreen.x,
                labelScreen.y,
                centerScreen.z
            );

        Vector3 labelWorld =
            cam.ScreenToWorldPoint(labelScreen3);

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            Draw.FontSize = HudShapes.PixelsToWorldSize(
                cam,
                labelWorld,
                fontSizePixels
            );
            Draw.Color = textColor;
            Draw.Text(labelWorld, rotation, label, TextAlign.Right);
        }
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

    // One left-aligned pop text with its shadow, for rewards and costs.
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

        Color shadowColor = layoutProfile.HypeRewardPopShadowColor;
        textColor.a *= alpha;
        shadowColor.a *= alpha;

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            Draw.FontSize = HudShapes.PixelsToWorldSize(cam, textWorld, fontSizePixels);
            Draw.TextLineSpacing = layoutProfile.HypeRewardPopLineSpacing;
            if (layoutProfile.HypeRewardPopBold) Draw.FontStyle = TMPro.FontStyles.Bold;

            if (shadowColor.a > 0f)
            {
                Vector3 shadowWorld = HudShapes.ScreenToWorld(
                    cam,
                    textScreen + (layoutProfile.HypeRewardPopShadowOffsetPixels * drawScale),
                    depth
                );

                Draw.Color = shadowColor;
                Draw.Text(shadowWorld, rotation, text, TextAlign.Left);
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

    #region Hype Burn Warning Icon

    private void DrawHypeBurnWarningIcon(
        Camera cam,
        Vector3 renderAnchorWorld,
        PlayerWorldHUDState state)
    {
        if (!ShouldDrawHypeBurnWarning(state))
        {
            return;
        }

        Vector3 anchorScreen =
            cam.WorldToScreenPoint(
                renderAnchorWorld
            );

        Vector2 iconCenter =
            new Vector2(
                anchorScreen.x,
                anchorScreen.y
            ) +
            (layoutProfile.HypeBurnWarningOffsetPixels * drawScale);

        // One severity-mapped color drives the ENTIRE icon so ring, arrow,
        // and bolt always read as one visual warning unit.
        Color warningColor =
            layoutProfile.GetHypeBurnWarningColor(
                state.HypeBurnMultiplier
            );

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawWarningBackgroundCircle(
                cam,
                anchorScreen.z,
                iconCenter + (layoutProfile.HypeBurnWarningBackgroundOffsetPixels * drawScale),
                (layoutProfile.HypeBurnWarningBackgroundRadiusPixels * drawScale),
                layoutProfile.HypeBurnWarningBackgroundColor
            );
        }

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawHypeBurnWarningRing(cam, anchorScreen.z, iconCenter, warningColor);
        }

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawHypeBurnWarningArrowShaft(cam, anchorScreen.z, iconCenter, warningColor);
        }

        // Mesh polygons bypass Draw.Triangle for the arrowhead and both bolt
        // pieces while preserving their original profile-authored vertices.
        // One command per piece: the three share one polygon mesh, and drawn
        // back to back in one command they are merged into one instanced
        // Shapes batch, which does not render in this project (the same
        // pitfall as HudShapes.DrawRoundedScreenRectangle).
        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawHypeBurnWarningArrowHead(cam, anchorScreen.z, iconCenter, warningColor);
        }

        DrawHypeBurnWarningBolt(cam, anchorScreen.z, iconCenter, warningColor);
    }

    private bool ShouldDrawHypeBurnWarning(
        PlayerWorldHUDState state)
    {
        if (state == null)
        {
            return false;
        }

        if (featureProfile != null &&
            !featureProfile.ShowHypeBurnFeedback)
        {
            return false;
        }

        return state.HypeBurnAboveBaseline > 0.0001f;
    }

    private void DrawHypeBurnWarningRing(
        Camera cam,
        float screenDepth,
        Vector2 iconCenter,
        Color color)
    {
        float gapCenterDegrees =
            layoutProfile.HypeBurnWarningGapCenterDegrees;

        float gapHalfDegrees =
            layoutProfile.HypeBurnWarningGapDegrees * 0.5f;

        float arcStartDegrees =
            gapCenterDegrees + gapHalfDegrees;

        float arcEndDegrees =
            gapCenterDegrees + 360f - gapHalfDegrees;

        Vector3 centerWorld =
            HudShapes.ScreenToWorld(
                cam,
                iconCenter,
                screenDepth
            );

        Draw.Arc(
            centerWorld,
            cam.transform.rotation,
            (layoutProfile.HypeBurnWarningRingRadiusPixels * drawScale),
            (layoutProfile.HypeBurnWarningRingThicknessPixels * drawScale),
            arcStartDegrees * Mathf.Deg2Rad,
            arcEndDegrees * Mathf.Deg2Rad,
            ArcEndCap.Round,
            color
        );
    }

    private void DrawHypeBurnWarningArrowShaft(
        Camera cam,
        float screenDepth,
        Vector2 iconCenter,
        Color color)
    {
        Vector2 arrowCenter =
            iconCenter +
            (layoutProfile.HypeBurnWarningArrowOffsetPixels * drawScale);

        float shaftLength =
            (layoutProfile.HypeBurnWarningArrowShaftLengthPixels * drawScale);

        float shaftHalf =
            shaftLength * 0.5f;

        Vector2 shaftTop =
            arrowCenter +
            new Vector2(0f, shaftHalf);

        Vector2 shaftBottom =
            arrowCenter +
            new Vector2(0f, -shaftHalf);

        Draw.Line(
            HudShapes.ScreenToWorld(cam, shaftTop, screenDepth),
            HudShapes.ScreenToWorld(cam, shaftBottom, screenDepth),
            (layoutProfile.HypeBurnWarningArrowShaftThicknessPixels * drawScale),
            color
        );
    }

    private void DrawHypeBurnWarningArrowHead(
        Camera cam,
        float screenDepth,
        Vector2 iconCenter,
        Color color)
    {
        Vector2 arrowCenter = iconCenter + (layoutProfile.HypeBurnWarningArrowOffsetPixels * drawScale);
        Vector2 shaftBottom = arrowCenter + new Vector2(
            0f,
            -(layoutProfile.HypeBurnWarningArrowShaftLengthPixels * drawScale) * 0.5f
        );

        float headWidthHalf =
            (layoutProfile.HypeBurnWarningArrowHeadWidthPixels * drawScale) * 0.5f;

        float headHeight =
            (layoutProfile.HypeBurnWarningArrowHeadHeightPixels * drawScale);

        Vector2 headBaseCenter = shaftBottom;

        Vector2 a =
            headBaseCenter +
            new Vector2(-headWidthHalf, 0f);

        Vector2 b =
            headBaseCenter +
            new Vector2(headWidthHalf, 0f);

        Vector2 c =
            headBaseCenter +
            new Vector2(0f, -headHeight);

        DrawScreenTrianglePolygon(cam, screenDepth, a, b, c, color);
    }

    private void DrawHypeBurnWarningBolt(
        Camera cam,
        float screenDepth,
        Vector2 iconCenter,
        Color color)
    {
        Vector2 boltCenter =
            iconCenter +
            (layoutProfile.HypeBurnWarningBoltOffsetPixels * drawScale);

        // Owns its command scopes: one per triangle (see DrawHypeBurnWarningIcon).
        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawObtuseBoltTriangle(
                cam,
                screenDepth,
                boltCenter + (layoutProfile.HypeBurnWarningBoltTriangleAOffsetPixels * drawScale),
                (layoutProfile.HypeBurnWarningBoltTriangleAWidthPixels * drawScale),
                (layoutProfile.HypeBurnWarningBoltTriangleAHeightPixels * drawScale),
                (layoutProfile.HypeBurnWarningBoltTriangleASkewPixels * drawScale),
                layoutProfile.HypeBurnWarningBoltTriangleARotationDegrees,
                color
            );
        }

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawObtuseBoltTriangle(
                cam,
                screenDepth,
                boltCenter + (layoutProfile.HypeBurnWarningBoltTriangleBOffsetPixels * drawScale),
                (layoutProfile.HypeBurnWarningBoltTriangleBWidthPixels * drawScale),
                (layoutProfile.HypeBurnWarningBoltTriangleBHeightPixels * drawScale),
                (layoutProfile.HypeBurnWarningBoltTriangleBSkewPixels * drawScale),
                layoutProfile.HypeBurnWarningBoltTriangleBRotationDegrees,
                color
            );
        }
    }

    private void DrawObtuseBoltTriangle(
        Camera cam,
        float screenDepth,
        Vector2 center,
        float width,
        float height,
        float skewPixels,
        float rotationDegrees,
        Color color)
    {
        float halfWidth = width * 0.5f;
        float halfHeight = height * 0.5f;

        Vector2 localA = new Vector2(-halfWidth, halfHeight);
        Vector2 localB = new Vector2(halfWidth, halfHeight);
        Vector2 localC = new Vector2(-halfWidth + skewPixels, -halfHeight);

        Quaternion rotation = Quaternion.Euler(0f, 0f, rotationDegrees);

        Vector2 a = center + (Vector2)(rotation * localA);
        Vector2 b = center + (Vector2)(rotation * localB);
        Vector2 c = center + (Vector2)(rotation * localC);

        DrawScreenTrianglePolygon(cam, screenDepth, a, b, c, color);
    }

    #endregion

    #region Low Speed Warning Icon

    private void DrawLowSpeedWarningIcon(
        Camera cam,
        Vector3 renderAnchorWorld,
        PlayerWorldHUDState state)
    {
        if (!ShouldDrawLowSpeedWarning(state))
        {
            return;
        }

        Vector3 anchorScreen = cam.WorldToScreenPoint(renderAnchorWorld);

        Vector2 iconCenter = new Vector2(anchorScreen.x, anchorScreen.y) + (layoutProfile.LowSpeedWarningOffsetPixels * drawScale);

        Color warningColor = layoutProfile.GetLowSpeedWarningColor(state.MaxSpeedPenaltyNormalized);

        Vector2 cartCenter = iconCenter + (layoutProfile.LowSpeedWarningCartOffsetPixels * drawScale);
        Vector2 weightCenter = iconCenter + (layoutProfile.LowSpeedWarningWeightOffsetPixels * drawScale);
        Vector2 arrowCenter = iconCenter + (layoutProfile.LowSpeedWarningArrowOffsetPixels * drawScale);

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawWarningBackgroundCircle(
                cam,
                anchorScreen.z,
                iconCenter + (layoutProfile.LowSpeedWarningBackgroundOffsetPixels * drawScale),
                (layoutProfile.LowSpeedWarningBackgroundRadiusPixels * drawScale),
                layoutProfile.LowSpeedWarningBackgroundColor
            );
        }

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawLowSpeedWarningCart(cam, anchorScreen.z, cartCenter, warningColor);
            DrawLowSpeedWarningArrowShaft(cam, anchorScreen.z, arrowCenter, warningColor);
        }

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawLowSpeedWarningWheels(cam, anchorScreen.z, cartCenter, warningColor);
        }

        // Only the missing weight body switches to a polygon. Keep the
        // working low-speed arrowhead on its original Triangle draw path.
        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawLowSpeedWarningWeight(cam, anchorScreen.z, weightCenter, warningColor);
        }

        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawLowSpeedWarningArrowHead(cam, anchorScreen.z, arrowCenter, warningColor);
        }

        // Keep the handle above the filled weight body if they overlap.
        using (Draw.Command(cam, drawPass))
        {
            HudShapes.ApplyHudDrawState();
            DrawLowSpeedWarningWeightHandle(cam, anchorScreen.z, weightCenter, warningColor);
        }
    }

    private bool ShouldDrawLowSpeedWarning(PlayerWorldHUDState state)
    {
        if (state == null)
        {
            return false;
        }

        if (featureProfile != null &&
            (!featureProfile.ShowOverloadSpeedWarning || !featureProfile.ShowSpeedConsequence))
        {
            return false;
        }

        return state.HasMaxSpeedPenalty;
    }

    private void DrawLowSpeedWarningCart(
        Camera cam,
        float screenDepth,
        Vector2 iconCenter,
        Color color)
    {
        float thickness = (layoutProfile.LowSpeedWarningCartStrokeThicknessPixels * drawScale);

        Vector2 basketTopLeft = iconCenter + (layoutProfile.LowSpeedWarningCartBasketTopLeftOffsetPixels * drawScale);
        Vector2 basketTopRight = iconCenter + (layoutProfile.LowSpeedWarningCartBasketTopRightOffsetPixels * drawScale);
        Vector2 basketBottomRight = iconCenter + (layoutProfile.LowSpeedWarningCartBasketBottomRightOffsetPixels * drawScale);
        Vector2 basketBottomLeft = iconCenter + (layoutProfile.LowSpeedWarningCartBasketBottomLeftOffsetPixels * drawScale);

        // 1) Basket trapezoid.
        DrawScreenLine(cam, screenDepth, basketTopLeft, basketTopRight, thickness, color);
        DrawScreenLine(cam, screenDepth, basketTopRight, basketBottomRight, thickness, color);
        DrawScreenLine(cam, screenDepth, basketBottomRight, basketBottomLeft, thickness, color);
        DrawScreenLine(cam, screenDepth, basketBottomLeft, basketTopLeft, thickness, color);

        // 2) + 3) Two-segment handle.
        Vector2 handleJoint = iconCenter + (layoutProfile.LowSpeedWarningCartHandleJointOffsetPixels * drawScale);
        Vector2 handleEnd = iconCenter + (layoutProfile.LowSpeedWarningCartHandleEndOffsetPixels * drawScale);
        DrawScreenLine(cam, screenDepth, basketTopLeft, handleJoint, thickness, color);
        DrawScreenLine(cam, screenDepth, handleJoint, handleEnd, thickness, color);

        // Two base segments sharing one middle point. The wheel arcs have
        // their own pass so this method only emits Lines.
        Vector2 baseLeftEnd = iconCenter + (layoutProfile.LowSpeedWarningCartBaseLeftEndOffsetPixels * drawScale);
        Vector2 baseMid = iconCenter + (layoutProfile.LowSpeedWarningCartBaseMidOffsetPixels * drawScale);
        Vector2 baseRightEnd = iconCenter + (layoutProfile.LowSpeedWarningCartBaseRightEndOffsetPixels * drawScale);
        DrawScreenLine(cam, screenDepth, baseLeftEnd, baseMid, thickness, color);
        DrawScreenLine(cam, screenDepth, baseMid, baseRightEnd, thickness, color);
    }

    private void DrawLowSpeedWarningWheels(
        Camera cam,
        float screenDepth,
        Vector2 iconCenter,
        Color color)
    {
        float thickness = (layoutProfile.LowSpeedWarningCartStrokeThicknessPixels * drawScale);
        Vector2 leftWheelCenter = iconCenter + (layoutProfile.LowSpeedWarningCartLeftWheelOffsetPixels * drawScale);
        Vector2 rightWheelCenter = iconCenter + (layoutProfile.LowSpeedWarningCartRightWheelOffsetPixels * drawScale);
        DrawScreenCircleStroke(cam, screenDepth, leftWheelCenter, (layoutProfile.LowSpeedWarningCartWheelRadiusPixels * drawScale), thickness, color);
        DrawScreenCircleStroke(cam, screenDepth, rightWheelCenter, (layoutProfile.LowSpeedWarningCartWheelRadiusPixels * drawScale), thickness, color);
    }

    private void DrawLowSpeedWarningWeight(
        Camera cam,
        float screenDepth,
        Vector2 center,
        Color color)
    {
        float widthTop = (layoutProfile.LowSpeedWarningWeightTopWidthPixels * drawScale);
        float widthBottom = (layoutProfile.LowSpeedWarningWeightBottomWidthPixels * drawScale);
        float height = (layoutProfile.LowSpeedWarningWeightBodyHeightPixels * drawScale);
        if (widthTop <= 0f || widthBottom <= 0f || height <= 0f) return;

        float topWidthRatio = widthTop / widthBottom;
        if (weightBodyPath == null || topWidthRatio != weightTopWidthRatio)
        {
            // Rebuild only when the authored top/bottom proportions change.
            // Uniform HUD scaling is applied by the drawing matrix below.
            weightBodyPath?.Dispose();
            weightBodyPath = new PolygonPath();
            weightBodyPath.AddPoint(-topWidthRatio * 0.5f, 0.5f);
            weightBodyPath.AddPoint(topWidthRatio * 0.5f, 0.5f);
            weightBodyPath.AddPoint(0.5f, -0.5f);
            weightBodyPath.AddPoint(-0.5f, -0.5f);
            weightTopWidthRatio = topWidthRatio;
        }

        DrawScreenPolygon(
            cam,
            screenDepth,
            weightBodyPath,
            center,
            new Vector2(widthBottom, 0f),
            new Vector2(0f, height),
            color
        );
    }

    private void DrawLowSpeedWarningWeightHandle(
        Camera cam,
        float screenDepth,
        Vector2 center,
        Color color)
    {
        Vector2 ringCenter = center + (layoutProfile.LowSpeedWarningWeightRingOffsetPixels * drawScale);
        DrawScreenCircleStroke(
            cam,
            screenDepth,
            ringCenter,
            (layoutProfile.LowSpeedWarningWeightRingRadiusPixels * drawScale),
            (layoutProfile.LowSpeedWarningWeightRingThicknessPixels * drawScale),
            color
        );
    }

    private void DrawLowSpeedWarningArrowShaft(
        Camera cam,
        float screenDepth,
        Vector2 center,
        Color color)
    {
        float shaftLength = (layoutProfile.LowSpeedWarningArrowShaftLengthPixels * drawScale);
        float shaftHalf = shaftLength * 0.5f;

        Vector2 top = center + new Vector2(0f, shaftHalf);
        Vector2 bottom = center + new Vector2(0f, -shaftHalf);

        DrawScreenLine(
            cam,
            screenDepth,
            top,
            bottom,
            (layoutProfile.LowSpeedWarningArrowShaftThicknessPixels * drawScale),
            color
        );
    }

    private void DrawLowSpeedWarningArrowHead(
        Camera cam,
        float screenDepth,
        Vector2 center,
        Color color)
    {
        Vector2 bottom = center + new Vector2(
            0f,
            -(layoutProfile.LowSpeedWarningArrowShaftLengthPixels * drawScale) * 0.5f
        );

        float headWidthHalf = (layoutProfile.LowSpeedWarningArrowHeadWidthPixels * drawScale) * 0.5f;
        float headHeight = (layoutProfile.LowSpeedWarningArrowHeadHeightPixels * drawScale);

        Vector2 a = bottom + new Vector2(-headWidthHalf, 0f);
        Vector2 b = bottom + new Vector2(headWidthHalf, 0f);
        Vector2 c = bottom + new Vector2(0f, -headHeight);

        DrawScreenTriangle(cam, screenDepth, a, b, c, color);
    }

    private void DrawScreenLine(
        Camera cam,
        float screenDepth,
        Vector2 a,
        Vector2 b,
        float thicknessPixels,
        Color color)
    {
        Draw.Line(
            HudShapes.ScreenToWorld(cam, a, screenDepth),
            HudShapes.ScreenToWorld(cam, b, screenDepth),
            thicknessPixels,
            color
        );
    }

    private void DrawScreenTriangle(
        Camera cam,
        float screenDepth,
        Vector2 a,
        Vector2 b,
        Vector2 c,
        Color color)
    {
        Draw.Triangle(
            HudShapes.ScreenToWorld(cam, a, screenDepth),
            HudShapes.ScreenToWorld(cam, b, screenDepth),
            HudShapes.ScreenToWorld(cam, c, screenDepth),
            color
        );
    }

    private void DrawScreenTrianglePolygon(
        Camera cam,
        float screenDepth,
        Vector2 a,
        Vector2 b,
        Vector2 c,
        Color color)
    {
        float signedArea =
            (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        if (Mathf.Abs(signedArea) <= 0.0001f) return;

        // Keep clockwise winding and a non-reflected transform for every
        // arrow direction and either orientation of the bolt pieces.
        if (signedArea > 0f)
        {
            Vector2 swap = b;
            b = c;
            c = swap;
        }

        if (filledTrianglePath == null)
        {
            filledTrianglePath = new PolygonPath();
            filledTrianglePath.AddPoint(0f, 0f);
            filledTrianglePath.AddPoint(1f, 0f);
            filledTrianglePath.AddPoint(0f, -1f);
        }

        DrawScreenPolygon(
            cam,
            screenDepth,
            filledTrianglePath,
            a,
            b - a,
            a - c,
            color
        );
    }

    private void DrawScreenPolygon(
        Camera cam,
        float screenDepth,
        PolygonPath path,
        Vector2 originPixels,
        Vector2 xAxisPixels,
        Vector2 yAxisPixels,
        Color color)
    {
        // Polygon vertices use local XY coordinates. Project the pixel basis
        // onto this camera's render plane so size/offset stay correct in 2P/4P.
        Vector3 origin = HudShapes.ScreenToWorld(cam, originPixels, screenDepth);
        Vector3 xAxis = HudShapes.ScreenToWorld(cam, originPixels + xAxisPixels, screenDepth) - origin;
        Vector3 yAxis = HudShapes.ScreenToWorld(cam, originPixels + yAxisPixels, screenDepth) - origin;
        Vector3 forward = cam.transform.forward;

        Matrix4x4 matrix = Matrix4x4.identity;
        matrix.SetColumn(0, new Vector4(xAxis.x, xAxis.y, xAxis.z, 0f));
        matrix.SetColumn(1, new Vector4(yAxis.x, yAxis.y, yAxis.z, 0f));
        matrix.SetColumn(2, new Vector4(forward.x, forward.y, forward.z, 0f));
        matrix.SetColumn(3, new Vector4(origin.x, origin.y, origin.z, 1f));

        Matrix4x4 previousMatrix = Draw.Matrix;
        try
        {
            Draw.Matrix = matrix;
            Draw.Polygon(path, color);
        }
        finally
        {
            Draw.Matrix = previousMatrix;
        }
    }

    private void DrawScreenCircleStroke(
        Camera cam,
        float screenDepth,
        Vector2 center,
        float radiusPixels,
        float thicknessPixels,
        Color color)
    {
        Draw.Arc(
            HudShapes.ScreenToWorld(cam, center, screenDepth),
            cam.transform.rotation,
            radiusPixels,
            thicknessPixels,
            0f,
            Mathf.PI * 2f,
            ArcEndCap.Round,
            color
        );
    }

    #endregion

    #region Warning Background Helper

    private void DrawWarningBackgroundCircle(
        Camera cam,
        float screenDepth,
        Vector2 center,
        float radiusPixels,
        Color color)
    {
        Draw.Disc(
            HudShapes.ScreenToWorld(cam, center, screenDepth),
            cam.transform.rotation,
            radiusPixels,
            color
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

    private float GetSlotAngleDegrees(
        int slotIndex,
        int visibleSlotCount,
        float bottomDegrees,
        float topDegrees)
    {
        if (visibleSlotCount <= 1)
        {
            return Mathf.Lerp(
                bottomDegrees,
                topDegrees,
                0.5f
            );
        }

        float t =
            slotIndex /
            (visibleSlotCount - 1f);

        return Mathf.Lerp(
            bottomDegrees,
            topDegrees,
            t
        );
    }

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
