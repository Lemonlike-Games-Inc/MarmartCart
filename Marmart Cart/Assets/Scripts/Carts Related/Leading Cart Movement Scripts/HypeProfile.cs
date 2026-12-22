using UnityEngine;

/// <summary>
/// Shared Hype tuning for every leading cart: the meter, passive regeneration,
/// Speed Up burn, and which actions pay Hype. Each mechanic has its own toggle.
///
/// CartControlScript holds the reference; the reward components read it from
/// there. Definitions only: the current Hype lives on CartControlScript.
/// "Carts" always means owned follower carts, without the leading cart.
/// </summary>
[CreateAssetMenu(
    fileName = "HypeProfile",
    menuName = "Scriptable Objects/Hype Profile"
)]
public class HypeProfile : ScriptableObject
{
    #region Meter

    [Header("Meter")]
    [Min(0.01f)]
    public float maxHype = 100f;

    [Tooltip("Hype at the start of every Round.")]
    [Min(0f)]
    public float startingHype = 50f;

    #endregion

    #region Passive Regeneration

    [Header("Passive Regeneration")]
    [Tooltip("Hype refills on its own whenever the player is not spending it on Speed Up.")]
    public bool enablePassiveRegen = true;

    [Tooltip("Hype per second at or below Short Chain Carts.")]
    [Min(0f)]
    public float shortChainRegenPerSecond = 8f;

    [Tooltip("Hype per second at or above Long Chain Carts. Between the two cart counts, Regen By Chain Length shapes the rate.")]
    [Min(0f)]
    public float longChainRegenPerSecond = 3f;

    [Min(0)]
    public int shortChainCarts = 0;

    [Min(0)]
    public int longChainCarts = 10;

    [Tooltip(
        "The regeneration rate as the chain grows. Left edge (0) = Short Chain Carts, right edge (1) = Long Chain Carts. " +
        "Top (1) = the short chain rate, bottom (0) = the long chain rate. " +
        "A straight line costs the same for every cart; a line that stays high and then dives punishes long chains more."
    )]
    public AnimationCurve regenByChainLength = new AnimationCurve(
        new Keyframe(0f, 1f, 0f, 0f),
        new Keyframe(1f, 0f, -2f, -2f)
    );

    [Tooltip("Seconds after Speed Up stops before Hype starts to refill. 0 = at once.")]
    [Min(0f)]
    public float regenDelayAfterSpeedup = 0f;

    #endregion

    #region Speed Up Burn

    [Header("Speed Up Burn")]
    [Tooltip("Hype spent per second of Speed Up.")]
    [Min(0f)]
    public float burnPerSecond = 10f;

    [Tooltip(
        "Hype taken at once when Speed Up starts. It pays for the first part of the boost " +
        "(5 Hype at 10 per second = the first 0.5 s), so only shorter taps cost extra. " +
        "A player with less than this pays all they have left and gets a boost of that length. 0 = no start cost."
    )]
    [Min(0f)]
    public float speedupStartCost = 5f;

    [Header("Length-Based Burn (VGX rule)")]
    [Tooltip("On: long chains burn Hype faster, as in the VGX build. Off: one burn rate for every chain length.")]
    public bool enableLengthBasedBurn = false;

    [Tooltip("Chains with this many carts or fewer burn at the normal rate.")]
    [Min(0)]
    public int safeCarts = 10;

    [Tooltip("Burn multiplier for the first cart above Safe Carts.")]
    [Min(1f)]
    public float firstPenalizedCartMultiplier = 1.5f;

    [Tooltip("Added to the multiplier for each cart after that one.")]
    [Min(0f)]
    public float multiplierPerExtraCart = 0.1f;

    [Min(1f)]
    public float maxBurnMultiplier = 2.5f;

    #endregion

    #region Rewards

    // Every fixed Hype reward plays these steps, whatever paid it:
    //   0 s                    light bar appears, text pops in and holds
    //   Reward Preview Seconds the Hype is paid: the fill starts, the text starts to float and fade
    [Header("Reward Payout Timeline (every reward)")]
    [Tooltip(
        "STEP 1. The light bar and the text appear together and hold this long. " +
        "Then the Hype is paid and can be spent. 0 = paid at once."
    )]
    [Min(0f)]
    public float rewardPreviewSeconds = 0.5f;

    [Tooltip("STEP 1. Length of the text's pop at the start: it overshoots, then settles. Keep it below Reward Preview Seconds.")]
    [Min(0f)]
    public float rewardTextPopInSeconds = 0.22f;

    [Tooltip("STEP 2. Seconds the meter takes to fill up to the end of the light bar, for any amount. Visual only.")]
    [Min(0f)]
    public float rewardFillSeconds = 0.5f;

    [Tooltip("STEP 2. Seconds the text floats up before it is gone. Starts together with the fill.")]
    [Min(0.05f)]
    public float rewardTextFloatSeconds = 1f;

    [Tooltip("STEP 2. Part of the float (0 to 1) after which the text starts to fade out.")]
    [Range(0f, 0.95f)]
    public float rewardTextFadeStart = 0.35f;

