using LightSide;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One mission in a player's mission list: a checkbox, the mission text and a
/// line that crosses the text out when the mission is done. Lives on the root
/// of the Tutorial Mission Row prefab; TutorialMissionListView places it.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class TutorialMissionRowView : MonoBehaviour
{
    [Header("Parts")]
    [SerializeField] private UniText label;

    [Tooltip("Shown only when the mission is done.")]
    [SerializeField] private Graphic checkMark;

    [Tooltip("Left-middle anchored at the start of the text. Its width grows across the text when the mission is done.")]
    [SerializeField] private RectTransform strikeLine;

    [Header("Done Look")]
    [Range(0f, 1f)]
    [SerializeField] private float doneLabelAlpha = 0.55f;

    [Tooltip("How far the line reaches past the text on each side, in prefab pixels.")]
    [SerializeField] private float strikePadding = 4f;

    [Tooltip("Real-time seconds for the line to cross the text.")]
    [Min(0.01f)]
    [SerializeField] private float strikeSeconds = 0.25f;

    private RectTransform rectTransform;
    private Color labelColor = Color.white;
    private bool labelColorRead;
    private float labelWidth;
    private float strike01;

    public bool IsDone { get; private set; }

    private void Awake()
    {
        ReadLabelColor();
        enabled = false;
    }

    private void Update()
    {
        strike01 = Mathf.MoveTowards(strike01, 1f, Time.unscaledDeltaTime / strikeSeconds);
        ApplyStrike();

        if (strike01 >= 1f) enabled = false;
    }

    /// <summary>Top-left anchored position inside the list's rows area.</summary>
    public void SetPosition(Vector2 position)
    {
        if (rectTransform == null) rectTransform = (RectTransform)transform;

        rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(0f, 1f);
        rectTransform.pivot = new Vector2(0f, 1f);
        rectTransform.anchoredPosition = position;
    }

    public void SetContent(string text, bool isDone)
    {
        if (label != null)
        {
            label.Text = text;
            MeasureLabel();
        }

        SetDone(isDone, false);
    }

    public void SetDone(bool isDone, bool animate)
    {
        bool changed = isDone != IsDone;
        IsDone = isDone;

        ReadLabelColor();

        if (checkMark != null) checkMark.enabled = isDone;

        if (label != null)
        {
            Color color = labelColor;
            if (isDone) color.a *= doneLabelAlpha;
            label.color = color;
        }

        if (isDone && animate && changed && gameObject.activeInHierarchy)
        {
            strike01 = 0f;
            ApplyStrike();
            enabled = true;
            return;
        }

        strike01 = isDone ? 1f : 0f;
        ApplyStrike();
        enabled = false;
    }

    private void ReadLabelColor()
    {
        if (labelColorRead || label == null) return;

        labelColor = label.color;
        labelColorRead = true;
    }

    private void MeasureLabel()
    {
        ILayoutElement layout = label;
        layout.CalculateLayoutInputHorizontal();

        float available = ((RectTransform)label.transform).rect.width;
        labelWidth = Mathf.Ceil(layout.preferredWidth);
        if (available > 0f) labelWidth = Mathf.Min(labelWidth, available);
    }

    private void ApplyStrike()
    {
        if (strikeLine == null) return;

        bool visible = strike01 > 0f;
        if (strikeLine.gameObject.activeSelf != visible) strikeLine.gameObject.SetActive(visible);
        if (!visible) return;

        strikeLine.sizeDelta = new Vector2((labelWidth + strikePadding * 2f) * strike01, strikeLine.sizeDelta.y);
    }
}
