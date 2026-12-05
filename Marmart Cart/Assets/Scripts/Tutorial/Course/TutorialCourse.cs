using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Root of one tutorial course: the whole tutorial level for one player. The
/// scene holds one copy per player; a copy differs only by Player Index.
/// Runs its sections in order, keeps the player's HUD parts hidden until a
/// section turns them on, times the course and each section, and restarts the
/// player's current section when they hold Reset.
/// TutorialSceneDirector binds it to that player's chain and begins it.
/// See Docs/Design/onboarding-tutorial.md.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialCourse : MonoBehaviour
{
    // The controls a section can turn on.
    private const CartControlPart SectionControls = CartControlPart.Drift | CartControlPart.Speedup;

    [Range(1, PlayerHudVisibility.MaxPlayers)]
    [SerializeField] private int playerIndex = 1;

    [Tooltip("Empty: every TutorialSection under this object, in hierarchy order.")]
    [SerializeField] private TutorialSection[] sections;

    [Tooltip("HUD parts that are never hidden. Every other part stays hidden until a section turns it on.")]
    [SerializeField] private PlayerHudPart alwaysShownHud = PlayerHudPart.ViewDividers;

    [Tooltip("Cart controls that are never locked. Every other one stays locked until a section turns it on.")]
    [SerializeField] private CartControlPart alwaysOnControls = CartControlPart.None;

    [Tooltip("Seconds the player holds Reset (Y) to restart their current section. 0 turns the restart off.")]
    [Min(0f)]
    [SerializeField] private float restartHoldSeconds = 1f;

    [Tooltip(
        "Seconds the player holds Check Out (X on a pad) to skip to the last section, where players wait for each other. " +
        "0 turns the skip off. It does nothing while the guidebook is open or inside a checkout lane.")]
    [Min(0f)]
    [SerializeField] private float skipHoldSeconds = 2f;

    [Tooltip(
        "A restart lines the player's carts up in front of the start spot, so they drive straight back into them. " +
        "This is the distance from the spot to the first cart.")]
    [Min(0f)]
    [SerializeField] private float restartCartRowStart = 4f;

    [Tooltip("Distance between the carts of that row.")]
    [Min(0.5f)]
    [SerializeField] private float restartCartRowSpacing = 2.5f;

    [SerializeField] private bool logProgress = true;

    private SnakeCartManager chain;
    private int currentIndex = -1;
    private int lastStartedIndex = -1;
    private float startTime;
    private float finalSeconds;
    private PlayerHudPart shownHud;
    private int hudHideHandle;
    private CartControlPart unlockedControls;
    private int controlLockHandle;

    // The runtime leading cart and the parts a restart has to reset.
    private Transform leadingCartRoot;
    private CartControlScript cartControl;
    private Rigidbody[] leaderBodies;
    private LeadingCartBehaviour[] leaderWheels;
    private LeadingCartStallController[] leaderStalls;
    private SnakePathHistory pathHistory;

    private Coroutine restartRoutine;
    private WaitForSeconds restartWait;

    // Every cart this player has collected during the course. A restart gives them back.
    private readonly List<ChainedCartManager> courseCarts = new List<ChainedCartManager>(16);
    private readonly List<GameObject> ownedBuffer = new List<GameObject>(16);
    private readonly WaitForFixedUpdate waitForPhysics = new WaitForFixedUpdate();
    private Coroutine cartRowRoutine;

    private float skipHeldSeconds;
    private bool skipUsedThisHold;

    public int PlayerIndex => playerIndex;
    public SnakeCartManager Chain => chain;
    public bool IsRunning { get; private set; }
    public bool IsComplete { get; private set; }
    public int SectionCount => sections != null ? sections.Length : 0;

    /// <summary>Index of the section the player is in (the last one that started), or -1 before the first.</summary>
    public int LastStartedIndex => lastStartedIndex;

    /// <summary>The section that is waiting for its enter trigger or running, or null.</summary>
    public TutorialSection CurrentSection =>
        IsRunning && currentIndex >= 0 && currentIndex < SectionCount ? sections[currentIndex] : null;

    /// <summary>The section the player is in: the last one that started, or null before the first.</summary>
    public TutorialSection LastStartedSection =>
        lastStartedIndex >= 0 && lastStartedIndex < SectionCount ? sections[lastStartedIndex] : null;

    /// <summary>The player's runtime cart input, or null until the leading cart exists.</summary>
    public CartControlScript CartControl => cartControl;

    /// <summary>Time since the course began; frozen when it completes.</summary>
    public float Seconds => IsRunning ? Time.time - startTime : finalSeconds;

    public TutorialSection GetSection(int index)
    {
        return index >= 0 && index < SectionCount ? sections[index] : null;
    }

    public event Action<TutorialCourse, TutorialSection> SectionStarted;
    public event Action<TutorialCourse, TutorialMission> MissionCompleted;
    public event Action<TutorialCourse, TutorialSection> SectionCompleted;

    /// <summary>The player was put back at a start spot. The section is null before the first one starts.</summary>
    public event Action<TutorialCourse, TutorialSection> SectionRestarted;

    /// <summary>The player opened (true) or closed (false) the guidebook.</summary>
    public event Action<TutorialCourse, bool> ReadingChanged;

    /// <summary>Something in the level asks for these guidebook pages to open now (by page name).</summary>
    public event Action<TutorialCourse, string[]> GuidebookRequested;

    /// <summary>Asks the guidebook to open on these pages. Nothing happens if the scene has no guidebook.</summary>
    public void RequestGuidebook(string[] pageNames)
    {
        if (pageNames == null || pageNames.Length == 0 || !(IsRunning || IsComplete)) return;

        GuidebookRequested?.Invoke(this, pageNames);
    }

    /// <summary>True while the player's guidebook is open: their cart is held still.</summary>
    public bool IsReading { get; private set; }

    public event Action<TutorialCourse> CourseCompleted;

    /// <summary>
    /// Gives this course its player's chain and moves the chain root to the
    /// first start spot. Call it in Awake: the chain spawns its leading cart
    /// at its root in Start.
    /// </summary>
    public void Bind(SnakeCartManager playerChain, int startSection = 0)
    {
        chain = playerChain;
        if (chain == null) return;

        CollectSections();

        // A test run that starts at a later section spawns at that section's spot.
        startSection = ClampSectionIndex(startSection);
        Transform spawn = startSection > 0 ? FindStartSpot(startSection, -1) : null;
        if (spawn == null) spawn = FindStartSpot(0, 1);

        if (spawn == null)
        {
            Debug.LogWarning(
                $"[Tutorial] P{playerIndex} course has no StartSpot in any section. The chain stays where it is in the scene.",
                this);
            return;
        }

        chain.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
    }

    /// <summary>
    /// Starts the course. Call it once the player's leading cart exists.
    /// A start section above 0 is for testing: the sections before it count
    /// as done (their HUD parts and controls are on, their gates open).
    /// </summary>
    public void Begin(int startSection = 0)
    {
        if (chain == null || IsRunning || IsComplete) return;

        CollectSections();
        startSection = ClampSectionIndex(startSection);

        unlockedControls = alwaysOnControls;
        shownHud = alwaysShownHud;

        for (int i = 0; i < sections.Length; i++)
        {
            TutorialSection section = sections[i];
            if (section == null) continue;

            section.Initialize(this);
            if (i >= startSection) continue;

            section.Skip();
            unlockedControls |= section.ControlsOn;
            shownHud |= section.HudPartsOn;
        }

        TryFindLeadingCart();
        RefreshControlLock();
        EmptyHands();
        RefreshHud();

        chain.OnOwnedFollowersChanged -= RememberOwnedCarts;
        chain.OnOwnedFollowersChanged += RememberOwnedCarts;

        IsRunning = true;
        startTime = Time.time;
        currentIndex = startSection - 1;
        lastStartedIndex = -1;

        if (logProgress)
        {
            string from = startSection > 0 ? $", starting at section {startSection} (test run)" : string.Empty;
            Debug.Log($"[Tutorial] P{playerIndex} course started: {sections.Length} section(s){from}.", this);
        }

        ArmNextSection();
    }

    /// <summary>True when the collider belongs to this course's player's leading cart.</summary>
    public bool IsLeadingCart(Collider other)
    {
        if (chain == null || other == null) return false;
        if (leadingCartRoot == null && !TryFindLeadingCart()) return false;

        return other.transform.IsChildOf(leadingCartRoot);
    }

    /// <summary>
    /// Called by the guidebook when it opens or closes. While reading, the
    /// cart stops where it is, ignores input and is not treated as stalled.
    /// The other players keep playing.
    /// </summary>
    public void SetReading(bool reading)
    {
        if (IsReading == reading) return;

        IsReading = reading;

        if (leadingCartRoot != null || (chain != null && TryFindLeadingCart()))
        {
            RefreshControlLock();
            if (reading) ClearLeaderVelocity();

            for (int i = 0; i < leaderStalls.Length; i++)
            {
                if (leaderStalls[i] != null) leaderStalls[i].SetStallDetectionSuppressed(reading);
            }
        }

        if (logProgress)
            Debug.Log($"[Tutorial] P{playerIndex} guidebook {(reading ? "opened" : "closed")} at {Seconds:F1} s.", this);

        ReadingChanged?.Invoke(this, reading);
    }

    /// <summary>
    /// Puts the player's leading cart back at the start spot of the section
    /// they are in (the last one that started), and starts that section's
    /// missions again if it is still running.
    /// </summary>
    public bool RestartSection()
    {
        if (chain == null || IsReading || !(IsRunning || IsComplete)) return false;
        if (leadingCartRoot == null && !TryFindLeadingCart()) return false;

        // A checkout lane owns the cart until it lets go.
        if (cartControl != null && cartControl.GetIsInPit()) return false;

        TutorialSection section = lastStartedIndex >= 0 ? sections[lastStartedIndex] : null;
        Transform spot = lastStartedIndex >= 0 ? FindStartSpot(lastStartedIndex, -1) : null;
        if (spot == null) spot = FindStartSpot(0, 1);

        if (spot == null)
        {
            Debug.LogWarning($"[Tutorial] P{playerIndex} restart: no StartSpot found.", this);
            return false;
        }

        // A restart never moves a chain: the followers go back to being loose
        // carts. Carts placed in this section return to their spots; the carts
        // the player brought along are lined up in front of the start spot.
        // A section that offers groceries starts with empty carts and a full set.
        bool refillGroceries = section != null && section.OffersGroceries;
        if (refillGroceries) EmptyCourseCarts();

        RememberOwnedCarts();
        chain.DetachAllFollowersForReset();

        TeleportLeadingCart(spot);

        if (section != null)
        {
            section.ResetCartSupplies();
            if (refillGroceries) section.RefillGrocerySupplies();
            section.ResetDummies();
            ApplyStartState(section);
            section.RestartMissions();
        }

        if (cartRowRoutine != null) StopCoroutine(cartRowRoutine);
        cartRowRoutine = StartCoroutine(LineUpCourseCarts(section, spot));

        if (logProgress)
        {
            string where = section != null ? $"section '{section.DisplayName}'" : "the course start";
            Debug.Log($"[Tutorial] P{playerIndex} restarted at {where} ({spot.name}).", this);
        }

        SectionRestarted?.Invoke(this, section);
        return true;
    }

    /// <summary>
    /// Takes the player straight to the last section (where players wait for
    /// each other): every section before it counts as done, so its HUD parts,
    /// controls and hint rows are on and its gate is open. The cart is put at
    /// the last section's start spot with its carts lined up in front, and
    /// that section starts when it rolls into the enter trigger, as usual.
    /// </summary>
    public bool SkipToLastSection()
    {
        if (chain == null || !IsRunning || IsReading || sections == null) return false;
        if (leadingCartRoot == null && !TryFindLeadingCart()) return false;
        if (cartControl != null && cartControl.GetIsInPit()) return false;

        int last = sections.Length - 1;
        while (last >= 0 && sections[last] == null) last--;

        // Already there, or already on the way to its enter trigger.
        if (last <= 0 || currentIndex >= last) return false;

        Transform spot = FindStartSpot(last, -1);
        if (spot == null) return false;

        for (int i = 0; i < last; i++)
        {
            TutorialSection section = sections[i];
            if (section == null) continue;

            bool wasRunning = section.State == TutorialSection.SectionState.Active;
            section.Skip();

            unlockedControls |= section.ControlsOn;
            shownHud |= section.HudPartsOn;

            // Listeners of that section (its guidebook zones, the mission list) stop.
            if (wasRunning) SectionCompleted?.Invoke(this, section);
        }

        RefreshControlLock();
        RefreshHud();

        RememberOwnedCarts();
        chain.DetachAllFollowersForReset();
        TeleportLeadingCart(spot);

        if (cartRowRoutine != null) StopCoroutine(cartRowRoutine);
        cartRowRoutine = StartCoroutine(LineUpCourseCarts(sections[last], spot));

        if (logProgress)
            Debug.Log($"[Tutorial] P{playerIndex} skipped to section '{sections[last].DisplayName}' at {Seconds:F1} s.", this);

        currentIndex = last - 1;
        ArmNextSection();
        return true;
    }

    // The skip is a hold on the pad's own button, read here: Check Out has
    // no held event, and a tap must stay a normal checkout press.
    private void Update()
    {
        if (skipHoldSeconds <= 0f || !IsRunning || cartControl == null) return;

        Gamepad pad = cartControl.PairedDevice as Gamepad;

        if (pad == null || !pad.buttonWest.isPressed)
        {
            skipHeldSeconds = 0f;
            skipUsedThisHold = false;
            return;
        }

        if (skipUsedThisHold) return;

        skipHeldSeconds += Time.deltaTime;
        if (skipHeldSeconds < skipHoldSeconds) return;

        skipUsedThisHold = true;
        SkipToLastSection();
    }

    #region Called by TutorialSection

    public void NotifySectionStarted(TutorialSection section)
    {
        lastStartedIndex = Array.IndexOf(sections, section);

        shownHud |= section.HudPartsOn;
        RefreshHud();

        unlockedControls |= section.ControlsOn;
        RefreshControlLock();
        ApplyStartState(section);

        if (logProgress)
        {
            Debug.Log(
                $"[Tutorial] P{playerIndex} section '{section.DisplayName}' started at {Seconds:F1} s. " +
                $"Controls unlocked: {unlockedControls}.",
                this);
        }

        SectionStarted?.Invoke(this, section);
    }

    public void NotifyMissionCompleted(TutorialSection section, TutorialMission mission)
    {
        if (logProgress)
        {
            Debug.Log(
                $"[Tutorial] P{playerIndex} mission '{mission.MissionText}' done " +
                $"({section.DisplayName}: {section.Seconds:F1} s).",
                this);
        }

        MissionCompleted?.Invoke(this, mission);
    }

    public void NotifySectionCompleted(TutorialSection section)
    {
        if (logProgress)
        {
            Debug.Log(
                $"[Tutorial] P{playerIndex} section '{section.DisplayName}' complete: " +
                $"{section.Seconds:F1} s (course {Seconds:F1} s).",
                this);
        }

        SectionCompleted?.Invoke(this, section);
        ArmNextSection();
    }

    #endregion

    private void OnDisable()
    {
        restartRoutine = null;
        cartRowRoutine = null;
    }

    private void OnDestroy()
    {
        if (chain != null) chain.OnOwnedFollowersChanged -= RememberOwnedCarts;

        if (cartControl != null)
        {
            cartControl.OnResetHeld -= HandleResetHeld;
            cartControl.RemoveControlLock(controlLockHandle);
        }

        controlLockHandle = 0;

        if (hudHideHandle != 0 && PlayerHudVisibility.Instance != null)
            PlayerHudVisibility.Instance.RemoveHide(hudHideHandle);

        hudHideHandle = 0;
    }

    private void CollectSections()
    {
        if (sections == null || sections.Length == 0)
            sections = GetComponentsInChildren<TutorialSection>(true);
    }

    // Puts the player into the state a section wants them to start in.
    // Carts and cargo are handled by the restart itself.
    private void ApplyStartState(TutorialSection section)
    {
        if (!section.SetsHypeOnStart) return;
        if (cartControl == null && !TryFindLeadingCart()) return;

        float target = cartControl.MaxHype * section.StartHypePercent / 100f;
        float change = target - cartControl.CurrentHype;

        if (change > 0f) cartControl.AddHype(change);
        else cartControl.RemoveHype(-change);
    }

    private int ClampSectionIndex(int index)
    {
        return Mathf.Clamp(index, 0, Mathf.Max(0, SectionCount - 1));
    }

    private void ArmNextSection()
    {
        currentIndex++;

        while (currentIndex < sections.Length && sections[currentIndex] == null) currentIndex++;

        if (currentIndex < sections.Length)
        {
            sections[currentIndex].Arm();
            return;
        }

        finalSeconds = Time.time - startTime;
        IsRunning = false;
        IsComplete = true;

        if (logProgress)
            Debug.Log($"[Tutorial] P{playerIndex} course complete: {finalSeconds:F1} s.", this);

        CourseCompleted?.Invoke(this);
    }

    // The first start spot at or after (step 1) or at or before (step -1) a section.
    private Transform FindStartSpot(int fromIndex, int step)
    {
        if (sections == null) return null;

        for (int i = fromIndex; i >= 0 && i < sections.Length; i += step)
        {
            if (sections[i] == null) continue;

            Transform spot = sections[i].StartSpot;
            if (spot != null) return spot;
        }

        return null;
    }

    #region Leading cart

    // The leading cart is spawned at runtime as a child of the chain root.
    // CartControlScript sits on one of its children, not on its root.
    private bool TryFindLeadingCart()
    {
        CartControlScript control = chain.GetComponentInChildren<CartControlScript>();
        if (control == null) return false;

        Transform root = control.transform;
        while (root.parent != null && root.parent != chain.transform) root = root.parent;

        leadingCartRoot = root;
        leaderBodies = root.GetComponentsInChildren<Rigidbody>(true);
        leaderWheels = root.GetComponentsInChildren<LeadingCartBehaviour>(true);
        leaderStalls = root.GetComponentsInChildren<LeadingCartStallController>(true);
        pathHistory = chain.GetComponent<SnakePathHistory>();

        if (control != cartControl)
        {
            if (cartControl != null)
            {
                cartControl.OnResetHeld -= HandleResetHeld;
                cartControl.RemoveControlLock(controlLockHandle);
            }

            controlLockHandle = 0;
            cartControl = control;
            cartControl.OnResetHeld += HandleResetHeld;

            if (IsRunning || IsComplete) RefreshControlLock();
        }

        return true;
    }

    // Drift and Speedup stay locked on the cart until a section turns them on.
    // Drive is locked only while the player reads the guidebook.
    private void RefreshControlLock()
    {
        if (cartControl == null) return;

        CartControlPart locked = SectionControls & ~unlockedControls;
        if (IsReading) locked |= CartControlPart.Drive;

        if (controlLockHandle == 0)
        {
            controlLockHandle = cartControl.AddControlLock(locked);
        }
        else if (locked == CartControlPart.None)
        {
            cartControl.RemoveControlLock(controlLockHandle);
            controlLockHandle = 0;
        }
        else
        {
            cartControl.SetControlLock(controlLockHandle, locked);
        }
    }

    // Moves only the leading cart. A restart detaches the followers first.
    private void TeleportLeadingCart(Transform spot)
    {
        ClearLeaderVelocity();
        leadingCartRoot.SetPositionAndRotation(spot.position, spot.rotation);
        Physics.SyncTransforms();
        ClearLeaderVelocity();

        for (int i = 0; i < leaderWheels.Length; i++)
        {
            if (leaderWheels[i] != null) leaderWheels[i].ResetSpeed();
        }

        // Suppressing clears a latched stall; releasing gives the normal grace period.
        for (int i = 0; i < leaderStalls.Length; i++)
        {
            if (leaderStalls[i] == null) continue;

            leaderStalls[i].SetStallDetectionSuppressed(true);
            leaderStalls[i].SetStallDetectionSuppressed(false);
        }

        if (chain.GetOwnedFollowerCount() > 0)
            chain.CompleteMoveBackwardRecovery();
        else if (pathHistory != null)
            pathHistory.ResetHistoryToSource();
    }

    private void ClearLeaderVelocity()
    {
        for (int i = 0; i < leaderBodies.Length; i++)
        {
            Rigidbody body = leaderBodies[i];
            if (body == null || body.isKinematic) continue;

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }

    #endregion

    #region Course carts

    private void RememberOwnedCarts()
    {
        chain.FillOwnedFollowerCarts(ownedBuffer);

        for (int i = 0; i < ownedBuffer.Count; i++)
        {
            if (ownedBuffer[i].TryGetComponent(out ChainedCartManager cart) && !courseCarts.Contains(cart))
                courseCarts.Add(cart);
        }

        ownedBuffer.Clear();
    }

    private void EmptyCourseCarts()
    {
        for (int i = courseCarts.Count - 1; i >= 0; i--)
        {
            if (courseCarts[i] == null) continue;

            // The cargo component sits on a child of the cart.
            ChainCartCargo cargo = courseCarts[i].GetComponentInChildren<ChainCartCargo>(true);
            if (cargo != null) cargo.ClearCargo();
        }
    }

    // Waits for physics first: a cart that was just detached is still being pushed away.
    private IEnumerator LineUpCourseCarts(TutorialSection section, Transform spot)
    {
        yield return waitForPhysics;
        yield return waitForPhysics;

        int placed = 0;

        for (int i = courseCarts.Count - 1; i >= 0; i--)
        {
            ChainedCartManager cart = courseCarts[i];

            if (cart == null)
            {
                courseCarts.RemoveAt(i);
                continue;
            }

            if (cart.isCollectedByPlayer) continue;
            if (section != null && section.SuppliesCart(cart)) continue;

            Vector3 position = spot.position + spot.forward * (restartCartRowStart + placed * restartCartRowSpacing);
            cart.transform.SetPositionAndRotation(position, spot.rotation);

            if (cart.TryGetComponent(out Rigidbody body))
            {
                body.position = position;
                body.rotation = spot.rotation;

                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
            }

            // Held: a loose cart of the course never disappears by itself.
            cart.OnSpawnerHoldStart();
            placed++;
        }

        if (placed > 0) Physics.SyncTransforms();
        cartRowRoutine = null;
    }

    #endregion

    #region Restart input

    private void HandleResetHeld(bool held)
    {
        if (restartRoutine != null)
        {
            StopCoroutine(restartRoutine);
            restartRoutine = null;
        }

        if (!held || restartHoldSeconds <= 0f || !isActiveAndEnabled) return;
        if (!(IsRunning || IsComplete)) return;

        restartRoutine = StartCoroutine(RestartAfterHold());
    }

    private IEnumerator RestartAfterHold()
    {
        restartWait ??= new WaitForSeconds(restartHoldSeconds);
        yield return restartWait;

        restartRoutine = null;
        RestartSection();
    }

    #endregion

    // The tutorial hands out Items itself (section 7). Nobody starts with one.
    private void EmptyHands()
    {
        PlayerAbilityController ability = chain.GetComponentInChildren<PlayerAbilityController>(true);
        if (ability != null && ability.Sample != null) ability.SetSample(null);

        PlayerItemHand hand = chain.GetComponentInChildren<PlayerItemHand>(true);
        if (hand != null) hand.ClearMapItem();
    }

    private void RefreshHud()
    {
        PlayerHudVisibility visibility = PlayerHudVisibility.Instance;

        if (visibility == null)
        {
            Debug.LogWarning("[Tutorial] The scene has no PlayerHudVisibility. HUD parts cannot be hidden.", this);
            return;
        }

        PlayerHudPart hidden = PlayerHudPart.All & ~shownHud;

        if (hudHideHandle == 0)
        {
            hudHideHandle = visibility.AddHide(PlayerHudVisibility.MaskFor(playerIndex), hidden);
        }
        else if (hidden == PlayerHudPart.None)
        {
            visibility.RemoveHide(hudHideHandle);
            hudHideHandle = 0;
        }
        else
        {
            visibility.SetHideParts(hudHideHandle, hidden);
        }
    }
}
