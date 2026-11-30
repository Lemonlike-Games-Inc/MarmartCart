using System;
using UnityEngine;

/// <summary>A control the tutorial can show a hint row for. Sections turn rows on (TutorialSection, Hints On).</summary>
[Flags]
public enum TutorialControlHint
{
    None = 0,
    Steer = 1 << 0,
    MoveBackward = 1 << 1,
    Drift = 1 << 2,
    Speedup = 1 << 3,
    Checkout = 1 << 4,
    Aim = 1 << 5,
    UseItem = 1 << 6,
    SwapItem = 1 << 7
}

/// <summary>One control hint row: which control, its button picture and its text.</summary>
[Serializable]
public struct TutorialControlHintEntry
{
    public TutorialControlHint control;

    [Tooltip("Button picture. A plain texture is fine (the Kenney input prompts are not sprites).")]
    public Texture glyph;

    public string label;
}

/// <summary>Where a tutorial panel sits in a player's view, in 1920x1080 pixels.</summary>
[Serializable]
public struct TutorialPanelLayout
{
    [Tooltip(
        "Gap from the panel's anchor. Hints (left middle): X from the left, Y shifts up. " +
        "Missions (top left): X from the left, Y from the top. Timer (top right): X from the right, Y from the top.")]
    public Vector2 offset;

    [Tooltip("Scale of the panel as authored in the prefab.")]
    [Min(0.1f)]
    public float scale;

    public TutorialPanelLayout(float offsetX, float offsetY, float scale)
    {
        offset = new Vector2(offsetX, offsetY);
        this.scale = scale;
    }
}

/// <summary>
/// Style and layout of the tutorial's per-player canvas UI: the view prefabs,
/// the control hint rows, and where each panel sits in 2P and 4P. Nothing
/// writes here at runtime. See Docs/Design/onboarding-tutorial.md.
/// </summary>
[CreateAssetMenu(
    menuName = "Marmart Carts/UI/Tutorial UI Profile",
    fileName = "TutorialUIProfile"
)]
public sealed class TutorialUIProfile : ScriptableObject
{
    [Header("View Prefabs (one copy per player, HUD layer)")]
    [SerializeField] private TutorialControlHintsView controlHintsPrefab;
    [SerializeField] private TutorialMissionListView missionListPrefab;

    [Tooltip("For our testing only: course and section time.")]
    [SerializeField] private TutorialTestTimerView testTimerPrefab;

    [Header("Guidebook (one copy per player, Banner layer)")]
    [SerializeField] private TutorialGuidebookView guidebookPrefab;

    [Tooltip("Scale of the guidebook as authored in the prefab, with 2 players.")]
    [Min(0.1f)]
    [SerializeField] private float twoPlayerGuidebookScale = 1f;

    [Tooltip("Scale of the guidebook as authored in the prefab, with 4 players.")]
    [Min(0.1f)]
    [SerializeField] private float fourPlayerGuidebookScale = 0.6f;

    [Header("Control Hints (rows show in this order)")]
    [SerializeField] private TutorialControlHintEntry[] controlHints;

    [Header("2 Players")]
    [SerializeField] private TutorialPanelLayout twoPlayerHints = new TutorialPanelLayout(24f, 0f, 0.9f);
    [SerializeField] private TutorialPanelLayout twoPlayerMissions = new TutorialPanelLayout(16f, 16f, 0.75f);
    [SerializeField] private TutorialPanelLayout twoPlayerTimer = new TutorialPanelLayout(16f, 16f, 1f);

    [Header("4 Players")]
    [SerializeField] private TutorialPanelLayout fourPlayerHints = new TutorialPanelLayout(14f, 0f, 0.54f);
    [SerializeField] private TutorialPanelLayout fourPlayerMissions = new TutorialPanelLayout(10f, 10f, 0.45f);
    [SerializeField] private TutorialPanelLayout fourPlayerTimer = new TutorialPanelLayout(10f, 10f, 0.6f);

    public TutorialControlHintsView ControlHintsPrefab => controlHintsPrefab;
    public TutorialMissionListView MissionListPrefab => missionListPrefab;
    public TutorialTestTimerView TestTimerPrefab => testTimerPrefab;
    public TutorialGuidebookView GuidebookPrefab => guidebookPrefab;

    public float GetGuidebookScale(int activePlayerCount)
    {
        return activePlayerCount > 2 ? fourPlayerGuidebookScale : twoPlayerGuidebookScale;
    }

    public int HintCount => controlHints != null ? controlHints.Length : 0;

    public TutorialControlHintEntry GetHint(int index)
    {
        return controlHints[index];
    }

    public TutorialPanelLayout GetHintsLayout(int activePlayerCount)
    {
        return activePlayerCount > 2 ? fourPlayerHints : twoPlayerHints;
    }

    public TutorialPanelLayout GetMissionsLayout(int activePlayerCount)
    {
        return activePlayerCount > 2 ? fourPlayerMissions : twoPlayerMissions;
    }

    public TutorialPanelLayout GetTimerLayout(int activePlayerCount)
    {
        return activePlayerCount > 2 ? fourPlayerTimer : twoPlayerTimer;
    }
}
