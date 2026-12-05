using LightSide;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Pops a short text in every active player's Banner layer the moment a
/// match-flow session goes live: "CHECKOUT OPEN!", "FLASH SALE!".
/// See Docs/Design/ui-architecture.md.
///
/// Presentation only: MatchFlowDirector raises the phase change; this view
/// shows one label per player for a moment. A session type with an empty
/// text has no shoutout, and neither has a checkout session that opens no
/// station (the opening cart drop). The label look lives in the label prefab.
///
/// Entry animation: the letters pop in one after another. This view only
/// moves the front of the label's UniText Reveal style from 0 to 100%; how
/// one letter pops (length, overshoot) is that style's Pop effect, on the
/// label prefab. A label without a Reveal style just appears.
/// </summary>
[DisallowMultipleComponent]
public sealed class SessionShoutoutView : MonoBehaviour
{
    private const int MaxViews = PlayerViewService.MaxViews;

    [Header("References")]
    [Tooltip("Auto-found if left empty.")]
    [SerializeField] private MatchFlowDirector flowDirector;

    [Tooltip("Auto-found if left empty.")]
    [SerializeField] private ViewportCanvasSystem viewportCanvas;

    [Tooltip("Prefab with the UniText label. One copy goes into each player's Banner layer.")]
    [SerializeField] private UniText labelPrefab;

    [Header("Texts (empty = no shoutout)")]
    [Tooltip("Checkout Window goes live: the stations open.")]
    [SerializeField] private string checkoutText = "CHECKOUT OPEN!";
    [Tooltip("Checkout + Restock goes live.")]
    [SerializeField] private string checkoutRestockText = "CHECKOUT OPEN!";
    [Tooltip("Zone Loot goes live: the loot starts dropping.")]
    [SerializeField] private string zoneLootText = "FLASH SALE!";
    [Tooltip("Tutorial Zone Loot goes live.")]
    [SerializeField] private string tutorialZoneLootText = "FLASH SALE!";

    [Header("Timing")]
    [Tooltip("Seconds the text stays on screen, counted from the moment it starts to pop in.")]
    [Min(0.1f)]
    [SerializeField] private float showSeconds = 2f;
    [Tooltip("Seconds for the letters to pop in one after another, first to last. 0 = all letters pop together. How one letter pops is the Reveal style on the label prefab.")]
    [Min(0f)]
    [SerializeField] private float letterCascadeSeconds = 0.22f;

    [Header("Hooks")]
    [Tooltip("Raised once per shoutout, for a sound.")]
    [SerializeField] private UnityEvent onShoutout;

    [SerializeField] private bool logShoutouts = true;

    private readonly UniText[] labels = new UniText[MaxViews];
    private readonly RevealModifier[] reveals = new RevealModifier[MaxViews];
    private string currentText;
    private bool visible;
    private bool cascading;
    private float shownAtTime;
    private int shownAtFrame;

    #region Unity

    private void Awake()
    {
        if (flowDirector == null)
            flowDirector = FindFirstObjectByType<MatchFlowDirector>();

        if (viewportCanvas == null)
            viewportCanvas = ViewportCanvasSystem.Instance != null
                ? ViewportCanvasSystem.Instance
                : FindFirstObjectByType<ViewportCanvasSystem>();

        if (labelPrefab == null)
            Debug.LogError("[UI] SessionShoutoutView has no label prefab. The shoutout will not show.", this);
    }

    private void OnEnable()
    {
        if (flowDirector != null)
            flowDirector.OnSessionPhaseChanged += HandleSessionPhaseChanged;

        if (viewportCanvas != null)
            viewportCanvas.LayoutChanged += Refresh;

        Refresh();
    }

    private void OnDisable()
    {
        if (flowDirector != null)
            flowDirector.OnSessionPhaseChanged -= HandleSessionPhaseChanged;

        if (viewportCanvas != null)
            viewportCanvas.LayoutChanged -= Refresh;

        visible = false;
        Refresh();
    }

