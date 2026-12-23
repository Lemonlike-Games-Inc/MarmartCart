using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Wind that streams over the leading cart during Speed Up, like the smoke in a
/// wind tunnel: lines start at the head of the cart, run along its slanted sides
/// and top to the back edge, and follow the chain behind it. A drift burst has a
/// lighter, shorter version in the colour of its level.
/// Lives on the Cart Feedback prefab and listens to LeadingCartFeedbackRelay.
///
/// The lines are laid along the path the chain drives on (SnakePathHistory), so
/// they bend with the carts. All lines are one mesh, built once per cart; the
/// script only updates the path, and the SpeedWind shader bends the mesh along it
/// and turns the lines to every camera.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class CartSpeedWind : MonoBehaviour
{
    [SerializeField] private CartBoostFxProfile profile;
    [SerializeField] private PlayerIdentityProfile identityProfile;

    [Tooltip("Only for the level colours of the drift burst.")]
    [SerializeField] private CartDriftSparkProfile colorProfile;

    // Outline of the leading cart around its root, in metres, measured on Cart_Geo. Seen from above it is a
    // trapezoid: narrow at the front, widest at the back edge.
    private const float CartHalfLength = 1.56f;
    private const float FrontHalfWidth = 0.7f;
    private const float RearHalfWidth = 1.25f;
    private const float FrontTop = 0.85f;
    private const float RearTop = 1.49f;

    // How softly the lines bend at the back edge.
    private const float BendRadius = 0.5f;

    // From cart to cart in the chain.
    private const float CartSpacing = 3.4f;

    // The part of a line that stays on the leading cart. The rest follows the chain.
    private const float HeadLength = 4.6f;
    private const int HeadPoints = 20;
    private const int TailPoints = 30;

    // Same number as in the SpeedWind shader.
    private const int PathPoints = 24;

    // The path is read this far apart, in metres. The first part right behind the cart is left out: there the
    // path and the cart point in different directions in a turn.
    private const float PathStep = 1f;
    private const float PathGap = 1.2f;

    private const int FirstLoosePoint = 2;
    private const int SmoothPasses = 3;

    // Metres of tail per second when the chain gets longer or shorter.
    private const float LengthSpeed = 20f;

    // Side lines: height. Top lines: place across the cart, -1 and 1 are its edges.
    private static readonly float[] SideHeights = { -1.25f, -0.6f, 0.05f, 0.7f };
    private static readonly float[] TopOffsets = { -0.7f, -0.35f, 0f, 0.35f, 0.7f };

    private static readonly int ColorId = Shader.PropertyToID("_WindColor");
    private static readonly int CoreId = Shader.PropertyToID("_WindCore");
    private static readonly int StreakId = Shader.PropertyToID("_WindStreak");
    private static readonly int LengthId = Shader.PropertyToID("_WindLength");
    private static readonly int PathId = Shader.PropertyToID("_WindPath");

    private LeadingCartFeedbackRelay relay;
    private Rigidbody cartBody;
    private SnakeCartManager snake;
    private SnakePathHistory chainPath;
    private MeshRenderer lines;
    private Mesh mesh;
    private MaterialPropertyBlock properties;
    private readonly Vector4[] path = new Vector4[PathPoints];
    private readonly Vector3[] rough = new Vector3[64];
    private Color playerColor;
    private Color color;
    private float strength;
    private float travelled;
    private float tailLength;

    private void Awake()
    {
        relay = GetComponentInParent<LeadingCartFeedbackRelay>();
        cartBody = GetComponentInParent<Rigidbody>();
        lines = GetComponent<MeshRenderer>();
        lines.enabled = false;

        if (relay == null || cartBody == null || profile == null || identityProfile == null || colorProfile == null)
        {
            Debug.LogError("[CartFeedback] Speed Wind: the relay, the cart Rigidbody or a profile is missing.", this);
            enabled = false;
            return;
        }

        properties = new MaterialPropertyBlock();
        mesh = BuildMesh();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    private void OnDisable()
    {
        strength = 0f;
        if (lines != null) lines.enabled = false;
    }

    private void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }

    // After the cart has moved, so the wind stays around it.
    private void LateUpdate()
    {
        bool fast = profile.showWind && (relay.IsSpeedingUp || (profile.alsoOnColaBoost && relay.IsColaBoostActive));
        float target = fast ? 1f : GetBurstStrength();
        if (target <= 0f && strength <= 0f) return;

        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f) return;

        if (snake == null && !FindChain()) return;

        if (fast) color = playerColor;
        else if (target > 0f) color = colorProfile.GetColors(relay.RunningBurstLevel).main;

        float chainLength = fast ? profile.windChainShare * snake.GetOwnedFollowerCount() * CartSpacing : 0f;
        float targetLength = Mathf.Max(profile.windMinLength, chainLength);

        if (!lines.enabled)
        {
            lines.enabled = true;
            tailLength = targetLength;
        }

        strength = Mathf.MoveTowards(strength, target, deltaTime / (target > strength ? profile.windFadeIn : profile.windFadeOut));
        tailLength = Mathf.MoveTowards(tailLength, targetLength, LengthSpeed * deltaTime);
        travelled += cartBody.linearVelocity.magnitude * profile.windSpeed * deltaTime;

        // The shader places the lines in the world; this only keeps the mesh bounds on the cart.
        transform.SetPositionAndRotation(cartBody.position, Quaternion.identity);
        UpdatePath();

        color.a = profile.windOpacity * strength;
        properties.SetColor(ColorId, color);
        properties.SetFloat(CoreId, 1f - profile.windPlayerEdge);
        properties.SetVector(StreakId, new Vector4(travelled / profile.windStreakSpacing, 1f / profile.windStreakSpacing, profile.windStreakLength, profile.windLineWidth));
        properties.SetVector(LengthId, new Vector4(tailLength, HeadLength + tailLength, 0f, 0f));
        properties.SetVectorArray(PathId, path);
        lines.SetPropertyBlock(properties);

        if (strength <= 0f) lines.enabled = false;
    }

    // The cart is put into its chain after Awake.
    private bool FindChain()
    {
        snake = GetComponentInParent<SnakeCartManager>();
        if (snake == null) return false;

        chainPath = snake.GetComponent<SnakePathHistory>();
        playerColor = identityProfile.GetColor(snake.GetPlayerId());
        return true;
    }

    // The root keeps the wind of a small burst visible.
    private float GetBurstStrength()
    {
        if (!profile.showBurstWind || !relay.IsDriftBursting) return 0f;
        return Mathf.Sqrt(profile.GetBurstShare(relay.RunningBurstLevel)) * profile.GetBurstFade(relay.DriftBurstProgress);
    }

    #region Path

    // Points from the head of the cart to the end of the wind, evenly spaced: along the leading cart, then on the
    // path of the chain.
    private void UpdatePath()
    {
        Vector3 center = cartBody.position;
        Vector3 forward = Vector3.ProjectOnPlane(cartBody.transform.forward, Vector3.up).normalized;
        float length = HeadLength + tailLength;

        int count = 0;
        rough[count++] = center + forward * CartHalfLength;
        rough[count++] = center;

        if (chainPath != null && chainPath.TryGetPositionAtProgress(chainPath.HeadProgress, out Vector3 last))
        {
            // Same height above the floor as on the cart.
            float lift = center.y - last.y;

            for (float behind = PathGap; behind < length + PathStep && count < rough.Length; behind += PathStep)
            {
                chainPath.TryGetPositionAtProgress(chainPath.HeadProgress - behind, out Vector3 point);
                Vector3 travel = last - point;
                last = point;

                // The air keeps some of its own way, so it swings wide in a turn and lags behind the carts.
                if (profile.windDrift > 0f) point += travel.normalized * (profile.windDrift * (1f - Mathf.Exp(-behind / (profile.windDrift * 2f))));

                point.y += lift;
                rough[count++] = point;
            }
        }
        else
        {
            rough[count++] = center - forward * length;
        }

        SpreadEvenly(count, length / (PathPoints - 1));

        // Rounds the corner between the cart and the path. The points on the cart stay.
        for (int pass = 0; pass < SmoothPasses; pass++)
        {
            Vector4 before = path[FirstLoosePoint - 1];

            for (int i = FirstLoosePoint; i < PathPoints - 1; i++)
            {
                Vector4 now = path[i];
                path[i] = (before + now * 2f + path[i + 1]) * 0.25f;
                before = now;
            }
        }
    }

    // The path grows in physics steps, but the cart moves every frame. Measuring from the cart keeps the tail steady.
    private void SpreadEvenly(int count, float step)
    {
        int segment = 0;
        float segmentStart = 0f;
        float segmentLength = Vector3.Distance(rough[0], rough[1]);

        for (int i = 0; i < PathPoints; i++)
        {
            float distance = i * step;

            while (distance > segmentStart + segmentLength && segment < count - 2)
            {
                segmentStart += segmentLength;
                segment++;
                segmentLength = Vector3.Distance(rough[segment], rough[segment + 1]);
            }

            float share = segmentLength > 0.0001f ? (distance - segmentStart) / segmentLength : 0f;
            path[i] = Vector3.LerpUnclamped(rough[segment], rough[segment + 1], share);
        }
    }

    #endregion

    #region Lines

    private Mesh BuildMesh()
    {
        List<Vector3> offsets = new List<Vector3>();
        List<Vector3> slopes = new List<Vector3>();
        List<Vector4> data = new List<Vector4>();
        List<int> triangles = new List<int>();
        int line = 0;

        foreach (float height in SideHeights)
        {
            AddLine(true, height, 1f, line++, offsets, slopes, data, triangles);
            AddLine(true, height, -1f, line++, offsets, slopes, data, triangles);
        }

        foreach (float offset in TopOffsets) AddLine(false, offset, 1f, line++, offsets, slopes, data, triangles);

        Mesh built = new Mesh { name = "Speed Wind Lines" };
        built.SetVertices(offsets);
        built.SetNormals(slopes);
        built.SetUVs(0, data);
        built.SetTriangles(triangles, 0);

        // The shader moves every vertex. Long chains reach far, so leave room.
        built.bounds = new Bounds(Vector3.zero, Vector3.one * 160f);
        return built;
    }

    // Sideways and up from the path, at this many metres behind the head of the cart.
    private Vector2 GetOffset(bool isSide, float place, float side, float distance)
    {
        // 1 at the front edge, falling evenly to 0 at the back edge, then 0: straight along the cart, straight behind it.
        float toRear = CartHalfLength * 2f - distance;
        float front = 0.5f * (toRear + Mathf.Sqrt(toRear * toRear + BendRadius * BendRadius)) / (CartHalfLength * 2f);
        float width = Mathf.LerpUnclamped(RearHalfWidth, FrontHalfWidth, front);

        if (isSide) return new Vector2(side * (width + profile.windGap), place);

        return new Vector2(place * width, Mathf.LerpUnclamped(RearTop, FrontTop, front) + profile.windGap);
    }

    // Two vertices per point. Position: sideways and up from the path. Normal: how fast those change per metre.
    // Data: side of the line (-1 or 1), metres on the cart, share of the tail, random number of the line.
    private void AddLine(bool isSide, float place, float side, int line, List<Vector3> offsets, List<Vector3> slopes, List<Vector4> data, List<int> triangles)
    {
        int first = offsets.Count;
        int points = HeadPoints + TailPoints;
        float random = Mathf.Repeat(line * 0.618f, 1f);

        for (int i = 0; i < points; i++)
        {
            float head = Mathf.Min(1f, i / (HeadPoints - 1f)) * HeadLength;
            float tail = Mathf.Max(0f, (i - HeadPoints + 1f) / TailPoints);

            // The shape settles soon after the cart, so the length of the tail does not matter here.
            float distance = head + tail * 10f;
            Vector2 offset = GetOffset(isSide, place, side, distance);
            Vector2 slope = (GetOffset(isSide, place, side, distance + 0.05f) - GetOffset(isSide, place, side, distance - 0.05f)) / 0.1f;

            for (int edge = -1; edge <= 1; edge += 2)
            {
                offsets.Add(offset);
                slopes.Add(slope);
                data.Add(new Vector4(edge, head, tail, random));
            }

            if (i == 0) continue;

            int v = first + i * 2;
            triangles.Add(v - 2); triangles.Add(v - 1); triangles.Add(v);
            triangles.Add(v - 1); triangles.Add(v + 1); triangles.Add(v);
        }
    }

    #endregion
}
