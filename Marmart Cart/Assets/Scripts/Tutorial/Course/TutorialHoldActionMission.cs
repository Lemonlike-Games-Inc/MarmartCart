using UnityEngine;

/// <summary>
/// Mission: keep doing a cart action for a number of seconds. Drift counts
/// while the cart is really drifting; Speedup counts while it is burning Hype
/// to speed up. By default the seconds add up over several tries.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialHoldActionMission : TutorialMission
{
    public enum CartAction
    {
        Drift,
        Speedup
    }

    [SerializeField] private CartAction action = CartAction.Drift;

    [Min(0.1f)]
    [SerializeField] private float seconds = 2f;

    [Tooltip("On: the seconds must come from one unbroken hold; letting go starts again from zero. Off: they add up.")]
    [SerializeField] private bool oneHold;

    private CartControlScript control;
    private CartDriftController drift;
    private float heldSeconds;

    public override float Progress01 => IsDone ? 1f : Mathf.Clamp01(heldSeconds / seconds);

    private void Awake()
    {
        if (!IsActive) enabled = false;
    }

    private void Update()
    {
        if (Course == null) return;

        // The leading cart is spawned at runtime and may not exist yet.
        if (control != Course.CartControl)
        {
            control = Course.CartControl;
            drift = control != null ? control.GetComponent<CartDriftController>() : null;
        }

        if (control == null) return;

        bool holding = action == CartAction.Drift
            ? drift != null && drift.IsDrifting
            : control.IsSpeedingUp();

        if (holding)
        {
            heldSeconds += Time.deltaTime;
            if (heldSeconds >= seconds) Complete();
        }
        else if (oneHold)
        {
            heldSeconds = 0f;
        }
    }

    protected override void OnBegin()
    {
        heldSeconds = 0f;
        enabled = true;
    }

    protected override void OnEnd()
    {
        enabled = false;
    }
}
