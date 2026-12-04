using Shapes;
using UnityEngine;

/// <summary>
/// Scene-level Shapes renderer that highlights OTHER players while those
/// players are actually visible in the current gameplay camera.
///
/// For each gameplay camera:
/// - PlayerViewService says which player owns that viewport;
/// - never draw that player's own marker;
/// - loop over every other currently-bound player (2/3/4-player safe);
/// - draw a downward-pointing raindrop/map-pin marker above targets that are
///   on-screen and, optionally, not occluded by world geometry.
///
/// This is intentionally separate from OtherPlayerPointerRenderer:
/// - OtherPlayerPointerRenderer = directional/orbit information.
/// - OtherPlayerVisibleMarkerRenderer = "that visible cart is Player X".
///
/// Sizes are 1920x1080 reference pixels times UI scale and the 2P/4P factor.
///
/// Intro markers (SetIntroMarkers): for the arena map reveal every player gets
/// a marker with its own label (P1 to P4), the viewer's own cart included,
/// also while the pre-round hides the HUD. Whoever turns it on turns it off
/// again.
/// </summary>
[DisallowMultipleComponent]
public class OtherPlayerVisibleMarkerRenderer : ImmediateModeShapeDrawer
{
    #region References

    [Header("References")]
    [SerializeField] private PlayerWorldHUDSystem hudSystem;
    [SerializeField] private OtherPlayerVisibleMarkerProfile markerProfile;

    [Tooltip("Player colours and labels.")]
    [SerializeField] private PlayerIdentityProfile playerIdentity;

    #endregion

    #region Visibility

    [Header("Visibility")]
    [SerializeField] private bool drawingEnabled = true;

    #endregion

    #region Intro Markers

    [Header("Intro Markers (arena map reveal)")]
    [Tooltip("Marker size during the map reveal, which uses one full-screen view. 1 = the normal size in a 2-player match.")]
    [Min(0.1f)]
    [SerializeField] private float introMarkerScale = 1f;

    [Tooltip("Seconds the markers take to pop in.")]
    [Min(0f)]
    [SerializeField] private float introPopSeconds = 0.25f;

    [Tooltip("How far a marker grows past its size before it settles. 0 = no overshoot.")]
    [Min(0f)]
    [SerializeField] private float introPopOvershoot = 2.5f;

    private bool introMarkers;
    private float introShownAtTime;

    /// <summary>
    /// On: every player's marker draws, the viewer's own one included, also
    /// while the HUD is hidden for the pre-round. Off: back to rival markers
    /// only, under the normal HUD visibility.
    /// </summary>
    public void SetIntroMarkers(bool on)
    {
        if (introMarkers == on) return;

        introMarkers = on;
        introShownAtTime = Time.unscaledTime;
    }

    // 0 at the start, past 1 on the way, 1 at the end (back ease-out).
    private float IntroPopScale()
    {
        float elapsed = Time.unscaledTime - introShownAtTime;
        if (introPopSeconds <= 0f || elapsed >= introPopSeconds) return 1f;

        float t = Mathf.Clamp01(elapsed / introPopSeconds) - 1f;
        return 1f + (introPopOvershoot + 1f) * t * t * t + introPopOvershoot * t * t;
    }

    #endregion

    #region Unity

    private void Awake()
    {
        if (hudSystem == null) hudSystem = FindFirstObjectByType<PlayerWorldHUDSystem>();
    }

    public override void OnDisable()
    {
        base.OnDisable();
        introMarkers = false;
    }

    public override void DrawShapes(Camera cam)
    {
        if (!drawingEnabled) return;
        if (cam == null || hudSystem == null || markerProfile == null || playerIdentity == null) return;

        if (!HudShapes.TryGetViewPlayer(cam, out int ownerPlayerIndex)) return;

        bool intro = introMarkers;

        if (!intro)
        {
            if (!PlayerHudVisibility.IsShown(ownerPlayerIndex, PlayerHudPart.RivalPointers)) return;
            if (!hudSystem.TryGetRenderableAnchor(ownerPlayerIndex, out _)) return;
        }

        float uiScale = HudShapes.Scale();

        // The intro runs in one full-screen view, so it does not use the 4-player size.
        float scale = intro
            ? uiScale * markerProfile.GetModeScale(2) * introMarkerScale * IntroPopScale()
            : uiScale * markerProfile.GetModeScale(HudShapes.ViewCount());

        if (scale <= 0.001f) return;

        // Intro: drawn right at the near plane. Zoomed far out, the near part of the map lies
        // behind the camera position and would cover markers at the usual HUD distance.
        float renderDepth = intro
            ? cam.nearClipPlane + markerProfile.NearClipSafetyPadding
            : HudShapes.RenderDepth(cam, markerProfile.NearCameraRenderDistance, markerProfile.NearClipSafetyPadding);

        using (Draw.Command(cam))
        {
            HudShapes.ApplyHudDrawState();

            for (int targetPlayerIndex = 1; targetPlayerIndex <= PlayerWorldHUDSystem.MaxPlayerSlots; targetPlayerIndex++)
            {
                // The owning player's own marker shows only in the intro.
                if (!intro && targetPlayerIndex == ownerPlayerIndex) continue;

                TryDrawMarker(cam, renderDepth, scale, uiScale, targetPlayerIndex, intro);
            }
        }
    }

