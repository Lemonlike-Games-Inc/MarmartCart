using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;
using UnityEngine.Serialization;

/// <summary>Leading cart controls that another system can lock for a while (CartControlScript.AddControlLock).</summary>
[System.Flags]
public enum CartControlPart
{
    None = 0,
    Drift = 1 << 0,
    Speedup = 1 << 1,

    /// <summary>The cart stops driving itself and ignores steering, drift and speedup.</summary>
    Drive = 1 << 2,

    All = Drift | Speedup | Drive
}

/// <summary>
/// Central input/state gateway for the leading cart.
/// Reads the assigned player's Input System actions and exposes movement state/events.
/// It does not directly move the Rigidbody.
/// </summary>
public class CartControlScript : MonoBehaviour
{
    #region Input Runtime

    private InputSystem_Actions _inputActions;
    private InputUser user;

    private Vector2 _inputVector;
    private Vector3 _input;

    public Vector3 desiredDirection { get; private set; }
    public Vector2 MoveInput => powerupFrozen || IsDriveLocked ? Vector2.zero : _inputVector;

    /// <summary>The device this cart reads (gamepad or keyboard), or null before input is initialized.</summary>
    public InputDevice PairedDevice =>
        user.valid && user.pairedDevices.Count > 0 ? user.pairedDevices[0] : null;

    #endregion

    #region General Control State

    [Header("Control State")]
    [SerializeField] private bool controllable = true;
    [SerializeField] private bool isInPit = false;

    [Header("Power-up Freeze - Runtime Read Only")]
    [SerializeField] private bool powerupFrozen;

    public bool IsPowerupFrozen => powerupFrozen;
    public event System.Action<bool> OnPowerupFrozenChanged;

    #endregion

    #region Drift

    [Header("Drift")]
    [FormerlySerializedAs("canDrift")]
    [SerializeField] private bool allowDrift = true;

    [FormerlySerializedAs("prototypeSteerDeadzone")]
    [SerializeField] private float steerDeadzone = 0.15f;

    [Header("Drift / Speedup Mutual Override")]
    [SerializeField] private CartDriftController driftController;
    [SerializeField] private bool enableDriftSpeedupOverride = true;

    private bool isDriftHeld;

    public float GetSteerInput()
    {
        if (powerupFrozen || IsDriveLocked) return 0f;
        if (Mathf.Abs(_inputVector.x) < steerDeadzone) return 0f;
        return Mathf.Clamp(_inputVector.x, -1f, 1f);
    }

    #endregion

    #region Aiming

    private Vector2 _aimInputVector;
    private Vector3 _aimDirection;

    [Header("Aim Input")]
    [SerializeField] private bool canAim = false;

    [Tooltip(
        "Keyboard/mouse test fallback only. Mouse distance from the current screen center " +
        "reaches full analog magnitude at this many pixels. Controller aim already supplies 0..1 magnitude directly."
    )]
    [Min(1f)]
    [SerializeField] private float keyboardAimFullMagnitudePixels = 300f;

    /// <summary>
    /// Unnormalized 2D aim input after device filtering and a unit-circle clamp.
    /// Targeting code must use this value so stick magnitude can control range.
    /// </summary>
    public Vector2 RawAimInput => _aimInputVector;
    public float AimInputMagnitude => Mathf.Clamp01(_aimInputVector.magnitude);

    /// <summary>
    /// Compatibility world-space aim vector. Its magnitude is intentionally
    /// preserved; consumers that need only a direction must normalize locally.
    /// </summary>
    public Vector3 AimDirection => _aimDirection;

    #endregion

    #region Hype / Speedup

    [Header("Hype Resource")]
    [Tooltip("Hype tuning shared by all players: meter size, regeneration, burn, and which actions pay Hype.")]
    [SerializeField] private HypeProfile hypeProfile;

    [Tooltip("Owned follower source. Includes both active and compact pending carts.")]
    [SerializeField] private SnakeCartManager snakeCartManager;

    [Header("Speedup")]
    [SerializeField] private bool canSpeedup = true;

    [Header("Hype Runtime - Read Only")]
    [SerializeField] private float currentHype;
    [SerializeField] private int hypeBurnOwnedFollowerCount;

    private bool isSpeedingUp;
    private float hypeRegenDelayRemaining;

    // The start cost is taken on the first unpaused frame of a boost, so pressing
    // Speed Up while the world is frozen (countdown) costs nothing.
    private bool speedupStartCharged;
    private float prepaidHypeBurn;

    /// <summary>The assigned Hype profile, or the built-in defaults when none is assigned. Never null.</summary>
    public HypeProfile HypeProfile => hypeProfile != null ? hypeProfile : HypeProfile.Fallback;