    // The mirror of the reward timeline, for Hype taken in one go. The Hype is gone at once;
    // the cost bar shows the lost part, holds, then drains down to the fill.
    [Header("Fixed Cost Timeline (Speed Up start)")]
    [Tooltip("STEP 1. The cost bar and the text appear together and hold this long.")]
    [Min(0f)]
    public float costHoldSeconds = 0.1f;

    [Tooltip("STEP 1. Length of the text's pop at the start. 0 = full size at once.")]
    [Min(0f)]
    public float costTextPopInSeconds = 0.15f;

    [Tooltip("STEP 2. Seconds the cost bar takes to drain, for any amount. Visual only.")]
    [Min(0f)]
    public float costDrainSeconds = 0.4f;

    [Tooltip("STEP 2. Seconds the text sinks before it is gone. Starts together with the drain.")]
    [Min(0.05f)]
    public float costTextFloatSeconds = 0.6f;

    [Tooltip("STEP 2. Part of the sink (0 to 1) after which the text starts to fade out.")]
    [Range(0f, 0.95f)]
    public float costTextFadeStart = 0.35f;

    [Header("Drift Hype Payout (VGX rule)")]
    [Tooltip(
        "On: a clean drift pays Hype, as in the VGX build, with its HUD preview and DRIFT! text. " +
        "The payout numbers are on CartDriftHypeReward (Leading Cart Base)."
    )]
    public bool enableDriftHypePayout = false;

    [Header("Blocker Reward")]
    [Tooltip("Pays the player whose chain or leading cart a rival crashed into.")]
    public bool enableBlockReward = true;

    [Tooltip("Percent of Max Hype paid for each block. VGX: 50.")]
    [Range(0f, 100f)]
    public float blockRewardPercent = 10f;

    [Header("Revenge Refill")]
    [Tooltip(
        "Pays a player who crashed into a rival's chain or leading cart and lost carts, just as they can drive again. " +
        "A crash into the own chain pays nothing."
    )]
    public bool enableRevengeRefill = true;

    [Tooltip(
        "Pays a player whose chain a rival cut while they were stalled or reversing. All carts lost in that time count together. " +
        "It is paid once, when they are no longer vulnerable and drive forward again."
    )]
    public bool enableChainCutRefill = true;

    [Tooltip("Chain cut only: the forward speed, in m/s, that counts as driving forward again. Normal driving is 20.")]
    [Min(0f)]
    public float chainCutForwardSpeed = 3f;

    [Tooltip("Fewest carts the player must lose to get the refill.")]
    [Min(1)]
    public int revengeMinimumCarts = 1;

    [Tooltip("Percent of Max Hype paid for losing 1 cart. It rises evenly up to the full refill.")]
    [Range(0f, 100f)]
    public float revengePercentForOneCart = 30f;

    [Tooltip("Losing this many carts or more pays the full refill.")]
    [Min(2)]
    public int revengeFullRefillCarts = 5;

    [Tooltip("Percent of Max Hype paid for losing Revenge Full Refill Carts or more.")]
    [Range(0f, 100f)]
    public float revengeFullPercent = 50f;

    #endregion

    #region Queries

    public float BlockRewardHype => maxHype * blockRewardPercent / 100f;

    /// <summary>The refill for losing this many carts, for a crash and for a chain cut. The toggles are checked by the caller.</summary>
    public float GetRevengeHype(int cartsLost)
    {
        if (cartsLost < Mathf.Max(1, revengeMinimumCarts)) return 0f;

        float t = Mathf.InverseLerp(1f, revengeFullRefillCarts, cartsLost);
        return maxHype * Mathf.Lerp(revengePercentForOneCart, revengeFullPercent, t) / 100f;
    }

    public float GetRegenPerSecond(int carts)
    {
        if (!enablePassiveRegen) return 0f;

        float t = Mathf.InverseLerp(shortChainCarts, longChainCarts, carts);
        return Mathf.Lerp(longChainRegenPerSecond, shortChainRegenPerSecond, regenByChainLength.Evaluate(t));
    }

    public float GetBurnMultiplier(int carts)
    {
        if (!enableLengthBasedBurn || carts <= safeCarts) return 1f;

        float multiplier = firstPenalizedCartMultiplier + (carts - safeCarts - 1) * multiplierPerExtraCart;
        return Mathf.Min(maxBurnMultiplier, multiplier);
    }

    #endregion

    #region Fallback

    private static HypeProfile fallback;

    /// <summary>The default numbers above, for a cart with no profile assigned.</summary>
    public static HypeProfile Fallback
    {
        get
        {
            if (fallback == null)
            {
                fallback = CreateInstance<HypeProfile>();
                fallback.name = "HypeProfile (fallback)";
                fallback.hideFlags = HideFlags.HideAndDontSave;
            }

            return fallback;
        }
    }

    #endregion

    private void OnValidate()
    {
        startingHype = Mathf.Clamp(startingHype, 0f, maxHype);
        speedupStartCost = Mathf.Min(speedupStartCost, maxHype);

        // InverseLerp needs two different cart counts in this order.
        longChainCarts = Mathf.Max(longChainCarts, shortChainCarts + 1);
        maxBurnMultiplier = Mathf.Max(maxBurnMultiplier, firstPenalizedCartMultiplier);
    }
}
