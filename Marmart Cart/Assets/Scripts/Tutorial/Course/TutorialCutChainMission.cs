using UnityEngine;

/// <summary>
/// Mission: cut a vulnerable (stalled) chain. Done when the player's leading
/// cart hits a vulnerable cart and at least one cart comes loose.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialCutChainMission : TutorialMission
{
    private LeadingCartBattleController battle;

    protected override void OnBegin()
    {
        battle = Course.Chain != null ? Course.Chain.GetComponentInChildren<LeadingCartBattleController>(true) : null;

        if (battle == null)
        {
            Debug.LogError("[Tutorial] TutorialCutChainMission found no LeadingCartBattleController on the player's leading cart.", this);
            return;
        }

        battle.OnVulnerableCartHit += HandleVulnerableCartHit;
    }

    protected override void OnEnd()
    {
        if (battle != null) battle.OnVulnerableCartHit -= HandleVulnerableCartHit;
    }

    private void HandleVulnerableCartHit(ChainedCartManager cart, int detachedCount)
    {
        if (detachedCount > 0) Complete();
    }
}