    public float CurrentHype => currentHype;
    public float MaxHype => HypeProfile.maxHype;
    public float HypeNormalized => MaxHype > 0.01f ? Mathf.Clamp01(currentHype / MaxHype) : 0f;
    public int HypeBurnOwnedFollowerCount => hypeBurnOwnedFollowerCount;
    public int SafeOwnedFollowerCount => HypeProfile.safeCarts;
    public int PenalizedOwnedFollowerCount => Mathf.Max(0, hypeBurnOwnedFollowerCount - SafeOwnedFollowerCount);
    public float FirstPenalizedHypeBurnMultiplier => HypeProfile.firstPenalizedCartMultiplier;

    public float CurrentHypeBurnMultiplier => HypeProfile.GetBurnMultiplier(hypeBurnOwnedFollowerCount);
    public float CurrentHypeBurnPerSecond => HypeProfile.burnPerSecond * CurrentHypeBurnMultiplier;

    /// <summary>Passive regeneration rate for the current chain length, whether or not it is paused right now.</summary>
    public float CurrentHypeRegenPerSecond => HypeProfile.GetRegenPerSecond(hypeBurnOwnedFollowerCount);

    public event System.Action<float, float> OnHypeChanged;
    public event System.Action<float> OnHypeBurnRateChanged;

    [Header("Cola Mentos Boost - Runtime Read Only")]
    [SerializeField] private bool colaMentosBoostActive;
    [SerializeField] private float colaMentosTargetSpeed;

    public bool IsColaMentosBoostActive => colaMentosBoostActive;
    public float ColaMentosTargetSpeed => colaMentosTargetSpeed;
    public event System.Action<bool, float> OnColaMentosBoostChanged;

    #endregion

    #region Move Backward

    [Header("Move Backward")]
    [SerializeField] private bool canMoveBackward = false;

    public bool CanMoveBackward => canMoveBackward && !powerupFrozen;
    public event System.Action<bool> OnCanMoveBackwardChanged;

    #endregion

    #region Powerup / Checkout

    [Header("Powerup")]
    [SerializeField] private bool canActivatePowerUp = false;

    [Tooltip(
        "Temporary migration fallback for the legacy power-up system. " +
        "The new PlayerItemHand receives OnPowerupUsePressed instead."
    )]
    [SerializeField] private PowerupsManager powerupsManager;

    private CheckOutManager activeCheckoutManager;

    #endregion

    #region Hidden Reset Input

    private bool isResetHeld;
    public bool IsResetHeld => isResetHeld;

    #endregion

    #region Input Events

    public System.Action OnTutorialPrev;
    public System.Action OnTutorialNext;

    public System.Action OnMoveBackwardPressed;
    public System.Action OnCheckoutReleased;

    /// <summary>
    /// Raised after the Activate Power-up action passes this input gateway.
    /// PlayerItemHand owns the item slots and blocker validation.
    /// </summary>
    public event System.Action OnPowerupUsePressed;

    /// <summary>
    /// Raised by this player's Swap Item press (LB). PlayerItemHand decides
    /// whether there is anything to swap.
    /// </summary>
    public event System.Action OnSwapItemPressed;

    /// <summary>
    /// Raised by this player's Emergency Call press (X, shared with Checkout)
    /// while no checkout station holds the cart. EmergencyCartDeliverySystem
    /// decides whether the call is allowed.
    /// </summary>
    public event System.Action OnEmergencyCallPressed;

    /// <summary>
    /// Menu step from the UI map's Navigate, for between-Round screens such as
    /// the Ability pick: -1 (left) or +1 (right) once per push of a stick, the
    /// D-pad, or A/D and the arrow keys. The stick must come back before it steps again.
    /// </summary>
    public event System.Action<int> OnMenuHorizontalStep;

    /// <summary>Menu confirm from the UI map's Submit: A on a gamepad, Enter on the keyboard.</summary>
    public event System.Action OnMenuSubmitPressed;

    /// <summary>
    /// Raised only when the stored raw aim value actually changes.
    /// </summary>
    public event System.Action<Vector2> OnAimInputChanged;

    // Kept for existing feedback listeners during the migration.
    public System.Action OnShootPressed;

    public System.Action<bool> OnMoveHeld;
    public System.Action<bool> OnDriftHeld;
    public System.Action<bool> OnAimHeld;
    public System.Action<bool> OnSpeedupHeld;
    public System.Action<bool> OnResetHeld;

    #endregion

    #region Initialization

    public void InitializeWithDevice(InputDevice device)
    {
        CleanupInput();

        if (device == null)
        {
            Debug.LogError("[CartControlScript] Cannot initialize with a null input device.", this);
            return;
        }

        _inputActions = new InputSystem_Actions();

        user = InputUser.CreateUserWithoutPairedDevices();
        user.AssociateActionsWithUser(_inputActions);
        InputUser.PerformPairingWithDevice(device, user);

        BindControllerActions(device);
        _inputActions.Enable();
    }

    public void InitializeWithKeyboard()
    {
        CleanupInput();

        if (Keyboard.current == null)
        {
            Debug.LogError("[CartControlScript] Keyboard.current is null.", this);
            return;
        }

        _inputActions = new InputSystem_Actions();

        user = InputUser.CreateUserWithoutPairedDevices();
        user.AssociateActionsWithUser(_inputActions);
        InputUser.PerformPairingWithDevice(Keyboard.current, user);

        BindKeyboardActions();
        _inputActions.Enable();
    }

