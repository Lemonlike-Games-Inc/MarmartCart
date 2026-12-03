using UnityEngine;

/// <summary>Mission: carry at least this many groceries in the chain's carts at the same time.</summary>
[DisallowMultipleComponent]
public sealed class TutorialCarryGroceriesMission : TutorialMission
{
    [Min(1)]
    [SerializeField] private int groceryCount = 3;

    private CargoCapacityController cargo;

    public override float Progress01 =>
        IsDone ? 1f : cargo != null ? Mathf.Clamp01((float)cargo.TotalCargoEntryCount / groceryCount) : 0f;

    protected override void OnBegin()
    {
        cargo = Course.Chain != null ? Course.Chain.GetComponentInChildren<CargoCapacityController>(true) : null;

        if (cargo == null)
        {
            Debug.LogError("[Tutorial] TutorialCarryGroceriesMission found no CargoCapacityController on the player's chain.", this);
            return;
        }

        cargo.OnCargoEntryCountChanged += Check;
        Check(cargo.TotalCargoEntryCount);
    }

    protected override void OnEnd()
    {
        if (cargo != null) cargo.OnCargoEntryCountChanged -= Check;
    }

    private void Check(int carried)
    {
        if (carried >= groceryCount) Complete();
    }
}
