using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mission: collect this many different follower carts. A cart counts once it
/// has joined the chain and keeps counting if the chain is lost afterwards, so
/// a crash does not undo the mission. A restart starts the count again.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialCollectCartsMission : TutorialMission
{
    [Min(1)]
    [SerializeField] private int cartCount = 3;

    private readonly HashSet<int> collectedCarts = new HashSet<int>();
    private readonly List<GameObject> ownedBuffer = new List<GameObject>(16);
    private SnakeCartManager chain;

    public override float Progress01 => IsDone ? 1f : Mathf.Clamp01((float)collectedCarts.Count / cartCount);

    protected override void OnBegin()
    {
        collectedCarts.Clear();

        chain = Course.Chain;
        if (chain == null) return;

        chain.OnOwnedFollowersChanged += Check;
        Check();
    }

    protected override void OnEnd()
    {
        if (chain != null) chain.OnOwnedFollowersChanged -= Check;
    }

    private void Check()
    {
        chain.FillOwnedFollowerCarts(ownedBuffer);

        for (int i = 0; i < ownedBuffer.Count; i++) collectedCarts.Add(ownedBuffer[i].GetInstanceID());

        ownedBuffer.Clear();

        if (collectedCarts.Count >= cartCount) Complete();
    }
}
