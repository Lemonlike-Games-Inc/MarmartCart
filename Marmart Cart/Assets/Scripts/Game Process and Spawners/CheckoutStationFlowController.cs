using System;
using UnityEngine;

public enum CheckoutStationId
{
    North,
    East,
    South,
    West
}

public enum CheckoutStationState
{
    Closed,
    Telegraphing,
    Open
}

/// <summary>
/// Match-flow wrapper around one existing checkout station.
///
/// Closing a station prevents NEW entry. If a player is already checking out,
/// their committed checkout session is allowed to finish normally.
/// </summary>
[DisallowMultipleComponent]
public class CheckoutStationFlowController : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private CheckoutStationId stationId = CheckoutStationId.North;

    [Header("Checkout")]
    [SerializeField] private CheckOutManager checkOutManager;

    [Header("Pit Availability Visual")]
    [Tooltip(
        "Root containing the checkout pit's open-state mesh, lights, and VFX. " +
        "It is enabled only while this station is open; telegraph and closed " +
        "states keep it disabled. Assign a child object, not this controller's " +
        "own GameObject."
    )]
    [SerializeField] private GameObject onOffVisuals;

    [Header("Optional Prototype State Visuals")]
    [SerializeField] private GameObject telegraphIndicator;
    [SerializeField] private GameObject openIndicator;
    [SerializeField] private GameObject closedIndicator;

    [Header("Runtime - Read Only")]
    [SerializeField] private bool isOpen;
    [SerializeField] private bool isTelegraphing;

    private CheckoutStationState lastRaisedState = CheckoutStationState.Closed;
    private float telegraphEndTime;
    private bool hasOpenCountdown;

    public CheckoutStationId StationId => stationId;
    public bool IsOpen => isOpen;

    public CheckoutStationState State =>
        isOpen ? CheckoutStationState.Open :
        isTelegraphing ? CheckoutStationState.Telegraphing :
        CheckoutStationState.Closed;

    /// <summary>
    /// True while telegraphing with a known time to opening. A telegraph
    /// started without a duration has no countdown.
    /// </summary>
    public bool HasOpenCountdown => isTelegraphing && hasOpenCountdown;

    /// <summary>Game-time seconds until this station opens; 0 without a countdown.</summary>
    public float SecondsUntilOpen => HasOpenCountdown ? Mathf.Max(0f, telegraphEndTime - Time.time) : 0f;

    /// <summary>
    /// Raised only on a real closed-to-open transition. Reapplying SetOpen(true)
    /// to an already-open station does not replay opening feedback.
    /// </summary>
    public event Action OnStationOpened;

    /// <summary>
    /// Raised when State changes. For presentation (outline, label); a new
    /// listener reads State once for the current value.
    /// </summary>
    public event Action<CheckoutStationState> OnStateChanged;

    private void Awake()
    {
        if (checkOutManager == null) checkOutManager = GetComponent<CheckOutManager>();

        RefreshPitAvailabilityVisual();
    }

    private void OnEnable()
    {
        RefreshPitAvailabilityVisual();
    }

    public void SetTelegraphing(bool telegraphing)
    {
        SetTelegraphing(telegraphing, 0f);
    }

    /// <param name="secondsUntilOpen">Time until the caller opens the station; 0 or less = unknown.</param>
    public void SetTelegraphing(bool telegraphing, float secondsUntilOpen)
    {
        if (telegraphing)
        {
            ApplyOpen(false);

            isTelegraphing = true;
            hasOpenCountdown = secondsUntilOpen > 0f;
            telegraphEndTime = Time.time + Mathf.Max(0f, secondsUntilOpen);
        }
        else
        {
            isTelegraphing = false;
        }

        if (telegraphIndicator != null) telegraphIndicator.SetActive(telegraphing);

        RaiseStateIfChanged();
    }

    public void SetOpen(bool open)
    {
        bool wasOpen = isOpen;

        ApplyOpen(open);
        RaiseStateIfChanged();

        if (open && !wasOpen)
        {
            OnStationOpened?.Invoke();
        }
    }

    private void ApplyOpen(bool open)
    {
        isOpen = open;
        isTelegraphing = false;

        if (checkOutManager != null)
        {
            if (open) checkOutManager.EnableStation();
            else checkOutManager.DisableStation();
        }

        if (telegraphIndicator != null) telegraphIndicator.SetActive(false);
        if (openIndicator != null) openIndicator.SetActive(open);
        if (closedIndicator != null) closedIndicator.SetActive(!open);

        RefreshPitAvailabilityVisual();
    }

    private void RaiseStateIfChanged()
    {
        CheckoutStationState state = State;
        if (state == lastRaisedState) return;

        lastRaisedState = state;
        OnStateChanged?.Invoke(state);
    }

    private void RefreshPitAvailabilityVisual()
    {
        if (onOffVisuals == null) return;

        if (onOffVisuals == gameObject)
        {
            Debug.LogError(
                "[CheckoutStationFlowController] On Off Visuals must reference " +
                "a child visual root, not the CheckoutStationFlowController's " +
                "own GameObject.",
                this
            );
            return;
        }

        onOffVisuals.SetActive(isOpen);
    }
}
