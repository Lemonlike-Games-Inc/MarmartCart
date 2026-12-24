using UnityEngine;

/// <summary>
/// Tells the HUD how much the cargo overload slows this player down, for the
/// overweight icon.
///
/// Attach once under the player's chain hierarchy. The player number comes from
/// the parent SnakeCartManager.
/// </summary>
[DisallowMultipleComponent]
public class CartWorldHUDCargoAdapter : MonoBehaviour
{
    #region References

    [Header("Cargo")]
    [SerializeField] private CargoCapacityController cargoCapacityController;

    [Header("HUD State")]
    [SerializeField] private PlayerWorldHUDStateSystem stateSystem;

    [Header("Runtime - Read Only")]
    [SerializeField] private int resolvedPlayerIndex;

    #endregion

    #region Unity

    private void Awake()
    {
        if (cargoCapacityController == null)
        {
            cargoCapacityController = GetComponentInParent<CargoCapacityController>();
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
        SubscribeCargo();
    }

    private void Start()
    {
        // CargoCapacityController refreshes its real totals in Start().
        // Pushing here ensures we capture its initialized state even when no
        // value-change event happened after this adapter subscribed.
        PushSpeedMultiplier();
    }

    private void OnDisable()
    {
        UnsubscribeCargo();
    }

    #endregion

    #region Cargo Events

    private void SubscribeCargo()
    {
        if (cargoCapacityController == null) return;

        cargoCapacityController.OnMovementSpeedMultiplierChanged -= HandleMovementSpeedMultiplierChanged;
        cargoCapacityController.OnMovementSpeedMultiplierChanged += HandleMovementSpeedMultiplierChanged;
    }

    private void UnsubscribeCargo()
    {
        if (cargoCapacityController == null) return;

        cargoCapacityController.OnMovementSpeedMultiplierChanged -= HandleMovementSpeedMultiplierChanged;
    }

    private void HandleMovementSpeedMultiplierChanged(float value)
    {
        PushSpeedMultiplier();
    }

    #endregion

    #region State Push

    private void PushSpeedMultiplier()
    {
        if (cargoCapacityController == null || stateSystem == null || resolvedPlayerIndex <= 0) return;

        stateSystem.SetMaxSpeedMultiplier(
            resolvedPlayerIndex,
            cargoCapacityController.MovementSpeedMultiplier
        );
    }

    #endregion
}
