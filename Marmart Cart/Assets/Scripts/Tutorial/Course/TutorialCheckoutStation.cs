using UnityEngine;

/// <summary>
/// Opens a checkout station inside a tutorial course, which has no match flow
/// to do it. The station is closed until its section starts, and opens a
/// moment after the player has closed that section's guidebook, so they see
/// it open. It stays open for the rest of the course.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialCheckoutStation : MonoBehaviour
{
    [Tooltip("Empty: the CheckoutStationFlowController on this object or under it.")]
    [SerializeField] private CheckoutStationFlowController station;

    [Tooltip("Seconds between the player closing the guidebook and the station opening.")]
    [Min(0f)]
    [SerializeField] private float openDelay = 0.5f;

    private TutorialCourse course;
    private TutorialSection section;
    private bool waitingToOpen;
    private float secondsWithoutBook;

    private void Awake()
    {
        if (station == null) station = GetComponentInChildren<CheckoutStationFlowController>(true);
        course = GetComponentInParent<TutorialCourse>(true);
        section = GetComponentInParent<TutorialSection>(true);

        if (station == null || course == null || section == null)
        {
            Debug.LogError(
                "[Tutorial] TutorialCheckoutStation needs a CheckoutStationFlowController and must sit under a TutorialSection of a TutorialCourse.",
                this);
            enabled = false;
            return;
        }

        course.SectionStarted += HandleSectionStarted;
    }

    // The station counts as available until something closes it.
    private void Start()
    {
        station.SetOpen(false);
        enabled = waitingToOpen;
    }

    private void OnDestroy()
    {
        if (course != null) course.SectionStarted -= HandleSectionStarted;
    }

    private void HandleSectionStarted(TutorialCourse startedCourse, TutorialSection startedSection)
    {
        if (startedSection != section || station == null || station.IsOpen) return;

        waitingToOpen = true;
        secondsWithoutBook = 0f;
        enabled = true;
    }

    // Runs only while waiting to open.
    private void Update()
    {
        if (course.IsReading)
        {
            secondsWithoutBook = 0f;
            return;
        }

        secondsWithoutBook += Time.deltaTime;
        if (secondsWithoutBook < openDelay) return;

        waitingToOpen = false;
        enabled = false;
        station.SetOpen(true);

        Debug.Log($"[Tutorial] P{course.PlayerIndex} checkout station '{station.name}' opened.", this);
    }
}
