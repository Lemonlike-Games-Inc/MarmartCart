using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One player's control hints, at the left middle of their view: a row per
/// control, added as sections turn them on. A new row slides in; a row lights
/// up while its control is pressed. Lives on the root of the Tutorial Control
/// Hints prefab; it only displays what TutorialUIPresenter gives it. Animates
/// in unscaled time and turns its Update off when settled.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class TutorialControlHintsView : MonoBehaviour
{
    [Header("Parts")]
    [Tooltip("Left-middle anchored; holds the rows. The layout moves and scales it.")]
    [SerializeField] private RectTransform content;

    [SerializeField] private TutorialControlHintRowView rowPrefab;

    [Header("Look")]
    [Tooltip("Row height, in prefab pixels.")]
    [Min(0f)]
    [SerializeField] private float rowHeight = 56f;

    [Min(0f)]
    [SerializeField] private float rowGap = 4f;

    [Header("Motion (real-time seconds)")]
    [Min(0.01f)]
    [SerializeField] private float appearSeconds = 0.3f;

    [Tooltip("How far a new row slides in from the left, in prefab pixels.")]
    [SerializeField] private float slideDistance = 40f;

    private readonly List<TutorialControlHintRowView> rows = new List<TutorialControlHintRowView>(8);
    private TutorialControlHint pressed;

    private void Awake()
    {
        enabled = false;
    }

    private void Update()
    {
        float step = Time.unscaledDeltaTime / appearSeconds;
        bool settled = true;

        for (int i = 0; i < rows.Count; i++)
        {
            TutorialControlHintRowView row = rows[i];
            if (!row.gameObject.activeSelf || row.Appear01 >= 1f) continue;

            row.SetAppear(row.Appear01 + step, slideDistance);
            if (row.Appear01 < 1f) settled = false;
        }

        if (settled) enabled = false;
    }

    public void ApplyLayout(in TutorialPanelLayout layout)
    {
        if (content == null) return;

        content.anchorMin = content.anchorMax = new Vector2(0f, 0.5f);
        content.pivot = new Vector2(0f, 0.5f);
        content.localScale = new Vector3(layout.scale, layout.scale, 1f);
        content.anchoredPosition = layout.offset;
    }

    /// <summary>Shows a row for every control in the mask, in the profile's order. New rows slide in.</summary>
    public void SetHints(TutorialControlHint shown, TutorialUIProfile profile)
    {
        if (content == null || rowPrefab == null || profile == null) return;

        int visibleCount = 0;

        for (int i = 0; i < profile.HintCount; i++)
        {
            if ((shown & profile.GetHint(i).control) != 0) visibleCount++;
        }

        float totalHeight = visibleCount * rowHeight + Mathf.Max(0, visibleCount - 1) * rowGap;
        int slot = 0;
        bool anyAppearing = false;

        for (int i = 0; i < profile.HintCount; i++)
        {
            TutorialControlHintEntry entry = profile.GetHint(i);
            TutorialControlHintRowView row = FindRow(entry.control);

            if ((shown & entry.control) == 0)
            {
                if (row != null && row.gameObject.activeSelf) row.gameObject.SetActive(false);
                continue;
            }

            bool isNew = row == null || !row.gameObject.activeSelf;

            if (row == null)
            {
                row = Instantiate(rowPrefab, content, false);
                row.name = $"{entry.control} Hint";
                row.SetContent(entry.control, entry.glyph, entry.label);
                rows.Add(row);
            }
            else if (isNew)
            {
                row.gameObject.SetActive(true);
            }

            float y = totalHeight * 0.5f - rowHeight * 0.5f - slot * (rowHeight + rowGap);
            row.SetPosition(new Vector2(0f, y));
            row.SetAppear(isNew ? 0f : row.Appear01, slideDistance);
            row.SetPressed((pressed & entry.control) != 0);

            if (row.Appear01 < 1f) anyAppearing = true;
            slot++;
        }

        if (anyAppearing && gameObject.activeInHierarchy) enabled = true;
    }

    /// <summary>Lights up the rows of the controls in the mask.</summary>
    public void SetPressed(TutorialControlHint pressedControls)
    {
        if (pressedControls == pressed) return;

        pressed = pressedControls;

        for (int i = 0; i < rows.Count; i++)
        {
            TutorialControlHintRowView row = rows[i];
            if (row.gameObject.activeSelf) row.SetPressed((pressed & row.Control) != 0);
        }
    }

    private TutorialControlHintRowView FindRow(TutorialControlHint control)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Control == control) return rows[i];
        }

        return null;
    }
}
