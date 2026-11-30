using UnityEngine;

/// <summary>
/// Mission: read the guidebook and close it. Done when the player's guidebook
/// closes. If no guidebook is open when the mission starts (the section has
/// no page, or the scene has no guidebook UI), it is done at once so nobody
/// gets stuck.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialReadGuidebookMission : TutorialMission
{
    protected override void OnBegin()
    {
        if (!Course.IsReading)
        {
            Complete();
            return;
        }

        Course.ReadingChanged += HandleReadingChanged;
    }

    protected override void OnEnd()
    {
        if (Course != null) Course.ReadingChanged -= HandleReadingChanged;
    }

    private void HandleReadingChanged(TutorialCourse course, bool reading)
    {
        if (!reading) Complete();
    }
}
