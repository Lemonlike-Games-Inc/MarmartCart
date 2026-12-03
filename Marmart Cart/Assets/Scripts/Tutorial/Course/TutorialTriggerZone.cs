using System;
using UnityEngine;

/// <summary>
/// A trigger box inside a tutorial course. While armed, it reports once when
/// the leading cart of its course's player enters, then switches itself off.
/// A section uses one as its enter trigger; TutorialReachZoneMission uses one
/// as its goal. See Docs/Design/onboarding-tutorial.md.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class TutorialTriggerZone : MonoBehaviour
{
    [Tooltip("Hide this object's renderer in Play Mode. It stays visible in the editor for level building.")]
    [SerializeField] private bool hideRendererInPlay = true;

    private Collider zoneCollider;
    private TutorialCourse course;
    private bool initialized;

    public event Action<TutorialTriggerZone> Entered;

    public bool IsArmed => zoneCollider != null && zoneCollider.enabled;

    private void Awake()
    {
        EnsureInitialized();
    }

    /// <summary>
    /// Armed: the collider is on and the next entry is reported. Arming while
    /// the cart is already inside reports on the next physics step.
    /// </summary>
    public void SetArmed(bool armed)
    {
        EnsureInitialized();
        if (zoneCollider != null) zoneCollider.enabled = armed;
    }

    private void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        zoneCollider = GetComponent<Collider>();
        zoneCollider.isTrigger = true;
        zoneCollider.enabled = false;

        course = GetComponentInParent<TutorialCourse>(true);
        if (course == null)
            Debug.LogError("[Tutorial] TutorialTriggerZone is not under a TutorialCourse. It will never fire.", this);

        if (hideRendererInPlay && TryGetComponent(out Renderer zoneRenderer))
            zoneRenderer.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (course == null || !IsArmed || !course.IsLeadingCart(other)) return;

        SetArmed(false);
        Entered?.Invoke(this);
    }
}
