using System.Collections.Generic;
using LightSide;
using UnityEngine;

/// <summary>
/// One player's mission list, at the right middle of their view: a header and
/// one row per mission of the section they are in. A new section replaces the
/// list. Lives on the root of the Tutorial Mission List prefab; it only
/// displays what TutorialUIPresenter gives it.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class TutorialMissionListView : MonoBehaviour
{
    [Header("Parts")]
    [Tooltip("Holds the header and the rows. The layout anchors it to the right middle, moves and scales it; its height follows the row count.")]
    [SerializeField] private RectTransform content;

    [SerializeField] private UniText headerLabel;

    [Tooltip("Top-left of the first row. Rows stack downward from here.")]
    [SerializeField] private RectTransform rowsRoot;

    [SerializeField] private TutorialMissionRowView rowPrefab;

    [Header("Look")]
    [SerializeField] private string headerText = "MISSIONS";

    [Tooltip("Space for the header above the first row, in prefab pixels.")]
    [Min(0f)]
    [SerializeField] private float headerHeight = 48f;

    [Min(0f)]
    [SerializeField] private float rowHeight = 44f;

    [Min(0f)]
    [SerializeField] private float rowGap = 6f;

    [Min(0f)]
    [SerializeField] private float bottomPadding = 14f;

    private readonly List<TutorialMissionRowView> rows = new List<TutorialMissionRowView>(4);
    private TutorialSection section;

    private void Awake()
    {
        if (headerLabel != null) headerLabel.Text = headerText;
    }

    public void ApplyLayout(in TutorialPanelLayout layout)
    {
        if (content == null) return;

        // Right middle: the list stays centred on that point as rows are added.
        content.anchorMin = content.anchorMax = new Vector2(1f, 0.5f);
        content.pivot = new Vector2(1f, 0.5f);
        content.localScale = new Vector3(layout.scale, layout.scale, 1f);
        content.anchoredPosition = new Vector2(-layout.offset.x, layout.offset.y);
    }

    /// <summary>Shows this section's missions. Null, or a section without missions, hides the list.</summary>
    public void SetMissions(TutorialSection newSection)
    {
        section = newSection;
        if (content == null || rowsRoot == null || rowPrefab == null) return;

        int count = section != null ? section.MissionCount : 0;
        int shown = 0;

        for (int i = 0; i < count; i++)
        {
            TutorialMission mission = section.GetMission(i);
            if (mission == null) continue;

            TutorialMissionRowView row = GetRow(shown);
            if (!row.gameObject.activeSelf) row.gameObject.SetActive(true);

            row.SetPosition(new Vector2(0f, -shown * (rowHeight + rowGap)));
            row.SetContent(mission.MissionText, mission.IsDone);
            shown++;
        }

        for (int i = shown; i < rows.Count; i++)
        {
            if (rows[i].gameObject.activeSelf) rows[i].gameObject.SetActive(false);
        }

        if (content.gameObject.activeSelf != shown > 0) content.gameObject.SetActive(shown > 0);

        float height = headerHeight + shown * rowHeight + Mathf.Max(0, shown - 1) * rowGap + bottomPadding;
        content.sizeDelta = new Vector2(content.sizeDelta.x, height);
    }

    /// <summary>Ticks or clears each row to match its mission.</summary>
    public void RefreshDone(bool animate)
    {
        if (section == null) return;

        int shown = 0;

        for (int i = 0; i < section.MissionCount && shown < rows.Count; i++)
        {
            TutorialMission mission = section.GetMission(i);
            if (mission == null) continue;

            rows[shown].SetDone(mission.IsDone, animate);
            rows[shown].SetProgress(mission.Progress01);
            shown++;
        }
    }

    /// <summary>Moves each row's progress bar and text to its mission's. Cheap enough to call every frame.</summary>
    public void RefreshProgress()
    {
        if (section == null) return;

        int shown = 0;

        for (int i = 0; i < section.MissionCount && shown < rows.Count; i++)
        {
            TutorialMission mission = section.GetMission(i);
            if (mission == null) continue;

            rows[shown].SetText(mission.MissionText);
            rows[shown].SetProgress(mission.Progress01);
            shown++;
        }
    }

    private TutorialMissionRowView GetRow(int index)
    {
        while (rows.Count <= index)
        {
            TutorialMissionRowView row = Instantiate(rowPrefab, rowsRoot, false);
            row.name = $"Mission Row {rows.Count + 1}";
            rows.Add(row);
        }

        return rows[index];
    }
}
