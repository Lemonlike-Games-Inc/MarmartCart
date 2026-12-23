using UnityEngine;

/// <summary>
/// Sparks on the two rear wheels while drifting, heating up with the burst
/// level, and a ring on both wheels at each new level and (optional) when
/// letting go into a burst.
/// Lives on the Cart Feedback prefab and listens to LeadingCartFeedbackRelay.
///
/// One emitter per wheel, always running, so the sparks come out evenly along
/// the path of the wheel. Materials are shared by all players, and nothing is
/// created or destroyed in play.
/// </summary>
[DisallowMultipleComponent]
public class CartDriftSparks : MonoBehaviour
{
    [SerializeField] private CartDriftSparkProfile profile;

    [Header("Particle Systems")]
    [Tooltip("Sparks that fly off the rear left wheel. World space.")]
    [SerializeField] private ParticleSystem leftSparks;

    [Tooltip("Sparks that fly off the rear right wheel. World space.")]
    [SerializeField] private ParticleSystem rightSparks;

    [Tooltip("Rings flat on the floor. Local space; this object follows the rear axle, so they stay on the wheels.")]
    [SerializeField] private ParticleSystem rings;

    // Sparks fly backwards, away from the cart and a little up.
    private const float SparkOut = 1f;
    private const float SparkUp = 0.5f;

    // Above the axle: the camera looks down, so lower sparks end up behind the wheel.
    private const float SparkHeight = 0.2f;

    // Seconds of travel ahead of the wheel. Sparks fall behind at once, so without this the front of the wheel stays bare.
    private const float SparkLead = 0.02f;

    // The colour moves in steps, so it is not rebuilt every frame.
    private const float ColorSteps = 20f;

    private static readonly int DotSizeId = Shader.PropertyToID("_DotSize");
    private static readonly int HaloId = Shader.PropertyToID("_Halo");
    private static readonly int HotCenterId = Shader.PropertyToID("_HotCenter");

    private LeadingCartFeedbackRelay relay;
    private Rigidbody cartBody;
    private ParticleSystemRenderer leftRenderer;
    private ParticleSystemRenderer rightRenderer;
    private MaterialPropertyBlock glowProperties;

    // What the emitters are set to now. Level -1 = no sparks.
    private int sparkLevel = -1;
    private int sparkColorStep = -1;
    private CartDriftSide sparkSide;

