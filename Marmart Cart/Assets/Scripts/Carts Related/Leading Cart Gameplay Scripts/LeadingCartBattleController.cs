using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Resolves battle contacts from the leading cart's front battle trigger shape.
///
/// Normal battle rule:
/// - Hit your own non-vulnerable collected cart -> attacker loses.
/// - Hit another player's non-vulnerable collected cart -> attacker loses.
/// - Hit another player's leading cart -> attacker loses.
/// - Loose/uncollected carts do not count.
///
/// Vulnerable exception:
/// - If the contacted collected follower is Vulnerable, the attacker does NOT lose.
/// - The hit vulnerable cart itself is detached.
/// - Every defender cart behind that vulnerable cart is also detached and becomes loose.
///
/// Ghost mode (after a crash or a checkout) covers the whole player, leading cart and chain:
/// - A ghost cannot crash into anything, and nobody can crash into a ghost.
/// - Its leading cart passes through the other leading carts.
/// - It lasts at least its given time, then ends as soon as the player no longer overlaps
///   anyone they could crash with, so nobody turns solid inside somebody else.
/// - Head-on: two players who crash into each other at the same moment both lose, although
///   the first one is already a ghost when the second crash is resolved.
/// </summary>
[RequireComponent(typeof(Collider))]
[DisallowMultipleComponent]
public class LeadingCartBattleController : MonoBehaviour
{
    #region References

    [Header("References")]
    [SerializeField] private Rigidbody cartBody;

    [Tooltip("The four LeadingCartBehaviour virtual wheels that drive this Rigidbody.")]
    [SerializeField] private LeadingCartBehaviour[] wheelMovements;

    [SerializeField] private SfxManager sfxManager;
    [SerializeField] private CartMaterialManager cartMaterialManager;

    private SnakeCartManager snakeCartManager;
    private SnakeMoveBackwardController moveBackwardController;
    private CartCrashEffect crashEffect;
    private CartControlScript cartControl;

    #endregion

    #region Battle Loss Settings

    [Header("Battle Loss")]
    [Tooltip("Shortest ghost time after losing. It lasts longer while this player still overlaps someone.")]
    [Min(0f)]
    [SerializeField] private float ghostDuration = 4f;

    [Tooltip("How long wheel drive stays stopped after losing.")]
    [Min(0f)]
    [SerializeField] private float stopDuration = 2f;

    [Tooltip("Old crash only: knockback impulse on the leading Rigidbody. The new crash uses the CartCrashProfile.")]
    [Min(0f)]
    [SerializeField] private float knockbackImpulse = 200f;

    [Tooltip(
        "Two players who crash into each other within this many seconds both lose (head-on). " +
        "Keep it equal to Mutual Crash Window on CartBlockHypeReward."
    )]
    [Min(0f)]
    [SerializeField] private float headOnCrashWindow = 0.1f;

    #endregion

    #region Vulnerable Hit Settings

    [Header("Vulnerable Chain Hit")]
    [Tooltip("Short gate preventing compound battle triggers from resolving several vulnerable hits at once.")]
    [Min(0f)]
    [SerializeField] private float vulnerableHitCooldown = 0.12f;

    #endregion

    #region Runtime

    [Header("Runtime - Read Only")]
    [SerializeField] private bool ghostActive;
    [SerializeField] private float ghostUntilTime;
    [Tooltip("The ghost time is over, but this player still overlaps someone.")]
    [SerializeField] private bool ghostWaitingUntilClear;
    [SerializeField] private float nextVulnerableHitTime;
    [SerializeField] private bool checkoutBattleSuppressed;
    [SerializeField] private bool crashStopActive;

    private Coroutine stopRoutine;
    private int crashStopSpeedupLock;

    // Who this player last crashed into (0 = nobody), for the head-on rule.
    private int lastCrashRivalIndex;
    private float lastCrashTime = float.NegativeInfinity;
    private Vector3 velocityBeforeLastCrash;

    private BoxCollider[] frontBoxes;
    private Collider[] solidColliders;

    private readonly List<GameObject> followerBuffer = new List<GameObject>(16);

    private static readonly List<LeadingCartBattleController> activeControllers = new List<LeadingCartBattleController>(4);
    private static readonly Collider[] overlapResults = new Collider[64];

    // Turning solid needs a small gap, not just no overlap.
    private const float ClearMargin = 0.05f;

    public bool IsInGhostMode => ghostActive;
    public bool IsCheckoutBattleSuppressed => checkoutBattleSuppressed;

