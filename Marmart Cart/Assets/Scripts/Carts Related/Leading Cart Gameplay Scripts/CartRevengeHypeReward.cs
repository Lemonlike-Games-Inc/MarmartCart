using UnityEngine;

/// <summary>
/// Pays Hype to this player after they crashed into a rival's chain or leading
/// cart and lost carts, so they can hit back ("REVENGE!"). The toggle and the
/// amounts are on the HypeProfile (Revenge Refill).
///
/// The preview starts early enough that the Hype arrives when the cart can
/// drive again. A crash into the own chain pays nothing. In a head-on, both
/// players are paid if they lost carts.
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

    private void Awake()
    {
        if (cartController == null) cartController = GetComponentInParent<CartControlScript>();

        if (battleController == null)
        {
            SnakeCartManager owner = GetComponentInParent<SnakeCartManager>();
            if (owner != null) battleController = owner.GetComponentInChildren<LeadingCartBattleController>(true);
        }
    }

    private void OnEnable()
    {
        if (battleController != null) battleController.OnCrashed += HandleCrashed;
    }

    private void OnDisable()
    {
        if (battleController != null) battleController.OnCrashed -= HandleCrashed;

        pendingHype = 0f;
    }

    private void Update()
    {
        if (pendingHype <= 0f || Time.time < payTime) return;

        float amount = pendingHype;
        pendingHype = 0f;

        cartController.PayHypeReward(amount, PlayerHypeRewardSource.Revenge);
    }

    private void HandleCrashed(CartCrashInfo info)
    {
        if (cartController == null || !info.IsIntoRival) return;

        HypeProfile profile = cartController.HypeProfile;
        float amount = profile.GetRevengeHype(info.CartsLost);

        if (amount <= 0f) return;

        pendingHype = amount;
        payTime = Time.time + Mathf.Max(0f, battleController.CrashStopSeconds - profile.rewardPreviewSeconds);

        if (debugReward)
        {
            Debug.Log($"[Revenge Hype] P{info.CrashedPlayerIndex} lost {info.CartsLost} carts: {amount:F0} Hype after the crash stop", this);
        }
    }
}
