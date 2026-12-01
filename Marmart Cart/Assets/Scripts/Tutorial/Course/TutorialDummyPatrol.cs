using System;
using UnityEngine;

/// <summary>
/// Drives a TutorialDummyChain in a straight line from where it is placed to
/// a destination, again and again: on arrival it starts over from its placed
/// spot. When its front cart drives into a player's chain or leading cart it
/// is blocked: it loses its chain like a player would (followers come loose,
/// the front cart fades out) and stays gone until a section restart. If that
/// player is stalled and the cart it hits is vulnerable, it cuts the player's
/// chain there instead and drives on.
/// A player who drives into the dummy crashes by the normal rules.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(TutorialDummyChain))]
public sealed class TutorialDummyPatrol : MonoBehaviour
{
    [Tooltip("Where the front cart drives to. The dummy turns to face it; only its position counts.")]
    [SerializeField] private Transform destination;

    [Min(0.1f)]
    [SerializeField] private float speed = 5f;

    [Tooltip(
        "When blocked, the followers come loose at once and the front cart blinks as a ghost " +
        "for this long before it is removed. It cannot be hit while it fades.")]
    [Min(0f)]
    [SerializeField] private float frontFadeSeconds = 1.5f;

    [Header("Block Check")]
    [Tooltip(
        "Size of the box in front of the front cart that looks for a player's cart. " +
        "It is centred on the front cart's height; a leading cart's solid collider sits low, so keep it tall.")]
    [SerializeField] private Vector3 frontBoxSize = new Vector3(1.4f, 1.8f, 0.6f);

    [Tooltip("Distance from the front cart's centre to the middle of that box.")]
    [Min(0f)]
    [SerializeField] private float frontBoxDistance = 1.6f;

    [Tooltip("Layers of the carts (leading and follower). Keeps the ground and the shelves out of the check.")]
    [SerializeField] private LayerMask cartLayers = ~0;

    private static readonly Collider[] HitBuffer = new Collider[16];

    // Like the battle controller's own gate: one cut per contact, not one per collider.
    private const float CutCooldown = 0.15f;

    private TutorialDummyChain chain;
    private Vector3 startPosition;
    private Vector3 endPosition;
    private Vector3 frontPosition;
    private float nextCutTime;
    private bool running;

    /// <summary>Where the front cart is on its way (this object itself does not move).</summary>
    public Vector3 FrontPosition => frontPosition;

    /// <summary>True once a player has blocked the dummy; false again after a section restart.</summary>
    public bool IsBlocked { get; private set; }

    /// <summary>A player blocked the dummy. The chain is that player's.</summary>
    public event Action<TutorialDummyPatrol, SnakeCartManager> Blocked;

    private void Awake()
    {
        chain = GetComponent<TutorialDummyChain>();
        startPosition = transform.position;
        frontPosition = startPosition;

        if (destination == null)
        {
            Debug.LogError("[Tutorial] TutorialDummyPatrol has no Destination. The dummy stays where it is.", this);
            return;
        }

        endPosition = destination.position;
        endPosition.y = startPosition.y;

        Vector3 travel = endPosition - startPosition;
        if (travel.sqrMagnitude < 0.01f) return;

        transform.rotation = Quaternion.LookRotation(travel.normalized, Vector3.up);
        running = true;
    }

    private void OnEnable()
    {
        chain.ChainReset += HandleChainReset;
    }

    private void OnDisable()
    {
        chain.ChainReset -= HandleChainReset;
    }

    // This object stays where it is placed; the carts are moved one by one.
    private void FixedUpdate()
    {
        if (!running || chain.FrontCart == null) return;

        frontPosition = Vector3.MoveTowards(frontPosition, endPosition, speed * Time.fixedDeltaTime);
        bool arrived = (frontPosition - endPosition).sqrMagnitude < 0.0001f;

        // Arrived: start over from the placed spot.
        if (arrived) frontPosition = startPosition;
        chain.PlaceLine(frontPosition, arrived);

        Vector3 centre = frontPosition + transform.forward * frontBoxDistance;

        int count = Physics.OverlapBoxNonAlloc(
            centre,
            frontBoxSize * 0.5f,
            HitBuffer,
            transform.rotation,
            cartLayers,
            QueryTriggerInteraction.Ignore);

        // The same rules a player's front trigger follows. A leading cart or a
        // normal chained cart blocks the dummy. A vulnerable (stalled) cart
        // does not: the dummy cuts that player's chain there and drives on.
        SnakeCartManager blocker = null;
        Collider blockContact = null;
        SnakeCartManager cutOwner = null;
        ChainedCartManager cutCart = null;

        for (int i = 0; i < count; i++)
        {
            Collider hit = HitBuffer[i];
            HitBuffer[i] = null;

            if (blocker != null || !TryGetPlayerContact(hit, out SnakeCartManager owner, out ChainedCartManager vulnerableCart))
                continue;

            if (vulnerableCart == null)
            {
                blocker = owner;
                blockContact = hit;
            }
            else if (cutCart == null)
            {
                cutOwner = owner;
                cutCart = vulnerableCart;
            }
        }

        if (blocker != null)
        {
            GetBlocked(blocker, blockContact);
        }
        else if (cutCart != null && Time.time >= nextCutTime)
        {
            nextCutTime = Time.time + CutCooldown;
            int detached = cutOwner.DetachFromVulnerableCart(cutCart);

            if (detached > 0)
                Debug.Log($"[Tutorial] Dummy '{name}' cut P{cutOwner.GetPlayerId()}'s stalled chain: {detached} cart(s) came loose.", this);
        }
    }

    // True for a player's leading cart or one of their collected carts.
    // Vulnerable Cart is set when it is a chained cart that can be cut.
    // A leading cart whose player has just crashed (ghost) does not count.
    private static bool TryGetPlayerContact(Collider hit, out SnakeCartManager owner, out ChainedCartManager vulnerableCart)
    {
        owner = null;
        vulnerableCart = null;

        if (hit == null) return false;

        owner = hit.GetComponentInParent<SnakeCartManager>();
        if (owner == null) return false;

        ChainedCartManager cart = hit.GetComponentInParent<ChainedCartManager>();

        if (cart != null)
        {
            if (!cart.isCollectedByPlayer) return false;
            if (cart.IsVulnerable) vulnerableCart = cart;

            return true;
        }

        LeadingCartBattleController battle = owner.GetComponentInChildren<LeadingCartBattleController>();
        return battle == null || !battle.IsInGhostMode;
    }

    private void GetBlocked(SnakeCartManager blocker, Collider contact)
    {
        running = false;
        IsBlocked = true;
        chain.LoseChain(frontFadeSeconds);

        Debug.Log(
            $"[Tutorial] Dummy '{name}' drove into P{blocker.GetPlayerId()}'s '{contact.transform.root.name}/{contact.name}' " +
            $"at {contact.bounds.center} and lost its chain.",
            this);
        Blocked?.Invoke(this, blocker);
    }

    private void HandleChainReset(TutorialDummyChain resetChain)
    {
        IsBlocked = false;
        frontPosition = startPosition;
        running = destination != null;
    }
}
