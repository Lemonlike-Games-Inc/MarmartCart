using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Presentation only. Drives the station's QuickOutline components from the
/// station state: a thick gold line while open, a thinner one while it is
/// about to open, nothing while closed.
/// </summary>
[DisallowMultipleComponent]
public class CheckoutStationOutline : MonoBehaviour
{
    // QuickOutline's own Inspector slider stops at 10; widths set from code are not limited.
    private const float MaxWidth = 40f;

    [Header("References")]
    [Tooltip("Empty: the CheckoutStationFlowController on this object or above it.")]
    [SerializeField] private CheckoutStationFlowController station;

    [Tooltip("QuickOutline components to drive. Empty: every Outline under this object.")]
    [SerializeField] private Outline[] outlines;

    [Header("Open")]
    [Tooltip("Outline All shows through shelves and over carts in front. Outline Visible is hidden by anything in front.")]
    [SerializeField] private Outline.Mode openMode = Outline.Mode.OutlineAll;
    [FormerlySerializedAs("openColorA")]
    [SerializeField] private Color openColor = new Color(1f, 0.72f, 0.05f, 1f);
    [Range(0f, MaxWidth)]
    [SerializeField] private float openWidth = 20f;

    [Header("About To Open")]
    [SerializeField] private bool showWhileTelegraphing = true;
    [SerializeField] private Outline.Mode telegraphMode = Outline.Mode.OutlineAll;
    [SerializeField] private Color telegraphColor = new Color(1f, 0.85f, 0.2f, 1f);
    [Range(0f, MaxWidth)]
    [SerializeField] private float telegraphWidth = 8f;

    private CheckoutStationState shownState = CheckoutStationState.Closed;

    private void Awake()
    {
        if (station == null) station = GetComponentInParent<CheckoutStationFlowController>(true);
        if (outlines == null || outlines.Length == 0) outlines = GetComponentsInChildren<Outline>(true);

        SetOutlinesEnabled(false);
    }

    private void OnEnable()
    {
        if (station == null) return;

        station.OnStateChanged += Show;
        Show(station.State);
    }

    private void OnDisable()
    {
        if (station != null) station.OnStateChanged -= Show;

        SetOutlinesEnabled(false);
    }

    private void Show(CheckoutStationState state)
    {
        shownState = state;

        bool open = state == CheckoutStationState.Open;
        bool visible = open || (state == CheckoutStationState.Telegraphing && showWhileTelegraphing);

        if (visible)
        {
            Outline.Mode mode = open ? openMode : telegraphMode;
            Color color = open ? openColor : telegraphColor;
            float width = open ? openWidth : telegraphWidth;

            for (int i = 0; i < outlines.Length; i++)
            {
                Outline outline = outlines[i];
                if (outline == null) continue;

                outline.OutlineMode = mode;
                outline.OutlineColor = color;
                outline.OutlineWidth = width;
            }
        }

        SetOutlinesEnabled(visible);
    }

    private void SetOutlinesEnabled(bool enabledState)
    {
        if (outlines == null) return;

        for (int i = 0; i < outlines.Length; i++)
        {
            Outline outline = outlines[i];
            if (outline != null && outline.enabled != enabledState) outline.enabled = enabledState;
        }
    }

#if UNITY_EDITOR
    // Lets the values be tuned live in Play Mode.
    private void OnValidate()
    {
        if (Application.isPlaying && isActiveAndEnabled && outlines != null) Show(shownState);
    }
#endif
}
