using UnityEngine;

/// <summary>Mission: drive the leading cart into this object's trigger box.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(TutorialTriggerZone))]
public sealed class TutorialReachZoneMission : TutorialMission
{
    private TutorialTriggerZone zone;

    protected override void OnBegin()
    {
        if (zone == null) zone = GetComponent<TutorialTriggerZone>();

        zone.Entered += HandleEntered;
        zone.SetArmed(true);
    }

    protected override void OnEnd()
    {
        if (zone == null) return;

        zone.Entered -= HandleEntered;
        zone.SetArmed(false);
    }

    private void HandleEntered(TutorialTriggerZone enteredZone)
    {
        Complete();
    }
}
