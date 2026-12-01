using Shapes;
using UnityEngine;

/// <summary>
/// Scene-level Shapes drawer: a small "RIVAL" tag above the front cart of
/// every tutorial dummy, in each player's view, like the player tag over a
/// real rival. A dummy that is gone (blocked) has no tag.
/// Sizes are 1920x1080 reference pixels times the UI scale and the 2P/4P factor.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialRivalTagRenderer : ImmediateModeShapeDrawer
{
    [SerializeField] private string label = "RIVAL";

    [Header("Look")]
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.92f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Vector2 tagSizePixels = new Vector2(96f, 36f);
    [Min(0f)]
    [SerializeField] private float cornerRadiusPixels = 12f;
    [Tooltip("Shapes text size, on the same scale as the other HUD labels: about 11 per screen pixel of letter height.")]
    [Min(1f)]
    [SerializeField] private float fontSizePixels = 230f;

    [Header("Placement")]
    [Tooltip("Height above the front cart's pivot that the tag hangs from, in world units.")]
    [SerializeField] private float worldHeight = 1.5f;

    [Tooltip("Extra shift on screen from that point.")]
    [SerializeField] private Vector2 screenOffsetPixels = new Vector2(0f, 44f);

    [Header("Scale")]
    [Min(0.1f)]
    [SerializeField] private float twoPlayerScale = 1f;
    [Min(0.1f)]
    [SerializeField] private float fourPlayerScale = 0.7f;

    // Same depth values as the other-player marker.
    private const float NearCameraRenderDistance = 0.5f;
    private const float NearClipSafetyPadding = 0.03f;

    private TutorialDummyChain[] dummies;

    private void Awake()
    {
        dummies = FindObjectsByType<TutorialDummyChain>(FindObjectsSortMode.None);
    }

    public override void DrawShapes(Camera cam)
    {
        if (cam == null || dummies == null || dummies.Length == 0) return;
        if (!HudShapes.TryGetViewPlayer(cam, out _)) return;

        float scale = HudShapes.Scale(HudShapes.ViewCount() > 2 ? fourPlayerScale : twoPlayerScale);
        float depth = HudShapes.RenderDepth(cam, NearCameraRenderDistance, NearClipSafetyPadding);
        Rect view = cam.pixelRect;

        using (Draw.Command(cam))
        {
            HudShapes.ApplyHudDrawState();

            for (int i = 0; i < dummies.Length; i++)
            {
                if (dummies[i] == null) continue;

                ChainedCartManager front = dummies[i].FrontCart;
                if (front == null) continue;

                Vector3 screen = cam.WorldToScreenPoint(front.transform.position + Vector3.up * worldHeight);
                if (screen.z <= 0f || !view.Contains(new Vector2(screen.x, screen.y))) continue;

                Vector2 centre = (Vector2)screen + screenOffsetPixels * scale;

                // Text after each rectangle: two rectangles in a row do not render (see HudShapes).
                HudShapes.DrawRoundedScreenRectangle(cam, depth, centre, tagSizePixels * scale, cornerRadiusPixels * scale, backgroundColor);
                HudShapes.DrawCenteredScreenText(cam, depth, centre, label, fontSizePixels * scale, textColor);
            }
        }
    }
}
