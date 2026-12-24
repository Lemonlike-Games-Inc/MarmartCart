using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>The parts of the player HUD that can be hidden on their own.</summary>
[Flags]
public enum PlayerHudPart
{
    None = 0,

    /// <summary>The Hype ring and its text pops.</summary>
    HypeMeter = 1 << 0,

    /// <summary>The icon at the start of the Hype ring while overload slows the player.</summary>
    OverweightIcon = 1 << 1,

    /// <summary>The move-backward and checkout button prompts at the cart.</summary>
    CartPrompts = 1 << 2,

    Timer = 1 << 3,
    Leaderboard = 1 << 4,

    /// <summary>Rival pointers and rival markers.</summary>
    RivalPointers = 1 << 5,

    /// <summary>The session guide and the arena arrows.</summary>
    SessionGuide = 1 << 6,

    ActionBar = 1 << 7,

    /// <summary>The split-screen dividers.</summary>
    ViewDividers = 1 << 8,

    All = HypeMeter | OverweightIcon | CartPrompts | Timer | Leaderboard |
          RivalPointers | SessionGuide | ActionBar | ViewDividers
}

/// <summary>
/// Scene-local answer to "is this player's HUD shown?", for the player HUD:
/// the Shapes drawers (timer, leaderboard, hype ring, overweight icon, pointers,
/// markers, session guide, arena arrows) and the Player Action Bar. Other
/// systems hide it per player through add/remove handles, either the whole
/// HUD or single parts (PlayerHudPart).
///
/// Hide During Pre-Round: in a scene with Rounds (a MetaRoundController), the
/// HUD stays hidden from load until the match starts ("GO"), except the parts
/// in Shown During Pre-Round (the split-screen dividers). Scenes without
/// Rounds (tutorial) are never hidden by it. Without this component the HUD
/// always shows.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerHudVisibility : MonoBehaviour
{
    public const int MaxPlayers = PlayerViewService.MaxViews;

    /// <summary>Player mask for every player.</summary>
    public const int AllPlayers = (1 << MaxPlayers) - 1;

    [Tooltip("Hide the HUD from scene load until the match starts, in scenes with Rounds.")]
    [SerializeField] private bool hideDuringPreRound = true;

    [Tooltip("HUD parts that stay on screen during the pre-round. The dividers keep the split views apart during the countdown.")]
    [SerializeField] private PlayerHudPart shownDuringPreRound = PlayerHudPart.ViewDividers;

    [Tooltip("Auto-found if left empty.")]
    [SerializeField] private GameTimeManager gameTimeManager;

    [Header("Runtime - Read Only")]
    [Tooltip("Bit 0 = P1. A set bit means that player's whole HUD is hidden.")]
    [SerializeField] private int hiddenMask;

    // Per player (element 0 = P1): the HUD parts hidden right now.
    private readonly PlayerHudPart[] hiddenParts = new PlayerHudPart[MaxPlayers];

    private struct HideRequest
    {
        public int Handle;
        public int PlayerMask;
        public PlayerHudPart Parts;
    }

    private readonly List<HideRequest> requests = new List<HideRequest>(4);
    private int lastHandle;
    private int preRoundHandle;

    public static PlayerHudVisibility Instance { get; private set; }

    /// <summary>Some player's HUD was hidden or shown again.</summary>
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        Changed = null;
    }

    /// <summary>False only when this player's whole HUD is hidden. Always true without an instance.</summary>
    public static bool IsShown(int playerIndex)
    {
        PlayerHudVisibility instance = Instance;
        if (instance == null || playerIndex < 1 || playerIndex > MaxPlayers) return true;

        return (instance.hiddenMask & (1 << (playerIndex - 1))) == 0;
    }

    /// <summary>True when this HUD part should draw for this player. Always true without an instance.</summary>
    public static bool IsShown(int playerIndex, PlayerHudPart part)
    {
        PlayerHudVisibility instance = Instance;
        if (instance == null || playerIndex < 1 || playerIndex > MaxPlayers) return true;

        return (instance.hiddenParts[playerIndex - 1] & part) == 0;
    }

    /// <summary>IsShown for the player whose view this camera draws. True for other cameras.</summary>
    public static bool IsShownForCamera(Camera cam, PlayerHudPart part)
    {
        if (Instance == null || !HudShapes.TryGetViewPlayer(cam, out int playerIndex)) return true;
        return IsShown(playerIndex, part);
    }

    public static int MaskFor(int playerIndex)
    {
        return playerIndex >= 1 && playerIndex <= MaxPlayers ? 1 << (playerIndex - 1) : 0;
    }

    /// <summary>Hides the whole HUD of every player in the mask until removed. Returns a handle; 0 means nothing was added.</summary>
    public int AddHide(int playerMask)
    {
        return AddHide(playerMask, PlayerHudPart.All);
    }

    /// <summary>Hides these HUD parts for every player in the mask until removed. Returns a handle; 0 means nothing was added.</summary>
    public int AddHide(int playerMask, PlayerHudPart parts)
    {
        playerMask &= AllPlayers;
        parts &= PlayerHudPart.All;
        if (playerMask == 0 || parts == PlayerHudPart.None) return 0;

        lastHandle++;
        if (lastHandle <= 0) lastHandle = 1;

        requests.Add(new HideRequest { Handle = lastHandle, PlayerMask = playerMask, Parts = parts });
        Recalculate();
        return lastHandle;
    }

    /// <summary>Changes which parts an existing request hides, with no frame in between.</summary>
    public void SetHideParts(int handle, PlayerHudPart parts)
    {
        if (handle == 0) return;

        for (int i = 0; i < requests.Count; i++)
        {
            if (requests[i].Handle != handle) continue;

            HideRequest request = requests[i];
            request.Parts = parts & PlayerHudPart.All;
            requests[i] = request;
            Recalculate();
            return;
        }
    }

    public void RemoveHide(int handle)
    {
        if (handle == 0) return;

        for (int i = requests.Count - 1; i >= 0; i--)
        {
            if (requests[i].Handle != handle) continue;

            requests.RemoveAt(i);
            Recalculate();
            return;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
            Debug.LogWarning("[UI] More than one PlayerHudVisibility in the scene; the newest one is used.", this);

        Instance = this;

        if (gameTimeManager == null) gameTimeManager = FindFirstObjectByType<GameTimeManager>();

        if (hideDuringPreRound && gameTimeManager != null && FindFirstObjectByType<MetaRoundController>() != null)
        {
            preRoundHandle = AddHide(AllPlayers, PlayerHudPart.All & ~shownDuringPreRound);
            Debug.Log($"[UI] Player HUD hidden for the pre-round. Still shown: {shownDuringPreRound}.", this);
        }
    }

    private void OnEnable()
    {
        if (gameTimeManager != null) gameTimeManager.OnMatchStarted += HandleMatchStarted;
    }

    private void OnDisable()
    {
        if (gameTimeManager != null) gameTimeManager.OnMatchStarted -= HandleMatchStarted;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void HandleMatchStarted()
    {
        if (preRoundHandle == 0) return;

        RemoveHide(preRoundHandle);
        preRoundHandle = 0;
        Debug.Log("[UI] Player HUD shown: match started.", this);
    }

    private void Recalculate()
    {
        int mask = 0;
        bool changed = false;

        for (int slot = 0; slot < MaxPlayers; slot++)
        {
            PlayerHudPart parts = PlayerHudPart.None;

            for (int i = 0; i < requests.Count; i++)
            {
                if ((requests[i].PlayerMask & (1 << slot)) != 0) parts |= requests[i].Parts;
            }

            if (parts == PlayerHudPart.All) mask |= 1 << slot;
            if (parts == hiddenParts[slot]) continue;

            hiddenParts[slot] = parts;
            changed = true;
        }

        hiddenMask = mask;
        if (changed) Changed?.Invoke();
    }
}
