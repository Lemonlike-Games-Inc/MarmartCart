using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A scripted rival chain for a tutorial section: a front cart with follower
/// carts in a straight line behind it, built from the normal follower cart
/// prefab when the scene starts. It belongs to no player. Its carts count as
/// collected, so the real crash rules apply: driving into one is a crash,
/// unless the dummy is stalled, then its followers flash and can be cut.
/// The object's position and blue arrow are the front cart's.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialDummyChain : MonoBehaviour, ICartChainOwner
{
    [Tooltip("The follower cart prefab. Every cart of the dummy is one of these, the front cart too.")]
    [SerializeField] private ChainedCartManager cartPrefab;

    [Tooltip("Carts behind the front cart.")]
    [Min(0)]
    [SerializeField] private int followerCount = 5;

    [Tooltip("Distance between two carts of the line.")]
    [Min(0.5f)]
    [SerializeField] private float cartSpacing = 1.5f;

    [Tooltip(
        "On: the dummy counts as stalled. Its followers flash and can be cut. " +
        "The front cart can never be cut: driving into it is a crash.")]
    [SerializeField] private bool stalled = true;

    [Header("Cargo")]
    [Tooltip("Groceries the follower carts carry, picked at random. Empty: no cargo.")]
    [SerializeField] private GroceryLootDefinition[] cargoPool;

    [Tooltip(
        "Groceries per follower cart: a random number from X to Y. " +
        "A cart safely holds 2; what is above that spills when the chain is cut.")]
    [SerializeField] private Vector2Int cargoPerCart = new Vector2Int(1, 4);

    [Header("Look")]
    [Tooltip("The colour of the dummy's carts while it owns them. Not a player colour, so nobody takes it for a real rival. A cart that comes loose turns back to the normal loose colour.")]
    [SerializeField] private Color cartColour = new Color(0.08f, 0.08f, 0.08f, 1f);

    [Header("Sound")]
    [Tooltip("Optional. Plays Loose Carts Sfx Key when carts come loose (a cut, or a lost crash).")]
    [SerializeField] private SfxManager sfxManager;

    [SerializeField] private string looseCartsSfxKey = "Detach";

    // The carts the dummy still owns, front cart first.
    private readonly List<ChainedCartManager> chain = new List<ChainedCartManager>(8);

    // The bodies of those carts, same order.
    private readonly List<Rigidbody> bodies = new List<Rigidbody>(8);

    // Every cart built since the last reset, also the ones cut loose.
    private readonly List<ChainedCartManager> built = new List<ChainedCartManager>(8);

    private ChainedCartManager fadingFront;
    private Vector3 homePosition;
    private Quaternion homeRotation;

    /// <summary>The front cart plus the followers the dummy still owns.</summary>
    public int OwnedCartCount => chain.Count;

    /// <summary>The front cart, or null once the dummy is gone.</summary>
    public ChainedCartManager FrontCart => chain.Count > 0 ? chain[0] : null;

    public bool IsStalled => stalled;

    /// <summary>A player cut the chain; the number is how many carts came loose.</summary>
    public event Action<TutorialDummyChain, int> ChainCut;

    /// <summary>The full line was built again at the placed spot (section restart).</summary>
    public event Action<TutorialDummyChain> ChainReset;

    // The placed spot is read here, not in Awake: a TutorialDummyPatrol turns
    // this object toward its destination in its own Awake.
    private void Start()
    {
        homePosition = transform.position;
        homeRotation = transform.rotation;
        Build();
    }

    /// <summary>
    /// The dummy loses a crash, the way a player does: its followers come
    /// loose and keep their cargo, and the front cart turns ghost, can no
    /// longer be hit, and is removed after the fade. The dummy stays gone
    /// until a section restart.
    /// </summary>
    public void LoseChain(float frontFadeSeconds)
    {
        if (chain.Count == 0) return;

        for (int i = 1; i < chain.Count; i++)
        {
            ChainedCartManager follower = chain[i];
            if (follower == null) continue;

            follower.transform.SetParent(transform.parent, true);
            follower.OnDetach();
        }

        if (chain.Count > 1) PlayLooseCartsSfx();

        ChainedCartManager front = chain[0];
        chain.Clear();
        bodies.Clear();

        if (front == null) return;

        Collider[] colliders = front.GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;

        if (frontFadeSeconds > 0f)
        {
            CartMaterialManager materials = front.GetComponentInChildren<CartMaterialManager>(true);
            if (materials != null) materials.SetGhostMode(frontFadeSeconds);
        }

        fadingFront = front;
        Destroy(front.gameObject, Mathf.Max(0f, frontFadeSeconds));
    }

    /// <summary>
    /// Puts the line of carts so that the front cart is at this point; the
    /// followers stay behind it along this object's blue arrow. Call it from
    /// FixedUpdate. Moving this object itself does not move the carts: they
    /// are kinematic bodies and must be moved one by one.
    /// </summary>
    public void PlaceLine(Vector3 frontPosition, bool teleport)
    {
        Vector3 step = -transform.forward * cartSpacing;

        for (int i = 0; i < chain.Count; i++)
        {
            if (chain[i] == null || bodies[i] == null) continue;

            Vector3 position = frontPosition + step * i;

            if (teleport)
            {
                chain[i].transform.position = position;
                bodies[i].position = position;
            }
            else
            {
                bodies[i].MovePosition(position);
            }
        }
    }

    /// <summary>Stalled: the followers flash and can be cut. Not stalled: every cart is a crash.</summary>
    public void SetStalled(bool value)
    {
        stalled = value;

        for (int i = 1; i < chain.Count; i++)
        {
            if (chain[i] != null) chain[i].SetVulnerable(stalled);
        }
    }

    /// <summary>
    /// Called on a section restart: removes the dummy's carts, also the ones
    /// that were cut loose (a cart a player owns now is left alone), and
    /// builds the full line again.
    /// </summary>
    public void ResetChain()
    {
        for (int i = 0; i < built.Count; i++)
        {
            ChainedCartManager cart = built[i];
            if (cart == null) continue;

            if (chain.Contains(cart) || cart.isAvailable || cart == fadingFront) Destroy(cart.gameObject);
        }

        fadingFront = null;
        transform.SetPositionAndRotation(homePosition, homeRotation);
        Build();
        ChainReset?.Invoke(this);
    }

    public int DetachFromVulnerableCart(ChainedCartManager vulnerableCart)
    {
        if (vulnerableCart == null || !vulnerableCart.IsVulnerable) return 0;

        int index = chain.IndexOf(vulnerableCart);
        if (index < 1) return 0;

        int detached = chain.Count - index;

        for (int i = index; i < chain.Count; i++)
        {
            ChainedCartManager cart = chain[i];
            if (cart == null) continue;

            // Out from under this object, or the next hit would still find the dummy as its owner.
            cart.transform.SetParent(transform.parent, true);
            cart.OnDetach();
        }

        chain.RemoveRange(index, detached);
        bodies.RemoveRange(index, detached);
        PlayLooseCartsSfx();

        Debug.Log($"[Tutorial] Dummy '{name}' was cut: {detached} cart(s) came loose, {chain.Count} left.", this);
        ChainCut?.Invoke(this, detached);

        return detached;
    }

    private void Build()
    {
        chain.Clear();
        bodies.Clear();
        built.Clear();

        if (cartPrefab == null)
        {
            Debug.LogError("[Tutorial] TutorialDummyChain has no Cart Prefab.", this);
            return;
        }

        for (int i = 0; i <= followerCount; i++)
        {
            Vector3 position = transform.position - transform.forward * (cartSpacing * i);
            ChainedCartManager cart = Instantiate(cartPrefab, position, transform.rotation, transform);

            // Held: once cut loose, a dummy cart does not disappear by itself.
            cart.OnSpawnerHoldStart();
            cart.CollectByPlayer();

            // No player tag, so no player colour or outline: the dummy has its own.
            cart.SetCustomTeamColor(cartColour);

            if (i > 0)
            {
                cart.SetVulnerable(stalled);
                LoadCargo(cart);
            }

            chain.Add(cart);
            bodies.Add(cart.GetComponent<Rigidbody>());
            built.Add(cart);
        }
    }

    private void LoadCargo(ChainedCartManager cart)
    {
        if (cargoPool == null || cargoPool.Length == 0) return;

        ChainCartCargo cargo = cart.GetComponentInChildren<ChainCartCargo>(true);
        if (cargo == null) return;

        int count = UnityEngine.Random.Range(
            Mathf.Max(0, cargoPerCart.x),
            Mathf.Max(cargoPerCart.x, cargoPerCart.y) + 1);

        for (int i = 0; i < count; i++)
        {
            GroceryLootDefinition loot = cargoPool[UnityEngine.Random.Range(0, cargoPool.Length)];
            if (loot != null) cargo.TryAddLoot(loot);
        }
    }

    private void PlayLooseCartsSfx()
    {
        if (sfxManager != null && !string.IsNullOrEmpty(looseCartsSfxKey)) sfxManager.PlaySFX(looseCartsSfxKey);
    }

}
