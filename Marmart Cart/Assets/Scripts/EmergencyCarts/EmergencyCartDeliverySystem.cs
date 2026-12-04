using System;
using UnityEngine;

/// <summary>
/// Emergency Cart Delivery: a player with very few carts can call a small drop
/// of empty carts right next to them, on a cooldown. One per gameplay scene; it
/// holds every player's cooldown. A scene without it has no Emergency Cart
/// Delivery (the tutorial scenes have none), and its card and prompt stay hidden.
///
/// A call needs: the cooldown over, the match playing, the player not in a
/// checkout, and fewer owned follower carts than Usable Below Cart Count.
/// The cooldown counts game time only while the match is playing, like an
/// Ability charge. Each Round loads the scene again, so every Round starts with
/// the starting cooldown.
///
/// Gameplay only. The action bar card and the world prompt read the state and
/// the events from here.
/// </summary>
[DisallowMultipleComponent]
public sealed class EmergencyCartDeliverySystem : MonoBehaviour
{
    public enum CallState
    {
        /// <summary>No player in this slot.</summary>
        None,

        CoolingDown,

        /// <summary>Off cooldown, but a call is not allowed right now.</summary>
        Locked,

        Ready
    }

    private const int MaxPlayerSlots = PowerupRuntimeSystem.MaxPlayerSlots;

    [Header("References")]
    [SerializeField] private PowerupRuntimeSystem runtimeSystem;

    [Tooltip("The loose empty cart to drop. The same prefab the cart restock uses.")]
    [SerializeField] private GameObject emptyCartPrefab;

    [Tooltip("Optional parent of the dropped carts.")]
    [SerializeField] private Transform spawnedCartParent;

    [Header("Rules")]
    [Tooltip("A player can call only while they own fewer follower carts than this. The leading cart does not count.")]
    [Min(1)]
    [SerializeField] private int usableBelowCartCount = 3;

    [Min(1)]
    [SerializeField] private int cartsPerDelivery = 5;

    [Tooltip("Seconds from a call until the next one.")]
    [Min(0f)]
    [SerializeField] private float cooldownSeconds = 60f;

    [Tooltip("Cooldown every player starts the Round with.")]
    [Min(0f)]
    [SerializeField] private float startingCooldownSeconds = 20f;

    [Header("Drop Placement")]
    [Tooltip("Distance from the leading cart to the nearest row of dropped carts.")]
    [Min(0.5f)]
    [SerializeField] private float nearestDistance = 4.5f;

    [Tooltip("Free space between dropped carts, centre to centre.")]
    [Min(0.5f)]
    [SerializeField] private float spacing = 3.5f;

    [Tooltip("Carts never drop farther from the leading cart than this.")]
    [Min(1f)]
    [SerializeField] private float farthestDistance = 12f;

    [Tooltip("Carts drop inside this angle to each side of the cart's nose first. Spots all around are used only when the front is blocked.")]
    [Range(10f, 180f)]
    [SerializeField] private float frontHalfAngle = 70f;

    [Tooltip("Height above the floor the carts are released from.")]
    [Min(0f)]
    [SerializeField] private float dropHeight = 1.5f;

    [Tooltip("A drop spot needs this much free room around it.")]
    [Min(0.1f)]
    [SerializeField] private float clearanceRadius = 1.3f;

    [Header("Drop Validation Layers")]
    [Tooltip("Legal floor. A spot is valid when a ray from above hits this first.")]
    [SerializeField] private LayerMask groundLayers;

    [Tooltip("No-drop volumes (shelf tops, players). A spot is rejected when the ray hits one first.")]
    [SerializeField] private LayerMask noDropLayers;

    [Tooltip("Solid things a dropped cart must not overlap (shelves, walls, other carts).")]
    [SerializeField] private LayerMask blockingLayers;

    [Tooltip("Carts never drop behind one of these, seen from the leading cart (shelves, walls).")]
    [SerializeField] private LayerMask sightBlockingLayers;

    [Header("Debug")]
    [SerializeField] private bool logStateChanges = true;

    private sealed class Slot
    {
        public PlayerItemHand Hand;
        public SnakeCartManager Chain;
        public CartControlScript Input;
        public bool CooldownStarted;
        public float CooldownLeft;
        public float CooldownDuration;
        public CallState State;
    }

    private const float RayStartHeight = 20f;
    private const float RayDistance = 60f;
    private const float SightHeight = 1f;

