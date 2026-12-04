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
/// text has no shoutout. The label look lives in the label prefab.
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
    [Tooltip("Seconds the text stays on screen.")]
    [Min(0.1f)]
    [SerializeField] private float showSeconds = 1.2f;
    [Tooltip("The text starts this much bigger and settles to its normal size.")]
    [Min(1f)]
    [SerializeField] private float popScale = 1.35f;
    [Tooltip("Seconds the settle takes.")]
    [Min(0.01f)]
    [SerializeField] private float popSeconds = 0.18f;

    [Header("Hooks")]
    [Tooltip("Raised once per shoutout, for a sound.")]
    [SerializeField] private UnityEvent onShoutout;

    [SerializeField] private bool logShoutouts = true;

    private readonly UniText[] labels = new UniText[MaxViews];
    private string currentText;
    private bool visible;
    private float shownAtTime;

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

        if (elapsed <= popSeconds + Time.unscaledDeltaTime) ApplyScale(ScaleAt(elapsed));
    }

    #endregion

    #region Flow Events

    private void HandleSessionPhaseChanged(int sessionIndex, MatchFlowSession session, MatchFlowSessionPhase phase)
    {
        if (session == null || phase != MatchFlowSessionPhase.Active) return;

        string text = TextFor(session.type);
        if (string.IsNullOrEmpty(text)) return;

        Show(text);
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

        Refresh();
        ApplyScale(ScaleAt(0f));

        if (logShoutouts) Debug.Log($"[UI] Session shoutout: {text}", this);

        onShoutout?.Invoke();
    }

    private float ScaleAt(float elapsed)
    {
        float t = Mathf.Clamp01(elapsed / popSeconds);
        return Mathf.Lerp(popScale, 1f, 1f - (1f - t) * (1f - t));
    }

    private void ApplyScale(float scale)
    {
        Vector3 localScale = new Vector3(scale, scale, 1f);

        for (int i = 0; i < MaxViews; i++)
        {
            if (labels[i] != null) labels[i].transform.localScale = localScale;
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
        return label;
    }

    #endregion
}
