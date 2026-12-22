using UnityEngine;

/// <summary>
/// Tuning for the faster reverse out of a stall, with or without a chain.
/// Definitions only, shared by every player.
/// </summary>
[CreateAssetMenu(
    fileName = "CartReverseProfile",
    menuName = "Scriptable Objects/Cart Reverse Profile"
)]
public class CartReverseProfile : ScriptableObject
{
    [Header("Toggle")]
    [Tooltip(
        "On = the faster reverse below. Off = the VGX reverse, with the numbers on SnakeMoveBackwardController (Chain of Carts Base). " +
        "Can be switched during Play; the next reverse uses it."
    )]
    public bool enableFasterReverse = true;

    [Header("Motion")]
    [Tooltip("How far the cart backs up, in metres. With a chain, this is how far the tail travels.")]
    [Min(0.1f)]
    public float distance = 8f;

    [Tooltip("Seconds the whole reverse takes. The player drives again right after.")]
    [Min(0.05f)]
    public float duration = 0.65f;

    [Tooltip("Part of the distance covered (up, 0 to 1) by part of the time (right, 0 to 1). Steep = fast. It must end at 1.")]
    public AnimationCurve motion = new AnimationCurve(
        new Keyframe(0f, 0f, 1.2f, 1.2f),
        new Keyframe(0.3f, 0.45f, 1.7f, 1.7f),
        new Keyframe(1f, 1f, 0.3f, 0.3f)
    );

    [Header("Early Press")]
    [Tooltip(
        "A press on B this many seconds before the game notices the cart is stuck still counts: " +
        "the reverse starts as soon as it does. 0 = early presses are ignored."
    )]
    [Min(0f)]
    public float earlyPressSeconds = 0.3f;
}
