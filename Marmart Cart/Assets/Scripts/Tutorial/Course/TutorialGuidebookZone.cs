using UnityEngine;

/// <summary>
/// A trigger box that opens guidebook pages when the player's leading cart
/// drives into it: in the middle of a section (for example the box around the
/// groceries they cannot pick up yet), or at its exit once the missions are
/// done. It can also switch objects off at that moment. It fires once.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(TutorialTriggerZone))]
public sealed class TutorialGuidebookZone : MonoBehaviour
{
    [Tooltip("Pages to open, by the page object's name in the Tutorial Guidebook prefab. The book opens on the first one.")]
    [SerializeField] private string[] guidebookPages;

    [Tooltip(
        "On: the box only works once every mission of its section is done (a page at the exit). " +
        "Off: it works while the section is running.")]
    [SerializeField] private bool afterSectionDone;

    [Tooltip("On: the pages open only if the player owns no follower cart when they drive in.")]
    [SerializeField] private bool onlyWithoutCarts;

    [Tooltip("Open the pages by themselves this many seconds after the section starts, if the player has not driven in yet. 0: never.")]
    [Min(0f)]
    [SerializeField] private float openAfterSeconds;

    [Tooltip(
        "Objects switched off when this zone fires, for example the groceries the player must not pick up yet. " +
        "They stay off for the rest of the course, also after a restart.")]
    [SerializeField] private GameObject[] turnOffWhenFired;

    private TutorialTriggerZone zone;
    private TutorialCourse course;
    private TutorialSection section;
    private float openAtTime;

    private void Awake()
    {
        zone = GetComponent<TutorialTriggerZone>();
        course = GetComponentInParent<TutorialCourse>(true);
        section = GetComponentInParent<TutorialSection>(true);
        enabled = false;

        if (course == null || section == null)
        {
            Debug.LogError("[Tutorial] TutorialGuidebookZone must sit under a TutorialSection of a TutorialCourse.", this);
            return;
        }

        course.SectionStarted += HandleSectionStarted;
        course.SectionCompleted += HandleSectionCompleted;
    }

    private void OnDestroy()
    {
        if (course != null)
        {
            course.SectionStarted -= HandleSectionStarted;
            course.SectionCompleted -= HandleSectionCompleted;
        }

        if (zone != null) zone.Entered -= HandleEntered;
    }

    // Runs only while waiting for Open After Seconds.
    private void Update()
    {
        if (Time.time >= openAtTime) Fire();
    }

    private void HandleSectionStarted(TutorialCourse startedCourse, TutorialSection startedSection)
    {
        if (startedSection == section && !afterSectionDone) StartListening();
    }

    private void HandleSectionCompleted(TutorialCourse completedCourse, TutorialSection completedSection)
    {
        if (completedSection != section) return;

        if (afterSectionDone) StartListening();
        else StopListening();
    }

    private void StartListening()
    {
        zone.Entered -= HandleEntered;
        zone.Entered += HandleEntered;
        zone.SetArmed(true);

        if (openAfterSeconds > 0f)
        {
            openAtTime = Time.time + openAfterSeconds;
            enabled = true;
        }
    }

    private void HandleEntered(TutorialTriggerZone enteredZone)
    {
        Fire();
    }

    private void Fire()
    {
        StopListening();

        if (turnOffWhenFired != null)
        {
            for (int i = 0; i < turnOffWhenFired.Length; i++)
            {
                if (turnOffWhenFired[i] != null) turnOffWhenFired[i].SetActive(false);
            }
        }

        if (onlyWithoutCarts && course.Chain != null && course.Chain.GetOwnedFollowerCount() > 0) return;

        course.RequestGuidebook(guidebookPages);
    }

    private void StopListening()
    {
        enabled = false;
        zone.Entered -= HandleEntered;
        zone.SetArmed(false);
    }
}
