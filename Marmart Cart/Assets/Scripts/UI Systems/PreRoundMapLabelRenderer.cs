using System;
using Shapes;
using UnityEngine;

/// <summary>
/// Shapes drawer for the arena map reveal: bubble labels on the map
/// ("CART RESTOCK AREA", "FLASH SALE AREA", "CHECKOUT"). Each group pops in a
/// set time after Play, and Stop turns everything off.
///
/// Presentation only: ArenaMapRevealStage calls Play and Stop. While it plays
/// it hides the checkout station labels, which sit in the same place. The
/// player markers (P1 to P4) are not drawn here: at their time this drawer
/// switches on the intro markers of OtherPlayerVisibleMarkerRenderer and
/// switches them off at Stop.
/// Sizes are 1920x1080 reference pixels times the UI scale and Label Scale.
/// </summary>
[DisallowMultipleComponent]
public sealed class PreRoundMapLabelRenderer : ImmediateModeShapeDrawer
{
    [Serializable]
    private sealed class LabelGroup
    {
        public string text = "LABEL";

        [Tooltip("These labels pop in this many real-time seconds after the reveal starts.")]
        [Min(0f)]
        public float showAtSeconds = 1f;

        [Tooltip("One label is drawn above each of these objects.")]
        public Transform[] points = new Transform[0];

        public Color backgroundColor = new Color(0f, 0f, 0f, 0.92f);
        public Color textColor = Color.white;

        [Tooltip("Height above each object that the label hangs from, in world units.")]
        public float worldHeight;
    }

    [Header("References")]
    [Tooltip("Draws the player markers. Auto-found if left empty.")]
    [SerializeField] private OtherPlayerVisibleMarkerRenderer playerMarkers;

    [Header("Map Labels")]
    [SerializeField] private LabelGroup[] groups = new LabelGroup[0];

    [Header("Player Markers")]
    [Tooltip("The player markers (P1 to P4) pop in this many real-time seconds after the reveal starts. Below 0 = no player markers. Their look is on the marker renderer and its profile.")]
    [SerializeField] private float playersAtSeconds = 7f;

    [Header("Size")]
    [Tooltip("Size of every label. Sizes below are for a scale of 1.")]
    [Min(0.1f)]
    [SerializeField] private float labelScale = 1f;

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

    [Tooltip("Shift on screen from the point above the object.")]
    [SerializeField] private Vector2 screenOffsetPixels = new Vector2(0f, 40f);

    [Header("Pop")]
    [Tooltip("Seconds a label takes to pop in.")]
    [Min(0f)]
    [SerializeField] private float popSeconds = 0.25f;

    [Tooltip("How far a label grows past its size before it settles. 0 = no overshoot.")]
    [Min(0f)]
    [SerializeField] private float popOvershoot = 2.5f;

    private const float NearClipSafetyPadding = 0.03f;

    private bool playing;
    private bool playerMarkersOn;
    private float startTime;

    public bool IsPlaying => playing;

    #region Unity

    private void Awake()
    {
        if (playerMarkers == null)
            playerMarkers = FindFirstObjectByType<OtherPlayerVisibleMarkerRenderer>();
    }

    public override void OnDisable()
    {
        base.OnDisable();
        Stop();
    }

    private void Update()
    {
        if (!playing || playerMarkersOn || playersAtSeconds < 0f || playerMarkers == null) return;
        if (Time.unscaledTime - startTime < playersAtSeconds) return;

        playerMarkersOn = true;
        playerMarkers.SetIntroMarkers(true);
    }

    #endregion

    #region Play

    /// <summary>Starts the reveal from the beginning. Real time.</summary>
    public void Play()
    {
        Stop();

        if (!isActiveAndEnabled) return;

        playing = true;
        startTime = Time.unscaledTime;
        CheckoutStationLabelRenderer.HideAll = true;
    }

    /// <summary>Hides the labels and the player markers at once. Safe to call when nothing plays.</summary>
    public void Stop()
    {
        if (playerMarkersOn)
        {
            playerMarkersOn = false;
            if (playerMarkers != null) playerMarkers.SetIntroMarkers(false);
        }

        if (!playing) return;

        playing = false;
        CheckoutStationLabelRenderer.HideAll = false;
    }

    #endregion

    #region Drawing

    public override void DrawShapes(Camera cam)
    {
        if (!playing || cam == null) return;
        if (!HudShapes.TryGetViewPlayer(cam, out _)) return;

        float scale = HudShapes.Scale(labelScale);

        // Drawn right at the near plane, not at the usual HUD distance: zoomed far out, the near
        // part of the map lies behind the camera position and would cover the labels.
        float depth = cam.nearClipPlane + NearClipSafetyPadding;
        float elapsed = Time.unscaledTime - startTime;

        using (Draw.Command(cam, HudShapes.AboveDarknessPass))
        {
            HudShapes.ApplyHudDrawState();

            for (int g = 0; g < groups.Length; g++)
            {
                LabelGroup group = groups[g];
                float shownFor = elapsed - group.showAtSeconds;

                if (shownFor < 0f || string.IsNullOrEmpty(group.text) || group.points == null) continue;

                float pop = PopScale(shownFor);

                for (int p = 0; p < group.points.Length; p++)
                {
                    Transform point = group.points[p];
                    if (point == null || !point.gameObject.activeInHierarchy) continue;

                    DrawLabel(cam, depth, point.position + Vector3.up * group.worldHeight, group, scale, pop);
                }
            }
        }
    }

    private void DrawLabel(Camera cam, float depth, Vector3 worldPoint, LabelGroup group, float scale, float pop)
    {
        float size = scale * pop;
        if (size <= 0.001f) return;

        Vector3 screen = cam.WorldToScreenPoint(worldPoint);

        // Zoomed far out, the near part of the map is behind the orthographic camera's plane but still on screen.
        if (!cam.orthographic && screen.z <= 0f) return;
        if (!cam.pixelRect.Contains(new Vector2(screen.x, screen.y))) return;

        // The offset keeps its full size while the label pops, so the label grows in place.
        Vector2 centre = (Vector2)screen + screenOffsetPixels * scale;

        Vector2 box = new Vector2(
            group.text.Length * fontSizePixels * letterWidthFactor + paddingPixels.x * 2f,
            lineHeightPixels + paddingPixels.y * 2f);

        HudShapes.DrawRoundedScreenRectangle(cam, depth, centre, box * size, cornerRadiusPixels * size, group.backgroundColor);
        HudShapes.DrawCenteredScreenText(cam, depth, centre, group.text, fontSizePixels * size, group.textColor);
    }

    // 0 at the start, past 1 on the way, 1 at the end (back ease-out).
    private float PopScale(float elapsed)
    {
        if (popSeconds <= 0f || elapsed >= popSeconds) return 1f;

        float t = Mathf.Clamp01(elapsed / popSeconds) - 1f;
        return 1f + (popOvershoot + 1f) * t * t * t + popOvershoot * t * t;
    }

    #endregion
}