    private void BindControllerActions(InputDevice device)
    {
        _inputActions.Player.Move.performed += ctx =>
        {
            if (ctx.control.device == device) _inputVector = ctx.ReadValue<Vector2>();
        };

        _inputActions.Player.Move.canceled += ctx =>
        {
            if (ctx.control.device == device) _inputVector = Vector2.zero;
        };

        _inputActions.Player.Drift.performed += ctx =>
        {
            if (ctx.control.device == device && CanDrift()) HandleDriftPressed();
        };

        _inputActions.Player.Drift.canceled += ctx =>
        {
            if (ctx.control.device == device) HandleDriftReleased();
        };

        _inputActions.Player.Aim.performed += ctx =>
        {
            if (ctx.control.device == device && GetCanAim())
            {
                SetAimInput(ctx.ReadValue<Vector2>());
            }
        };

        _inputActions.Player.Aim.canceled += ctx =>
        {
            if (ctx.control.device == device)
            {
                SetAimInput(Vector2.zero);
            }
        };

        _inputActions.Player.Speedup.performed += ctx =>
        {
            if (ctx.control.device == device) HandleSpeedupPressed();
        };

        _inputActions.Player.Speedup.canceled += ctx =>
        {
            if (ctx.control.device == device) HandleSpeedupReleased();
        };

        _inputActions.Player.ActivatePowerUp.performed += ctx =>
        {
            if (ctx.control.device == device && GetCanActivatePowerUp())
            {
                ActivatePowerUp();
            }
        };

        _inputActions.Player.SwapItem.performed += ctx =>
        {
            if (ctx.control.device == device) OnSwapItemPressed?.Invoke();
        };

        _inputActions.Player.EmergencyCall.performed += ctx =>
        {
            if (ctx.control.device == device && activeCheckoutManager == null) OnEmergencyCallPressed?.Invoke();
        };

        _inputActions.Player.MoveBackward.performed += ctx =>
        {
            if (ctx.control.device == device) HandleMoveBackwardPressed();
        };

        _inputActions.Player.CheckOut.performed += ctx =>
        {
            if (ctx.control.device == device && activeCheckoutManager != null)
            {
                activeCheckoutManager.TryCheckoutCart();
                OnCheckoutReleased?.Invoke();
            }
        };


        _inputActions.Player.Reset.performed += ctx =>
        {
            if (ctx.control.device == device)
            {
                SetResetHeld(true);
            }
        };

        _inputActions.Player.Reset.canceled += ctx =>
        {
            if (ctx.control.device == device)
            {
                SetResetHeld(false);
            }
        };

        _inputActions.Player.TutorialPrev.performed += ctx =>
        {
            if (ctx.control.device == device) OnTutorialPrev?.Invoke();
        };

        _inputActions.Player.TutorialNext.performed += ctx =>
        {
            if (ctx.control.device == device) OnTutorialNext?.Invoke();
        };

        _inputActions.UI.Navigate.performed += ctx =>
        {
            if (ctx.control.device == device) HandleMenuNavigate(ctx.ReadValue<Vector2>());
        };

        _inputActions.UI.Navigate.canceled += ctx =>
        {
            if (ctx.control.device == device) HandleMenuNavigate(Vector2.zero);
        };

        _inputActions.UI.Submit.performed += ctx =>
        {
            if (ctx.control.device == device) OnMenuSubmitPressed?.Invoke();
        };
    }

