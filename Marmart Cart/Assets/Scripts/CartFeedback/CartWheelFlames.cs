using UnityEngine;

/// <summary>
/// A flame on each rear wheel. In a drift burst it has the colour of the burst
/// level, pops when the burst kicks in and shrinks away with it. In Speed Up it
/// has the player's colour and burns for as long as Speed Up is held.
/// Lives on the Cart Feedback prefab and listens to LeadingCartFeedbackRelay.
///
/// Each flame is one quad; the DriftFlame shader draws the fire and turns it to
/// every camera, so it looks right in all split-screen views.
/// </summary>
[DisallowMultipleComponent]
public class CartWheelFlames : MonoBehaviour
{
    [SerializeField] private CartBoostFxProfile profile;

    [Tooltip("Only for the level colours, so the burst flame matches the drift sparks.")]
    [SerializeField] private CartDriftSparkProfile colorProfile;

    [Tooltip("The player colours, for the Speed Up flame.")]
    [SerializeField] private PlayerIdentityProfile identityProfile;

    [SerializeField] private MeshRenderer leftFlame;
    [SerializeField] private MeshRenderer rightFlame;

    private const float FlameUp = 0.12f;
    private const float FlameHeight = 0.1f;
    private const float PopTime = 0.12f;

    // Shares per second when a flame goes out: a burst cut short, or Speed Up let go.
    private const float CutSpeed = 8f;

    // How much lighter the second tone and the middle of a Speed Up flame are than the player's colour.
    private const float SpeedupMixLight = 0.4f;
    private const float SpeedupHotLight = 0.9f;

    private static readonly Color BurstHotColor = new Color(1f, 0.96f, 0.78f);

    // The shader moves the vertices, so Unity cannot work out where the flame is.
    private static readonly Bounds FlameBounds = new Bounds(Vector3.zero, Vector3.one * 10f);

    private static readonly int SizeId = Shader.PropertyToID("_FlameSize");
    private static readonly int ColorId = Shader.PropertyToID("_FlameColor");
    private static readonly int MixId = Shader.PropertyToID("_FlameMix");
    private static readonly int HotId = Shader.PropertyToID("_HotColor");
    private static readonly int PhaseId = Shader.PropertyToID("_FlamePhase");

    private LeadingCartFeedbackRelay relay;
    private MaterialPropertyBlock properties;
    private bool isSpeedup;
    private float fullLength;
    private float strength;
    private float age;
    private float phase;

    private void Awake()
    {
        relay = GetComponentInParent<LeadingCartFeedbackRelay>();

        if (relay == null || profile == null || colorProfile == null || identityProfile == null || leftFlame == null || rightFlame == null ||
            relay.RearLeftWheel == null || relay.RearRightWheel == null)
        {
            Debug.LogError("[CartFeedback] Wheel Flames: the relay, its rear wheels, a profile or a flame is missing.", this);
            enabled = false;
            return;
        }

        properties = new MaterialPropertyBlock();
        leftFlame.localBounds = FlameBounds;
        rightFlame.localBounds = FlameBounds;
        Show(false);
    }

    private void OnEnable()
    {
        if (relay != null) relay.DriftBurstStarted += HandleBurstStarted;
    }

    private void OnDisable()
    {
        if (relay != null) relay.DriftBurstStarted -= HandleBurstStarted;
        isSpeedup = false;
        strength = 0f;
        Show(false);
    }

    private void HandleBurstStarted(int level)
    {
        if (!profile.showBurstFlames) return;

        DriftSparkColors colors = colorProfile.GetColors(level);
        isSpeedup = false;
        Ignite(profile.GetFlameLength(level), colors.main, colors.mix, BurstHotColor);
    }

    private void IgniteSpeedup()
    {
        Color color = identityProfile.GetColor(relay.PlayerIndex);
        isSpeedup = true;
        Ignite(profile.speedupFlameLength, color, Color.Lerp(color, Color.white, SpeedupMixLight), Color.Lerp(color, Color.white, SpeedupHotLight));
    }

    private void Ignite(float length, Color color, Color mix, Color hot)
    {
        fullLength = length;
        strength = 1f;
        age = 0f;

        properties.SetColor(ColorId, color);
        properties.SetColor(MixId, mix);
        properties.SetColor(HotId, hot);
        Show(true);
    }

    // After the cart has moved, so the flames sit on the wheels.
    private void LateUpdate()
    {
        bool speedup = profile.showSpeedupFlames && (relay.IsSpeedingUp || (profile.alsoOnColaBoost && relay.IsColaBoostActive));

        // Also relights a flame that is still going out after a short tap.
        if (speedup && (!isSpeedup || strength < 1f)) IgniteSpeedup();
        if (strength <= 0f) return;

        float deltaTime = Time.deltaTime;
        age += deltaTime;
        phase += deltaTime * profile.flameSpeed;

        if (!speedup)
        {
            strength = relay.IsDriftBursting && !isSpeedup
                ? profile.GetBurstFade(relay.DriftBurstProgress)
                : strength - CutSpeed * deltaTime;
        }

        if (strength <= 0f)
        {
            strength = 0f;
            Show(false);
            return;
        }

        float pop = 1f + profile.flamePop * Mathf.Clamp01(1f - age / PopTime);
        float length = fullLength * strength * pop;
        float width = fullLength * profile.flameWidth * Mathf.Sqrt(strength);

        Vector3 axle = Vector3.ProjectOnPlane(relay.RearRightWheel.position - relay.RearLeftWheel.position, Vector3.up).normalized;
        Vector3 back = Vector3.Cross(Vector3.up, axle);

        DrawFlame(leftFlame, relay.RearLeftWheel, back - axle * profile.flameOut, length, width, 0f);
        DrawFlame(rightFlame, relay.RearRightWheel, back + axle * profile.flameOut, length, width, 17f);
    }

    private void DrawFlame(MeshRenderer flame, Transform wheel, Vector3 direction, float length, float width, float offset)
    {
        flame.transform.SetPositionAndRotation(
            wheel.position + Vector3.up * FlameHeight,
            Quaternion.LookRotation(direction + Vector3.up * FlameUp));

        properties.SetVector(SizeId, new Vector4(length, width, 0f, 0f));
        properties.SetFloat(PhaseId, phase + offset);
        flame.SetPropertyBlock(properties);
    }

    private void Show(bool visible)
    {
        if (leftFlame != null) leftFlame.enabled = visible;
        if (rightFlame != null) rightFlame.enabled = visible;
    }
}
