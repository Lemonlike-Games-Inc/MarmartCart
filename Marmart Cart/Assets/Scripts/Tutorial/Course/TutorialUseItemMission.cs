using UnityEngine;

/// <summary>
/// Mission: use an Item (a Powerup picked up from the map). Done when the
/// player's use press is accepted, that is with an item in hand and a valid
/// aim. It does not have to hit anything.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialUseItemMission : TutorialMission
{
    private PlayerItemHand hand;

    protected override void OnBegin()
    {
        hand = Course.Chain != null ? Course.Chain.GetComponentInChildren<PlayerItemHand>(true) : null;

        if (hand == null)
        {
            Debug.LogError("[Tutorial] TutorialUseItemMission found no PlayerItemHand on the player's chain.", this);
            return;
        }

        hand.OnItemUseRequested += HandleItemUseRequested;
    }

    protected override void OnEnd()
    {
        if (hand != null) hand.OnItemUseRequested -= HandleItemUseRequested;
    }

    private void HandleItemUseRequested(PlayerItemHand itemHand, ItemDefinition item)
    {
        Complete();
    }
}
