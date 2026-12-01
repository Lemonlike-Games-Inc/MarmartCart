using System;
using UnityEngine;

/// <summary>
/// One thing a player must do in a tutorial section. A section starts its
/// missions when it starts and completes when all of them are done. Each kind
/// of mission is a small subclass that watches the game and calls Complete().
/// </summary>
public abstract class TutorialMission : MonoBehaviour
{
    [Tooltip("Shown in the player's mission list.")]
    [SerializeField] private string missionText = "Mission";

    /// <summary>The line in the mission list. A mission may change it while it runs (a countdown).</summary>
    public virtual string MissionText => missionText;

    /// <summary>The text typed in the Inspector.</summary>
    protected string AuthoredMissionText => missionText;
    public bool IsActive { get; private set; }
    public bool IsDone { get; private set; }

    /// <summary>How far along the mission is, 0 to 1, for missions that fill up (seconds held, carts owned).</summary>
    public virtual float Progress01 => IsDone ? 1f : 0f;

    /// <summary>The course this mission runs for. Set while the mission is active.</summary>
    protected TutorialCourse Course { get; private set; }

    public event Action<TutorialMission> Completed;

    public void Begin(TutorialCourse course)
    {
        if (IsActive) return;

        Course = course;
        IsDone = false;
        IsActive = true;
        OnBegin();
    }

    /// <summary>Stops watching without completing (section restart, teardown).</summary>
    public void Cancel()
    {
        if (!IsActive) return;

        IsActive = false;
        OnEnd();
    }

    /// <summary>Completes the mission for the player (timeout, staff skip).</summary>
    public void ForceComplete()
    {
        Complete();
    }

    protected void Complete()
    {
        if (!IsActive || IsDone) return;

        IsDone = true;
        IsActive = false;
        OnEnd();
        Completed?.Invoke(this);
    }

    /// <summary>Start watching. May call Complete() right away.</summary>
    protected abstract void OnBegin();

    /// <summary>Stop watching. Called on completion and on cancel.</summary>
    protected abstract void OnEnd();
}