    // Presentation animation: unscaled time.
    private void Update()
    {
        if (!visible) return;

        float elapsed = Time.unscaledTime - shownAtTime;

        if (elapsed >= showSeconds)
        {
            visible = false;
            Refresh();
            return;
        }

        // The text must be drawn once at front 0 first, or the first letters appear without their pop.
        if (!cascading || Time.frameCount <= shownAtFrame + 1) return;

        float front = letterCascadeSeconds > 0f ? Mathf.Clamp01(elapsed / letterCascadeSeconds) : 1f;
        SetRevealFront(front * 100f);
        if (front >= 1f) cascading = false;
    }

    #endregion

    #region Flow Events

    private void HandleSessionPhaseChanged(int sessionIndex, MatchFlowSession session, MatchFlowSessionPhase phase)
    {
        if (session == null || phase != MatchFlowSessionPhase.Active) return;

        // A checkout session that opens no station is a plain cart drop: nothing opens, nothing to shout.
        if (OpensNoStation(session)) return;

        string text = TextFor(session.type);
        if (string.IsNullOrEmpty(text)) return;

        Show(text);
    }

    private static bool OpensNoStation(MatchFlowSession session)
    {
        return (session.type == MatchFlowSessionType.CheckoutWindow ||
                session.type == MatchFlowSessionType.CheckoutRestock) &&
               session.checkoutStations == CheckoutStationMask.None;
    }

    private string TextFor(MatchFlowSessionType type)
    {
        switch (type)
        {
            case MatchFlowSessionType.CheckoutWindow: return checkoutText;
            case MatchFlowSessionType.CheckoutRestock: return checkoutRestockText;
            case MatchFlowSessionType.ZoneLoot: return zoneLootText;
            case MatchFlowSessionType.TutorialZoneLoot: return tutorialZoneLootText;
            default: return null;
        }
    }

    #endregion

    #region Labels

    /// <summary>Shows a text in every active player view for Show Seconds.</summary>
    public void Show(string text)
    {
        if (string.IsNullOrEmpty(text)) return;

        currentText = text;
        visible = true;
        shownAtTime = Time.unscaledTime;
        shownAtFrame = Time.frameCount;
        cascading = true;

        Refresh();
        SetRevealFront(0f);

        if (logShoutouts) Debug.Log($"[UI] Session shoutout: {text}", this);

        onShoutout?.Invoke();
    }

    // How much of the text is revealed, 0 to 100. Letters the front passes play the label's Pop effect.
    private void SetRevealFront(float percent)
    {
        UnitValue front = UnitValue.Percent(percent);

        for (int i = 0; i < MaxViews; i++)
        {
            if (reveals[i] != null) reveals[i].Front = front;
        }
    }

    // Makes every label match the current text, visibility and player views.
    private void Refresh()
    {
        if (viewportCanvas == null || !viewportCanvas.IsReady) return;

        for (int i = 0; i < MaxViews; i++)
        {
            bool showHere = visible && viewportCanvas.IsPlayerViewActive(i + 1);
            UniText label = showHere ? GetOrCreateLabel(i) : labels[i];
            if (label == null) continue;

            if (showHere && label.Text != currentText)
                label.Text = currentText;

            label.IsVisible = showHere;
        }
    }

    private UniText GetOrCreateLabel(int slot)
    {
        if (labels[slot] != null || labelPrefab == null) return labels[slot];

        if (!viewportCanvas.TryGetPlayerLayer(slot + 1, ViewportCanvasSystem.PlayerLayer.Banner, out RectTransform layer))
            return null;

        UniText label = Instantiate(labelPrefab, layer, false);
        label.name = $"P{slot + 1} Session Shoutout";
        labels[slot] = label;
        reveals[slot] = label.GetModifier<RevealModifier>();
        return label;
    }

    #endregion
}