    // Neighbours on a ring sit a little closer than Spacing (chord, not arc).
    private const float MinSpacingFactor = 0.8f;

    // Filled here, not in Awake: the HUD adapter on this object can read the state before this Awake runs.
    private readonly Slot[] slots = CreateSlots();
    private readonly Action[] callHandlers = new Action[MaxPlayerSlots];
    private Vector3[] dropPoints = Array.Empty<Vector3>();
    private int dropPointCount;
    private PowerupRuntimeSystem subscribedRuntimeSystem;
    private bool missingSetupLogged;

    /// <summary>A player's call state changed: player index (1 to 4).</summary>
    public event Action<int> StateChanged;

    /// <summary>
    /// Carts were delivered: player index, how many, and where that player's
    /// leading cart was. For VFX and audio.
    /// </summary>
    public event Action<int, int, Vector3> Delivered;

    public int UsableBelowCartCount => usableBelowCartCount;

    private void Awake()
    {
        for (int i = 0; i < MaxPlayerSlots; i++)
        {
            int slotIndex = i;
            callHandlers[i] = () => TryCall(slotIndex);
        }
    }

    private static Slot[] CreateSlots()
    {
        Slot[] created = new Slot[MaxPlayerSlots];

        for (int i = 0; i < created.Length; i++)
        {
            created[i] = new Slot();
        }

        return created;
    }

    private void OnEnable()
    {
        BindRuntimeSystem();
    }

    private void Start()
    {
        BindRuntimeSystem();

        if (runtimeSystem == null)
        {
            Debug.LogError("[Emergency] No PowerupRuntimeSystem in the scene; Emergency Cart Delivery is off.", this);
        }
    }

    private void OnDisable()
    {
        if (subscribedRuntimeSystem != null)
        {
            subscribedRuntimeSystem.OnPlayerRegistered -= HandlePlayerRegistered;
            subscribedRuntimeSystem.OnPlayerUnregistered -= HandlePlayerUnregistered;
            subscribedRuntimeSystem = null;
        }

        for (int i = 0; i < MaxPlayerSlots; i++)
        {
            UnbindPlayer(i);
        }
    }

    private void Update()
    {
        bool playing = runtimeSystem != null && runtimeSystem.MatchPlaying;
        float deltaTime = Time.deltaTime;

        for (int i = 0; i < MaxPlayerSlots; i++)
        {
            Slot slot = slots[i];

            if (slot.Hand == null)
            {
                // The player object was destroyed without unregistering.
                if (slot.State != CallState.None) UnbindPlayer(i);
                continue;
            }

            SyncInput(i);

            if (playing && slot.CooldownLeft > 0f)
            {
                slot.CooldownLeft = Mathf.Max(0f, slot.CooldownLeft - deltaTime);

                if (slot.CooldownLeft <= 0f && logStateChanges)
                {
                    Debug.Log($"[Emergency] P{i + 1} cooldown over.", this);
                }
            }

            SetState(i, Evaluate(slot, playing));
        }
    }

    #region Read API

    /// <summary>This player has Emergency Cart Delivery in this scene.</summary>
    public bool HasPlayer(int playerIndex)
    {
        return GetState(playerIndex) != CallState.None;
    }

    public CallState GetState(int playerIndex)
    {
        int slotIndex = playerIndex - 1;
        return slotIndex >= 0 && slotIndex < MaxPlayerSlots ? slots[slotIndex].State : CallState.None;
    }

    public float GetCooldownSecondsLeft(int playerIndex)
    {
        int slotIndex = playerIndex - 1;
        return slotIndex >= 0 && slotIndex < MaxPlayerSlots ? slots[slotIndex].CooldownLeft : 0f;
    }

    /// <summary>0 when a cooldown starts, 1 when it is over.</summary>
    public float GetCooldownProgress01(int playerIndex)
    {
        int slotIndex = playerIndex - 1;
        if (slotIndex < 0 || slotIndex >= MaxPlayerSlots) return 1f;

        Slot slot = slots[slotIndex];
        return slot.CooldownDuration > 0f ? 1f - Mathf.Clamp01(slot.CooldownLeft / slot.CooldownDuration) : 1f;
    }

    #endregion

    #region Players

