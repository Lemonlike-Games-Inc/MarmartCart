using UnityEngine;

/// <summary>
/// Publishes "this player can call an Emergency Cart Delivery now" to the
/// semantic Player World HUD state, which draws the button prompt at the cart.
/// Sits next to EmergencyCartDeliverySystem, so the gameplay script stays
/// unaware of the HUD.
/// </summary>
[DisallowMultipleComponent]
public sealed class EmergencyCartWorldHUDAdapter : MonoBehaviour
{
    private const int MaxPlayerSlots = PowerupRuntimeSystem.MaxPlayerSlots;

    [SerializeField] private EmergencyCartDeliverySystem deliverySystem;
    [SerializeField] private PlayerWorldHUDStateSystem stateSystem;

    private bool subscribed;

    private void Reset()
    {
        deliverySystem = GetComponent<EmergencyCartDeliverySystem>();
    }

    private void OnEnable()
    {
        Bind();
    }

    private void Start()
    {
        Bind();
    }

    private void OnDisable()
    {
        if (subscribed)
        {
            deliverySystem.StateChanged -= HandleCallStateChanged;
            if (stateSystem != null) stateSystem.OnStateChanged -= HandleHudStateChanged;
            subscribed = false;
        }

        if (stateSystem == null) return;

        for (int playerIndex = 1; playerIndex <= MaxPlayerSlots; playerIndex++)
        {
            stateSystem.SetCanCallEmergencyCarts(playerIndex, false);
        }
    }

    private void Bind()
    {
        if (subscribed) return;

        if (deliverySystem == null) deliverySystem = GetComponent<EmergencyCartDeliverySystem>();
        if (stateSystem == null) stateSystem = FindFirstObjectByType<PlayerWorldHUDStateSystem>();
        if (deliverySystem == null || stateSystem == null) return;

        subscribed = true;
        deliverySystem.StateChanged += HandleCallStateChanged;
        stateSystem.OnStateChanged += HandleHudStateChanged;

        for (int playerIndex = 1; playerIndex <= MaxPlayerSlots; playerIndex++)
        {
            Push(playerIndex);
        }
    }

    private void HandleCallStateChanged(int playerIndex)
    {
        Push(playerIndex);
    }

    // A general HUD-state reset clears the prompt; publish the real state again.
    private void HandleHudStateChanged(int playerIndex, PlayerWorldHUDStateChange change)
    {
        if (change == PlayerWorldHUDStateChange.All) Push(playerIndex);
    }

    private void Push(int playerIndex)
    {
        stateSystem.SetCanCallEmergencyCarts(
            playerIndex,
            deliverySystem.GetState(playerIndex) == EmergencyCartDeliverySystem.CallState.Ready
        );
    }
}
