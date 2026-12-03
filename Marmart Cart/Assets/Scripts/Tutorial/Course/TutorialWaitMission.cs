using UnityEngine;

/// <summary>
/// The last section's mission: wait for the other players. It never completes
/// by itself. Once every player is waiting, the scene director counts down
/// and this line shows the countdown, until the director loads the match.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialWaitMission : TutorialMission
{
    [Tooltip("Shown while the director counts down. {0} is the seconds left.")]
    [SerializeField] private string countdownText = "Round 1 starts in {0}";

    private TutorialSceneDirector director;
    private string currentText;
    private int shownSeconds = -1;

    public override string MissionText => currentText ?? AuthoredMissionText;

    public override float Progress01 =>
        director != null && director.IsCountingDown && director.StartCountdownSeconds > 0f
            ? 1f - Mathf.Clamp01(director.CountdownSecondsLeft / director.StartCountdownSeconds)
            : 0f;

    private void Awake()
    {
        enabled = false;
    }

    protected override void OnBegin()
    {
        if (director == null) director = FindFirstObjectByType<TutorialSceneDirector>();

        currentText = null;
        shownSeconds = -1;
        enabled = director != null;
    }

    protected override void OnEnd()
    {
        enabled = false;
        currentText = null;
    }

    // Runs only while the mission is active. The text is rebuilt once a second.
    private void Update()
    {
        if (!director.IsCountingDown)
        {
            if (currentText != null)
            {
                currentText = null;
                shownSeconds = -1;
            }

            return;
        }

        int seconds = Mathf.CeilToInt(director.CountdownSecondsLeft);
        if (seconds == shownSeconds) return;

        shownSeconds = seconds;
        currentText = string.Format(countdownText, seconds);
    }
}