    /// <summary>True from the crash until the wheels drive again.</summary>
    public bool IsInCrashStop => crashStopActive;

    /// <summary>How long the wheels stay off after a crash.</summary>
    public float CrashStopSeconds => stopDuration;

    public bool IsBattleDetectionSuppressed =>
        checkoutBattleSuppressed ||
        (moveBackwardController != null && moveBackwardController.IsMovingBackward);

    #endregion

    #region Events

    public System.Action OnBattleLost;
    public System.Action<ChainedCartManager, int> OnVulnerableCartHit;

    /// <summary>Raised right after OnBattleLost, with the crash data.</summary>
    public event System.Action<CartCrashInfo> OnCrashed;

    /// <summary>Raised on the rival whose leading cart or chain a crashing cart hit.</summary>
    public event System.Action<CartCrashInfo> OnCausedCrash;

    /// <summary>Raised on the player whose vulnerable chain a rival cut. Argument: the carts lost.</summary>
    public event System.Action<int> OnChainCutByRival;

    public int PlayerIndex => snakeCartManager != null ? snakeCartManager.GetPlayerId() : 0;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        if (cartBody == null) Debug.LogError("[LeadingCartBattleController] Cart Rigidbody is not assigned.", this);

        if ((wheelMovements == null || wheelMovements.Length == 0) && cartBody != null)
        {
            wheelMovements = cartBody.GetComponentsInChildren<LeadingCartBehaviour>(true);
        }

        if (cartMaterialManager == null && cartBody != null)
        {
            cartMaterialManager = cartBody.GetComponentInChildren<CartMaterialManager>(true);
        }

        if (cartBody != null)
        {
            crashEffect = cartBody.GetComponent<CartCrashEffect>();
            cartControl = cartBody.GetComponentInChildren<CartControlScript>(true);
        }

