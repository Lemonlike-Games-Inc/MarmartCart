using UnityEngine;

/// <summary>
/// One section of a tutorial course, on the section's root object. It waits
/// until the section before it is complete, starts (on its enter trigger, or
/// at once), runs its missions, and opens its gate when all of them are done.
/// See Docs/Design/onboarding-tutorial.md.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialSection : MonoBehaviour
{
    public enum StartMode
    {
        [Tooltip("Starts when the leading cart drives into the enter trigger.")]
        OnEnterTrigger,

        [Tooltip("Starts as soon as the section before it is complete (the first section: when the course begins).")]
        Immediately
    }

    public enum SectionState
    {
        Waiting,
        Armed,
        Active,
        Complete
    }

    [SerializeField] private string displayName = "Section";

    [Tooltip(
        "The headline of this section's first guidebook page. It is shown on the gate that leads here, " +
        "so the player sees the page coming. Empty: the Display Name.")]
    [SerializeField] private string headline;

    [SerializeField] private StartMode startMode = StartMode.OnEnterTrigger;

    [Tooltip("Empty: the first TutorialTriggerZone under this object that is not a mission.")]
    [SerializeField] private TutorialTriggerZone enterTrigger;

    [Tooltip("Empty: every TutorialMission under this object, in hierarchy order.")]
    [SerializeField] private TutorialMission[] missions;

    [Tooltip("Optional. Empty: the first TutorialSectionGate under this object, if any.")]
    [SerializeField] private TutorialSectionGate gate;

    [Tooltip("HUD parts that appear when this section starts and stay on for the rest of the course.")]
    [SerializeField] private PlayerHudPart hudPartsOn = PlayerHudPart.None;

    [Tooltip(
        "Cart controls that unlock when this section starts and stay unlocked for the rest of the course. " +
        "Only Drift and Speedup count; Drive is locked only while the guidebook is open.")]
    [SerializeField] private CartControlPart controlsOn = CartControlPart.None;

    [Tooltip("Control hint rows that appear when this section starts and stay for the rest of the course.")]
    [SerializeField] private TutorialControlHint hintsOn = TutorialControlHint.None;

    [Tooltip(
        "Guidebook pages this section opens when it starts, by the page object's name in the Tutorial Guidebook prefab. " +
        "The book opens on the first one. Empty: no book.")]
    [SerializeField] private string[] guidebookPages;

    [Tooltip(
        "Where a restart puts the player: position and facing (blue arrow). Empty: a child named StartSpot. " +
        "The first section's spot is also where the player spawns.")]
    [SerializeField] private Transform startSpot;

    [Header("Start State")]
    [Tooltip("On: the player's Hype is set to Start Hype Percent when this section starts, and again on a restart.")]
    [SerializeField] private bool setHypeOnStart;

    [Range(0f, 100f)]
    [SerializeField] private float startHypePercent;

    private const string StartSpotName = "StartSpot";

    private TutorialCourse course;
    private TutorialCartSupply[] cartSupplies;
    private TutorialGrocerySupply[] grocerySupplies;
    private TutorialDummyChain[] dummies;
    private float startTime;
    private float finalSeconds;
    private bool startingMissions;

    public string DisplayName => displayName;
    public string Headline => string.IsNullOrEmpty(headline) ? displayName : headline;

    /// <summary>This section's gate, or null. Known once the course has begun.</summary>
    public TutorialSectionGate Gate => gate;
    public PlayerHudPart HudPartsOn => hudPartsOn;
    public CartControlPart ControlsOn => controlsOn;
    public TutorialControlHint HintsOn => hintsOn;
    /// <summary>Cart supplies under this section. A restart puts their carts back.</summary>
    public int CartSupplyCount => cartSupplies != null ? cartSupplies.Length : 0;

    public void ResetCartSupplies()
    {
        if (cartSupplies == null) return;

        for (int i = 0; i < cartSupplies.Length; i++)
        {
            if (cartSupplies[i] != null) cartSupplies[i].ResetCarts();
        }
    }

    /// <summary>True when the cart was placed in this section (one of its cart supplies holds it).</summary>
    public bool SuppliesCart(ChainedCartManager cart)
    {
        if (cartSupplies == null) return false;

        for (int i = 0; i < cartSupplies.Length; i++)
        {
            if (cartSupplies[i] != null && cartSupplies[i].Contains(cart)) return true;
        }

        return false;
    }

    /// <summary>True when this section has placed groceries. A restart refills them and empties the player's carts.</summary>
    public bool OffersGroceries
    {
        get
        {
            if (grocerySupplies == null) return false;

            for (int i = 0; i < grocerySupplies.Length; i++)
            {
                if (grocerySupplies[i] != null && grocerySupplies[i].GroceryCount > 0) return true;
            }

            return false;
        }
    }

    /// <summary>Puts every dummy chain of this section back to its full line.</summary>
    public void ResetDummies()
    {
        if (dummies == null) return;

        for (int i = 0; i < dummies.Length; i++)
        {
            if (dummies[i] != null) dummies[i].ResetChain();
        }
    }

    public void RefillGrocerySupplies()
    {
        if (grocerySupplies == null) return;

        for (int i = 0; i < grocerySupplies.Length; i++)
        {
            if (grocerySupplies[i] != null) grocerySupplies[i].Refill();
        }
    }

    public bool SetsHypeOnStart => setHypeOnStart;
    public float StartHypePercent => startHypePercent;
    public int GuidebookPageCount => guidebookPages != null ? guidebookPages.Length : 0;

    public string GetGuidebookPage(int index)
    {
        return guidebookPages != null && index >= 0 && index < guidebookPages.Length ? guidebookPages[index] : null;
    }

    /// <summary>True once the player has entered this section (running or complete).</summary>
    public bool HasStarted => State == SectionState.Active || State == SectionState.Complete;
    public SectionState State { get; private set; }
    public int MissionCount => missions != null ? missions.Length : 0;

    /// <summary>This section's start spot, or null if it has none.</summary>
    public Transform StartSpot
    {
        get
        {
            if (startSpot == null) startSpot = transform.Find(StartSpotName);
            return startSpot;
        }
    }

    /// <summary>Time since this section started; frozen when it completes.</summary>
    public float Seconds => State == SectionState.Active ? Time.time - startTime : finalSeconds;

    public TutorialMission GetMission(int index)
    {
        return missions != null && index >= 0 && index < missions.Length ? missions[index] : null;
    }

    /// <summary>Called by the course before it begins.</summary>
    public void Initialize(TutorialCourse owner)
    {
        course = owner;

        if (missions == null || missions.Length == 0)
            missions = GetComponentsInChildren<TutorialMission>(true);

        if (gate == null) gate = GetComponentInChildren<TutorialSectionGate>(true);
        cartSupplies = GetComponentsInChildren<TutorialCartSupply>(true);
        grocerySupplies = GetComponentsInChildren<TutorialGrocerySupply>(true);
        dummies = GetComponentsInChildren<TutorialDummyChain>(true);

        if (enterTrigger == null && startMode == StartMode.OnEnterTrigger)
        {
            enterTrigger = FindEnterTrigger();

            if (enterTrigger == null)
            {
                Debug.LogError(
                    $"[Tutorial] Section '{displayName}' has no enter trigger. " +
                    "It will start as soon as the section before it is complete.",
                    this);
            }
        }

        if (gate != null) gate.Close();

        finalSeconds = 0f;
        State = SectionState.Waiting;
    }

    /// <summary>
    /// Called by the course when a test run starts at a later section, or
    /// when the player skips ahead: this section counts as done and its gate
    /// is open. Missions that have not started never do; running ones stop.
    /// The course is not told (no completed event from here).
    /// </summary>
    public void Skip()
    {
        if (State == SectionState.Complete) return;

        // A player can also skip in the middle of the course: this section may
        // be waiting for its enter trigger, or running its missions.
        if (enterTrigger != null)
        {
            enterTrigger.Entered -= HandleEntered;
            enterTrigger.SetArmed(false);
        }

        if (State == SectionState.Active)
        {
            for (int i = 0; i < missions.Length; i++)
            {
                if (missions[i] == null) continue;

                missions[i].Completed -= HandleMissionCompleted;
                missions[i].Cancel();
            }

            finalSeconds = Time.time - startTime;
        }
        else
        {
            finalSeconds = 0f;
        }

        State = SectionState.Complete;
        if (gate != null) gate.Open();
    }

    /// <summary>Called by the course when this section is the next one.</summary>
    public void Arm()
    {
        if (course == null || State != SectionState.Waiting) return;

        if (startMode == StartMode.Immediately || enterTrigger == null)
        {
            Begin();
            return;
        }

        State = SectionState.Armed;
        enterTrigger.Entered += HandleEntered;
        enterTrigger.SetArmed(true);
    }

    private void OnDestroy()
    {
        if (enterTrigger != null) enterTrigger.Entered -= HandleEntered;

        if (missions == null) return;

        for (int i = 0; i < missions.Length; i++)
        {
            if (missions[i] != null) missions[i].Completed -= HandleMissionCompleted;
        }
    }

    private void HandleEntered(TutorialTriggerZone zone)
    {
        zone.Entered -= HandleEntered;
        Begin();
    }

    private void Begin()
    {
        State = SectionState.Active;
        startTime = Time.time;
        course.NotifySectionStarted(this);
        StartMissions();
    }

    /// <summary>
    /// Called by the course on a restart: every mission of a running section
    /// starts again, also the ones already done. The section time keeps counting.
    /// </summary>
    public void RestartMissions()
    {
        if (State != SectionState.Active) return;

        for (int i = 0; i < missions.Length; i++)
        {
            if (missions[i] != null) missions[i].Cancel();
        }

        StartMissions();
    }

    private void StartMissions()
    {
        // A mission may complete inside Begin (its goal is already met), so
        // the all-done check waits until every mission has started.
        startingMissions = true;

        for (int i = 0; i < missions.Length; i++)
        {
            TutorialMission mission = missions[i];
            if (mission == null) continue;

            mission.Completed -= HandleMissionCompleted;
            mission.Completed += HandleMissionCompleted;
            mission.Begin(course);
        }

        startingMissions = false;
        FinishIfAllDone();
    }

    private void HandleMissionCompleted(TutorialMission mission)
    {
        mission.Completed -= HandleMissionCompleted;
        course.NotifyMissionCompleted(this, mission);

        if (!startingMissions) FinishIfAllDone();
    }

    private void FinishIfAllDone()
    {
        if (State != SectionState.Active) return;

        for (int i = 0; i < missions.Length; i++)
        {
            if (missions[i] != null && !missions[i].IsDone) return;
        }

        finalSeconds = Time.time - startTime;
        State = SectionState.Complete;

        if (gate != null) gate.Open();
        course.NotifySectionCompleted(this);
    }

    private TutorialTriggerZone FindEnterTrigger()
    {
        TutorialTriggerZone[] zones = GetComponentsInChildren<TutorialTriggerZone>(true);

        for (int i = 0; i < zones.Length; i++)
        {
            if (zones[i].TryGetComponent(out TutorialMission _)) continue;
            if (zones[i].TryGetComponent(out TutorialGuidebookZone _)) continue;

            return zones[i];
        }

        return null;
    }
}
