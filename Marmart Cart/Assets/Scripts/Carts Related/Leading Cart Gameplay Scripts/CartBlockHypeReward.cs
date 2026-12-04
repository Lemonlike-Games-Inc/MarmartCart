using UnityEngine;

/// <summary>
/// Pays Hype to this player for a block: a rival crashed into this player's
/// chain or leading cart (LeadingCartBattleController.OnCausedCrash).
///
/// Each block pays on its own, so two rivals crashing at once pay twice.
/// Hype that does not fit in the meter is lost, as with the drift reward.
///
/// Mutual crash: when this player and the rival crash into each other in the
/// same moment (a head-on), nobody blocked anybody and nothing is paid. To see
/// that, a block is paid a moment late (Mutual Crash Window).
/// </summary>
[DisallowMultipleComponent]
public class CartBlockHypeReward : MonoBehaviour
{
    private const int MaxPlayers = 4;
    private const float NoTime = -1f;

    #region References

    [Header("References")]
    [SerializeField] private CartControlScript cartController;

    [Tooltip("This cart's battle controller. Auto-found under the player's chain if left empty.")]
    [SerializeField] private LeadingCartBattleController battleController;

    #endregion

    #region Reward Rules

    [Header("Reward")]
    [SerializeField] private bool enableBlockHypeReward = true;

    [Tooltip("Hype paid for each rival who crashes into this player.")]
    [Min(0f)]
    [SerializeField] private float hypePerBlock = 50f;

    [Tooltip("On: a rival crashing into this player's leading cart also pays. Off: only crashes into the chain pay.")]
    [SerializeField] private bool rewardLeadingCartBlocks = true;

    [Tooltip(
        "Seconds a block waits before it pays. If this player crashes into the same rival within this time " +
        "(before or after), it was a mutual crash and nothing is paid."
    )]
    [Min(0f)]
    [SerializeField] private float mutualCrashWindow = 0.1f;

    [Header("Debug")]
    [SerializeField] private bool debugReward = true;

    #endregion

    #region Runtime

    // Index = rival player index (1-4). Time.time of the event, NoTime = none.
    private readonly float[] pendingBlockTime = new float[MaxPlayers + 1];
    private readonly float[] crashedIntoRivalTime = new float[MaxPlayers + 1];
    private int pendingBlockCount;

    public bool BlockHypeRewardEnabled => enableBlockHypeReward;
    public float HypePerBlock => hypePerBlock;

    /// <summary>A block paid its reward. Argument: the Hype added. For presentation (HUD, feedback).</summary>
    public event System.Action<float> OnHypeRewardPaid;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        if (cartController == null) cartController = GetComponentInParent<CartControlScript>();

        if (battleController == null)
        {
            SnakeCartManager owner = GetComponentInParent<SnakeCartManager>();
            if (owner != null) battleController = owner.GetComponentInChildren<LeadingCartBattleController>(true);
        }

        ClearState();
    }

    private void OnEnable()
    {
        if (battleController == null) return;

        battleController.OnCausedCrash += HandleCausedCrash;
        battleController.OnCrashed += HandleCrashed;
    }

    private void OnDisable()
    {
        if (battleController != null)
        {
            battleController.OnCausedCrash -= HandleCausedCrash;
            battleController.OnCrashed -= HandleCrashed;
        }

        ClearState();
    }

    private void Update()
    {
        if (pendingBlockCount <= 0) return;

        float now = Time.time;

        for (int rival = 1; rival <= MaxPlayers; rival++)
        {
            float blockTime = pendingBlockTime[rival];

            if (blockTime < 0f || now - blockTime < mutualCrashWindow) continue;

            pendingBlockTime[rival] = NoTime;
            pendingBlockCount--;

            float crashTime = crashedIntoRivalTime[rival];
            bool mutualCrash = crashTime >= 0f && Mathf.Abs(crashTime - blockTime) <= mutualCrashWindow;

            if (mutualCrash)
            {
                if (debugReward)
                {
                    Debug.Log($"[Block Hype] P{PlayerIndex} and P{rival} crashed into each other. No payout.", this);
                }

                continue;
            }

            PayBlock(rival);
        }
    }

    #endregion

    #region Battle Events

    // A rival crashed into this player. info.Cause is from the rival's side.
    private void HandleCausedCrash(CartCrashInfo info)
    {
        if (!enableBlockHypeReward || hypePerBlock <= 0f) return;
        if (info.Cause == CartCrashCause.RivalLeadingCart && !rewardLeadingCartBlocks) return;

        int rival = info.CrashedPlayerIndex;
        if (rival < 1 || rival > MaxPlayers) return;

        if (pendingBlockTime[rival] < 0f) pendingBlockCount++;
        pendingBlockTime[rival] = Time.time;
    }

    // This player crashed. Remembered to spot a mutual crash with that rival.
    private void HandleCrashed(CartCrashInfo info)
    {
        int rival = info.OtherPlayerIndex;
        if (rival < 1 || rival > MaxPlayers) return;

        crashedIntoRivalTime[rival] = Time.time;
    }

    #endregion

    #region Payout

    private void PayBlock(int rival)
    {
        if (cartController == null) return;

        float hypeBefore = cartController.CurrentHype;
        cartController.AddHype(hypePerBlock);
        float added = cartController.CurrentHype - hypeBefore;

        if (debugReward)
        {
            Debug.Log($"[Block Hype] P{PlayerIndex} blocked P{rival} | +{added:F1} Hype (of {hypePerBlock:F0})", this);
        }

        if (added > 0.01f) OnHypeRewardPaid?.Invoke(added);
    }

    private int PlayerIndex => battleController != null ? battleController.PlayerIndex : 0;

    private void ClearState()
    {
        for (int i = 0; i <= MaxPlayers; i++)
        {
            pendingBlockTime[i] = NoTime;
            crashedIntoRivalTime[i] = NoTime;
        }

        pendingBlockCount = 0;
    }

    #endregion
}
