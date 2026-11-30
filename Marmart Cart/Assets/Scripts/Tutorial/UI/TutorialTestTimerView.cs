using System.Text;
using LightSide;
using UnityEngine;

/// <summary>
/// For our testing only: one player's tutorial times, in the top right corner
/// of their view. Shows the whole course and the section they are in, counting
/// up. Not the match timer. Lives on the root of the Tutorial Test Timer
/// prefab; TutorialUIPresenter feeds it (Show Test Timer).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class TutorialTestTimerView : MonoBehaviour
{
    [Tooltip("Top-right anchored; holds the label. The layout moves and scales it.")]
    [SerializeField] private RectTransform content;

    [SerializeField] private UniText label;

    private readonly StringBuilder builder = new StringBuilder(48);

    public void ApplyLayout(in TutorialPanelLayout layout)
    {
        if (content == null) return;

        content.anchorMin = content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(1f, 1f);
        content.localScale = new Vector3(layout.scale, layout.scale, 1f);
        content.anchoredPosition = new Vector2(-layout.offset.x, -layout.offset.y);
    }

    /// <summary>The section name may be null before the first section starts.</summary>
    public void SetTimes(float courseSeconds, string sectionName, float sectionSeconds)
    {
        if (label == null) return;

        builder.Clear();
        builder.Append("COURSE ");
        AppendTime(courseSeconds);

        if (!string.IsNullOrEmpty(sectionName))
        {
            builder.Append("   ");
            builder.Append(sectionName);
            builder.Append(' ');
            AppendTime(sectionSeconds);
        }

        label.Text = builder.ToString();
    }

    private void AppendTime(float seconds)
    {
        int tenths = Mathf.Max(0, Mathf.FloorToInt(seconds * 10f));
        int minutes = tenths / 600;
        int wholeSeconds = tenths / 10 % 60;

        if (minutes < 10) builder.Append('0');
        builder.Append(minutes);
        builder.Append(':');
        if (wholeSeconds < 10) builder.Append('0');
        builder.Append(wholeSeconds);
        builder.Append('.');
        builder.Append(tenths % 10);
    }
}
