using System;
using UnityEngine;

[Flags]
public enum PlayerWorldHUDStateChange
{
    None = 0,
    Hype = 1 << 0,
    DriftReward = 1 << 1,
    Load = 1 << 2,
    Speed = 1 << 3,
    Streak = 1 << 4,
    DriftPenalty = 1 << 5,
    MoveBackward = 1 << 6,
    EmergencyCarts = 1 << 7,

    All =
        Hype |
        DriftReward |
        DriftPenalty |
        Load |
        Speed |
        Streak |
        MoveBackward |
        EmergencyCarts
}

/// <summary>What paid a player Hype. The HUD names it in the Hype reward pop.</summary>
public enum PlayerHypeRewardSource
{
    Drift = 0,

    /// <summary>A rival crashed into this player's chain or leading cart.</summary>
    Block = 1,

    /// <summary>This player crashed into a rival and lost carts.</summary>
    Revenge = 2
}

/// <summary>
/// NEW SCRIPT.
///
/// Stores semantic HUD state for Player 1-4.
///
/// This is intentionally separate from PlayerWorldHUDSystem:
///
/// PlayerWorldHUDSystem
///     = runtime player/camera/HUDWorldAnchor binding.
///
/// PlayerWorldHUDStateSystem
///     = gameplay values the HUD should display.
///
/// The renderer reads BOTH systems:
///     HUDSystem tells it WHO/WHERE to draw.
///     HUDStateSystem tells it WHAT to draw.
/// </summary>
[DisallowMultipleComponent]
public class PlayerWorldHUDStateSystem : MonoBehaviour
{
    public const int MaxPlayerSlots = 4;

    [Header("Runtime Player HUD State")]
    [SerializeField]
    private PlayerWorldHUDState[] playerStates =
        new PlayerWorldHUDState[MaxPlayerSlots];

    public event Action<int, PlayerWorldHUDStateChange> OnStateChanged;

    /// <summary>
    /// A Hype reward starts its preview: player index (1-4), reward id, amount, source, and the
    /// profile with the payout timeline. A moment, not stored state.
    /// </summary>
    public event Action<int, int, float, PlayerHypeRewardSource, HypeProfile> OnHypeRewardStarted;

    /// <summary>That reward was paid: player index (1-4), reward id, the part of the meter it added (0 to 1), profile.</summary>
    public event Action<int, int, float, HypeProfile> OnHypeRewardPaid;

    /// <summary>A fixed Hype cost was taken: player index (1-4), amount, the part of the meter it took (0 to 1), profile.</summary>
    public event Action<int, float, float, HypeProfile> OnHypeCostPaid;

    #region Unity

    private void Reset()
    {
        EnsureFourStates();
        ResetAllStates();
    }

    private void Awake()
    {
        EnsureFourStates();
    }

    private void OnValidate()
    {
        EnsureFourStates();
    }

    #endregion

    #region Read API

