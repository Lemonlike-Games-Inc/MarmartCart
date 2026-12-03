using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Shows each tutorial player's control hints, mission list and test timer in
/// the HUD layer of their view (ViewportCanvasSystem), from what their
/// TutorialCourse reports. Presentation only: it reads the course and the
/// player's device, and changes nothing in the game.
/// See Docs/Design/onboarding-tutorial.md and ui-architecture.md.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialUIPresenter : MonoBehaviour
{
    private const int MaxViews = PlayerViewService.MaxViews;

    [Header("References")]
    [SerializeField] private TutorialUIProfile profile;

    [Tooltip("Auto-found if left empty.")]
    [SerializeField] private ViewportCanvasSystem viewportCanvas;

    [Tooltip("Empty: every active TutorialCourse in the scene.")]
    [SerializeField] private TutorialCourse[] courses;

    [Header("Test Timer")]
    [Tooltip("For our testing only: shows the course and section time at the top of each view.")]
    [SerializeField] private bool showTestTimer = true;

    [Header("Pressed Feedback")]
    [Tooltip("How far a stick or trigger must be pushed to count as pressed.")]
    [Range(0.05f, 0.95f)]
    [SerializeField] private float analogPressThreshold = 0.35f;

    private sealed class PlayerUi
    {
        public TutorialCourse Course;
        public TutorialControlHintsView Hints;
        public TutorialMissionListView Missions;
        public TutorialTestTimerView Timer;
        public TutorialSection MissionSection;
        public TutorialControlHint ShownHints;
        public int LastTimerTenths = -1;
    }

    // Element 0 = P1. Null where no course exists for that player.
    private readonly PlayerUi[] players = new PlayerUi[MaxViews];

    #region Unity

    private void Awake()
    {
        if (viewportCanvas == null)
            viewportCanvas = ViewportCanvasSystem.Instance != null
                ? ViewportCanvasSystem.Instance
                : FindFirstObjectByType<ViewportCanvasSystem>();

        if (courses == null || courses.Length == 0)
            courses = FindObjectsByType<TutorialCourse>(FindObjectsSortMode.None);

        for (int i = 0; i < courses.Length; i++)
        {
            TutorialCourse course = courses[i];
            if (course == null) continue;

            int slot = course.PlayerIndex - 1;
            if (slot < 0 || slot >= MaxViews || players[slot] != null) continue;

            players[slot] = new PlayerUi { Course = course };
        }

        if (profile == null)
            Debug.LogError("[UI] TutorialUIPresenter has no TutorialUIProfile. The tutorial UI will not show.", this);
    }

    private void OnEnable()
    {
        for (int i = 0; i < MaxViews; i++)
        {
            if (players[i] == null) continue;

            TutorialCourse course = players[i].Course;
            course.SectionStarted += HandleSectionChanged;
            course.SectionCompleted += HandleSectionChanged;
            course.SectionRestarted += HandleSectionChanged;
            course.MissionCompleted += HandleMissionCompleted;
        }

        if (viewportCanvas != null) viewportCanvas.LayoutChanged += RefreshAll;

        RefreshAll();
    }

    // The canvas may become ready after OnEnable.
    private void Start()
    {
        RefreshAll();
    }

    private void OnDisable()
    {
        for (int i = 0; i < MaxViews; i++)
        {
            if (players[i] == null || players[i].Course == null) continue;

            TutorialCourse course = players[i].Course;
            course.SectionStarted -= HandleSectionChanged;
            course.SectionCompleted -= HandleSectionChanged;
            course.SectionRestarted -= HandleSectionChanged;
            course.MissionCompleted -= HandleMissionCompleted;
        }

        if (viewportCanvas != null) viewportCanvas.LayoutChanged -= RefreshAll;
    }

    private void OnDestroy()
    {
        for (int i = 0; i < MaxViews; i++)
        {
            PlayerUi ui = players[i];
            if (ui == null) continue;

            if (ui.Hints != null) Destroy(ui.Hints.gameObject);
            if (ui.Missions != null) Destroy(ui.Missions.gameObject);
            if (ui.Timer != null) Destroy(ui.Timer.gameObject);
        }
    }

    private void Update()
    {
#if UNITY_EDITOR
        ApplyProfileEditsLive();
#endif

        for (int i = 0; i < MaxViews; i++)
        {
            PlayerUi ui = players[i];
            if (ui == null) continue;

            if (ui.Hints != null && ui.ShownHints != TutorialControlHint.None)
                ui.Hints.SetPressed(ReadPressed(ui.Course.CartControl) & ui.ShownHints);

            if (ui.Missions != null && ui.MissionSection != null &&
                ui.MissionSection.State == TutorialSection.SectionState.Active)
            {
                ui.Missions.RefreshProgress();
            }

            if (ui.Timer != null) UpdateTimer(ui);
        }
    }

    #endregion

    #region Course Events

    private void HandleSectionChanged(TutorialCourse course, TutorialSection section)
    {
        Refresh(FindUi(course), true);
    }

    private void HandleMissionCompleted(TutorialCourse course, TutorialMission mission)
    {
        Refresh(FindUi(course), true);
    }

    #endregion

    #region Views

    private void RefreshAll()
    {
        for (int i = 0; i < MaxViews; i++) Refresh(players[i], false);
    }

    // Makes one player's views match their course: views exist and are laid
    // out, hint rows cover every section entered so far, and the mission list
    // shows the section the player is in.
    private void Refresh(PlayerUi ui, bool animate)
    {
        if (ui == null || !EnsureViews(ui)) return;

        TutorialCourse course = ui.Course;
        TutorialControlHint hints = TutorialControlHint.None;

        for (int i = 0; i < course.SectionCount; i++)
        {
            TutorialSection section = course.GetSection(i);
            if (section != null && section.HasStarted) hints |= section.HintsOn;
        }

        ui.ShownHints = hints;
        if (ui.Hints != null) ui.Hints.SetHints(hints, profile);

        if (ui.Missions == null) return;

        TutorialSection current = course.LastStartedSection;

        if (current != ui.MissionSection)
        {
            ui.MissionSection = current;
            ui.Missions.SetMissions(current);
        }
        else
        {
            ui.Missions.RefreshDone(animate);
        }
    }

    private bool EnsureViews(PlayerUi ui)
    {
        if (profile == null || viewportCanvas == null || !viewportCanvas.IsReady) return false;

        int playerIndex = ui.Course.PlayerIndex;
        bool viewActive = viewportCanvas.IsPlayerViewActive(playerIndex);

        if (!viewActive)
        {
            SetViewsActive(ui, false);
            return false;
        }

        if (!viewportCanvas.TryGetPlayerLayer(playerIndex, ViewportCanvasSystem.PlayerLayer.Hud, out RectTransform layer))
            return false;

        if (ui.Hints == null && profile.ControlHintsPrefab != null)
        {
            ui.Hints = Instantiate(profile.ControlHintsPrefab, layer, false);
            ui.Hints.name = $"P{playerIndex} Tutorial Control Hints";
            Stretch((RectTransform)ui.Hints.transform);
        }

        if (ui.Missions == null && profile.MissionListPrefab != null)
        {
            ui.Missions = Instantiate(profile.MissionListPrefab, layer, false);
            ui.Missions.name = $"P{playerIndex} Tutorial Mission List";
            Stretch((RectTransform)ui.Missions.transform);
            ui.MissionSection = null;
            ui.Missions.SetMissions(null);
        }

        if (ui.Timer == null && showTestTimer && profile.TestTimerPrefab != null)
        {
            ui.Timer = Instantiate(profile.TestTimerPrefab, layer, false);
            ui.Timer.name = $"P{playerIndex} Tutorial Test Timer";
            Stretch((RectTransform)ui.Timer.transform);
            ui.LastTimerTenths = -1;
        }

        SetViewsActive(ui, true);

        int playerCount = viewportCanvas.ActivePlayerCount;
        if (ui.Hints != null) ui.Hints.ApplyLayout(profile.GetHintsLayout(playerCount));
        if (ui.Missions != null) ui.Missions.ApplyLayout(profile.GetMissionsLayout(playerCount));
        if (ui.Timer != null) ui.Timer.ApplyLayout(profile.GetTimerLayout(playerCount));

        return true;
    }

#if UNITY_EDITOR
    private TutorialPanelLayout liveHints;
    private TutorialPanelLayout liveMissions;
    private TutorialPanelLayout liveTimer;

    // Editor only: offsets and scales changed in the profile during Play Mode
    // show at once. In a build the layouts are applied on course events only.
    private void ApplyProfileEditsLive()
    {
        if (profile == null || viewportCanvas == null || !viewportCanvas.IsReady) return;

        int playerCount = viewportCanvas.ActivePlayerCount;
        TutorialPanelLayout hints = profile.GetHintsLayout(playerCount);
        TutorialPanelLayout missions = profile.GetMissionsLayout(playerCount);
        TutorialPanelLayout timer = profile.GetTimerLayout(playerCount);

        if (SameLayout(hints, liveHints) && SameLayout(missions, liveMissions) && SameLayout(timer, liveTimer)) return;

        liveHints = hints;
        liveMissions = missions;
        liveTimer = timer;

        for (int i = 0; i < MaxViews; i++)
        {
            PlayerUi ui = players[i];
            if (ui == null) continue;

            if (ui.Hints != null) ui.Hints.ApplyLayout(hints);
            if (ui.Missions != null) ui.Missions.ApplyLayout(missions);
            if (ui.Timer != null) ui.Timer.ApplyLayout(timer);
        }
    }

    private static bool SameLayout(in TutorialPanelLayout a, in TutorialPanelLayout b)
    {
        return a.offset == b.offset && Mathf.Approximately(a.scale, b.scale);
    }
#endif

    private static void SetViewsActive(PlayerUi ui, bool active)
    {
        if (ui.Hints != null && ui.Hints.gameObject.activeSelf != active) ui.Hints.gameObject.SetActive(active);
        if (ui.Missions != null && ui.Missions.gameObject.activeSelf != active) ui.Missions.gameObject.SetActive(active);
        if (ui.Timer != null && ui.Timer.gameObject.activeSelf != active) ui.Timer.gameObject.SetActive(active);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private PlayerUi FindUi(TutorialCourse course)
    {
        for (int i = 0; i < MaxViews; i++)
        {
            if (players[i] != null && players[i].Course == course) return players[i];
        }

        return null;
    }

    #endregion

    #region Timer and Pressed Feedback

    private void UpdateTimer(PlayerUi ui)
    {
        TutorialCourse course = ui.Course;
        int tenths = Mathf.FloorToInt(course.Seconds * 10f);
        if (tenths == ui.LastTimerTenths) return;

        ui.LastTimerTenths = tenths;

        TutorialSection section = course.LastStartedSection;
        ui.Timer.SetTimes(
            course.Seconds,
            section != null ? section.DisplayName : null,
            section != null ? section.Seconds : 0f);
    }

    // Reads the pad itself, not the cart: a locked control (Drift in section 1)
    // must still light up its row when the hint is on screen.
    private TutorialControlHint ReadPressed(CartControlScript control)
    {
        Gamepad pad = control != null ? control.PairedDevice as Gamepad : null;
        if (pad == null) return TutorialControlHint.None;

        float threshold = analogPressThreshold;
        float thresholdSquared = threshold * threshold;
        TutorialControlHint pressed = TutorialControlHint.None;

        if (pad.leftStick.ReadValue().sqrMagnitude > thresholdSquared) pressed |= TutorialControlHint.Steer;
        if (pad.buttonEast.isPressed) pressed |= TutorialControlHint.MoveBackward;
        if (pad.rightShoulder.isPressed) pressed |= TutorialControlHint.Drift;
        if (pad.rightTrigger.ReadValue() > threshold) pressed |= TutorialControlHint.Speedup;
        if (pad.buttonWest.isPressed) pressed |= TutorialControlHint.Checkout;
        if (pad.rightStick.ReadValue().sqrMagnitude > thresholdSquared) pressed |= TutorialControlHint.Aim;
        if (pad.leftTrigger.ReadValue() > threshold) pressed |= TutorialControlHint.UseItem;
        if (pad.leftShoulder.isPressed) pressed |= TutorialControlHint.SwapItem;

        return pressed;
    }

    #endregion
}
