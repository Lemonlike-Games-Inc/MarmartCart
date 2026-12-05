using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Gameplay-scene debug shortcuts.
///
/// Keyboard only:
/// - U / I / O / P : safe reset of Player 1 / 2 / 3 / 4. The leading cart goes
///   back to that player's debug point; its followers stay behind as loose carts.
/// Restart Round (scene reload) is F2 in MetaRoundController.
///
/// Controller only:
/// - Hold Y / Button North on ANY single gamepad for the configured duration
///   to return to Main Menu.
/// - Hold timers are per-device. Two controllers cannot combine progress.
///
/// This is intentionally a scene-local debug helper.
/// </summary>
[DisallowMultipleComponent]
public sealed class GameplayDebugger : MonoBehaviour
{
    private const int MaxPlayers = 4;

    #region Feature Toggles

    [Header("Listeners")]
    [SerializeField] private bool listenForPlayerTeleport = true;
    [SerializeField] private bool listenForReturnToMenu = true;

    #endregion

    #region Player Teleport

    [Header("Runtime Player Source")]
    [Tooltip("Optional. Auto-found if left empty.")]
    [SerializeField] private PlayerInputManager playerInputManager;

    [Header("Teleport Targets")]
    [Tooltip("The leading cart is put at this point's position and rotation (its forward is the cart's forward).")]
    [SerializeField] private Transform p1TeleportPoint;
    [SerializeField] private Transform p2TeleportPoint;
    [SerializeField] private Transform p3TeleportPoint;
    [SerializeField] private Transform p4TeleportPoint;

    [Header("Teleport Recovery")]
    [Tooltip("Zero the velocity of the leading cart's Rigidbody before and after the teleport.")]
    [SerializeField] private bool clearRigidBodyVelocity = true;

    [Tooltip("Reset all LeadingCartBehaviour wheel speeds after teleport.")]
    [SerializeField] private bool restoreWheelMovement = true;

    [Tooltip(
        "Restore the common CartControlScript permissions that can leave a debug-teleported " +
        "player unable to move/use normal gameplay actions."
    )]
    [SerializeField] private bool restoreCartControlState = true;

    [Tooltip("Clear Ice freeze and Cola+Mentos temporary movement overrides.")]
    [SerializeField] private bool clearTemporaryPowerupEffects = true;

    [Tooltip("Refill the teleported player's Hype to maximum.")]
    [SerializeField] private bool refillHype = true;

    [Tooltip(
        "Clear a latched stall and give stall detection its normal post-recovery grace."
    )]
    [SerializeField] private bool clearStallState = true;

    [Tooltip(
        "Restart the chain's hinge probe and path history at the new spot, so carts " +
        "collected afterwards line up behind the cart and not along the old trail."
    )]
    [SerializeField] private bool rebuildChainPath = true;

    #endregion

    #region Return To Menu

    [Header("Return To Main Menu")]
    [Tooltip("Scene loaded after any ONE controller holds Y / Button North long enough.")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Min(0.1f)]
    [SerializeField] private float returnToMenuHoldSeconds = 5f;

    #endregion

    #region Runtime Diagnostics

    [Header("Runtime - Read Only")]
    [SerializeField] private int lastTeleportedPlayer;
    [SerializeField] private int returnHoldingGamepadDeviceId = -1;
    [SerializeField] private float returnHoldingSeconds;
    [SerializeField] private bool sceneLoadRequested;

