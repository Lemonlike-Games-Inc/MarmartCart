using UnityEngine;

/// <summary>
/// Pays Hype to a player who lost carts to a rival, so they can hit back. The
/// toggles and the amounts are on the HypeProfile (Revenge Refill).
///
/// Crash into a rival's chain or leading cart: the preview starts early enough
/// that the Hype arrives when the cart can drive again. A crash into the own
/// chain pays nothing. In a head-on, both players are paid if they lost carts.
///
/// Chain cut by a rival while vulnerable: all carts lost are added up and paid
/// once, when the player is no longer vulnerable and drives forward.
/// </summary>
[DisallowMultipleComponent]
public class CartRevengeHypeReward : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CartControlScript cartController;

    [Tooltip("This cart's battle controller. Auto-found under the player's chain if left empty.")]
    [SerializeField] private LeadingCartBattleController battleController;

    [Header("Debug")]
    [SerializeField] private bool debugReward = true;

    [Header("Runtime - Read Only")]
    [SerializeField] private float pendingHype;
    [SerializeField] private float payTime;
    [SerializeField] private int cartsLostToCuts;

    private SnakeCartManager chain;
    private Rigidbody cartBody;

    private void Awake()
    {
        if (cartController == null) cartController = GetComponentInParent<CartControlScript>();

        chain = GetComponentInParent<SnakeCartManager>();
        cartBody = GetComponentInParent<Rigidbody>();

        if (battleController == null && chain != null)
        {
            battleController = chain.GetComponentInChildren<LeadingCartBattleController>(true);
        }
    }

    private void OnEnable()
    {
        if (battleController == null) return;

        battleController.OnCrashed += HandleCrashed;
        battleController.OnChainCutByRival += HandleChainCut;
    }

    private void OnDisable()
    {
        if (battleController != null)
        {
            battleController.OnCrashed -= HandleCrashed;
            battleController.OnChainCutByRival -= HandleChainCut;
        }

        pendingHype = 0f;
        cartsLostToCuts = 0;
    }

    private void Update()
    {
        if (cartsLostToCuts > 0 && IsDrivingAgain()) PayChainCut();
        if (pendingHype > 0f && Time.time >= payTime) PayCrash();
    }

    private void PayCrash()
    {
        float amount = pendingHype;
        pendingHype = 0f;

        cartController.PayHypeReward(amount, PlayerHypeRewardSource.Revenge);
    }

    private void HandleCrashed(CartCrashInfo info)
    {
        if (cartController == null || !info.IsIntoRival) return;

        HypeProfile profile = cartController.HypeProfile;
        if (!profile.enableRevengeRefill) return;

        float amount = profile.GetRevengeHype(info.CartsLost);

        if (amount <= 0f) return;

        pendingHype = amount;
        payTime = Time.time + Mathf.Max(0f, battleController.CrashStopSeconds - profile.rewardPreviewSeconds);

        if (debugReward)
        {
            Debug.Log($"[Revenge Hype] P{info.CrashedPlayerIndex} lost {info.CartsLost} carts: {amount:F0} Hype after the crash stop", this);
        }
    }

    private void HandleChainCut(int cartsLost)
    {
        if (cartController == null || !cartController.HypeProfile.enableChainCutRefill) return;

        cartsLostToCuts += cartsLost;
    }

    private bool IsDrivingAgain()
    {
        if (chain == null || cartBody == null) return false;
        if (chain.IsVulnerabilitySessionActive || battleController.IsInCrashStop) return false;

        return Vector3.Dot(cartBody.linearVelocity, cartBody.transform.forward) >= cartController.HypeProfile.chainCutForwardSpeed;
    }

    private void PayChainCut()
    {
        float amount = cartController.HypeProfile.GetRevengeHype(cartsLostToCuts);

        if (debugReward)
        {
            Debug.Log($"[Revenge Hype] P{battleController.PlayerIndex} lost {cartsLostToCuts} carts to cuts: {amount:F0} Hype", this);
        }

        cartsLostToCuts = 0;
        cartController.PayHypeReward(amount, PlayerHypeRewardSource.Revenge);
    }
}