    public PlayerWorldHUDState GetState(int playerIndex)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return null;
        }

        return playerStates[index];
    }

    public bool TryGetState(
        int playerIndex,
        out PlayerWorldHUDState state)
    {
        state = null;

        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return false;
        }

        state = playerStates[index];
        return state != null;
    }

    #endregion

    #region Hype

    public void SetHype(
        int playerIndex,
        float currentHype,
        float maxHype,
        float burnMultiplier,
        float burnPerSecond,
        bool isSpeedingUp)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return;
        }

        playerStates[index].SetHype(
            currentHype,
            maxHype,
            burnMultiplier,
            burnPerSecond,
            isSpeedingUp
        );

        OnStateChanged?.Invoke(
            playerIndex,
            PlayerWorldHUDStateChange.Hype
        );
    }

    /// <summary>Tells the HUD that a Hype reward was earned and will be paid in a moment.</summary>
    public void ReportHypeRewardStarted(
        int playerIndex,
        int rewardId,
        float amount,
        PlayerHypeRewardSource source,
        HypeProfile timeline)
    {
        if (amount <= 0f ||
            timeline == null ||
            !TryGetStateIndex(playerIndex, out _))
        {
            return;
        }

        OnHypeRewardStarted?.Invoke(playerIndex, rewardId, amount, source, timeline);
    }

    /// <summary>Tells the HUD that this reward was just paid. The Hype value itself still comes through SetHype.</summary>
    public void ReportHypeRewardPaid(
        int playerIndex,
        int rewardId,
        float addedNormalized,
        HypeProfile timeline)
    {
        if (timeline == null ||
            !TryGetStateIndex(playerIndex, out _))
        {
            return;
        }

        OnHypeRewardPaid?.Invoke(playerIndex, rewardId, addedNormalized, timeline);
    }

    /// <summary>Tells the HUD that a fixed amount of Hype was just taken. The Hype value itself still comes through SetHype.</summary>
    public void ReportHypeCost(
        int playerIndex,
        float amount,
        float takenNormalized,
        HypeProfile timeline)
    {
        if (amount <= 0f ||
            timeline == null ||
            !TryGetStateIndex(playerIndex, out _))
        {
            return;
        }

        OnHypeCostPaid?.Invoke(playerIndex, amount, takenNormalized, timeline);
    }

    #endregion

    #region Drift Reward

    public void SetDriftRewardPreview(
        int playerIndex,
        bool active,
        float potentialReward)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return;
        }

        playerStates[index].SetDriftRewardPreview(
            active,
            potentialReward
        );

        OnStateChanged?.Invoke(
            playerIndex,
            PlayerWorldHUDStateChange.DriftReward
        );
    }

    public void ClearDriftRewardPreview(
        int playerIndex)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return;
        }

        playerStates[index].ClearDriftRewardPreview();

        OnStateChanged?.Invoke(
            playerIndex,
            PlayerWorldHUDStateChange.DriftReward
        );
    }

    #endregion

    #region Drift Penalty

    public void SetDriftPenaltyPreview(
        int playerIndex,
        bool active,
        float potentialPenalty)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return;
        }

        playerStates[index].SetDriftPenaltyPreview(
            active,
            potentialPenalty
        );

        OnStateChanged?.Invoke(
            playerIndex,
            PlayerWorldHUDStateChange.DriftPenalty
        );
    }

    public void ClearDriftPenaltyPreview(
        int playerIndex)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return;
        }

        playerStates[index].ClearDriftPenaltyPreview();

        OnStateChanged?.Invoke(
            playerIndex,
            PlayerWorldHUDStateChange.DriftPenalty
        );
    }

    public void ClearAllDriftPreviews(
        int playerIndex)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return;
        }

        playerStates[index].ClearAllDriftPreviews();

        OnStateChanged?.Invoke(
            playerIndex,
            PlayerWorldHUDStateChange.DriftReward |
            PlayerWorldHUDStateChange.DriftPenalty
        );
    }

    #endregion

    #region Load

    public void SetLoad(
        int playerIndex,
        float currentLoad,
        float safeCapacity,
        float overloadAmount)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return;
        }

        playerStates[index].SetLoad(
            currentLoad,
            safeCapacity,
            overloadAmount
        );

        OnStateChanged?.Invoke(
            playerIndex,
            PlayerWorldHUDStateChange.Load
        );
    }

    #endregion

    #region Speed

    public void SetMaxSpeedMultiplier(
        int playerIndex,
        float multiplier)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return;
        }

        playerStates[index].SetMaxSpeedMultiplier(
            multiplier
        );

        OnStateChanged?.Invoke(
            playerIndex,
            PlayerWorldHUDStateChange.Speed
        );
    }

    #endregion

    #region Control Prompts

    public void SetCanMoveBackward(
        int playerIndex,
        bool canMoveBackward)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return;
        }

        PlayerWorldHUDState state = playerStates[index];

        if (state.CanMoveBackward == canMoveBackward)
        {
            return;
        }

        state.SetCanMoveBackward(canMoveBackward);

        OnStateChanged?.Invoke(
            playerIndex,
            PlayerWorldHUDStateChange.MoveBackward
        );
    }

    public void SetCanCallEmergencyCarts(
        int playerIndex,
        bool canCall)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return;
        }

        PlayerWorldHUDState state = playerStates[index];

        if (state.CanCallEmergencyCarts == canCall)
        {
            return;
        }

        state.SetCanCallEmergencyCarts(canCall);

        OnStateChanged?.Invoke(
            playerIndex,
            PlayerWorldHUDStateChange.EmergencyCarts
        );
    }

    #endregion

    #region Checkout / Streak

    public void SetCheckoutStreak(
        int playerIndex,
        bool eligible,
        int streakLevel,
        float progressNormalized)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return;
        }

        playerStates[index].SetCheckoutStreak(
            eligible,
            streakLevel,
            progressNormalized
        );

        OnStateChanged?.Invoke(
            playerIndex,
            PlayerWorldHUDStateChange.Streak
        );
    }

    #endregion

    #region Reset

    public void ResetPlayerState(
        int playerIndex)
    {
        if (!TryGetStateIndex(playerIndex, out int index))
        {
            return;
        }

        playerStates[index].ResetState();

        OnStateChanged?.Invoke(
            playerIndex,
            PlayerWorldHUDStateChange.All
        );
    }

    [ContextMenu("Reset All HUD States")]
    public void ResetAllStates()
    {
        EnsureFourStates();

        for (int i = 0; i < MaxPlayerSlots; i++)
        {
            playerStates[i].ResetState();

            OnStateChanged?.Invoke(
                i + 1,
                PlayerWorldHUDStateChange.All
            );
        }
    }

    #endregion

    #region Internal

    private bool TryGetStateIndex(
        int playerIndex,
        out int index)
    {
        index = playerIndex - 1;

        if (index >= 0 &&
            index < MaxPlayerSlots)
        {
            return true;
        }

        Debug.LogError(
            $"[PlayerWorldHUDStateSystem] Player index {playerIndex} is invalid. Expected 1..{MaxPlayerSlots}.",
            this
        );

        index = -1;
        return false;
    }

    private void EnsureFourStates()
    {
        if (playerStates == null ||
            playerStates.Length != MaxPlayerSlots)
        {
            PlayerWorldHUDState[] oldStates =
                playerStates;

            playerStates =
                new PlayerWorldHUDState[
                    MaxPlayerSlots
                ];

            if (oldStates != null)
            {
                int copyCount =
                    Mathf.Min(
                        oldStates.Length,
                        MaxPlayerSlots
                    );

                for (int i = 0; i < copyCount; i++)
                {
                    playerStates[i] =
                        oldStates[i];
                }
            }
        }

        for (int i = 0; i < MaxPlayerSlots; i++)
        {
            if (playerStates[i] == null)
            {
                playerStates[i] =
                    new PlayerWorldHUDState();
            }
        }
    }

    #endregion
}
