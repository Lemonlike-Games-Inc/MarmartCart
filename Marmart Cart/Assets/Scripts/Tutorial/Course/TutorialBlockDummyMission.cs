using UnityEngine;

/// <summary>
/// Mission: block a moving dummy. Done when a TutorialDummyPatrol of this
/// section drives into the player's chain or leading cart.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialBlockDummyMission : TutorialMission
{
    private TutorialDummyPatrol[] patrols;

    protected override void OnBegin()
    {
        if (patrols == null)
        {
            TutorialSection section = GetComponentInParent<TutorialSection>(true);
            patrols = section != null
                ? section.GetComponentsInChildren<TutorialDummyPatrol>(true)
                : new TutorialDummyPatrol[0];
        }

        if (patrols.Length == 0)
        {
            Debug.LogError("[Tutorial] TutorialBlockDummyMission found no TutorialDummyPatrol in its section.", this);
            return;
        }

        for (int i = 0; i < patrols.Length; i++)
        {
            if (patrols[i] != null) patrols[i].Blocked += HandleBlocked;
        }
    }

    protected override void OnEnd()
    {
        if (patrols == null) return;

        for (int i = 0; i < patrols.Length; i++)
        {
            if (patrols[i] != null) patrols[i].Blocked -= HandleBlocked;
        }
    }

    private void HandleBlocked(TutorialDummyPatrol patrol, SnakeCartManager blocker)
    {
        if (blocker == Course.Chain) Complete();
    }
}
