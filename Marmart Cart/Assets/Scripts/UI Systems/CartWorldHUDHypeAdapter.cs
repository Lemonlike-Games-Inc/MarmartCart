using UnityEngine;

/// <summary>
/// Pushes REAL cart Hype + drift risk/reward preview into PlayerWorldHUDStateSystem.
///
/// Attach once under the leading-cart hierarchy. The player number comes from
/// the parent SnakeCartManager; a cart outside a player's chain pushes nothing.
///
/// This adapter intentionally owns ONLY:
/// - Hype
/// - drift success preview
/// - drift failure preview
/// - the preview of any Hype reward that is about to be paid
/// - the moments a Hype reward starts and is paid (for the reward text and the fill)
/// - the moment a fixed Hype cost is taken (for the cost bar and its text)
///
/// It does not overwrite Load / Speed / Streak state.
/// </summary>
[DisallowMultipleComponent]
public class CartWorldHUDHypeAdapter : MonoBehaviour
{
    #region References

    [Header("Cart")]
    [SerializeField]
    private CartControlScript cartController;

    [SerializeField]
    private CartDriftHypeReward driftHypeReward;

    [Header("HUD State")]
    [SerializeField]
    private PlayerWorldHUDStateSystem stateSystem;

    [Header("Runtime - Read Only")]
    [SerializeField]
    private int resolvedPlayerIndex;

    #endregion

    #region Unity

    private void Awake()
    {
        if (cartController == null)
        {
            cartController = GetComponentInParent<CartControlScript>();
        }

        if (driftHypeReward == null)
        {
            driftHypeReward = GetComponentInParent<CartDriftHypeReward>();
        }

        if (stateSystem == null)
        {
            stateSystem = FindFirstObjectByType<PlayerWorldHUDStateSystem>();
        }

        SnakeCartManager owner = GetComponentInParent<SnakeCartManager>();
        resolvedPlayerIndex = owner != null ? owner.GetPlayerId() : 0;
    }

    private void OnEnable()
    {
        if (cartController != null)
        {
            cartController.OnHypeRewardStarted += HandleHypeRewardStarted;
            cartController.OnHypeRewardPaid += HandleHypeRewardPaid;
            cartController.OnHypeCostPaid += HandleHypeCostPaid;
        }
    }

    private void OnDisable()
    {
        if (cartController != null)
        {
            cartController.OnHypeRewardStarted -= HandleHypeRewardStarted;
            cartController.OnHypeRewardPaid -= HandleHypeRewardPaid;
            cartController.OnHypeCostPaid -= HandleHypeCostPaid;
        }

        if (stateSystem != null &&
            resolvedPlayerIndex > 0)
        {
            stateSystem.ClearAllDriftPreviews(
                resolvedPlayerIndex
            );
        }
    }

    private void LateUpdate()
    {
        if (stateSystem == null ||
            cartController == null ||
            resolvedPlayerIndex <= 0)
        {
            return;
        }

        PushHypeState();
        PushRewardPreviewState();
    }

    #endregion

    #region State Push

    private void PushHypeState()
    {
        stateSystem.SetHype(
            resolvedPlayerIndex,
            cartController.CurrentHype,
            cartController.MaxHype,
            cartController.CurrentHypeBurnMultiplier,
            cartController.CurrentHypeBurnPerSecond,
            cartController.IsSpeedingUp()
        );
    }

    private void HandleHypeRewardStarted(int rewardId, float amount, PlayerHypeRewardSource source)
    {
        if (stateSystem == null ||
            resolvedPlayerIndex <= 0)
        {
            return;
        }

        stateSystem.ReportHypeRewardStarted(
            resolvedPlayerIndex,
            rewardId,
            amount,
            source,
            cartController.HypeProfile
        );
    }

    private void HandleHypeRewardPaid(int rewardId, float amountAdded)
    {
        if (stateSystem == null ||
            resolvedPlayerIndex <= 0)
        {
            return;
        }

        stateSystem.ReportHypeRewardPaid(
            resolvedPlayerIndex,
            rewardId,
            amountAdded / cartController.MaxHype,
            cartController.HypeProfile
        );
    }

    private void HandleHypeCostPaid(float amount)
    {
        if (stateSystem == null ||
            resolvedPlayerIndex <= 0)
        {
            return;
        }

        stateSystem.ReportHypeCost(
            resolvedPlayerIndex,
            amount,
            amount / cartController.MaxHype,
            cartController.HypeProfile
        );
    }

    // One light bar for everything the player is about to be paid: rewards already
    // earned, plus the drift reward still building up (VGX rule, when it is on).
    private void PushRewardPreviewState()
    {
        bool driftPending =
            driftHypeReward != null &&
            driftHypeReward.IsTrackingDrift &&
            driftHypeReward.HasPendingReward;

        float previewHype = cartController.PendingHypeRewardTotal;

        if (driftPending)
        {
            previewHype += driftHypeReward.EffectivePendingHypeReward;
        }

        if (previewHype <= 0f)
        {
            stateSystem.ClearAllDriftPreviews(
                resolvedPlayerIndex
            );

            return;
        }

        stateSystem.SetDriftRewardPreview(
            resolvedPlayerIndex,
            true,
            previewHype
        );

        stateSystem.SetDriftPenaltyPreview(
            resolvedPlayerIndex,
            driftPending && driftHypeReward.FailedDriftHypePenaltyEnabled,
            driftPending ? driftHypeReward.PotentialFailedDriftHypePenalty : 0f
        );
    }

    #endregion
}
