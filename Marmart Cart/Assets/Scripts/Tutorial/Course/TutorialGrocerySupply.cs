using UnityEngine;

/// <summary>
/// The groceries a tutorial section offers, on their parent object. When the
/// player restarts the section it puts every grocery back where it was placed,
/// also the ones already collected. Set Self Clean Time to 0 on the placed
/// groceries, or they disappear by themselves.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialGrocerySupply : MonoBehaviour
{
    private struct Entry
    {
        public GroceryLootPickup Template;
        public GroceryLootPickup Live;
        public Vector3 LocalPosition;
        public Quaternion LocalRotation;
    }

    private const string TemplateRootName = "Grocery Templates";

    private Entry[] entries;

    public int GroceryCount => entries != null ? entries.Length : 0;

    private void Awake()
    {
        GroceryLootPickup[] pickups = GetComponentsInChildren<GroceryLootPickup>(false);

        // A collected grocery destroys itself, so each one keeps an untouched
        // copy to refill from. A copy under an inactive parent never wakes up.
        GameObject templateRoot = new GameObject(TemplateRootName);
        templateRoot.SetActive(false);
        templateRoot.transform.SetParent(transform, false);

        entries = new Entry[pickups.Length];

        for (int i = 0; i < pickups.Length; i++)
        {
            Transform pickup = pickups[i].transform;

            entries[i] = new Entry
            {
                Template = Instantiate(pickups[i], templateRoot.transform),
                Live = pickups[i],
                LocalPosition = transform.InverseTransformPoint(pickup.position),
                LocalRotation = Quaternion.Inverse(transform.rotation) * pickup.rotation
            };
        }
    }

    /// <summary>Removes what is left of the groceries and places a fresh set.</summary>
    public void Refill()
    {
        if (entries == null) return;

        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i].Live != null) Destroy(entries[i].Live.gameObject);
            if (entries[i].Template == null) continue;

            entries[i].Live = Instantiate(
                entries[i].Template,
                transform.TransformPoint(entries[i].LocalPosition),
                transform.rotation * entries[i].LocalRotation,
                transform);
        }
    }
}
