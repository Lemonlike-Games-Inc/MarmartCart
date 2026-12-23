using UnityEngine;

/// <summary>Two colours the sparks are mixed from.</summary>
[System.Serializable]
public struct DriftSparkColors
{
    [Tooltip("Main colour.")]
    public Color main;

    [Tooltip("Second colour. Every spark is a random mix of the two.")]
    public Color mix;

    public DriftSparkColors(Color main, Color mix)
    {
        this.main = main;
        this.mix = mix;
    }
}

/// <summary>
/// Look of the drift sparks and rings (CartDriftSparks), shared by every player.
/// When a level is reached is on CartMovementProfile, not here.
/// Sizes are in metres; a cart is about 2 m long.
/// Changes made while playing show up at the next level or the next drift.
/// </summary>
[CreateAssetMenu(fileName = "CartDriftSparkProfile", menuName = "Marmart Carts/Cart Drift Spark Profile")]
public sealed class CartDriftSparkProfile : ScriptableObject
{
    [Header("On / Off")]
    public bool showSparks = true;

    [Tooltip("Sparks get a hot centre and a soft halo. Off = plain dots in one colour.")]
    public bool glowSparks = true;

    [Tooltip("The colour changes smoothly on the way to the next level. Off = it jumps at each level.")]
    public bool gradualColors = true;

    [Tooltip("The ring on each rear wheel when a level is reached.")]
    public bool showLevelRing = true;

    [Tooltip("The ring on each rear wheel when the drift button is let go into a burst.")]
    public bool showBurstRing = false;

    [Header("Colours")]
    [Tooltip("At the start of a drift.")]
    public DriftSparkColors startColors = new DriftSparkColors(new Color(1f, 1f, 1f), new Color(1f, 0.95f, 0.75f));

    [Tooltip("Level 1, 2 and 3.")]
    public DriftSparkColors[] levelColors =
    {
        new DriftSparkColors(new Color(1f, 0.8f, 0.08f), new Color(1f, 0.92f, 0.4f)),
        new DriftSparkColors(new Color(1f, 0.42f, 0.02f), new Color(1f, 0.6f, 0.08f)),
        new DriftSparkColors(new Color(1f, 0.13f, 0.02f), new Color(1f, 0.28f, 0.03f)),
    };

    [Header("Sparks (each rear wheel)")]
    [Tooltip("Width of the biggest sparks, in metres. The smallest are half of it.")]
    [Min(0f)] public float sparkSize = 0.4f;

    [Tooltip("Average of the two rear wheels. Each wheel can have 200 sparks alive at once.")]
    [Min(0f)] public float sparksPerSecond = 60f;

    [Tooltip("Sparks on the wheel inside the turn, compared to the outside wheel, which carries the weight. 1 = both the same, 0 = outside wheel only. The total stays the same.")]
    [Range(0f, 1f)] public float insideWheelShare = 0.4f;

    [Min(0f)] public float sparkSpeed = 20f;

    [Tooltip("How much of the cart's own speed sparks keep. 0 = they stay behind at once, higher = they stay around the wheel longer and fan out more.")]
    [Range(0f, 1f)] public float sparkCarry = 0.5f;

    [Tooltip("How far sparks fan out, in degrees.")]
    [Range(0f, 90f)] public float sparkSpread = 60f;

    [Tooltip("How far out from the middle of the wheel sparks start, in metres. The wheel's outer face is at 0.1.")]
    [Min(0f)] public float sparkOffset = 0.05f;

    [Tooltip("Sparks start anywhere within this distance of that point, in metres. 0 = all from one point. A wheel is 0.24 in radius.")]
    [Min(0f)] public float sparkArea = 0.2f;

    [Header("Spark glow")]
    [Tooltip("Width of the halo, compared to the spark. 1 = no halo.")]
    [Range(1f, 4f)] public float glowSize = 2.3f;

    [Tooltip("How strong the halo is.")]
    [Range(0f, 1f)] public float glowStrength = 0.6f;

    [Tooltip("How bright the middle of a spark burns. 0 = the whole spark in its own colour.")]
    [Range(0f, 1f)] public float hotCenter = 0.5f;

    [Header("Levels")]
    [Tooltip("How many more sparks, and how much bigger the rings, with each level.")]
    [Range(0f, 1f)] public float growthPerLevel = 0.15f;

    [Tooltip("How much bigger each spark gets with each level. Too high and they melt into one blob.")]
    [Range(0f, 1f)] public float sparkSizeGrowth = 0.12f;

    [Header("Rings (each rear wheel)")]
    [Tooltip("Ring when a level is reached, in the new colour.")]
    [Min(0f)] public float levelRingSize = 2.2f;

    [Tooltip("Ring when the drift button is let go.")]
    [Min(0f)] public float burstRingSize = 2.7f;

    /// <summary>0 = the start colours. A level above the last colour uses the last one.</summary>
    public DriftSparkColors GetColors(int level)
    {
        if (level <= 0 || levelColors.Length == 0) return startColors;
        return levelColors[Mathf.Min(level, levelColors.Length) - 1];
    }

    /// <summary>The colours on the way to the next level. Progress: 0 = just reached this level, 1 = at the next one.</summary>
    public DriftSparkColors GetColors(int level, float progress)
    {
        DriftSparkColors now = GetColors(level);
        if (!gradualColors || progress <= 0f) return now;

        DriftSparkColors next = GetColors(level + 1);
        return new DriftSparkColors(Color.Lerp(now.main, next.main, progress), Color.Lerp(now.mix, next.mix, progress));
    }

    public float GetScale(int level) => 1f + growthPerLevel * Mathf.Max(0, level);

    public float GetSparkSize(int level) => sparkSize * (1f + sparkSizeGrowth * Mathf.Max(0, level));
}