    private void TryDrawMarker(
        Camera cam,
        float renderDepth,
        float scale,
        float uiScale,
        int targetPlayerIndex,
        bool intro)
    {
        GameObject targetRoot = hudSystem.GetPlayerRoot(targetPlayerIndex);
        Transform targetAnchor = hudSystem.GetHUDWorldAnchor(targetPlayerIndex);

        if (targetRoot == null || targetAnchor == null) return;

        Vector3 targetScreen = cam.WorldToScreenPoint(targetAnchor.position);

        if (intro)
        {
            // The intro shows where everyone is: no line-of-sight test, and for the far zoom
            // no "in front of the camera" test either (see the render depth note).
            if (!cam.pixelRect.Contains(new Vector2(targetScreen.x, targetScreen.y))) return;
        }
        else
        {
            if (!IsTargetOnScreen(cam, targetScreen, markerProfile.ScreenVisibilityPaddingPixels * uiScale)) return;
            if (!HasLineOfSight(cam, targetScreen, targetAnchor.position, targetRoot.transform)) return;
        }

        DrawTargetMarker(cam, renderDepth, scale, targetScreen, targetPlayerIndex);
    }

    #endregion

    #region Visibility Tests

    private static bool IsTargetOnScreen(Camera cam, Vector3 targetScreen, float padding)
    {
        if (targetScreen.z <= 0f) return false;

        Rect rect = cam.pixelRect;

        return targetScreen.x >= rect.xMin - padding &&
               targetScreen.x <= rect.xMax + padding &&
               targetScreen.y >= rect.yMin - padding &&
               targetScreen.y <= rect.yMax + padding;
    }

    private bool HasLineOfSight(
        Camera cam,
        Vector3 targetScreen,
        Vector3 targetWorld,
        Transform targetRoot)
    {
        if (!markerProfile.RequireLineOfSight) return true;

        Ray ray = cam.ScreenPointToRay(targetScreen);
        float targetDistance = Vector3.Dot(targetWorld - ray.origin, ray.direction);

        if (targetDistance <= 0f) return false;

        float rayDistance = targetDistance + markerProfile.LineOfSightTargetTolerance;

        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                rayDistance,
                markerProfile.LineOfSightBlockingMask,
                QueryTriggerInteraction.Ignore))
        {
            // No blocker before the target position.
            return true;
        }

        // If the first thing hit belongs to the target player itself, the
        // target is visible. Otherwise some other world/player geometry is in front.
        return hit.transform == targetRoot || hit.transform.IsChildOf(targetRoot);
    }

    #endregion

    #region Marker Drawing

    private void DrawTargetMarker(
        Camera cam,
        float renderDepth,
        float scale,
        Vector3 targetScreen,
        int targetPlayerIndex)
    {
        // This point is the downward TIP of the raindrop marker.
        Vector2 tip = (Vector2)targetScreen + markerProfile.MarkerTipOffsetPixels * scale;

        float radius = markerProfile.BodyRadiusPixels * scale;
        float tailHeight = markerProfile.TailHeightPixels * scale;
        float tailHalfWidth = markerProfile.TailWidthPixels * scale * 0.5f;
        float overlap = Mathf.Min(markerProfile.TailBodyOverlapPixels * scale, radius * 1.8f);

        Vector2 tailBaseCenter = tip + new Vector2(0f, tailHeight);

        // Place the circular body so its lower portion overlaps the triangle's
        // base, making the two simple Shapes read as one continuous raindrop.
        Vector2 bodyCenter = tailBaseCenter + new Vector2(0f, radius - overlap);

        Color playerColor = playerIdentity.GetColor(targetPlayerIndex);

        // Tail first, body second. Drawing the disc after the triangle hides
        // the triangle's top seam and gives a cleaner rounded silhouette.
        Draw.Triangle(
            HudShapes.ScreenToWorld(cam, tailBaseCenter + new Vector2(-tailHalfWidth, 0f), renderDepth),
            HudShapes.ScreenToWorld(cam, tailBaseCenter + new Vector2(tailHalfWidth, 0f), renderDepth),
            HudShapes.ScreenToWorld(cam, tip, renderDepth),
            playerColor
        );

        Draw.Disc(
            HudShapes.ScreenToWorld(cam, bodyCenter, renderDepth),
            cam.transform.rotation,
            radius,
            playerColor
        );

        DrawPlayerLabel(cam, renderDepth, scale, bodyCenter, targetPlayerIndex);
    }

    private void DrawPlayerLabel(
        Camera cam,
        float renderDepth,
        float scale,
        Vector2 bodyCenter,
        int playerIndex)
    {
        string label = playerIdentity.GetLabel(playerIndex);
        if (string.IsNullOrEmpty(label)) return;

        Vector2 labelScreen = bodyCenter + markerProfile.TextOffsetPixels * scale;
        Vector3 labelWorld = HudShapes.ScreenToWorld(cam, labelScreen, renderDepth);

        Draw.FontSize = HudShapes.PixelsToWorldSize(cam, labelWorld, markerProfile.FontSizePixels * scale);

        Color previousColor = Draw.Color;
        Draw.Color = markerProfile.TextColor;

        Draw.Text(
            labelWorld,
            cam.transform.rotation,
            label,
            TextAlign.Center
        );

        Draw.Color = previousColor;
    }

    #endregion
}
