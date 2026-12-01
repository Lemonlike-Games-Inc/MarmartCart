using UnityEngine;

/// <summary>
/// Mission: check out at a checkout station. Done when a checkout of the
/// course's player banks points (the moment the score manager commits it).
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialCheckoutMission : TutorialMission
{
    private CashScoreManager scoreManager;

    protected override void OnBegin()
    {
        if (scoreManager == null) scoreManager = FindFirstObjectByType<CashScoreManager>();

        if (scoreManager == null)
        {
            Debug.LogError("[Tutorial] TutorialCheckoutMission found no CashScoreManager in the scene.", this);
            return;
        }

        scoreManager.OnCheckoutSessionCommitted += HandleCheckoutCommitted;
    }

    protected override void OnEnd()
    {
        if (scoreManager != null) scoreManager.OnCheckoutSessionCommitted -= HandleCheckoutCommitted;
    }

    private void HandleCheckoutCommitted(CheckoutSessionCommit commit)
    {
        if (Course.Chain == null || commit.PlayerIndex != Course.Chain.GetPlayerId()) return;
        if (commit.TotalGain > 0) Complete();
    }
}
