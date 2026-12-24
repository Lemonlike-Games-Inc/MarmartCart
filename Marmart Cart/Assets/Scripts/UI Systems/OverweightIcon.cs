using System;
using Shapes;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The overweight icon: a disc with a shopping cart that carries a weight, and
/// one to three arrows for how much slower the player is. Its rim looks like the
/// background of the Hype ring next to it.
/// PlayerWorldHUDRenderer decides when and where it shows.
///
/// All positions below are in radii of the disc inside the rim, around its center.
/// </summary>
public sealed class OverweightIcon : IDisposable
{
    private const float CartThickness = 0.11f;

    // Handle, then the basket.
    private static readonly Vector2[] CartLines =
    {
        new Vector2(-0.80f, 0.20f), new Vector2(-0.64f, 0.20f),
        new Vector2(-0.64f, 0.20f), new Vector2(-0.42f, -0.40f),
        new Vector2(-0.55f, -0.02f), new Vector2(0.40f, -0.02f),
        new Vector2(0.40f, -0.02f), new Vector2(0.30f, -0.40f),
        new Vector2(0.30f, -0.40f), new Vector2(-0.42f, -0.40f)
    };

    private static readonly Vector2 LeftWheel = new Vector2(-0.28f, -0.60f);
    private static readonly Vector2 RightWheel = new Vector2(0.17f, -0.60f);
    private const float WheelRadius = 0.10f;

    private static readonly Vector2 WeightRing = new Vector2(-0.06f, 0.53f);
    private const float WeightRingRadius = 0.10f;
    private const float WeightRingThickness = 0.08f;

    private const float ArrowX = 0.68f;
    private const float ArrowsCenterY = -0.05f;
    private const float ArrowHalfWidth = 0.13f;
    private const float ArrowSpacing = 0.25f;

    private PolygonPath weightBody;

    /// <summary>Sizes in screen pixels; the outer radius includes the rim. Level = number of arrows.</summary>
    public void Draw(
        Camera cam, RenderPassEvent pass, float depth, Vector2 center, float outerRadius, float rim, int level,
        Color rimColor, Color discColor, Color inkColor)
    {
        float radius = Mathf.Max(0f, outerRadius - rim);
        Quaternion rotation = cam.transform.rotation;
        Vector3 At(Vector2 point) => HudShapes.ScreenToWorld(cam, center + point * radius, depth);

        // Two rings or two discs in a row in one command are merged into one batch that does not render in this
        // project (see HudShapes.DrawRoundedScreenRectangle). So each disc here has its own command, and the
        // wheels have the arrows between them.
        using (Shapes.Draw.Command(cam, pass))
        {
            HudShapes.ApplyHudDrawState();
            Shapes.Draw.Disc(At(Vector2.zero), rotation, outerRadius, rimColor);
        }

        using (Shapes.Draw.Command(cam, pass))
        {
            HudShapes.ApplyHudDrawState();
            Shapes.Draw.Disc(At(Vector2.zero), rotation, radius, discColor);
        }

        using (Shapes.Draw.Command(cam, pass))
        {
            HudShapes.ApplyHudDrawState();

            for (int i = 0; i < CartLines.Length; i += 2)
            {
                Shapes.Draw.Line(At(CartLines[i]), At(CartLines[i + 1]), CartThickness * radius, inkColor);
            }

            Shapes.Draw.Ring(At(WeightRing), rotation, WeightRingRadius * radius, WeightRingThickness * radius, inkColor);
            Shapes.Draw.Disc(At(LeftWheel), rotation, WheelRadius * radius, inkColor);

            for (int i = 0; i < level; i++)
            {
                float y = ArrowsCenterY + ((level - 1) * 0.5f - i) * ArrowSpacing;
                Vector2 tip = new Vector2(ArrowX, y - ArrowHalfWidth * 0.5f);
                Shapes.Draw.Line(At(tip + new Vector2(-ArrowHalfWidth, ArrowHalfWidth)), At(tip), CartThickness * radius, inkColor);
                Shapes.Draw.Line(At(tip + new Vector2(ArrowHalfWidth, ArrowHalfWidth)), At(tip), CartThickness * radius, inkColor);
            }

            Shapes.Draw.Disc(At(RightWheel), rotation, WheelRadius * radius, inkColor);
        }

        using (Shapes.Draw.Command(cam, pass))
        {
            HudShapes.ApplyHudDrawState();
            Vector3 origin = At(Vector2.zero);
            float unit = Vector3.Distance(origin, At(Vector2.right));
            Shapes.Draw.Matrix = Matrix4x4.TRS(origin, rotation, Vector3.one * unit);
            Shapes.Draw.Polygon(GetWeightBody(), inkColor);
        }
    }

    public void Dispose()
    {
        weightBody?.Dispose();
        weightBody = null;
    }

    private PolygonPath GetWeightBody()
    {
        if (weightBody != null) return weightBody;

        weightBody = new PolygonPath();
        weightBody.AddPoint(-0.28f, 0.45f);
        weightBody.AddPoint(0.16f, 0.45f);
        weightBody.AddPoint(0.27f, 0.05f);
        weightBody.AddPoint(-0.39f, 0.05f);
        return weightBody;
    }
}