    private void BindRuntimeSystem()
    {
        if (runtimeSystem == null) runtimeSystem = FindFirstObjectByType<PowerupRuntimeSystem>();
        if (runtimeSystem == null || subscribedRuntimeSystem == runtimeSystem || !isActiveAndEnabled) return;

        subscribedRuntimeSystem = runtimeSystem;
        subscribedRuntimeSystem.OnPlayerRegistered += HandlePlayerRegistered;
        subscribedRuntimeSystem.OnPlayerUnregistered += HandlePlayerUnregistered;

        for (int playerIndex = 1; playerIndex <= MaxPlayerSlots; playerIndex++)
        {
            if (runtimeSystem.TryGetPlayer(playerIndex, out PlayerItemHand hand)) BindPlayer(playerIndex - 1, hand);
        }
    }

    private void HandlePlayerRegistered(int playerIndex, PlayerItemHand hand)
    {
        BindPlayer(playerIndex - 1, hand);
    }

    private void HandlePlayerUnregistered(int playerIndex)
    {
        UnbindPlayer(playerIndex - 1);
    }

    private void BindPlayer(int slotIndex, PlayerItemHand hand)
    {
        if (slotIndex < 0 || slotIndex >= MaxPlayerSlots || hand == null) return;

        Slot slot = slots[slotIndex];
        if (slot.Hand == hand) return;

        UnbindPlayer(slotIndex);

        slot.Hand = hand;
        slot.Chain = hand.GetComponentInParent<SnakeCartManager>();

        // A player who registers again in the same Round keeps their cooldown.
        if (!slot.CooldownStarted)
        {
            slot.CooldownStarted = true;
            StartCooldown(slot, startingCooldownSeconds);
        }

        if (slot.Chain == null)
        {
            Debug.LogError($"[Emergency] P{slotIndex + 1} has no SnakeCartManager; they cannot call a delivery.", hand);
        }

        SyncInput(slotIndex);
        SetState(slotIndex, Evaluate(slot, runtimeSystem != null && runtimeSystem.MatchPlaying));
    }

    private void UnbindPlayer(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= MaxPlayerSlots) return;

        Slot slot = slots[slotIndex];
        if (slot == null) return;

        if (slot.Input != null) slot.Input.OnEmergencyCallPressed -= callHandlers[slotIndex];

        slot.Input = null;
        slot.Hand = null;
        slot.Chain = null;

