using UnityEngine;

/// <summary>
/// Drift burst levels. The further the cart turns in one drift, the higher the
/// level; letting go of the drift button gives one speed burst of that level.
///
/// LeadingCartBehaviour reads ExtraSpeed and PushMultiplier to drive the burst.
/// The numbers are on the CartMovementProfile (Drift Burst).
///
/// Only a real button release gives the burst. A drift that ends any other way
/// (Speed Up, crash, stall, freeze, Cola) loses its level.
/// </summary>
[DisallowMultipleComponent]
public class CartDriftBurst : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CartControlScript cartControl;
    [SerializeField] private CartDriftController driftController;
    [SerializeField] private CartMovementProfile movementProfile;

    [Tooltip("This cart's battle controller. Auto-found under the leading cart if left empty.")]
    [SerializeField] private LeadingCartBattleController battleController;

    [Header("Debug")]
    [SerializeField] private bool logBursts = true;

    [Header("Runtime - Read Only")]
    [SerializeField] private int level;
    [SerializeField] private float turnedDegrees;
    [SerializeField] private int burstLevel;
    [SerializeField] private float burstElapsed;

    private Rigidbody cartBody;
    private Transform cart;
    private CargoCapacityController cargoCapacity;
    private Vector3 lastForward;
    private float driftSeconds;

    /// <summary>The level this drift has reached. 0 = letting go gives nothing.</summary>
    public int Level => level;

    /// <summary>How far this drift is from its level (0) to the next one (1). 0 at the last level.</summary>
    public float LevelProgress => Settings.enableDriftBurst ? Settings.GetLevelProgress(level, turnedDegrees) : 0f;

    /// <summary>The level of the running burst. 0 = no burst.</summary>
    public int BurstLevel => burstLevel;

    public bool IsBursting => burstLevel > 0;

    /// <summary>How far the running burst is: 0 = just started, 1 = over. 1 without a burst.</summary>
    public float BurstProgress => IsBursting ? Mathf.Clamp01(burstElapsed / Settings.GetDuration(burstLevel)) : 1f;

    /// <summary>Speed above normal the burst asks for right now, in m/s, before overload.</summary>
    public float ExtraSpeed => Settings.GetExtraSpeed(burstLevel, burstElapsed);

    public float PushMultiplier => Settings.pushMultiplier;

    /// <summary>The drift just reached a new level. Argument: the level (1 = first).</summary>
    public event System.Action<int> OnLevelReached;

    /// <summary>Argument: the level (1 = first).</summary>
    public event System.Action<int> OnBurstStarted;
    public event System.Action OnBurstEnded;

    private CartDriftBurstSettings Settings => movementProfile.driftBurst;

    private void Awake()
    {
        if (cartControl == null) cartControl = GetComponentInParent<CartControlScript>();
        if (driftController == null) driftController = GetComponentInParent<CartDriftController>();

        Rigidbody body = GetComponentInParent<Rigidbody>();

        if (body != null)
        {
            cartBody = body;
            cart = body.transform;
            if (battleController == null) battleController = body.GetComponentInChildren<LeadingCartBattleController>(true);
        }

        if (cartControl == null || driftController == null || movementProfile == null || cart == null)
        {
            Debug.LogError("[Drift Burst] Cart Control, Drift Controller, Movement Profile or cart Rigidbody is missing.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        cargoCapacity = GetComponentInParent<CargoCapacityController>();
    }

    private void OnEnable()
    {
        if (cartControl == null || driftController == null) return;

        cartControl.OnDriftReleased += HandleDriftReleased;
        driftController.OnDriftStarted += HandleDriftStarted;
        driftController.OnDriftEndedClean += HandleDriftEnded;
        driftController.OnDriftInterrupted += HandleDriftEnded;
    }

    private void OnDisable()
    {
        if (cartControl != null) cartControl.OnDriftReleased -= HandleDriftReleased;

        if (driftController != null)
        {
            driftController.OnDriftStarted -= HandleDriftStarted;
            driftController.OnDriftEndedClean -= HandleDriftEnded;
            driftController.OnDriftInterrupted -= HandleDriftEnded;
        }

        level = 0;
        EndBurst();
    }

    private void Update()
    {
        UpdateLevel(Time.deltaTime);
        UpdateBurst(Time.deltaTime);
    }

    private void UpdateLevel(float deltaTime)
    {
        if (!Settings.enableDriftBurst || !driftController.IsDrifting) return;

        driftSeconds += deltaTime;

        Vector3 forward = GetCartForward();
        float turned = Vector3.SignedAngle(lastForward, forward, Vector3.up) * driftController.DriftSign;
        lastForward = forward;

        if (driftController.CurrentSpeed < Settings.minimumChargeSpeed) return;

        turnedDegrees += turned;

        int reached = Settings.GetLevel(turnedDegrees);

        while (level < reached)
        {
            level++;

            if (logBursts) Debug.Log($"[Drift Burst] P{PlayerIndex} level {level} after {turnedDegrees:F0} degrees, {driftSeconds:F2} s", this);
            OnLevelReached?.Invoke(level);
        }
    }

    private Vector3 GetCartForward() => Vector3.ProjectOnPlane(cart.forward, Vector3.up);

    private void UpdateBurst(float deltaTime)
    {
        if (!IsBursting) return;

        burstElapsed += deltaTime;

        if (burstElapsed >= Settings.GetDuration(burstLevel) || !CanBurst) EndBurst();
    }

    // CanDrift is false during a stall, a freeze, Cola and any control lock.
    private bool CanBurst =>
        Settings.enableDriftBurst &&
        cartControl.CanDrift() &&
        !cartControl.IsSpeedingUp() &&
        !cartControl.GetIsInPit() &&
        (battleController == null || !battleController.IsInCrashStop);

    // Runs before the drift controller sees the release, so the drift is still active here.
    private void HandleDriftReleased()
    {
        if (!driftController.IsDrifting || level <= 0 || !CanBurst) return;

        burstElapsed = 0f;
        burstLevel = level;
        level = 0;

        if (logBursts) Debug.Log($"[Drift Burst] P{PlayerIndex} level {burstLevel} burst after {turnedDegrees:F0} degrees, at {driftController.CurrentSpeed:F1} m/s", this);

        if (Settings.enableKick) Kick();
        OnBurstStarted?.Invoke(burstLevel);
    }

    // A sharp drift costs about half the speed, and the engine needs most of the
    // burst to win it back. The kick skips that. It never slows the cart down.
    private void Kick()
    {
        if (cartBody.isKinematic) return;

        float overload = cargoCapacity != null ? cargoCapacity.MovementSpeedMultiplier : 1f;
        float kickSpeed = (movementProfile.baseSpeed + ExtraSpeed * Settings.kickStrength) * overload;

        Vector3 velocity = cartBody.linearVelocity;
        float speed = Mathf.Max(kickSpeed, Vector3.ProjectOnPlane(velocity, Vector3.up).magnitude);

        cartBody.linearVelocity = GetCartForward().normalized * speed + Vector3.up * velocity.y;
    }

    private void HandleDriftStarted()
    {
        level = 0;
        turnedDegrees = 0f;
        driftSeconds = 0f;
        lastForward = GetCartForward();
        EndBurst();
    }

    private void HandleDriftEnded(string reason)
    {
        level = 0;
    }

    private void EndBurst()
    {
        if (!IsBursting) return;

        burstLevel = 0;
        OnBurstEnded?.Invoke();
    }

    private int PlayerIndex => battleController != null ? battleController.PlayerIndex : 0;
}
