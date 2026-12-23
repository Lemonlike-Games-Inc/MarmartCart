using UnityEngine;

/// <summary>
/// Look of the wheel flames (CartWheelFlames), the Speed Up wind (CartSpeedWind)
/// and the Speed Up camera and screen edge (MarmartFXCartJuice), shared by every
/// player.
/// Sizes are in metres; the leading cart is 2.5 wide and 3.1 long.
/// </summary>
[CreateAssetMenu(fileName = "CartBoostFxProfile", menuName = "Marmart Carts/Cart Boost FX Profile")]
public sealed class CartBoostFxProfile : ScriptableObject
{
    [Header("Flames on the rear wheels: all")]
    [Tooltip("Width, compared to the length.")]
    [Range(0.1f, 1f)] public float flameWidth = 0.42f;

    [Tooltip("How far the flames point away from the cart. 0 = straight back, in line with the cart.")]
    [Range(0f, 1f)] public float flameOut = 0.1f;

    [Tooltip("Extra length in the first moment, as a share.")]
    [Range(0f, 1f)] public float flamePop = 0.4f;

    [Tooltip("How fast the fire licks.")]
    [Min(0f)] public float flameSpeed = 3f;

    [Header("Drift burst: flame")]
    public bool showBurstFlames = true;

    [Tooltip("Length of the flame for burst level 1, 2 and 3. The colour comes from CartDriftSparkProfile.")]
    public float[] flameLengths = { 2.2f, 2.9f, 3.7f };

    [Tooltip("When the burst effects start to fade, as a share of the burst. They are gone when the burst ends.")]
    [Range(0f, 1f)] public float flameFadeStart = 0.45f;

    [Header("Drift burst: light version of Speed Up")]
    [Tooltip("How strong the effects below are for burst level 1, 2 and 3, compared to Speed Up. 1 = the same. They follow the Speed Up values further down.")]
    public float[] burstShares = { 0.3f, 0.45f, 0.6f };

    [Tooltip("Zoom, a kick of the camera at the start, and the blur at the screen edge.")]
    public bool showBurstCamera = true;

    [Tooltip("Wind over the leading cart, in the colour of the burst level.")]
    public bool showBurstWind = true;

    [Tooltip("The speed lines at the screen edge. Off = they stay special for Speed Up.")]
    public bool showBurstEdgeLines = false;

    [Header("Speed Up")]
    [Tooltip("All Speed Up effects also show while a Cola boost runs.")]
    public bool alsoOnColaBoost = true;

    [Header("Speed Up: flame")]
    [Tooltip("In the player's colour, for as long as Speed Up is held.")]
    public bool showSpeedupFlames = true;
    [Min(0f)] public float speedupFlameLength = 3.7f;

    [Header("Speed Up: wind over the leading cart and its chain")]
    public bool showWind = true;

    [Tooltip("Width of a wind line.")]
    [Min(0f)] public float windLineWidth = 0.32f;

    [Tooltip("Gap between the cart and the wind.")]
    [Min(0f)] public float windGap = 0.35f;

    [Tooltip("How much of the chain the wind covers. 0.5 = the first half of the carts.")]
    [Range(0f, 1f)] public float windChainShare = 0.5f;

    [Tooltip("The wind is never shorter than this, so it also shows with a short chain or none.")]
    [Min(1f)] public float windMinLength = 9f;

    [Tooltip("How far the wind keeps going its own way in a turn, in metres. 0 = it sticks exactly to the path of the chain, higher = it swings wider.")]
    [Range(0f, 8f)] public float windDrift = 3f;

    [Tooltip("Distance between two streaks on the same line.")]
    [Min(0.5f)] public float windStreakSpacing = 9f;

    [Tooltip("Length of a streak, as a share of that distance.")]
    [Range(0.05f, 1f)] public float windStreakLength = 0.6f;

    [Tooltip("Speed of the wind along the cart, compared to the speed of the cart.")]
    [Min(0f)] public float windSpeed = 1f;

    [Range(0f, 1f)] public float windOpacity = 0.95f;

    [Tooltip("The edge of a line is in the player's colour, the core is white. How much of the line is edge.")]
    [Range(0f, 1f)] public float windPlayerEdge = 0.45f;

    [Tooltip("Seconds to appear and to fade.")]
    [Min(0.01f)] public float windFadeIn = 0.12f;
    [Min(0.01f)] public float windFadeOut = 0.25f;

    [Header("Speed Up: camera")]
    [Tooltip("Zoom, shake and everything at the screen edge below.")]
    public bool showSpeedupCamera = true;

    [Tooltip("How much more of the store you see. 0.15 = 15% more, 0 = no zoom.")]
    [Range(0f, 0.6f)] public float zoomOut = 0.15f;

    [Tooltip("Seconds for the zoom and the screen edge to come in and to go away.")]
    [Min(0.01f)] public float cameraInTime = 0.17f;
    [Min(0.01f)] public float cameraOutTime = 0.33f;

    [Tooltip("Kick of the camera when Speed Up starts.")]
    [Range(0f, 1f)] public float startShake = 0.25f;

    [Tooltip("Light shake for as long as Speed Up is held.")]
    [Range(0f, 0.5f)] public float holdShake = 0.08f;

    [Header("Speed Up: screen edge")]
    [Tooltip("Area around the cart that stays sharp, compared to the height of the view.")]
    [Range(0f, 0.8f)] public float edgeClearRadius = 0.2f;

    [Tooltip("Zoom blur toward the screen edge. 0 = off.")]
    [Range(0f, 0.4f)] public float edgeBlur = 0.048f;

    [Header("Speed Up: speed lines at the screen edge")]
    public bool showEdgeLines = true;
    [Range(0f, 1f)] public float edgeLineOpacity = 0.9f;
    public Color edgeLineColor = Color.black;

    [Tooltip("Different shades. 0 = every line the same, 1 = the lightest line is almost white.")]
    [Range(0f, 1f)] public float edgeLineShades = 0.3f;

    [Tooltip("Where the lines start. 0 = at the cart, 1 = at the screen edge.")]
    [Range(0.2f, 0.95f)] public float edgeLineStart = 0.62f;

    [Tooltip("How many lines around the view.")]
    [Range(10, 200)] public int edgeLineCount = 80;
    [Range(0.05f, 1f)] public float edgeLineWidth = 0.4f;

    [Tooltip("How often per second each line shoots outward. Too fast looks like flicker.")]
    [Range(0f, 6f)] public float edgeLineSpeed = 1.6f;

    /// <summary>Level 1 = first. A level above the last one uses the last one.</summary>
    public float GetFlameLength(int level)
    {
        if (level <= 0 || flameLengths.Length == 0) return 0f;
        return flameLengths[Mathf.Min(level, flameLengths.Length) - 1];
    }

    /// <summary>Strength of the burst effects compared to Speed Up. Level 1 = first.</summary>
    public float GetBurstShare(int level)
    {
        if (level <= 0 || burstShares.Length == 0) return 0f;
        return Mathf.Clamp01(burstShares[Mathf.Min(level, burstShares.Length) - 1]);
    }

    /// <summary>1 at the start of a burst, 0 at its end. Progress: 0 = just started, 1 = over.</summary>
    public float GetBurstFade(float progress) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(flameFadeStart, 1f, progress));
}