        SetState(slotIndex, CallState.None);
    }

    // The leading cart, and its input, spawn after the player registers and can be replaced.
    private void SyncInput(int slotIndex)
    {
        Slot slot = slots[slotIndex];
        CartControlScript current = slot.Hand != null ? slot.Hand.CartControlInput : null;

        if (current == slot.Input) return;

        if (slot.Input != null) slot.Input.OnEmergencyCallPressed -= callHandlers[slotIndex];

        slot.Input = current;

        if (slot.Input != null) slot.Input.OnEmergencyCallPressed += callHandlers[slotIndex];
    }

    #endregion

    #region State

    private CallState Evaluate(Slot slot, bool playing)
    {
        if (slot.Hand == null) return CallState.None;
        if (slot.CooldownLeft > 0f) return CallState.CoolingDown;

        bool allowed =
            playing &&
            slot.Chain != null &&
            slot.Input != null &&
            !slot.Hand.IsUseBlocked(PowerupUseBlockReason.Checkout) &&
            slot.Chain.GetOwnedFollowerCount() < usableBelowCartCount;

        return allowed ? CallState.Ready : CallState.Locked;
    }

    private void SetState(int slotIndex, CallState state)
    {
        Slot slot = slots[slotIndex];
        if (slot.State == state) return;

        slot.State = state;
        StateChanged?.Invoke(slotIndex + 1);
    }

    private static void StartCooldown(Slot slot, float seconds)
    {
        slot.CooldownDuration = Mathf.Max(0f, seconds);
        slot.CooldownLeft = slot.CooldownDuration;
    }

    #endregion

    #region Call

    private void TryCall(int slotIndex)
    {
        Slot slot = slots[slotIndex];
        bool playing = runtimeSystem != null && runtimeSystem.MatchPlaying;

        // Read the rules again: the stored state is from the last Update.
        if (Evaluate(slot, playing) != CallState.Ready) return;

        if (emptyCartPrefab == null)
        {
            if (!missingSetupLogged)
            {
                missingSetupLogged = true;
                Debug.LogError("[Emergency] Empty Cart Prefab is not assigned.", this);
            }

            return;
        }

        Transform leadingCart = slot.Input.transform;
        Vector3 origin = leadingCart.position;
        int found = FindDropPoints(leadingCart);

        if (found == 0)
        {
            Debug.LogWarning($"[Emergency] P{slotIndex + 1} called a delivery, but no free spot is near. Nothing dropped, no cooldown.", this);
            return;
        }

        for (int i = 0; i < found; i++)
        {
            Quaternion rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            Instantiate(emptyCartPrefab, dropPoints[i] + Vector3.up * dropHeight, rotation, spawnedCartParent);
        }

        Physics.SyncTransforms();

        StartCooldown(slot, cooldownSeconds);

        if (logStateChanges)
        {
            Debug.Log(
                $"[Emergency] P{slotIndex + 1} called a delivery: {found}/{cartsPerDelivery} carts " +
                $"(owned {slot.Chain.GetOwnedFollowerCount()}). Cooldown {cooldownSeconds:0.#} s.",
                this
            );
        }

        SetState(slotIndex, Evaluate(slot, playing));
        Delivered?.Invoke(slotIndex + 1, found, origin);
    }

    // Fills dropPoints with floor points near the leading cart: in front first,
    // all around only when the front has too little room.
    private int FindDropPoints(Transform leadingCart)
    {
        if (dropPoints.Length < cartsPerDelivery) dropPoints = new Vector3[cartsPerDelivery];
        dropPointCount = 0;

        Vector3 origin = leadingCart.position;
        Vector3 forward = Vector3.ProjectOnPlane(leadingCart.forward, Vector3.up);
        forward = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;

        CollectDropPoints(origin, forward, -1f, frontHalfAngle);

        if (dropPointCount < cartsPerDelivery && frontHalfAngle < 180f)
        {
            CollectDropPoints(origin, forward, frontHalfAngle, 180f);
        }

        return dropPointCount;
    }

    // Walks rings around the cart, nearest first; on each ring from straight ahead outward.
    private void CollectDropPoints(Vector3 origin, Vector3 forward, float afterAngle, float upToAngle)
    {
        for (float distance = nearestDistance; distance <= farthestDistance + 0.01f; distance += spacing)
        {
            float stepDegrees = Mathf.Max(5f, spacing / distance * Mathf.Rad2Deg);

            for (float angle = 0f; angle <= upToAngle + 0.01f; angle += stepDegrees)
            {
                if (angle <= afterAngle) continue;

                TryAddDropPoint(origin, forward, distance, angle);
                if (dropPointCount >= cartsPerDelivery) return;

                if (angle > 0.01f && angle < 179.99f)
                {
                    TryAddDropPoint(origin, forward, distance, -angle);
                    if (dropPointCount >= cartsPerDelivery) return;
                }
            }
        }
    }

    private void TryAddDropPoint(Vector3 origin, Vector3 forward, float distance, float angle)
    {
        Vector3 candidate = origin + Quaternion.AngleAxis(angle, Vector3.up) * forward * distance;

        // Two spots can land almost on each other where a ring closes behind the cart.
        float minSpacing = spacing * MinSpacingFactor;

        for (int i = 0; i < dropPointCount; i++)
        {
            Vector3 offset = dropPoints[i] - candidate;
            offset.y = 0f;

            if (offset.sqrMagnitude < minSpacing * minSpacing) return;
        }

        Vector3 rayOrigin = new Vector3(candidate.x, origin.y + RayStartHeight, candidate.z);
        int rayMask = groundLayers.value | noDropLayers.value;

        if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, RayDistance, rayMask, QueryTriggerInteraction.Collide)) return;
        if ((groundLayers.value & (1 << hit.collider.gameObject.layer)) == 0) return;

        Vector3 ground = hit.point;
        Vector3 clearanceCenter = ground + Vector3.up * (clearanceRadius + 0.2f);

        if (Physics.CheckSphere(clearanceCenter, clearanceRadius, blockingLayers, QueryTriggerInteraction.Ignore)) return;

        Vector3 eye = new Vector3(origin.x, ground.y + SightHeight, origin.z);
        Vector3 target = ground + Vector3.up * SightHeight;

        if (Physics.Linecast(eye, target, sightBlockingLayers, QueryTriggerInteraction.Ignore)) return;

        dropPoints[dropPointCount++] = ground;
    }

    #endregion
}
