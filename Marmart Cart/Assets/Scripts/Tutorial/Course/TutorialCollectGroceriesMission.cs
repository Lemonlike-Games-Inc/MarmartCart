using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mission: load this many groceries into the chain's carts. It counts the
/// groceries loaded since the mission began, not the groceries carried now:
/// a player who crashes and loses the chain keeps the count.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialCollectGroceriesMission : TutorialMission
{
    [Min(1)]
    [SerializeField] private int groceryCount = 6;

    private readonly HashSet<CargoEntry> collectedGroceries = new HashSet<CargoEntry>();
    private CargoCapacityController cargo;

    public override float Progress01 =>
        IsDone ? 1f : Mathf.Clamp01((float)collectedGroceries.Count / groceryCount);

    protected override void OnBegin()
    {
        collectedGroceries.Clear();
        cargo = Course.Chain != null ? Course.Chain.GetComponentInChildren<CargoCapacityController>(true) : null;

        if (cargo == null)
        {
            Debug.LogError("[Tutorial] TutorialCollectGroceriesMission found no CargoCapacityController on the player's chain.", this);
            return;
        }

        cargo.OnCargoAdded += HandleCargoAdded;
    }

    protected override void OnEnd()
    {
        if (cargo != null) cargo.OnCargoAdded -= HandleCargoAdded;
    }

    // A set, so a grocery that only moves between carts is not counted twice.
    private void HandleCargoAdded(CargoEntry entry, ChainCartCargo cart)
    {
        if (entry == null) return;

        collectedGroceries.Add(entry);
        if (collectedGroceries.Count >= groceryCount) Complete();
    }
}