    private void BindKeyboardActions()
    {
        _inputActions.Player.Move.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current) _inputVector = ctx.ReadValue<Vector2>();
        };

        _inputActions.Player.Move.canceled += ctx =>
        {
            if (ctx.control.device == Keyboard.current) _inputVector = Vector2.zero;
        };

        _inputActions.Player.Drift.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current && CanDrift()) HandleDriftPressed();
        };

        _inputActions.Player.Drift.canceled += ctx =>
        {
            if (ctx.control.device == Keyboard.current) HandleDriftReleased();
        };

        _inputActions.Player.Aim.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current && GetCanAim())
            {
                Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
                Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
                Vector2 offset = mouseScreenPos - screenCenter;
                float magnitude = Mathf.Clamp01(
                    offset.magnitude / Mathf.Max(1f, keyboardAimFullMagnitudePixels)
                );

                Vector2 analogMouseAim = offset.sqrMagnitude > 0.0001f
                    ? offset.normalized * magnitude
                    : Vector2.zero;

                SetAimInput(analogMouseAim);
            }
        };

        _inputActions.Player.Aim.canceled += ctx =>
        {
            if (ctx.control.device == Keyboard.current)
            {
                SetAimInput(Vector2.zero);
            }
        };

        _inputActions.Player.Speedup.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current) HandleSpeedupPressed();
        };

        _inputActions.Player.Speedup.canceled += ctx =>
        {
            if (ctx.control.device == Keyboard.current) HandleSpeedupReleased();
        };

        _inputActions.Player.ActivatePowerUp.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current && GetCanActivatePowerUp())
            {
                ActivatePowerUp();
            }
        };

        _inputActions.Player.SwapItem.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current) OnSwapItemPressed?.Invoke();
        };

        _inputActions.Player.EmergencyCall.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current && activeCheckoutManager == null) OnEmergencyCallPressed?.Invoke();
        };

        _inputActions.Player.MoveBackward.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current) HandleMoveBackwardPressed();
        };

        _inputActions.Player.CheckOut.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current && activeCheckoutManager != null)
            {
                activeCheckoutManager.TryCheckoutCart();
                OnCheckoutReleased?.Invoke();
            }
        };


        _inputActions.Player.Reset.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current)
            {
                SetResetHeld(true);
            }
        };

        _inputActions.Player.Reset.canceled += ctx =>
        {
            if (ctx.control.device == Keyboard.current)
            {
                SetResetHeld(false);
            }
        };

        _inputActions.Player.TutorialPrev.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current) OnTutorialPrev?.Invoke();
        };

        _inputActions.Player.TutorialNext.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current) OnTutorialNext?.Invoke();
        };

        _inputActions.UI.Navigate.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current) HandleMenuNavigate(ctx.ReadValue<Vector2>());
        };

        _inputActions.UI.Navigate.canceled += ctx =>
        {
            if (ctx.control.device == Keyboard.current) HandleMenuNavigate(Vector2.zero);
        };

        _inputActions.UI.Submit.performed += ctx =>
        {
            if (ctx.control.device == Keyboard.current) OnMenuSubmitPressed?.Invoke();
        };
    }

    private const float MenuStepPressThreshold = 0.5f;
    private const float MenuStepReleaseThreshold = 0.3f;

    // -1 or +1 while a step is held, 0 when re-armed.
    private int menuStepHeld;

    private void HandleMenuNavigate(Vector2 value)
    {
        float x = value.x;

        if (menuStepHeld != 0)
        {
            // Still pushed the same way: no repeat.
            if (x * menuStepHeld > MenuStepReleaseThreshold) return;
            menuStepHeld = 0;
        }

        if (Mathf.Abs(x) < MenuStepPressThreshold) return;

        menuStepHeld = x > 0f ? 1 : -1;
        OnMenuHorizontalStep?.Invoke(menuStepHeld);
    }

    #endregion

    #region Unity Lifecycle

    private void Start()
    {
        if (hypeProfile == null)
        {
            Debug.LogWarning("[CartControlScript] No Hype Profile assigned. Using the built-in default numbers.", this);
        }

        currentHype = Mathf.Clamp(HypeProfile.startingHype, 0f, MaxHype);
        BindSnakeCartManager();
        NotifyHypeChanged();
    }

    private void OnDestroy()
    {
        UnbindSnakeCartManager();
    }

    private void OnValidate()
    {
        keyboardAimFullMagnitudePixels = Mathf.Max(1f, keyboardAimFullMagnitudePixels);
    }

    private void Update()
    {
        if (controllable && !isInPit && !powerupFrozen)
        {
            GatherInput();
        }
        else
        {
            desiredDirection = Vector3.zero;
        }

        if (!controllable || isInPit || !CanDrift()) isDriftHeld = false;
        if (!controllable || isInPit || !CanSpeedingUp()) StopSpeedupInput();

        if (powerupFrozen && _aimInputVector.sqrMagnitude > 0f)
        {
            SetAimInput(Vector2.zero);
        }

        UpdateSpeedup();
        UpdatePassiveHypeRegen();
        UpdatePendingHypeRewards();
        UpdateHeldEvents();
    }

    #endregion

    #region Movement Input

    private void GatherInput()
    {
        _input = new Vector3(_inputVector.x, 0f, _inputVector.y);
        desiredDirection = controllable && !IsDriveLocked ? _input.ToIso() : Vector3.zero;
    }

    public void CleanupInput()
    {
        SetResetHeld(false);

        if (_inputActions != null)
        {
            _inputActions.Disable();
            _inputActions.Dispose();
            _inputActions = null;
        }

        if (user.valid)
        {
            user.UnpairDevicesAndRemoveUser();
            user = default;
        }

        _inputVector = Vector2.zero;
        _aimInputVector = Vector2.zero;
        _input = Vector3.zero;
        desiredDirection = Vector3.zero;

        isDriftHeld = false;
        isSpeedingUp = false;
        menuStepHeld = 0;
        earlyMoveBackwardPressTime = -1f;
    }

    #endregion

    #region Hidden Reset Input Runtime

    private void SetResetHeld(bool held)
    {
        if (isResetHeld == held) return;

        isResetHeld = held;
        OnResetHeld?.Invoke(isResetHeld);
    }

    #endregion

    #region Aim Runtime

    private void SetAimInput(Vector2 aimInput)
    {
        Vector2 nextInput = GetCanAim()
            ? Vector2.ClampMagnitude(aimInput, 1f)
            : Vector2.zero;

        if ((_aimInputVector - nextInput).sqrMagnitude <= 0.000001f)
        {
            return;
        }

        _aimInputVector = nextInput;
        _aimDirection = new Vector3(
            _aimInputVector.x,
            0f,
            _aimInputVector.y
        ).ToIso();

        OnAimInputChanged?.Invoke(_aimInputVector);
    }

    #endregion

    #region Drift / Speedup Interaction

    private void HandleDriftPressed()
    {
        if (!CanDrift()) return;

        if (enableDriftSpeedupOverride) StopSpeedupInput();
        isDriftHeld = true;
    }

    /// <summary>
    /// The player let go of the drift button while drifting was allowed. Not raised
    /// when something else ends the drift.
    /// </summary>
    public event System.Action OnDriftReleased;

    private void HandleDriftReleased()
    {
        if (isDriftHeld) OnDriftReleased?.Invoke();
        isDriftHeld = false;
    }

    private void HandleSpeedupPressed()
    {
        if (!CanBeginSpeedup()) return;

        if (enableDriftSpeedupOverride) StopDriftInputForSpeedup("Speedup pressed");
        isSpeedingUp = true;
        speedupStartCharged = false;
        prepaidHypeBurn = 0f;
    }

    private bool CanBeginSpeedup()
    {
        return CanSpeedingUp() && currentHype > 0.01f;
    }

    private void HandleSpeedupReleased()
    {
        isSpeedingUp = false;
    }

    private void StopSpeedupInput()
    {
        if (!isSpeedingUp) return;

        isSpeedingUp = false;
        OnSpeedupHeld?.Invoke(false);
    }

    private void StopDriftInputForSpeedup(string reason)
    {
        if (!isDriftHeld && (driftController == null || !driftController.IsDrifting)) return;

        isDriftHeld = false;

        if (driftController != null) driftController.CancelDrift(reason);
    }

    #endregion

    #region Speedup Runtime

    private void UpdateSpeedup()
    {
        if (!isSpeedingUp)
        {
            OnSpeedupHeld?.Invoke(false);
            return;
        }

        if (!CanSpeedingUp())
        {
            StopSpeedupInput();
            return;
        }

        if (!speedupStartCharged && Time.deltaTime > 0f) ChargeSpeedupStart();

        float burn = CurrentHypeBurnPerSecond * Time.deltaTime;
        float coveredByStartCost = Mathf.Min(prepaidHypeBurn, burn);

        prepaidHypeBurn -= coveredByStartCost;
        RemoveHype(burn - coveredByStartCost);
        OnSpeedupHeld?.Invoke(true);

        if (currentHype <= 0.01f && prepaidHypeBurn <= 0f) StopSpeedupInput();
    }

    // Taken at once and not refunded, so a short tap never costs less than this.
    // With less Hype left, all of it is taken and buys a shorter boost.
    private void ChargeSpeedupStart()
    {
        speedupStartCharged = true;
        prepaidHypeBurn = Mathf.Min(HypeProfile.speedupStartCost, currentHype);
        RemoveHype(prepaidHypeBurn);

        if (prepaidHypeBurn > 0f) OnHypeCostPaid?.Invoke(prepaidHypeBurn);
    }

    // Pauses while Speed Up is spending. Scaled time, so it also stops while the world is paused.
    private void UpdatePassiveHypeRegen()
    {
        if (isSpeedingUp)
        {
            hypeRegenDelayRemaining = HypeProfile.regenDelayAfterSpeedup;
            return;
        }

        if (hypeRegenDelayRemaining > 0f)
        {
            hypeRegenDelayRemaining -= Time.deltaTime;
            return;
        }

        if (currentHype < MaxHype) AddHype(CurrentHypeRegenPerSecond * Time.deltaTime);
    }

    private void UpdateHeldEvents()
    {
        OnMoveHeld?.Invoke(MoveInput.sqrMagnitude > 0.05f);
        OnDriftHeld?.Invoke(IsDriftHeld());
        OnAimHeld?.Invoke(_aimInputVector.sqrMagnitude > 0.05f);
    }

    #endregion

    #region Checkout / Powerup References

    public void SetActiveCheckoutHandler(CheckOutManager currentCheckoutManager)
    {
        activeCheckoutManager = currentCheckoutManager;
    }

    public void SetPowerupsManager(PowerupsManager manager)
    {
        // Temporary legacy migration path. The replacement system subscribes
        // to OnPowerupUsePressed and does not use this reference.
        powerupsManager = manager;
    }

    #endregion

    #region Move Backward State

    public void AllowMoveBackward()
    {
        SetCanMoveBackward(true);
    }

    public void DisallowMoveBackward()
    {
        SetCanMoveBackward(false);
    }

    public bool GetCanMoveBackward()
    {
        return CanMoveBackward;
    }

    // Time.time of a press that came too early, or -1.
    private float earlyMoveBackwardPressTime = -1f;

    private void HandleMoveBackwardPressed()
    {
        if (CanMoveBackward)
        {
            BeginMoveBackwardFromInput();
            return;
        }

        if (controllable && !isInPit && !powerupFrozen) earlyMoveBackwardPressTime = Time.time;
    }

    /// <summary>
    /// Called when the cart has just stalled: a press up to this many seconds ago
    /// counts as a press now. Older presses are dropped.
    /// </summary>
    public void UseEarlyMoveBackwardPress(float maxAgeSeconds)
    {
        float pressTime = earlyMoveBackwardPressTime;
        earlyMoveBackwardPressTime = -1f;

        if (maxAgeSeconds <= 0f || pressTime < 0f || Time.time - pressTime > maxAgeSeconds) return;
        if (CanMoveBackward) BeginMoveBackwardFromInput();
    }

    private void BeginMoveBackwardFromInput()
    {
        earlyMoveBackwardPressTime = -1f;
        SetCanMoveBackward(false);
        OnMoveBackwardPressed?.Invoke();
    }

    private void SetCanMoveBackward(bool canMove)
    {
        if (canMoveBackward == canMove)
        {
            return;
        }

        bool wasAvailable = CanMoveBackward;
        canMoveBackward = canMove;
        bool isAvailable = CanMoveBackward;

        if (wasAvailable != isAvailable)
        {
            OnCanMoveBackwardChanged?.Invoke(isAvailable);
        }
    }

    #endregion

    #region Drift State

    public bool IsDriftHeld()
    {
        return isDriftHeld;
    }

    public bool CanDrift()
    {
        return allowDrift &&
               (lockedControls & (CartControlPart.Drift | CartControlPart.Drive)) == 0 &&
               !powerupFrozen &&
               !colaMentosBoostActive;
    }

    /// <summary>
    /// Raw permission owned by systems such as Stall/Checkout. Duration
    /// power-up gates are intentionally excluded so another system can save
    /// and restore only the permission it actually owns.
    /// </summary>
    public bool IsDriftPermissionEnabled => allowDrift;

    public void AllowDrift()
    {
        allowDrift = true;
    }

    public void DisallowDrift()
    {
        allowDrift = false;
        isDriftHeld = false;
    }

    #endregion

    #region Powerup State

    public bool GetCanActivatePowerUp()
    {
        return canActivatePowerUp && !powerupFrozen;
    }

    public void AllowActivatePowerUp()
    {
        SetPowerupInputEnabled(true);
    }

    public void DisallowActivatePowerUp()
    {
        SetPowerupInputEnabled(false);
    }

    public void SetPowerupInputEnabled(bool enabled)
    {
        canActivatePowerUp = enabled;
    }

    public void ActivatePowerUp()
    {
        if (!GetCanActivatePowerUp()) return;

        // During migration, a subscribed PlayerItemHand is always
        // authoritative. The legacy manager is used only when no replacement
        // listener exists yet, which keeps the project compile-safe while old
        // prefab components are removed one step at a time.
        if (OnPowerupUsePressed != null)
        {
            OnPowerupUsePressed.Invoke();
        }
        else if (powerupsManager != null)
        {
            powerupsManager.ActivateStoredPowerup();
        }

        OnShootPressed?.Invoke();
    }

    #endregion

    #region General Control / Pit State

    public void DisableControl()
    {
        controllable = false;
        isDriftHeld = false;
    }

    public void EnableControl()
    {
        controllable = true;
    }

    public void SetInPit()
    {
        isInPit = true;
        isDriftHeld = false;
    }

    public void SetOutPit()
    {
        isInPit = false;
    }

    public bool GetIsInPit()
    {
        return isInPit;
    }

    public bool GetCanAim()
    {
        return canAim && !powerupFrozen;
    }

    public void AllowAim()
    {
        SetAimInputEnabled(true);
    }

    public void DisallowAim()
    {
        SetAimInputEnabled(false);
    }

    public void SetAimInputEnabled(bool enabled)
    {
        if (canAim == enabled)
        {
            if (!enabled) SetAimInput(Vector2.zero);
            return;
        }

        canAim = enabled;

        if (!canAim)
        {
            SetAimInput(Vector2.zero);
        }
    }

    // Legacy charging state used by the old powerup/combat code.
    public bool IsCharing()
    {
        return !controllable;
    }

    #endregion

    #region Speedup State

    public bool IsSpeedingUp()
    {
        return isSpeedingUp;
    }

    public bool CanSpeedingUp()
    {
        return canSpeedup &&
               (lockedControls & (CartControlPart.Speedup | CartControlPart.Drive)) == 0 &&
               !powerupFrozen &&
               !colaMentosBoostActive;
    }

    /// <summary>
    /// Raw Hype-Speed-Up permission before Freeze or duration-effect gates.
    /// </summary>
    public bool IsSpeedupPermissionEnabled => canSpeedup;

    public void AllowSpeedingUp()
    {
        canSpeedup = true;
    }

    public void DisallowSpeedingUp()
    {
        canSpeedup = false;
        StopSpeedupInput();
    }

    #endregion

    #region Control Locks

    // Separate from the Allow/Disallow permissions above, which Stall and
    // Checkout save and restore. A control is locked while any request holds it.
    private struct ControlLockRequest
    {
        public int Handle;
        public CartControlPart Parts;
    }

    private readonly System.Collections.Generic.List<ControlLockRequest> controlLockRequests =
        new System.Collections.Generic.List<ControlLockRequest>(2);

    private int lastControlLockHandle;
    private CartControlPart lockedControls;

    public CartControlPart LockedControls => lockedControls;

    /// <summary>True while a Drive lock holds the cart: the wheels stop driving and input reads as none.</summary>
    public bool IsDriveLocked => (lockedControls & CartControlPart.Drive) != 0;

    /// <summary>Locks these controls until the request is removed. Returns a handle; 0 means nothing was added.</summary>
    public int AddControlLock(CartControlPart parts)
    {
        parts &= CartControlPart.All;
        if (parts == CartControlPart.None) return 0;

        lastControlLockHandle++;
        if (lastControlLockHandle <= 0) lastControlLockHandle = 1;

        controlLockRequests.Add(new ControlLockRequest { Handle = lastControlLockHandle, Parts = parts });
        RecalculateControlLocks();
        return lastControlLockHandle;
    }

    /// <summary>Changes which controls an existing request locks.</summary>
    public void SetControlLock(int handle, CartControlPart parts)
    {
        if (handle == 0) return;

        for (int i = 0; i < controlLockRequests.Count; i++)
        {
            if (controlLockRequests[i].Handle != handle) continue;

            ControlLockRequest request = controlLockRequests[i];
            request.Parts = parts & CartControlPart.All;
            controlLockRequests[i] = request;
            RecalculateControlLocks();
            return;
        }
    }

    public void RemoveControlLock(int handle)
    {
        if (handle == 0) return;

        for (int i = controlLockRequests.Count - 1; i >= 0; i--)
        {
            if (controlLockRequests[i].Handle != handle) continue;

            controlLockRequests.RemoveAt(i);
            RecalculateControlLocks();
            return;
        }
    }

    private void RecalculateControlLocks()
    {
        CartControlPart locked = CartControlPart.None;

        for (int i = 0; i < controlLockRequests.Count; i++) locked |= controlLockRequests[i].Parts;

        lockedControls = locked;

        if ((locked & (CartControlPart.Drift | CartControlPart.Drive)) != 0) isDriftHeld = false;
        if ((locked & (CartControlPart.Speedup | CartControlPart.Drive)) != 0) StopSpeedupInput();
    }

    #endregion

    #region Cola Mentos Boost State

    /// <summary>
    /// Independent duration-effect gate owned by ColaMentosEffectSystem.
    /// It never rewrites the base Drift/Speedup permissions used by Stall or
    /// Checkout, and it does not interfere with Freeze or pit state.
    /// </summary>
    public void SetColaMentosBoost(
        bool active,
        float fixedTargetSpeed)
    {
        float resolvedTargetSpeed = active
            ? Mathf.Max(0f, fixedTargetSpeed)
            : 0f;

        bool changed =
            colaMentosBoostActive != active ||
            !Mathf.Approximately(
                colaMentosTargetSpeed,
                resolvedTargetSpeed
            );

        colaMentosBoostActive = active;
        colaMentosTargetSpeed = resolvedTargetSpeed;

        if (colaMentosBoostActive)
        {
            isDriftHeld = false;
            StopSpeedupInput();
            driftController?.CancelDrift("Cola Mentos boost activated");
        }

        if (changed)
        {
            OnColaMentosBoostChanged?.Invoke(
                colaMentosBoostActive,
                colaMentosTargetSpeed
            );
        }
    }

    public bool TryGetColaMentosTargetSpeed(out float fixedTargetSpeed)
    {
        fixedTargetSpeed = colaMentosTargetSpeed;
        return colaMentosBoostActive;
    }

    #endregion

    #region Power-up Freeze State

    /// <summary>
    /// Independent runtime gate owned by the Ice effect. It never rewrites
    /// the authored/temporary Drift, Speedup, Aim, Activate, or general
    /// control permissions owned by Stall, Checkout, and other systems.
    /// </summary>
    public void SetPowerupFrozen(bool frozen)
    {
        if (powerupFrozen == frozen) return;

        bool moveBackwardWasAvailable = CanMoveBackward;
        powerupFrozen = frozen;

        if (powerupFrozen)
        {
            desiredDirection = Vector3.zero;
            isDriftHeld = false;
            StopSpeedupInput();
            SetAimInput(Vector2.zero);
        }

        bool moveBackwardIsAvailable = CanMoveBackward;

        if (moveBackwardWasAvailable != moveBackwardIsAvailable)
        {
            OnCanMoveBackwardChanged?.Invoke(moveBackwardIsAvailable);
        }

        OnPowerupFrozenChanged?.Invoke(powerupFrozen);
    }

    #endregion

    #region Hype Resource

    /// <summary>Changes the meter at once. For regeneration, resets and debug; a reward uses PayHypeReward.</summary>
    public void AddHype(float amount)
    {
        if (amount <= 0f) return;

        float previousHype = currentHype;
        currentHype = Mathf.Clamp(currentHype + amount, 0f, MaxHype);

        if (!Mathf.Approximately(previousHype, currentHype)) NotifyHypeChanged();
    }

    public void RemoveHype(float amount)
    {
        if (amount <= 0f || currentHype <= 0f) return;

        float previousHype = currentHype;
        currentHype = Mathf.Max(0f, currentHype - amount);

        if (!Mathf.Approximately(previousHype, currentHype)) NotifyHypeChanged();
    }

    private void NotifyHypeChanged()
    {
        OnHypeChanged?.Invoke(currentHype, MaxHype);
    }

    #endregion

    #region Hype Rewards

    private struct PendingReward
    {
        public int Id;
        public float Amount;
        public float PayTime;
        public PlayerHypeRewardSource Source;
    }

    private readonly System.Collections.Generic.List<PendingReward> pendingHypeRewards =
        new System.Collections.Generic.List<PendingReward>(4);

    /// <summary>Hype already earned and about to be paid. The HUD previews it.</summary>
    public float PendingHypeRewardTotal { get; private set; }

    private int lastHypeRewardId;

    /// <summary>Hype was taken in one go (Speed Up start). Argument: the amount. For presentation.</summary>
    public event System.Action<float> OnHypeCostPaid;

    /// <summary>A reward was earned and its preview starts. Arguments: reward id, the Hype that fits in the meter, what paid it.</summary>
    public event System.Action<int, float, PlayerHypeRewardSource> OnHypeRewardStarted;

    /// <summary>That reward reached the meter. Arguments: reward id, the Hype that was really added (can be 0).</summary>
    public event System.Action<int, float> OnHypeRewardPaid;

    /// <summary>
    /// The one way to pay a fixed amount of Hype (everything except passive
    /// regeneration): the HUD previews it, then it is paid after the profile's
    /// Reward Preview Seconds. Hype that does not fit in the meter is lost.
    /// The whole timeline is on the HypeProfile.
    /// </summary>
    public void PayHypeReward(float amount, PlayerHypeRewardSource source)
    {
        if (amount <= 0f) return;

        float amountThatFits = Mathf.Clamp(MaxHype - currentHype - PendingHypeRewardTotal, 0f, amount);

        lastHypeRewardId++;

        pendingHypeRewards.Add(new PendingReward
        {
            Id = lastHypeRewardId,
            Amount = amount,
            PayTime = Time.time + HypeProfile.rewardPreviewSeconds,
            Source = source
        });

        PendingHypeRewardTotal += amount;
        OnHypeRewardStarted?.Invoke(lastHypeRewardId, amountThatFits, source);
    }

    private void UpdatePendingHypeRewards()
    {
        if (pendingHypeRewards.Count == 0) return;

        float stillPending = 0f;

        for (int i = 0; i < pendingHypeRewards.Count; i++)
        {
            PendingReward reward = pendingHypeRewards[i];

            if (Time.time < reward.PayTime)
            {
                stillPending += reward.Amount;
                continue;
            }

            pendingHypeRewards.RemoveAt(i);
            i--;

            float hypeBefore = currentHype;
            AddHype(reward.Amount);
            float added = currentHype - hypeBefore;

            Debug.Log($"[Hype] {reward.Source} reward: +{added:F1} of {reward.Amount:F1}", this);

            OnHypeRewardPaid?.Invoke(reward.Id, added);
        }

        PendingHypeRewardTotal = stillPending;
    }

    #endregion

    #region Hype Burn Cart Count

    private void BindSnakeCartManager()
    {
        if (snakeCartManager == null) snakeCartManager = GetComponentInParent<SnakeCartManager>();

        if (snakeCartManager == null)
        {
            hypeBurnOwnedFollowerCount = 0;
            Debug.LogWarning("[CartControlScript] SnakeCartManager was not found. Hype burn will remain at its base rate.", this);
            return;
        }

        snakeCartManager.OnOwnedFollowersChanged -= HandleOwnedFollowersChanged;
        snakeCartManager.OnOwnedFollowersChanged += HandleOwnedFollowersChanged;

        RefreshHypeBurnCartCount();
    }

    private void UnbindSnakeCartManager()
    {
        if (snakeCartManager == null) return;
        snakeCartManager.OnOwnedFollowersChanged -= HandleOwnedFollowersChanged;
    }

    private void HandleOwnedFollowersChanged()
    {
        RefreshHypeBurnCartCount();
    }

    private void RefreshHypeBurnCartCount()
    {
        hypeBurnOwnedFollowerCount = snakeCartManager != null ? snakeCartManager.GetOwnedFollowerCount() : 0;
        OnHypeBurnRateChanged?.Invoke(CurrentHypeBurnPerSecond);
    }

    #endregion
}
