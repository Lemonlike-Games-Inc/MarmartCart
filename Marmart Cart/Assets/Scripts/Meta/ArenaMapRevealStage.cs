using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Pre-Round Stage: the arena map reveal. One player's camera fills the whole
/// screen, sits on the overview centre and zooms out, so all players read the
/// map together while its labels and the player markers pop in
/// (PreRoundMapLabelRenderer). When the time is up it cuts straight back to the
/// normal split screen with every camera on its cart, and the pre-round goes on
/// to the Round title and the countdown.
///
/// Presentation only. Real time, because the world is frozen during the
/// pre-round. To switch the reveal off, disable this component.
/// </summary>
[DisallowMultipleComponent]
public sealed class ArenaMapRevealStage : PreRoundStage
{
    // The cameras are normally configured before the pre-round starts. If they are not, the stage is skipped.
    private const float CameraWaitSeconds = 2f;

    [Header("References")]
    [Tooltip("Draws the map labels and switches on the player markers. Auto-found if left empty.")]
    [SerializeField] private PreRoundMapLabelRenderer mapLabels;

    [Tooltip("The point the camera sits on. Empty = it stays on the player's cart and only zooms out.")]
    [SerializeField] private Transform overviewCenter;

    [Header("View")]
    [Tooltip("The player whose camera shows the map on the whole screen.")]
    [Range(1, CameraManager.MaxPlayers)]
    [SerializeField] private int viewPlayerIndex = 1;

    [Tooltip("Camera size during the reveal. The normal size is about 30 in 2P and 20 in 4P.")]
    [Min(1f)]
    [SerializeField] private float overviewSize = 75f;

    [Header("Timing")]
    [Tooltip("Real-time seconds the map stays up before the cut to the split screen. The label times are on the Pre Round Map Label Renderer.")]
    [Min(0.1f)]
    [SerializeField] private float revealSeconds = 9f;

    [Tooltip("Off = only before Round 1.")]
    [SerializeField] private bool beforeEveryRound;

    [Header("Debug")]
    [Tooltip("Testing: go straight to the Round title and countdown. Works only in the Editor, so a build always shows the reveal.")]
    [SerializeField] private bool debugSkipReveal;

    private bool running;
    private bool showing;
    private bool finished;
    private bool focusHeld;
    private int round;
    private int shownPlayerIndex;
    private float waitDeadline;
    private float endTime;
    private CameraZoomHandle zoomHandle;

    public override bool ShadesViews => false;

    public override bool IsFinished => finished;

    public override bool RunsBeforeRound(int round) =>
        !(debugSkipReveal && Application.isEditor) && (beforeEveryRound || round == 1);

    #region Unity

    private void Awake()
    {
        if (mapLabels == null)
            mapLabels = FindFirstObjectByType<PreRoundMapLabelRenderer>();
    }

    private void OnDisable()
    {
        Restore();
        running = false;
        finished = true;
    }

    private void Update()
    {
        if (!running) return;

        if (!showing)
        {
            if (TryShow() || Time.unscaledTime < waitDeadline) return;

            Debug.LogWarning("[Meta] Arena map reveal skipped: the player cameras are not configured.", this);
            Finish();
            return;
        }

        if (Time.unscaledTime >= endTime) Finish();
    }

    #endregion

    #region Stage

    public override void Begin(int round)
    {
        Restore();

        this.round = round;
        running = true;
        finished = false;
        waitDeadline = Time.unscaledTime + CameraWaitSeconds;

        TryShow();
    }

    public override void Cancel()
    {
        Restore();
        running = false;
        finished = true;
    }

    private void Finish()
    {
        bool wasShowing = showing;

        Restore();
        running = false;
        finished = true;

        if (wasShowing) Debug.Log($"[Meta] Arena map reveal ended | Round {round}", this);
    }

    #endregion

    #region View

    private bool TryShow()
    {
        CameraManager cameras = CameraManager.Instance;
        int playerCount = cameras != null ? cameras.ConfiguredPlayerCount : 0;

        if (playerCount <= 0) return false;

        int playerIndex = Mathf.Clamp(viewPlayerIndex, 1, playerCount);
        CinemachineCamera followCamera = cameras.GetCinemachineCamera(playerIndex);
        float normalSize = followCamera != null ? followCamera.Lens.OrthographicSize : overviewSize;

        cameras.SetSingleView(playerIndex);
        zoomHandle = cameras.AddZoomOffset(playerIndex, Mathf.Max(0f, overviewSize - normalSize));

        if (overviewCenter != null)
        {
            cameras.SetFocusOverride(playerIndex, overviewCenter);
            focusHeld = true;
        }

        // Hard cut: the camera is on the centre on the first frame, with no follow smoothing.
        cameras.SnapCamera(playerIndex);

        if (mapLabels != null) mapLabels.Play();

        shownPlayerIndex = playerIndex;
        showing = true;
        endTime = Time.unscaledTime + revealSeconds;

        Debug.Log($"[Meta] Arena map reveal started | Round {round} | Player {playerIndex}'s camera, {revealSeconds:0.#} s", this);
        return true;
    }

    // Back to the split screen with the camera on its cart, at once. Safe to call when nothing is shown.
    private void Restore()
    {
        if (!showing) return;

        showing = false;

        if (mapLabels != null) mapLabels.Stop();

        CameraManager cameras = CameraManager.Instance;

        if (cameras != null)
        {
            cameras.RemoveZoomOffset(zoomHandle);

            if (focusHeld) cameras.ClearFocusOverride(shownPlayerIndex);

            cameras.SnapCamera(shownPlayerIndex);
            cameras.ClearSingleView();
        }

        zoomHandle = null;
        focusHeld = false;
    }

    #endregion
}
