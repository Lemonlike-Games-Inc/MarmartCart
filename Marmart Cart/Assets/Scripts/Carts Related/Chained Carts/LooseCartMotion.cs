using UnityEngine;

/// <summary>
/// How a loose cart moves: solid to other loose carts, rolls to a stop, and pops
/// off the chain after a crash. Does nothing while the cart is in a chain, or
/// while the new crash is switched off on the CartCrashProfile.
///
/// The bumper is a tall invisible box on its own layer. It touches only other
/// bumpers, so players still drive through loose carts and collect them, and it
/// is tall so that overlapping carts can only slide apart sideways.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(ChainedCartManager))]
[DisallowMultipleComponent]
public class LooseCartMotion : MonoBehaviour
{
    public const string BumperLayerName = "LooseCart";
    private const float BumperHeight = 100f;
    private const float FlySpeedCapSeconds = 1.5f;
    private const float MaximumHopSeconds = 1.5f;
    private const float MinimumHopHeight = 0.08f;
    private const float MaximumHopStrength = 1.6f;
    private const float ScatterLimitSeconds = 3f;
    private const float MinimumBrakingDistance = 0.5f;

    [SerializeField] private CartCrashProfile profile;

    [Header("Runtime - Read Only")]
    [SerializeField] private bool looseMotionActive;
    [SerializeField] private bool isHopping;

    private static PhysicsMaterial bumperMaterial;

    private Rigidbody body;
    private ChainedCartManager cart;
    private ChainedCartBehaviour[] suspension;
    private BoxCollider bumper;

    private float originalAngularDamping;
    private float originalDepenetrationSpeed;

    private bool waitingToPop;
    private float popTimer;
    private float popStrength;
    private Vector3 popShove;
    private float flyCapTimer;
    private float flySpeedCap;
    private Vector3 scatterOrigin;
    private float scatterLimit;
    private float scatterLimitTimer;
    private float hopTimer;
    private float hopGroundHeight;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        cart = GetComponent<ChainedCartManager>();
        suspension = GetComponentsInChildren<ChainedCartBehaviour>(true);

        originalAngularDamping = body.angularDamping;
        originalDepenetrationSpeed = body.maxDepenetrationVelocity;

