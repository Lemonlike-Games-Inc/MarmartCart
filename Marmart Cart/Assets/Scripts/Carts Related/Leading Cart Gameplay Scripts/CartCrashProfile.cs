using UnityEngine;

/// <summary>
/// Tuning for the crash effect: the leading cart's knock-back and how its chain
/// flies apart. Presentation of the crash only; the crash rules live on
/// LeadingCartBattleController. Definitions only, shared by every player.
/// </summary>
[CreateAssetMenu(
    fileName = "CartCrashProfile",
    menuName = "Scriptable Objects/Cart Crash Profile"
)]
public class CartCrashProfile : ScriptableObject
{
    [Header("Toggle")]
    [Tooltip(
        "On = the new crash. Off = the old crash (long knock-back, weak random push, loose carts pass through each other). " +
        "Can be switched during Play; the next crash uses it."
    )]
    public bool enableNewCrash = true;

    [Header("Crash Power")]
    [Tooltip("On = faster crashes hit harder. Off = every crash has power 1.")]
    public bool scaleWithImpactSpeed = true;

    [Tooltip(
        "Crash power (up) by impact speed in m/s (right). Power multiplies the knock-back, shove, side kick, hop and spin below, " +
        "so 1 = exactly the numbers below. Normal driving is 20 m/s, Speed Up 25, head-on 40 or more (both speeds count)."
    )]
    public AnimationCurve powerByImpactSpeed = new AnimationCurve(
        new Keyframe(0f, 0.1f, 0.015f, 0.015f),
        new Keyframe(10f, 0.35f, 0.045f, 0.045f),
        new Keyframe(20f, 1f, 0.058f, 0.058f),
        new Keyframe(25f, 1.25f, 0.04f, 0.04f),
        new Keyframe(40f, 1.7f, 0.02f, 0.02f)
    );

    [Header("Leading Cart Knock-Back")]
    [Tooltip("Speed at which the leading cart is thrown back, in m/s.")]
    [Min(0f)]
    public float knockbackSpeed = 16f;

    [Tooltip("About how far the leading cart travels back before it stops, in metres.")]
    [Min(0.1f)]
    public float knockbackDistance = 8f;

    [Header("Energy Down The Chain")]
    [Tooltip("Speed at which the leading cart shoves the first cart behind it, in m/s. The shove travels down the chain.")]
    [Min(0f)]
    public float shoveSpeed = 16f;

    [Tooltip(
        "Share of the crash energy each cart passes on to the one behind it. " +
        "Lower = only the front carts fly and the tail keeps its shape. 1 = every cart is hit equally hard."
    )]
    [Range(0f, 1f)]
    public float energyPassedOn = 0.85f;

    [Tooltip("How different the carts are from each other. 0 = all get the same hit, 1 = some barely move and some fly twice as hard.")]
    [Range(0f, 1f)]
    public float cartVariation = 0.5f;

    [Header("Chain Wave")]
    [Tooltip("Seconds between one cart popping off and the next one behind it. 0 = all at once.")]
    [Min(0f)]
    public float waveDelayPerCart = 0.02f;

    [Tooltip("How much of the chain's forward speed each cart keeps when it pops off. 0 = none, 1 = all.")]
    [Range(0f, 1f)]
    public float speedKept = 0.25f;

    [Tooltip("Sideways speed of the pop, in m/s (random between the two), to a random side. Fades with the energy.")]
    public Vector2 sideKickSpeed = new Vector2(0f, 8f);

    [Tooltip("Height of the hop, in metres (random between the two). Fades with the energy. 0 = no hop.")]
    public Vector2 hopHeight = new Vector2(0.6f, 1.2f);

    [Tooltip("Spin of the pop, in degrees per second (random between the two). Fades with the energy.")]
    public Vector2 spinSpeed = new Vector2(170f, 400f);

    [Tooltip("Gravity while a cart hops. Higher = snappier landing.")]
    [Min(1f)]
    public float hopGravity = 26f;

    [Tooltip("Fastest a popped cart may fly, in m/s (rises with crash power above 1). Keep it above Knockback Speed, or the leading cart cannot push the carts it hits.")]
    [Min(0f)]
    public float maxFlySpeed = 18f;

    [Tooltip(
        "Farthest a popped cart may end up from where it left the chain, in metres (rises with crash power above 1). " +
        "Only carts that would go farther brake harder, in the air too; all others are untouched. 0 = no limit."
    )]
    [Min(0f)]
    public float maxScatterDistance = 11f;

    [Header("Loose Carts")]
    [Tooltip("How quickly loose carts roll to a stop. Higher = shorter slide. 0 = they glide on.")]
    [Min(0f)]
    public float rollBrake = 2.6f;

    [Tooltip("How quickly the spin fades.")]
    [Min(0f)]
    public float spinBrake = 2f;

    [Tooltip("How fast overlapping loose carts slide apart, in m/s.")]
    [Min(0.1f)]
    public float separationSpeed = 3f;

    [Tooltip("How much loose carts bounce off each other.")]
    [Range(0f, 1f)]
    public float bounciness = 0.2f;

    public float GetPower(float impactSpeed)
    {
        if (!scaleWithImpactSpeed || powerByImpactSpeed == null || powerByImpactSpeed.length == 0) return 1f;

        return Mathf.Max(0f, powerByImpactSpeed.Evaluate(impactSpeed));
    }
}
