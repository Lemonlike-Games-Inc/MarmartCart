using Shapes;
using UnityEngine;

/// <summary>
/// Scene-level Shapes drawer: a floating label above the gate at the end of
/// the section each player is in. It names what comes next, "SECTION 4 / 8"
/// and that section's headline, so the player sees the next guidebook page
/// coming. Dim while the gate is closed, lit once it opens, gone when the
/// next section starts. The page itself repeats the same two lines.
/// Sizes are 1920x1080 reference pixels times the UI scale and the 2P/4P factor.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialGateLabelRenderer : ImmediateModeShapeDrawer
{
    [Tooltip("{0} is the next section's number, {1} the number of sections.")]
    [SerializeField] private string sectionFormat = "SECTION {0} / {1}";

    [Header("Look")]
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.92f);
    [SerializeField] private Color sectionColor = new Color(1f, 1f, 1f, 0.8f);
    [SerializeField] private Color headlineColor = new Color(1f, 0.85f, 0.3f, 1f);

    [Tooltip("How strong the whole label is while the gate is still closed (1 = same as open).")]
    [Range(0f, 1f)]
    [SerializeField] private float closedStrength = 0.6f;

    [Tooltip("Shapes text sizes, on the same scale as the other HUD labels: about 11 per screen pixel of letter height.")]
    [Min(1f)]
    [SerializeField] private float sectionFontSizePixels = 160f;
    [Min(1f)]
    [SerializeField] private float headlineFontSizePixels = 230f;

    [Tooltip("Box width per letter of the longer line, as a share of that line's font size. The HUD font has one width for every letter.")]
    [Min(0.001f)]
    [SerializeField] private float letterWidthFactor = 0.052f;

    [SerializeField] private Vector2 paddingPixels = new Vector2(16f, 10f);
    [Min(0f)]
    [SerializeField] private float lineHeightPixels = 26f;
    [Min(0f)]
    [SerializeField] private float cornerRadiusPixels = 12f;

    [Header("Placement")]
    [Tooltip("Height above the gate's centre that the label hangs from, in world units.")]
    [SerializeField] private float worldHeight = 4f;

    [SerializeField] private Vector2 screenOffsetPixels = new Vector2(0f, 30f);

    [Header("Scale")]
    [Min(0.1f)]
    [SerializeField] private float twoPlayerScale = 1f;
    [Min(0.1f)]
    [SerializeField] private float fourPlayerScale = 0.7f;

    // Same depth values as the other-player marker.
    private const float NearCameraRenderDistance = 0.5f;
    private const float NearClipSafetyPadding = 0.03f;

    private TutorialCourse[] courses;

    // The section line is rebuilt only when its numbers change.
    private string[] sectionTexts;
    private int[] sectionTextKeys;

    private void Awake()
    {
        courses = FindObjectsByType<TutorialCourse>(FindObjectsSortMode.None);
        sectionTexts = new string[courses.Length];
        sectionTextKeys = new int[courses.Length];
    }

    public override void DrawShapes(Camera cam)
    {
        if (cam == null || courses == null || courses.Length == 0) return;
        if (!HudShapes.TryGetViewPlayer(cam, out _)) return;

        float scale = HudShapes.Scale(HudShapes.ViewCount() > 2 ? fourPlayerScale : twoPlayerScale);
        float depth = HudShapes.RenderDepth(cam, NearCameraRenderDistance, NearClipSafetyPadding);
        Rect view = cam.pixelRect;

        // A later pass than the cart's own HUD rings, so the rings do not cut through the text.
        using (Draw.Command(cam, HudShapes.AboveDarknessPass))
        {
            HudShapes.ApplyHudDrawState();

            for (int i = 0; i < courses.Length; i++)
            {
                TutorialCourse course = courses[i];
                if (course == null || !course.IsRunning) continue;

                int current = course.LastStartedIndex;
                TutorialSection section = course.GetSection(current);
                TutorialSection next = course.GetSection(current + 1);

                // Nothing ahead, or the player is already in it.
                if (section == null || next == null || next.HasStarted) continue;

                TutorialSectionGate gate = section.Gate;
                if (gate == null) continue;

                Vector3 screen = cam.WorldToScreenPoint(gate.transform.position + Vector3.up * worldHeight);
                if (screen.z <= 0f || !view.Contains(new Vector2(screen.x, screen.y))) continue;

                string sectionText = SectionText(i, current + 2, course.SectionCount);
                string headline = next.Headline;
                float strength = gate.IsOpen ? 1f : closedStrength;

                float width = Mathf.Max(
                    sectionText.Length * sectionFontSizePixels,
                    headline.Length * headlineFontSizePixels) * letterWidthFactor + paddingPixels.x * 2f;

                float height = lineHeightPixels * 2f + paddingPixels.y * 2f;
                Vector2 centre = (Vector2)screen + screenOffsetPixels * scale;
                Vector2 lineOffset = new Vector2(0f, lineHeightPixels * 0.5f * scale);

                // Text after the rectangle: two rectangles in a row do not render (see HudShapes).
                HudShapes.DrawRoundedScreenRectangle(
                    cam, depth, centre, new Vector2(width, height) * scale, cornerRadiusPixels * scale, Faded(backgroundColor, strength));
                HudShapes.DrawCenteredScreenText(
                    cam, depth, centre + lineOffset, sectionText, sectionFontSizePixels * scale, Faded(sectionColor, strength));
                HudShapes.DrawCenteredScreenText(
                    cam, depth, centre - lineOffset, headline, headlineFontSizePixels * scale, Faded(headlineColor, strength));
            }
        }
    }

    private string SectionText(int courseSlot, int number, int total)
    {
        int key = number * 100 + total;

        if (sectionTexts[courseSlot] == null || sectionTextKeys[courseSlot] != key)
        {
            sectionTextKeys[courseSlot] = key;
            sectionTexts[courseSlot] = string.Format(sectionFormat, number, total);
        }

        return sectionTexts[courseSlot];
    }

    private static Color Faded(Color color, float strength)
    {
        color.a *= strength;
        return color;
    }
}