        frontBoxes = GetComponents<BoxCollider>();
        CacheSolidColliders();
        ValidateTriggerColliders();
    }

    private void OnEnable()
    {
        activeControllers.Add(this);
    }

    private void Start()
    {
        snakeCartManager = GetComponentInParent<SnakeCartManager>();
        moveBackwardController = GetComponentInParent<SnakeMoveBackwardController>();

        if (snakeCartManager == null)
        {
            Debug.LogError("[LeadingCartBattleController] Could not find runtime SnakeCartManager owner.", this);
        }

        if (moveBackwardController == null)
        {
            Debug.LogWarning("[LeadingCartBattleController] SnakeMoveBackwardController was not found. MoveBackward battle suppression will be unavailable.", this);
        }
    }

    private void FixedUpdate()
    {
        if (!ghostActive || Time.time < ghostUntilTime) return;

        if (!IsClearOfOthers())
        {
            if (!ghostWaitingUntilClear)
            {
                ghostWaitingUntilClear = true;
                Debug.Log($"[Battle] P{PlayerIndex} stays a ghost: still overlapping someone", this);
            }

            return;
        }

        if (ghostWaitingUntilClear) Debug.Log($"[Battle] P{PlayerIndex} is clear, ghost mode ends", this);

        EndGhostMode();
    }

    private void OnDisable()
    {
        activeControllers.Remove(this);
        EndGhostMode();

        if (stopRoutine != null)
        {
            StopCoroutine(stopRoutine);
            stopRoutine = null;
        }

        EndCrashStop();
    }

    #endregion

    #region Battle Detection

    private void OnTriggerEnter(Collider other)
    {
        if (other == null || IsInGhostMode || IsBattleDetectionSuppressed) return;

        // Ignore colliders belonging to this same leading-cart Rigidbody.
        if (other.attachedRigidbody == cartBody) return;

        ChainedCartManager contactedCart = other.GetComponentInParent<ChainedCartManager>();

        if (contactedCart != null && contactedCart.isCollectedByPlayer)
        {
            SnakeCartManager chainOwner = contactedCart.GetComponentInParent<SnakeCartManager>();

            if (IsGhost(chainOwner)) return;

            if (contactedCart.IsVulnerable)
            {
                ResolveVulnerableCartHit(contactedCart);
                return;
            }

            bool ownChain = chainOwner != null && chainOwner == snakeCartManager;

            ResolveCrash(
                ownChain ? CartCrashCause.OwnChain : CartCrashCause.RivalChain,
                other,
                ownChain ? null : chainOwner,
                null
            );
            return;
        }

        if (TryGetOtherLeadingCart(other, out LeadingCartBattleController otherBattleController))
        {
            if (otherBattleController.IsInGhostMode && !otherBattleController.JustCrashedInto(PlayerIndex)) return;

            ResolveCrash(
                CartCrashCause.RivalLeadingCart,
                other,
                otherBattleController.snakeCartManager,
                otherBattleController
            );
        }
    }

    private bool TryGetOtherLeadingCart(Collider other, out LeadingCartBattleController otherBattleController)
    {
        otherBattleController = null;

        Rigidbody otherBody = other.attachedRigidbody;

        if (otherBody == null || otherBody == cartBody) return false;

        otherBattleController = otherBody.GetComponentInChildren<LeadingCartBattleController>(true);

        return otherBattleController != null && otherBattleController != this;
    }

    private bool JustCrashedInto(int playerIndex)
    {
        return playerIndex > 0 &&
               lastCrashRivalIndex == playerIndex &&
               Time.time - lastCrashTime <= headOnCrashWindow;
    }

    private static bool IsGhost(SnakeCartManager player)
    {
        LeadingCartBattleController controller = FindController(player);
        return controller != null && controller.ghostActive;
    }

    private static LeadingCartBattleController FindController(SnakeCartManager player)
    {
        if (player == null) return null;

        for (int i = 0; i < activeControllers.Count; i++)
        {
            if (activeControllers[i].snakeCartManager == player) return activeControllers[i];
        }

        return null;
    }

    #endregion

    #region Vulnerable Hit Resolution

    private void ResolveVulnerableCartHit(ChainedCartManager vulnerableCart)
    {
        if (vulnerableCart == null || !vulnerableCart.IsVulnerable) return;
        if (Time.time < nextVulnerableHitTime) return;

        // A player's SnakeCartManager, or a scripted chain (the tutorial dummy).
        ICartChainOwner defender = vulnerableCart.GetComponentInParent<ICartChainOwner>();

        if (defender == null)
        {
            Debug.LogError("[LeadingCartBattleController] Vulnerable cart has no owning chain (ICartChainOwner).", vulnerableCart);
            return;
        }

        nextVulnerableHitTime = Time.time + vulnerableHitCooldown;

        SnakeCartManager victim = defender as SnakeCartManager;
        int detachedCount = CutChain(defender, victim, vulnerableCart);

        OnVulnerableCartHit?.Invoke(vulnerableCart, detachedCount);

        if (detachedCount <= 0 || victim == null || victim == snakeCartManager) return;

        LeadingCartBattleController victimController = FindController(victim);
        if (victimController != null) victimController.OnChainCutByRival?.Invoke(detachedCount);
    }

    private int CutChain(ICartChainOwner defender, SnakeCartManager victim, ChainedCartManager vulnerableCart)
    {
        if (victim == null || !IsNewCrashEnabled) return defender.DetachFromVulnerableCart(vulnerableCart);

        // Carts in front of the hit one stay in the chain; the rest fly off.
        victim.FillOwnedFollowerCarts(followerBuffer);
        int cutIndex = followerBuffer.IndexOf(vulnerableCart.gameObject);
        int detachedCount = victim.DetachFromVulnerableCart(vulnerableCart);

        if (cutIndex >= 0 && detachedCount > 0)
        {
            float impactSpeed = cartBody != null ? Vector3.ProjectOnPlane(cartBody.linearVelocity, Vector3.up).magnitude : 0f;

            followerBuffer.RemoveRange(0, cutIndex);
            crashEffect.PopCutCarts(followerBuffer, impactSpeed);

            Debug.Log($"[Battle] P{PlayerIndex} cut {detachedCount} carts off P{victim.GetPlayerId()}, impact {impactSpeed:F1} m/s", this);
        }

        followerBuffer.Clear();
        return detachedCount;
    }

    #endregion

    #region Battle Loss Resolution

    public void LoseBattle()
    {
        if (IsInGhostMode) return;

        CartCrashInfo info = BuildCrashInfo(CartCrashCause.Other, null, null, null);
        TryLoseBattle(ref info);
    }

    private void ResolveCrash(
        CartCrashCause cause,
        Collider hitCollider,
        SnakeCartManager otherOwner,
        LeadingCartBattleController otherBattleController)
    {
        if (IsInGhostMode) return;

        CartCrashInfo info = BuildCrashInfo(cause, hitCollider, otherOwner, otherBattleController);

        if (!TryLoseBattle(ref info)) return;
        if (otherOwner == null) return;

        // Event-time lookup only; a chain hit knows the owner but not its leader.
        if (otherBattleController == null)
        {
            otherBattleController = otherOwner.GetComponentInChildren<LeadingCartBattleController>(true);
        }

        if (otherBattleController != null && otherBattleController != this)
        {
            otherBattleController.OnCausedCrash?.Invoke(info);
        }
    }

    private bool TryLoseBattle(ref CartCrashInfo info)
    {
        if (IsInGhostMode) return false;

        lastCrashRivalIndex = info.OtherPlayerIndex;
        lastCrashTime = Time.time;
        velocityBeforeLastCrash = cartBody != null ? cartBody.linearVelocity : Vector3.zero;

        EnterGhostMode(ghostDuration);
        if (crashEffect != null) crashEffect.SetImpact(PlayerIndex, info.ImpactSpeed);
        info.CartsLost = DetachOwnChain(info.SpeedBeforeHit);
        StopAndKnockBackCart();

        OnBattleLost?.Invoke();
        OnCrashed?.Invoke(info);

        return true;
    }

    /// <summary>Must run before StopAndKnockBackCart, which zeroes the velocity.</summary>
    private CartCrashInfo BuildCrashInfo(
        CartCrashCause cause,
        Collider hitCollider,
        SnakeCartManager otherOwner,
        LeadingCartBattleController otherLeadingCart)
    {
        Vector3 planarVelocity = cartBody != null
            ? Vector3.ProjectOnPlane(cartBody.linearVelocity, Vector3.up)
            : Vector3.zero;

        Vector3 direction = planarVelocity.sqrMagnitude > 0.001f
            ? planarVelocity.normalized
            : Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

        return new CartCrashInfo
        {
            Cause = cause,
            CrashedPlayerIndex = PlayerIndex,
            OtherPlayerIndex = otherOwner != null ? otherOwner.GetPlayerId() : 0,
            HitPoint = GetHitPoint(hitCollider),
            HitDirection = direction,
            SpeedBeforeHit = planarVelocity.magnitude,
            ImpactSpeed = GetImpactSpeed(planarVelocity, otherLeadingCart),
            CartsLost = 0
        };
    }

    // A chain counts as an obstacle: only this cart's speed matters. A leading cart
    // driving toward this one adds its own speed; one driving away takes none off.
    private float GetImpactSpeed(Vector3 planarVelocity, LeadingCartBattleController otherLeadingCart)
    {
        float ownSpeed = planarVelocity.magnitude;

        if (otherLeadingCart == null || otherLeadingCart.cartBody == null || cartBody == null) return ownSpeed;

        Vector3 toOther = Vector3.ProjectOnPlane(otherLeadingCart.cartBody.position - cartBody.position, Vector3.up);
        float closingSpeed = Vector3.Dot(planarVelocity - otherLeadingCart.GetVelocityBeforeCrash(), toOther.normalized);

        return Mathf.Max(ownSpeed, closingSpeed);
    }

    // In a head-on crash the first cart is already thrown back when the second
    // crash is resolved, so its speed from before that crash is what counts.
    private Vector3 GetVelocityBeforeCrash()
    {
        if (Time.time - lastCrashTime <= headOnCrashWindow) return velocityBeforeLastCrash;

        return cartBody.linearVelocity;
    }

    private Vector3 GetHitPoint(Collider hitCollider)
    {
        Vector3 origin = transform.position;

        if (hitCollider == null) return origin;

        // Physics.ClosestPoint does not support non-convex mesh colliders.
        if (hitCollider is MeshCollider meshCollider && !meshCollider.convex)
        {
            return hitCollider.bounds.ClosestPoint(origin);
        }

        return hitCollider.ClosestPoint(origin);
    }

    private int DetachOwnChain(float chainSpeed)
    {
        if (snakeCartManager == null) return 0;
        if (!IsNewCrashEnabled) return snakeCartManager.DetachAllFollowers();

        snakeCartManager.FillOwnedFollowerCarts(followerBuffer);
        int detachedCount = snakeCartManager.DetachAllFollowers();
        crashEffect.PopChain(followerBuffer, chainSpeed);
        followerBuffer.Clear();

        return detachedCount;
    }

    private bool IsNewCrashEnabled => crashEffect != null && crashEffect.IsNewCrashEnabled;

    private void StopAndKnockBackCart()
    {
        if (cartBody == null) return;

        Vector3 knockbackDirection = GetSafeKnockbackDirection();

        if (stopRoutine != null) StopCoroutine(stopRoutine);
        stopRoutine = StartCoroutine(StopCartRoutine(knockbackDirection));
    }

    private IEnumerator StopCartRoutine(Vector3 knockbackDirection)
    {
        crashStopActive = true;
        LockSpeedup(true);
        StopWheelMovement();

        cartBody.linearVelocity = Vector3.zero;

        if (IsNewCrashEnabled)
        {
            crashEffect.BeginKnockback(knockbackDirection);
        }
        else if (knockbackImpulse > 0f)
        {
            cartBody.AddForce(knockbackDirection * knockbackImpulse, ForceMode.Impulse);
        }

        if (stopDuration > 0f) yield return new WaitForSeconds(stopDuration);

        EndCrashStop();
        stopRoutine = null;
    }

    private void EndCrashStop()
    {
        crashStopActive = false;
        LockSpeedup(false);
        if (crashEffect != null) crashEffect.EndKnockback();
        ResetWheelMovement();
    }

    // Speed Up cannot move a stopped cart, so it must not spend Hype either.
    private void LockSpeedup(bool locked)
    {
        if (cartControl == null || locked == (crashStopSpeedupLock != 0)) return;

        if (locked)
        {
            crashStopSpeedupLock = cartControl.AddControlLock(CartControlPart.Speedup);
            return;
        }

        cartControl.RemoveControlLock(crashStopSpeedupLock);
        crashStopSpeedupLock = 0;
    }

    private void StopWheelMovement()
    {
        if (wheelMovements == null) return;

        for (int i = 0; i < wheelMovements.Length; i++)
        {
            if (wheelMovements[i] != null) wheelMovements[i].SetSpeedToZero();
        }
    }

    private void ResetWheelMovement()
    {
        if (wheelMovements == null) return;

        for (int i = 0; i < wheelMovements.Length; i++)
        {
            if (wheelMovements[i] != null) wheelMovements[i].ResetSpeed();
        }
    }

    private Vector3 GetSafeKnockbackDirection()
    {
        Vector3 planarVelocity = Vector3.ProjectOnPlane(cartBody.linearVelocity, Vector3.up);

        if (planarVelocity.sqrMagnitude > 0.001f) return -planarVelocity.normalized;

        Vector3 backward = -Vector3.ProjectOnPlane(cartBody.transform.forward, Vector3.up);

        if (backward.sqrMagnitude > 0.001f) return backward.normalized;

        return -Vector3.forward;
    }

    #endregion

    #region Silent Checkout Suppression

    /// <summary>
    /// Silently disables battle resolution while checkout owns this leader's
    /// movement. Unlike Ghost Mode, this does not trigger any material effect.
    /// </summary>
    public void SetCheckoutBattleSuppressed(bool suppressed)
    {
        checkoutBattleSuppressed = suppressed;
    }

    #endregion

    #region Ghost / Cooldown

    /// <summary>Makes this player, leading cart and chain, a ghost for at least this long.</summary>
    public void SetGhostMode(float duration)
    {
        EnterGhostMode(duration);

        if (ghostActive) SetChainGhostVisual(true);
    }

    private void EnterGhostMode(float duration)
    {
        if (duration <= 0f) return;

        ghostUntilTime = Mathf.Max(ghostUntilTime, Time.time + duration);
        ghostActive = true;
        ghostWaitingUntilClear = false;

        SetSolidToOtherCarts(false);

        if (cartMaterialManager != null) cartMaterialManager.BeginHeldGhost(ghostUntilTime - Time.time);
    }

    private void EndGhostMode()
    {
        if (!ghostActive) return;

        ghostActive = false;
        ghostWaitingUntilClear = false;

        SetSolidToOtherCarts(true);

        if (cartMaterialManager != null) cartMaterialManager.EndHeldGhost();
        SetChainGhostVisual(false);
    }

    private void SetChainGhostVisual(bool ghost)
    {
        if (snakeCartManager == null) return;

        snakeCartManager.FillOwnedFollowerCarts(followerBuffer);

        for (int i = 0; i < followerBuffer.Count; i++)
        {
            if (followerBuffer[i] != null && followerBuffer[i].TryGetComponent(out ChainedCartManager follower))
            {
                follower.SetOwnerGhostVisual(ghost, ghostUntilTime - Time.time);
            }
        }

        followerBuffer.Clear();
    }

    private void CacheSolidColliders()
    {
        if (cartBody == null)
        {
            solidColliders = new Collider[0];
            return;
        }

        List<Collider> solids = new List<Collider>(8);

        foreach (Collider candidate in cartBody.GetComponentsInChildren<Collider>(true))
        {
            if (!candidate.isTrigger) solids.Add(candidate);
        }

        solidColliders = solids.ToArray();
    }

    // Leading carts are the only carts that are solid to each other. The triggers
    // stay as they are; only the solid colliders stop touching the Cart layer.
    private void SetSolidToOtherCarts(bool solid)
    {
        if (cartBody == null || solidColliders == null) return;

        int cartLayerBit = 1 << cartBody.gameObject.layer;

        for (int i = 0; i < solidColliders.Length; i++)
        {
            if (solidColliders[i] == null) continue;

            int excluded = solidColliders[i].excludeLayers.value;
            solidColliders[i].excludeLayers = solid ? excluded & ~cartLayerBit : excluded | cartLayerBit;
        }
    }

    #endregion

    #region Ghost Clear Check

    /// <summary>
    /// True when ending ghost mode now would put nobody inside anybody: this
    /// player's front touches no leading or chained cart, the leading carts do
    /// not overlap, and no rival's front touches this player's carts.
    /// </summary>
    private bool IsClearOfOthers()
    {
        for (int i = 0; i < frontBoxes.Length; i++)
        {
            int count = OverlapCarts(frontBoxes[i], QueryTriggerInteraction.Collide);

            for (int k = 0; k < count; k++)
            {
                if (IsRivalLeadingCart(overlapResults[k].attachedRigidbody) || IsChainedCart(overlapResults[k])) return false;
            }
        }

        for (int i = 0; i < solidColliders.Length; i++)
        {
            if (!(solidColliders[i] is BoxCollider bodyBox)) continue;

            int count = OverlapCarts(bodyBox, QueryTriggerInteraction.Ignore);

            for (int k = 0; k < count; k++)
            {
                if (IsRivalLeadingCart(overlapResults[k].attachedRigidbody)) return false;
            }
        }

        for (int i = 0; i < activeControllers.Count; i++)
        {
            if (activeControllers[i] != this && activeControllers[i].IsFrontTouching(snakeCartManager)) return false;
        }

        return true;
    }

    private bool IsFrontTouching(SnakeCartManager player)
    {
        if (player == null) return false;

        for (int i = 0; i < frontBoxes.Length; i++)
        {
            int count = OverlapCarts(frontBoxes[i], QueryTriggerInteraction.Collide);

            for (int k = 0; k < count; k++)
            {
                if (overlapResults[k].GetComponentInParent<SnakeCartManager>() == player) return true;
            }
        }

        return false;
    }

    private int OverlapCarts(BoxCollider box, QueryTriggerInteraction triggers)
    {
        Transform boxTransform = box.transform;
        Vector3 size = Vector3.Scale(box.size, boxTransform.lossyScale);
        Vector3 halfExtents = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) * 0.5f;

        return Physics.OverlapBoxNonAlloc(
            boxTransform.TransformPoint(box.center),
            halfExtents + Vector3.one * ClearMargin,
            overlapResults,
            boxTransform.rotation,
            1 << cartBody.gameObject.layer,
            triggers
        );
    }

    private bool IsRivalLeadingCart(Rigidbody body)
    {
        if (body == null || body == cartBody) return false;

        for (int i = 0; i < activeControllers.Count; i++)
        {
            if (activeControllers[i].cartBody == body) return true;
        }

        return false;
    }

    private static bool IsChainedCart(Collider candidate)
    {
        ChainedCartManager cart = candidate.GetComponentInParent<ChainedCartManager>();
        return cart != null && cart.isCollectedByPlayer;
    }

    #endregion

    #region Validation

    private void ValidateTriggerColliders()
    {
        Collider[] colliders = GetComponents<Collider>();

        if (colliders.Length == 0)
        {
            Debug.LogError("[LeadingCartBattleController] No battle trigger colliders found on this GameObject.", this);
            return;
        }

        for (int i = 0; i < colliders.Length; i++)
        {
            if (!colliders[i].isTrigger)
            {
                Debug.LogError("[LeadingCartBattleController] Every battle detection Collider must have Is Trigger enabled.", colliders[i]);
            }
        }
    }

    #endregion
}
