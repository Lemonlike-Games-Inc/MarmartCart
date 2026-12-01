using System.Collections;
using UnityEngine;

/// <summary>
/// The loose carts a tutorial section offers, on their parent object. Keeps
/// them from despawning, and puts them back where they were placed when the
/// player restarts the section (the course detaches the player's followers
/// first).
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialCartSupply : MonoBehaviour
{
    private struct Entry
    {
        public ChainedCartManager Cart;
        public Rigidbody Body;
        public Vector3 LocalPosition;
        public Quaternion LocalRotation;
    }

    private Entry[] entries;
    private Coroutine resetRoutine;
    private readonly WaitForFixedUpdate waitForPhysics = new WaitForFixedUpdate();

    public int CartCount => entries != null ? entries.Length : 0;

    /// <summary>True when the cart is one of this supply's placed carts.</summary>
    public bool Contains(ChainedCartManager cart)
    {
        if (entries == null || cart == null) return false;

        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i].Cart == cart) return true;
        }

        return false;
    }

    private void Awake()
    {
        ChainedCartManager[] carts = GetComponentsInChildren<ChainedCartManager>(true);
        entries = new Entry[carts.Length];

        for (int i = 0; i < carts.Length; i++)
        {
            Transform cart = carts[i].transform;

            entries[i] = new Entry
            {
                Cart = carts[i],
                Body = carts[i].GetComponent<Rigidbody>(),
                LocalPosition = transform.InverseTransformPoint(cart.position),
                LocalRotation = Quaternion.Inverse(transform.rotation) * cart.rotation
            };

            carts[i].OnSpawnerHoldStart();
        }
    }

    private void OnDisable()
    {
        resetRoutine = null;
    }

    /// <summary>
    /// Puts every cart that no player owns back at its start pose. Call it
    /// after the player's followers were detached; it waits for physics first,
    /// because a detached cart is still being pushed away.
    /// </summary>
    public void ResetCarts()
    {
        if (!isActiveAndEnabled || entries == null) return;

        if (resetRoutine != null) StopCoroutine(resetRoutine);
        resetRoutine = StartCoroutine(ResetAfterPhysics());
    }

    private IEnumerator ResetAfterPhysics()
    {
        yield return waitForPhysics;
        yield return waitForPhysics;

        for (int i = 0; i < entries.Length; i++)
        {
            Entry entry = entries[i];
            if (entry.Cart == null || entry.Cart.isCollectedByPlayer) continue;

            Transform cart = entry.Cart.transform;
            Vector3 position = transform.TransformPoint(entry.LocalPosition);
            Quaternion rotation = transform.rotation * entry.LocalRotation;

            cart.SetParent(transform, true);
            cart.SetPositionAndRotation(position, rotation);

            if (entry.Body != null)
            {
                entry.Body.position = position;
                entry.Body.rotation = rotation;

                if (!entry.Body.isKinematic)
                {
                    entry.Body.linearVelocity = Vector3.zero;
                    entry.Body.angularVelocity = Vector3.zero;
                }
            }

            entry.Cart.OnSpawnerHoldStart();
        }

        Physics.SyncTransforms();
        resetRoutine = null;
    }
}