        CreateBumper();
    }

    private void OnDisable()
    {
        SetLooseMotionActive(false);
    }

    /// <summary>
    /// Sends a cart that just left a crashed chain on its way: it keeps rolling at
    /// the chain's speed until the wave reaches it, then pops off.
    /// </summary>
    /// <param name="delay">Seconds until the wave reaches this cart.</param>
    /// <param name="shove">Velocity added by the cart in front.</param>
    /// <param name="strength">Scales the side kick, hop and spin.</param>
    /// <param name="maximumFlySpeed">Planar speed limit right after the pop.</param>
    /// <param name="maximumDistance">Farthest it may end up from here. 0 = no limit.</param>
    public void PopOffChain(
        float delay,
        float chainSpeed,
        Vector3 shove,
        float strength,
        float maximumFlySpeed,
        float maximumDistance)
    {
        if (profile == null || !profile.enableNewCrash || !cart.isAvailable) return;

        SetLooseMotionActive(true);

        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        body.linearVelocity = forward * chainSpeed;

        waitingToPop = true;
        popTimer = delay;
        popShove = shove;
        popStrength = strength;
        flySpeedCap = maximumFlySpeed;
        scatterOrigin = body.position;
        scatterLimit = maximumDistance;
        scatterLimitTimer = maximumDistance > 0f ? ScatterLimitSeconds : 0f;
    }

    private void FixedUpdate()
    {
        bool shouldBeActive =
            profile != null && profile.enableNewCrash && cart.isAvailable && !body.isKinematic;

        if (shouldBeActive != looseMotionActive) SetLooseMotionActive(shouldBeActive);
        if (!looseMotionActive) return;

        float step = Time.fixedDeltaTime;

        if (waitingToPop)
        {
            popTimer -= step;
            if (popTimer <= 0f) Pop();
        }

        if (isHopping) UpdateHop(step);
        if (flyCapTimer > 0f) CapFlySpeed(step);
        RollToStop(step);
    }

    private void Pop()
    {
        waitingToPop = false;
        flyCapTimer = FlySpeedCapSeconds;

        Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        Vector3 velocity = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up) * profile.speedKept;
        velocity += popShove;
        velocity += right * (RandomSign() * popStrength * RandomBetween(profile.sideKickSpeed));

        float hopHeight = Mathf.Min(popStrength, MaximumHopStrength) * RandomBetween(profile.hopHeight);

        if (hopHeight > MinimumHopHeight)
        {
            velocity.y = Mathf.Sqrt(2f * profile.hopGravity * hopHeight);
            StartHop();
        }

        body.linearVelocity = velocity;
        body.angularVelocity =
            Vector3.up * (RandomSign() * popStrength * RandomBetween(profile.spinSpeed) * Mathf.Deg2Rad);
    }

    // The wheel springs hold a cart down, so they are off during the hop.
    private void StartHop()
    {
        isHopping = true;
        hopTimer = 0f;
        hopGroundHeight = body.position.y;
        SetSuspensionEnabled(false);
    }

    private void UpdateHop(float step)
    {
        hopTimer += step;

        Vector3 velocity = body.linearVelocity;
        bool landed = velocity.y <= 0f && body.position.y <= hopGroundHeight + 0.05f;

        if (landed || hopTimer >= MaximumHopSeconds)
        {
            velocity.y = 0f;
            body.linearVelocity = velocity;
            EndHop();
            return;
        }

        float extraGravity = profile.hopGravity + Physics.gravity.y;
        body.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
    }

    private void EndHop()
    {
        if (!isHopping) return;

        isHopping = false;
        SetSuspensionEnabled(true);
    }

    private void CapFlySpeed(float step)
    {
        flyCapTimer -= step;

        Vector3 velocity = body.linearVelocity;
        Vector3 planar = Vector3.ClampMagnitude(new Vector3(velocity.x, 0f, velocity.z), flySpeedCap);
        body.linearVelocity = new Vector3(planar.x, velocity.y, planar.z);
    }

    private void RollToStop(float step)
    {
        Vector3 velocity = body.linearVelocity;
        Vector3 planar = new Vector3(velocity.x, 0f, velocity.z);
        float brake = isHopping ? 0f : profile.rollBrake;

        if (scatterLimitTimer > 0f)
        {
            scatterLimitTimer -= step;
            brake = Mathf.Max(brake, GetScatterLimitBrake(planar));
        }

        if (brake > 0f) body.AddForce(-planar * Mathf.Min(brake, 1f / step), ForceMode.Acceleration);
    }

    // Zero unless the cart, left alone, would come to rest past the limit. Then it
    // is the brake that brings it to rest at the limit instead.
    private float GetScatterLimitBrake(Vector3 planarVelocity)
    {
        Vector3 travelled = Vector3.ProjectOnPlane(body.position - scatterOrigin, Vector3.up);
        float distance = travelled.magnitude;

        if (distance < 0.01f) return 0f;

        float outwardSpeed = Vector3.Dot(planarVelocity, travelled / distance);

        if (outwardSpeed <= 0f) return 0f;

        float distanceLeft = scatterLimit - distance;
        float rollDistance = outwardSpeed / Mathf.Max(0.1f, profile.rollBrake);
        float expectedDistance = outwardSpeed * GetRemainingHopSeconds() + rollDistance;

        if (expectedDistance <= distanceLeft) return 0f;

        return outwardSpeed / Mathf.Max(MinimumBrakingDistance, distanceLeft);
    }

    private float GetRemainingHopSeconds()
    {
        if (!isHopping) return 0f;

        float upSpeed = body.linearVelocity.y;
        float height = Mathf.Max(0f, body.position.y - hopGroundHeight);
        float gravity = profile.hopGravity;

        return (upSpeed + Mathf.Sqrt(Mathf.Max(0f, upSpeed * upSpeed + 2f * gravity * height))) / gravity;
    }

    private void SetLooseMotionActive(bool active)
    {
        if (looseMotionActive == active) return;

        looseMotionActive = active;
        if (bumper != null) bumper.enabled = active;

        if (active)
        {
            body.angularDamping = profile.spinBrake;
            body.maxDepenetrationVelocity = profile.separationSpeed;
            GetBumperMaterial().bounciness = profile.bounciness;
            return;
        }

        body.angularDamping = originalAngularDamping;
        body.maxDepenetrationVelocity = originalDepenetrationSpeed;

        waitingToPop = false;
        flyCapTimer = 0f;
        scatterLimitTimer = 0f;
        EndHop();
    }

    private void SetSuspensionEnabled(bool suspensionEnabled)
    {
        for (int i = 0; i < suspension.Length; i++)
        {
            if (suspension[i] != null) suspension[i].enabled = suspensionEnabled;
        }
    }

    private void CreateBumper()
    {
        BoxCollider solid = null;

        foreach (BoxCollider candidate in GetComponents<BoxCollider>())
        {
            if (!candidate.isTrigger) solid = candidate;
        }

        if (solid == null)
        {
            Debug.LogError("[LooseCartMotion] No solid BoxCollider on the cart root.", this);
            return;
        }

        bumper = CreateBumperCollider("Loose Cart Bumper");
        bumper.enabled = false;
        bumper.transform.SetParent(transform, false);
        bumper.center = solid.center;
        bumper.size = new Vector3(solid.size.x, BumperHeight / transform.lossyScale.y, solid.size.z);
    }

    /// <summary>An enabled box that touches only loose cart bumpers. The caller sizes it.</summary>
    public static BoxCollider CreateBumperCollider(string objectName)
    {
        GameObject bumperObject = new GameObject(objectName);
        int layer = LayerMask.NameToLayer(BumperLayerName);

        if (layer < 0) Debug.LogError($"[LooseCartMotion] The '{BumperLayerName}' layer is missing (Project Settings > Tags and Layers).");
        else bumperObject.layer = layer;

        BoxCollider box = bumperObject.AddComponent<BoxCollider>();
        box.excludeLayers = layer < 0 ? ~0 : ~(1 << layer);
        box.sharedMaterial = GetBumperMaterial();

        return box;
    }

    // Without friction, carts pressed together can still hop and slide apart.
    private static PhysicsMaterial GetBumperMaterial()
    {
        if (bumperMaterial == null)
        {
            bumperMaterial = new PhysicsMaterial("Loose Cart Bumper")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Maximum
            };
        }

        return bumperMaterial;
    }

    private static float RandomSign()
    {
        return UnityEngine.Random.value < 0.5f ? -1f : 1f;
    }

    private static float RandomBetween(Vector2 range)
    {
        return UnityEngine.Random.Range(range.x, range.y);
    }
}