    private readonly Gradient sparkGradient = new Gradient();
    private readonly GradientColorKey[] sparkColorKeys = new GradientColorKey[2];
    private readonly GradientAlphaKey[] sparkAlphaKeys = { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) };

    private void Awake()
    {
        relay = GetComponentInParent<LeadingCartFeedbackRelay>();
        cartBody = GetComponentInParent<Rigidbody>();

        if (relay == null || cartBody == null || profile == null || leftSparks == null || rightSparks == null || rings == null ||
            relay.RearLeftWheel == null || relay.RearRightWheel == null)
        {
            Debug.LogError("[CartFeedback] Drift Sparks: the relay, its rear wheels, the cart Rigidbody, the profile or a particle system is missing.", this);
            enabled = false;
            return;
        }

        leftRenderer = leftSparks.GetComponent<ParticleSystemRenderer>();
        rightRenderer = rightSparks.GetComponent<ParticleSystemRenderer>();
        glowProperties = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        if (relay == null) return;

        relay.DriftLevelReached += HandleLevelReached;
        relay.DriftBurstStarted += HandleBurstStarted;

        // A stopped system ignores Emit.
        leftSparks.Play(false);
        rightSparks.Play(false);
        rings.Play(false);
    }

    private void OnDisable()
    {
        if (relay == null) return;

        relay.DriftLevelReached -= HandleLevelReached;
        relay.DriftBurstStarted -= HandleBurstStarted;
        StopSparks();
    }

    // After the cart has moved, so everything sits on the wheels.
    private void LateUpdate()
    {
        if (rings.particleCount > 0) FollowRearAxle();

        // On the frame of the release the drift is still on, but its level is already gone.
        if (relay.IsDrifting && !relay.IsDriftBursting && profile.showSparks) UpdateSparks();
        else StopSparks();
    }

    // From the left to the right wheel. The cart model turns further than the cart itself in a drift, so this comes from the wheels.
    private Vector3 GetAxle()
    {
        return Vector3.ProjectOnPlane(relay.RearRightWheel.position - relay.RearLeftWheel.position, Vector3.up).normalized;
    }

    #region Sparks

    private void UpdateSparks()
    {
        Vector3 axle = GetAxle();
        Vector3 back = Vector3.Cross(Vector3.up, axle);
        Vector3 velocity = cartBody.linearVelocity;

        PlaceSparks(leftSparks, relay.RearLeftWheel, -axle, back, velocity);
        PlaceSparks(rightSparks, relay.RearRightWheel, axle, back, velocity);

        int level = relay.DriftBurstLevel;
        int colorStep = Mathf.FloorToInt(relay.DriftLevelProgress * ColorSteps);
        CartDriftSide side = relay.DriftSide;

        bool newLevel = level != sparkLevel;
        if (!newLevel && colorStep == sparkColorStep && side == sparkSide) return;

        if (newLevel)
        {
            BuildGlow();
            SetSparkLook(leftSparks, leftRenderer, level);
            SetSparkLook(rightSparks, rightRenderer, level);
        }

        if (newLevel || side != sparkSide) SetSparkRates(level, side);
        if (newLevel || colorStep != sparkColorStep) SetSparkColor(level, colorStep / ColorSteps);

        sparkLevel = level;
        sparkColorStep = colorStep;
        sparkSide = side;
    }

    // Sparks already in the air burn out by themselves.
    private void StopSparks()
    {
        if (sparkLevel < 0) return;

        sparkLevel = -1;
        SetRate(leftSparks, 0f);
        SetRate(rightSparks, 0f);
    }

    private void PlaceSparks(ParticleSystem system, Transform wheel, Vector3 outward, Vector3 back, Vector3 velocity)
    {
        Vector3 position = wheel.position + velocity * SparkLead + outward * profile.sparkOffset + Vector3.up * SparkHeight;
        system.transform.SetPositionAndRotation(position, Quaternion.LookRotation(back + outward * SparkOut + Vector3.up * SparkUp));

        ParticleSystem.MainModule main = system.main;
        main.emitterVelocity = velocity;
    }

    // Every spark takes a random point of this gradient.
    private void SetSparkColor(int level, float progress)
    {
        DriftSparkColors colors = profile.GetColors(level, progress);
        sparkColorKeys[0] = new GradientColorKey(colors.main, 0f);
        sparkColorKeys[1] = new GradientColorKey(colors.mix, 1f);
        sparkGradient.SetKeys(sparkColorKeys, sparkAlphaKeys);

        ParticleSystem.MinMaxGradient color = new ParticleSystem.MinMaxGradient(sparkGradient) { mode = ParticleSystemGradientMode.RandomColor };
        ParticleSystem.MainModule left = leftSparks.main;
        ParticleSystem.MainModule right = rightSparks.main;
        left.startColor = color;
        right.startColor = color;
    }

    // The weight goes to the wheel outside the turn: the right one in a left drift.
    private void SetSparkRates(int level, CartDriftSide side)
    {
        float outside = profile.sparksPerSecond * profile.GetScale(level) * 2f / (1f + profile.insideWheelShare);
        float inside = outside * profile.insideWheelShare;
        bool turnsLeft = side == CartDriftSide.Left;

        SetRate(leftSparks, turnsLeft ? inside : outside);
        SetRate(rightSparks, turnsLeft ? outside : inside);
    }

    private static void SetRate(ParticleSystem system, float perSecond)
    {
        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = perSecond;
    }

    private void SetSparkLook(ParticleSystem system, ParticleSystemRenderer dots, int level)
    {
        dots.SetPropertyBlock(glowProperties);

        float size = profile.GetSparkSize(level) * SpriteScale;
        ParticleSystem.MainModule main = system.main;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startSpeed = new ParticleSystem.MinMaxCurve(profile.sparkSpeed * 0.3f, profile.sparkSpeed);

        ParticleSystem.ShapeModule shape = system.shape;
        shape.angle = profile.sparkSpread;
        shape.radius = profile.sparkArea;

        ParticleSystem.InheritVelocityModule carry = system.inheritVelocity;
        carry.curve = profile.sparkCarry;
    }

    // The halo needs a bigger sprite around the same dot.
    private float SpriteScale => profile.glowSparks ? Mathf.Max(1f, profile.glowSize) : 1f;

    // On the renderers, not on the shared material, so playing never changes the asset.
    private void BuildGlow()
    {
        bool glow = profile.glowSparks;
        glowProperties.SetFloat(DotSizeId, 1f / SpriteScale);
        glowProperties.SetFloat(HaloId, glow ? profile.glowStrength : 0f);
        glowProperties.SetFloat(HotCenterId, glow ? profile.hotCenter : 0f);
    }

    #endregion

    #region Rings

    private void HandleLevelReached(int level)
    {
        if (profile.showLevelRing) EmitRings(level, profile.levelRingSize);
    }

    private void HandleBurstStarted(int level)
    {
        if (profile.showBurstRing) EmitRings(level, profile.burstRingSize);
    }

    // The cart body keeps turning after a release, and the rings have to turn with it.
    private void FollowRearAxle()
    {
        Vector3 forward = Vector3.Cross(GetAxle(), Vector3.up);
        if (forward == Vector3.zero) return;

        Vector3 middle = (relay.RearLeftWheel.position + relay.RearRightWheel.position) * 0.5f;
        rings.transform.SetPositionAndRotation(middle, Quaternion.LookRotation(forward));
    }

    private void EmitRings(int level, float size)
    {
        if (size <= 0f) return;

        FollowRearAxle();
        Color color = profile.GetColors(level).main;
        size *= profile.GetScale(level);

        EmitRing(relay.RearLeftWheel, color, size);
        EmitRing(relay.RearRightWheel, color, size);
    }

    private void EmitRing(Transform wheel, Color color, float size)
    {
        // Local-space particles ignore the scale of the cart, so InverseTransformPoint would pull them to its middle.
        Transform space = rings.transform;

        rings.Emit(new ParticleSystem.EmitParams
        {
            position = Quaternion.Inverse(space.rotation) * (wheel.position - space.position),
            velocity = Vector3.zero,
            startColor = color,
            startSize = size
        }, 1);
    }

    #endregion
}
