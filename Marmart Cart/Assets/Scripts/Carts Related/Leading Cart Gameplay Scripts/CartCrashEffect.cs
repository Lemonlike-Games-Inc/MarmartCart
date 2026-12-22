using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The new crash effect on a leading cart: throws it back a set distance,
/// lets it shove its own loose carts aside, and pops the chain apart in a wave.
/// LeadingCartBattleController decides when a crash happens and calls this.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[DisallowMultipleComponent]
public class CartCrashEffect : MonoBehaviour
{
    private const float PlowHeight = 100f;

    [SerializeField] private CartCrashProfile profile;

    [Tooltip("The leading cart's solid body box. The shove uses its size.")]
    [SerializeField] private BoxCollider bodyBox;

    [Header("Runtime - Read Only")]
    [SerializeField] private bool knockbackActive;
    [SerializeField] private float lastImpactSpeed;
    [SerializeField] private float lastPower;

    private Rigidbody body;
    private Rigidbody plow;

    public bool IsNewCrashEnabled => profile != null && profile.enableNewCrash;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void OnDisable()
    {
        EndKnockback();
    }

    private void OnDestroy()
    {
        if (plow != null) Destroy(plow.gameObject);
    }

    private void FixedUpdate()
    {
        if (!knockbackActive) return;

        Vector3 velocity = body.linearVelocity;
        float brake = profile.knockbackSpeed / profile.knockbackDistance;

        body.AddForce(new Vector3(-velocity.x, 0f, -velocity.z) * brake, ForceMode.Acceleration);

        if (plow == null) return;

        plow.MovePosition(GetPlowPosition() + velocity * Time.fixedDeltaTime);
        plow.MoveRotation(GetPlowRotation());
    }

    /// <summary>
    /// Sets how hard this crash hits. Call before PopChain and BeginKnockback.
    /// </summary>
    public void SetImpact(int playerIndex, float impactSpeed)
    {
        if (!IsNewCrashEnabled) return;

        lastImpactSpeed = impactSpeed;
        lastPower = profile.GetPower(impactSpeed);

        Debug.Log($"[Battle] P{playerIndex} crash: impact {impactSpeed:F1} m/s, power {lastPower:F2}", this);
    }

    /// <summary>
    /// Pops the carts that just left the chain, front to back. The hit starts at
    /// the leading cart and runs down the chain: each cart is shoved away from the
    /// one in front of it, and passes on only part of the energy.
    /// </summary>
    public void PopChain(List<GameObject> carts, float chainSpeed)
    {
        PopCarts(carts, chainSpeed, lastPower);
    }

    /// <summary>
    /// Pops carts this leading cart just cut off a rival's vulnerable chain. The
    /// hit starts at this cart and its speed sets the power.
    /// </summary>
    public void PopCutCarts(List<GameObject> carts, float impactSpeed)
    {
        if (!IsNewCrashEnabled) return;

        PopCarts(carts, 0f, profile.GetPower(impactSpeed));
    }

    private void PopCarts(List<GameObject> carts, float chainSpeed, float power)
    {
        float energy = power;
        float limitScale = Mathf.Max(1f, power);
        float flySpeedCap = profile.maxFlySpeed * limitScale;
        float scatterLimit = profile.maxScatterDistance * limitScale;
        float delay = 0f;
        Vector3 positionInFront = transform.position;

        for (int i = 0; i < carts.Count; i++)
        {
            if (carts[i] == null || !carts[i].TryGetComponent(out LooseCartMotion motion)) continue;

            Vector3 position = motion.transform.position;
            Vector3 shoveDirection = Vector3.ProjectOnPlane(position - positionInFront, Vector3.up).normalized;
            float hit = energy * Random.Range(1f - profile.cartVariation, 1f + profile.cartVariation);

            delay += profile.waveDelayPerCart * Random.Range(0.5f, 1.5f);
            motion.PopOffChain(delay, chainSpeed, shoveDirection * (profile.shoveSpeed * hit), hit, flySpeedCap, scatterLimit);

            energy *= profile.energyPassedOn;
            positionInFront = position;
        }
    }

    public void BeginKnockback(Vector3 direction)
    {
        if (!IsNewCrashEnabled) return;

        knockbackActive = true;
        body.linearVelocity = direction * (profile.knockbackSpeed * lastPower);

        if (plow == null) plow = CreatePlow();
        if (plow == null) return;

        plow.transform.SetPositionAndRotation(GetPlowPosition(), GetPlowRotation());
        plow.gameObject.SetActive(true);
    }

    public void EndKnockback()
    {
        knockbackActive = false;
        if (plow != null) plow.gameObject.SetActive(false);
    }

    // A separate kinematic body: it shoves loose carts, but they cannot shove
    // the leading cart, so the knock-back always wins.
    private Rigidbody CreatePlow()
    {
        if (bodyBox == null)
        {
            Debug.LogError("[CartCrashEffect] Body Box is not assigned.", this);
            return null;
        }

        BoxCollider box = LooseCartMotion.CreateBumperCollider($"{name} Crash Plow");
        Vector3 size = Vector3.Scale(bodyBox.size, bodyBox.transform.lossyScale);
        box.size = new Vector3(Mathf.Abs(size.x), PlowHeight, Mathf.Abs(size.z));

        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(box.gameObject, gameObject.scene);

        Rigidbody plowBody = box.gameObject.AddComponent<Rigidbody>();
        plowBody.isKinematic = true;
        plowBody.useGravity = false;
        return plowBody;
    }

    private Vector3 GetPlowPosition() => bodyBox.transform.TransformPoint(bodyBox.center);

    private Quaternion GetPlowRotation()
    {
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        return forward.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(forward, Vector3.up) : Quaternion.identity;
    }
}