    private readonly Dictionary<int, float> returnHoldTimesByDevice =
        new Dictionary<int, float>();

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        ResolveReferences();
    }

    private void Update()
    {
        if (sceneLoadRequested) return;

        HandleKeyboardDebug();
        HandleControllerReturnToMenu();
    }

    private void OnValidate()
    {
        returnToMenuHoldSeconds =
            Mathf.Max(0.1f, returnToMenuHoldSeconds);
    }

    #endregion

    #region Keyboard Debug

    private void HandleKeyboardDebug()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (!listenForPlayerTeleport) return;

        if (keyboard.uKey.wasPressedThisFrame)
        {
            TeleportAndRecoverPlayer(1);
        }
        else if (keyboard.iKey.wasPressedThisFrame)
        {
            TeleportAndRecoverPlayer(2);
        }
        else if (keyboard.oKey.wasPressedThisFrame)
        {
            TeleportAndRecoverPlayer(3);
        }
        else if (keyboard.pKey.wasPressedThisFrame)
        {
            TeleportAndRecoverPlayer(4);
        }
    }

    #endregion

    #region Teleport / Recovery

    /// <summary>
    /// Safe reset: the leading cart is put at its debug point as if it had just
    /// spawned there, with no followers, no speed, a fresh path and its normal
    /// controls. The followers become loose carts where they are, the same as a
    /// Tutorial restart.
    /// </summary>
    private void TeleportAndRecoverPlayer(int playerIndex)
    {
        ResolveReferences();

        if (playerInputManager == null)
        {
            Debug.LogError(
                "[GameplayDebugger] PlayerInputManager was not found.",
                this
            );
            return;
        }

        GameObject playerRoot =
            playerInputManager.GetPlayerRoot(playerIndex);

        Transform target =
            GetTeleportTarget(playerIndex);

        if (playerRoot == null ||
            !playerRoot.activeInHierarchy)
        {
            Debug.LogWarning(
                $"[GameplayDebugger] Player {playerIndex} is not active in this scene/mode.",
                this
            );
            return;
        }

        if (target == null)
        {
            Debug.LogWarning(
                $"[GameplayDebugger] P{playerIndex} Teleport Point is not assigned.",
                this
            );
            return;
        }

        SnakeCartManager snake =
            playerRoot.GetComponentInChildren<SnakeCartManager>(true);

        Transform leader = GetLeadingCart(snake);

        if (leader == null)
        {
            Debug.LogWarning(
                $"[GameplayDebugger] P{playerIndex} has no leading cart yet.",
                playerRoot
            );
            return;
        }

        // A reverse owns the cart for a short time and moves it along its own
        // path. Do not fight it.
        if (snake.IsMovingBackward())
        {
            Debug.LogWarning(
                $"[GameplayDebugger] P{playerIndex} is moving backward. Press the key again when it stops.",
                playerRoot
            );
            return;
        }

        CartControlScript control =
            playerInputManager.GetBoundCartControl(playerIndex);

        if (control == null)
        {
            control =
                leader.GetComponentInChildren<CartControlScript>(true);
        }

        // The followers stay where they are as loose carts, with their cargo.
        // Reported as a reset, so the cart-loss VFX does not play.
        int cartsLeftBehind = snake.DetachAllFollowersForReset();

        Rigidbody[] leaderBodies =
            leader.GetComponentsInChildren<Rigidbody>(true);

        if (clearRigidBodyVelocity)
        {
            ClearVelocity(leaderBodies);
        }

        // The leading cart itself, never the Chain of Carts root: the cart
        // drives away from that root, so moving the root does not put the
        // cart on the point.
        leader.SetPositionAndRotation(
            target.position,
            target.rotation
        );

        Physics.SyncTransforms();

        if (clearRigidBodyVelocity)
        {
            ClearVelocity(leaderBodies);
        }

        if (control != null)
        {
            RecoverCartControl(control);
        }
        else
        {
            Debug.LogWarning(
                $"[GameplayDebugger] P{playerIndex} CartControlScript was not found.",
                playerRoot
            );
        }

        if (restoreWheelMovement)
        {
            LeadingCartBehaviour[] wheels =
                leader.GetComponentsInChildren<LeadingCartBehaviour>(true);

            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] != null)
                {
                    wheels[i].ResetSpeed();
                }
            }
        }

        if (clearStallState)
        {
            LeadingCartStallController[] stalls =
                leader.GetComponentsInChildren<LeadingCartStallController>(true);

            for (int i = 0; i < stalls.Length; i++)
            {
                LeadingCartStallController stall = stalls[i];
                if (stall == null) continue;

                // Suppressing clears a currently latched stall. Releasing the
                // suppression immediately gives the controller its authored
                // post-recovery observation grace.
                stall.SetStallDetectionSuppressed(true);
                stall.SetStallDetectionSuppressed(false);
            }
        }

        if (rebuildChainPath)
        {
            RestartChainPath(snake, playerIndex);
        }

        lastTeleportedPlayer = playerIndex;

        Debug.Log(
            $"[GameplayDebugger] Player {playerIndex} reset to '{target.name}' at {target.position}. " +
            $"Carts left behind as loose carts: {cartsLeftBehind}.",
            playerRoot
        );
    }

    // SnakeCartManager spawns the leading cart at runtime as the first cart of the chain.
    private static Transform GetLeadingCart(SnakeCartManager snake)
    {
        if (snake == null) return null;

        List<GameObject> body = snake.GetSnakeBody();

        return body != null && body.Count > 0 && body[0] != null
            ? body[0].transform
            : null;
    }

    // The hinge probe and the path it records are separate objects left at the
    // old spot. These are the same two calls SnakeCartManager makes when it
    // spawns the leading cart, so the chain starts again from the new pose.
    private static void RestartChainPath(SnakeCartManager snake, int playerIndex)
    {
        PhysicalChainJointProbe probe = snake.GetComponent<PhysicalChainJointProbe>();
        SnakePathHistory history = snake.GetComponent<SnakePathHistory>();

        if (probe == null || history == null || probe.LeaderRearHitch == null)
        {
            Debug.LogWarning(
                $"[GameplayDebugger] P{playerIndex} reset, but its chain path could not be restarted " +
                "(probe, path history or RearHitch missing).",
                snake
            );
            return;
        }

        probe.Initialize(probe.LeaderRearHitch);

        if (probe.ProbeTransform == null)
        {
            Debug.LogWarning(
                $"[GameplayDebugger] P{playerIndex} reset, but the hinge probe was not rebuilt.",
                snake
            );
            return;
        }

        history.Initialize(probe.ProbeTransform);
    }

    private void RecoverCartControl(CartControlScript control)
    {
        if (control == null) return;

        // Remove any checkout/pit-side player state.
        control.SetOutPit();
        control.SetActiveCheckoutHandler(null);

        if (restoreCartControlState)
        {
            control.EnableControl();

            // Clear any held/latched drift input, then restore permission.
            control.DisallowDrift();
            control.AllowDrift();

            control.AllowSpeedingUp();
            control.AllowAim();
            control.AllowActivatePowerUp();

            // Reverse is a stall-owned recovery permission. Do not leave a
            // stale debug/checkout grant behind after teleport.
            control.DisallowMoveBackward();
        }

        if (clearTemporaryPowerupEffects)
        {
            control.SetPowerupFrozen(false);
            control.SetColaMentosBoost(false, 0f);
        }

        if (refillHype)
        {
            control.AddHype(control.MaxHype);
        }
    }

    private static void ClearVelocity(Rigidbody[] bodies)
    {
        for (int i = 0; i < bodies.Length; i++)
        {
            Rigidbody body = bodies[i];
            if (body == null || body.isKinematic) continue;

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }

    private Transform GetTeleportTarget(int playerIndex)
    {
        return playerIndex switch
        {
            1 => p1TeleportPoint,
            2 => p2TeleportPoint,
            3 => p3TeleportPoint,
            4 => p4TeleportPoint,
            _ => null
        };
    }

    #endregion

    #region Controller Return To Menu

    private void HandleControllerReturnToMenu()
    {
        if (!listenForReturnToMenu)
        {
            ResetReturnToMenuProgress();
            return;
        }

        var gamepads = Gamepad.all;

        int strongestDeviceId = -1;
        float strongestHold = 0f;

        for (int i = 0; i < gamepads.Count; i++)
        {
            Gamepad gamepad = gamepads[i];
            if (gamepad == null) continue;

            int deviceId = gamepad.deviceId;

            if (!returnHoldTimesByDevice.ContainsKey(deviceId))
            {
                returnHoldTimesByDevice.Add(deviceId, 0f);
            }

            if (gamepad.buttonNorth.isPressed)
            {
                returnHoldTimesByDevice[deviceId] +=
                    Time.unscaledDeltaTime;

                float held =
                    returnHoldTimesByDevice[deviceId];

                if (held > strongestHold)
                {
                    strongestHold = held;
                    strongestDeviceId = deviceId;
                }

                if (held >= returnToMenuHoldSeconds)
                {
                    returnHoldingGamepadDeviceId = deviceId;
                    returnHoldingSeconds = held;

                    LoadMainMenu();
                    return;
                }
            }
            else
            {
                // Continuous hold from one controller is required.
                returnHoldTimesByDevice[deviceId] = 0f;
            }
        }

        returnHoldingGamepadDeviceId =
            strongestDeviceId;

        returnHoldingSeconds =
            strongestHold;
    }

    private void LoadMainMenu()
    {
        if (sceneLoadRequested) return;

        if (string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            Debug.LogError(
                "[GameplayDebugger] Main Menu Scene Name is empty.",
                this
            );
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError(
                $"[GameplayDebugger] Main menu scene '{mainMenuSceneName}' cannot be loaded. " +
                "Check Build Settings / Build Profile.",
                this
            );
            return;
        }

        sceneLoadRequested = true;
        Time.timeScale = 1f;

        // Returning to Main Menu ends the current match session.
        // GMode should persist across Tutorial -> Gameplay, but not across
        // Gameplay -> Main Menu -> a new mode selection.
        GMode.DestroyPersistentInstance();

        Debug.Log(
            $"[GameplayDebugger] Controller held Y for {returnToMenuHoldSeconds:0.##}s. " +
            $"Loading '{mainMenuSceneName}'.",
            this
        );

        SceneManager.LoadScene(
            mainMenuSceneName,
            LoadSceneMode.Single
        );
    }

    private void ResetReturnToMenuProgress()
    {
        returnHoldTimesByDevice.Clear();
        returnHoldingGamepadDeviceId = -1;
        returnHoldingSeconds = 0f;
    }

    #endregion

    #region References

    private void ResolveReferences()
    {
        if (playerInputManager == null)
        {
            playerInputManager =
                FindFirstObjectByType<PlayerInputManager>();
        }
    }

    #endregion
}
