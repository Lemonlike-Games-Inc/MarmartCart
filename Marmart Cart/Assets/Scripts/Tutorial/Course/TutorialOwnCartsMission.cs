using UnityEngine;

/// <summary>Mission: have at least this many follower carts in the chain at the same time.</summary>
[DisallowMultipleComponent]
public sealed class TutorialOwnCartsMission : TutorialMission
{
    [Min(1)]
    [SerializeField] private int cartCount = 3;

    private SnakeCartManager chain;

    public override float Progress01 =>
        IsDone ? 1f : chain != null ? Mathf.Clamp01((float)chain.GetOwnedFollowerCount() / cartCount) : 0f;

    protected override void OnBegin()
    {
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
        if (chain.GetOwnedFollowerCount() >= cartCount) Complete();
    }
}
