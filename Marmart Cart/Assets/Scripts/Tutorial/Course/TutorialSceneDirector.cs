using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// One per tutorial scene. Gives each TutorialCourse its player's chain and
/// start spot before the carts spawn, then begins the courses once they have.
/// It also ends the tutorial: once every player waits in their last section
/// it counts down and loads the match, and staff can skip with a key.
/// The tutorial scene has no MatchFlowDirector and no GameTimeManager.
/// See Docs/Design/onboarding-tutorial.md.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialSceneDirector : MonoBehaviour
{
    [Tooltip("Empty: every active TutorialCourse in the scene.")]
    [SerializeField] private TutorialCourse[] courses;

    [Header("Ending")]
    [Tooltip("Scene loaded when the tutorial ends (Round 1). It must be in the build's scene list.")]
    [SerializeField] private string nextSceneName = "Gameplay Scene 2P";

    [Tooltip(
        "Once every player is in their last section with the guidebook closed, this countdown runs, " +
        "then the next scene loads.")]
    [Min(0f)]
    [SerializeField] private float startCountdownSeconds = 5f;

    [Header("Staff Keys")]
    [Tooltip("On: F3 ends the tutorial now and loads the next scene, F4 goes back to the main menu.")]
    [SerializeField] private bool staffKeys = true;

    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Testing")]
    [Tooltip(
        "Section every course starts at, counted from 0 in course order (0 = Welcome = the normal start). " +
        "Players spawn at that section's StartSpot; earlier sections count as done. Set it back to 0 before a build.")]
    [Min(0)]
    [SerializeField] private int debugStartSection;

    private bool loading;

    /// <summary>True while the end countdown runs: every player is waiting.</summary>
    public bool IsCountingDown { get; private set; }

    public float CountdownSecondsLeft { get; private set; }
    public float StartCountdownSeconds => startCountdownSeconds;

    private void Awake()
    {
        if (courses == null || courses.Length == 0)
            courses = FindObjectsByType<TutorialCourse>(FindObjectsSortMode.None);

        // Active chains only: the scene also keeps inactive reference copies.
        SnakeCartManager[] chains = FindObjectsByType<SnakeCartManager>(FindObjectsSortMode.None);

        for (int i = 0; i < courses.Length; i++)
        {
            TutorialCourse course = courses[i];
            if (course == null) continue;

            SnakeCartManager chain = FindChain(chains, course.PlayerIndex);

            if (chain == null)
            {
                Debug.LogWarning($"[Tutorial] No active chain for P{course.PlayerIndex}. Its course will not run.", course);
                continue;
            }

            course.Bind(chain, debugStartSection);
        }

        Debug.Log($"[Tutorial] Director ready: {courses.Length} course(s), {chains.Length} active chain(s).", this);

        if (debugStartSection > 0)
            Debug.LogWarning($"[Tutorial] Test run: every course starts at section {debugStartSection}. Set Debug Start Section to 0 before a build.", this);
    }

    // The leading carts spawn in the chains' Start, and Debug Starting Samples
    // are given there too. One frame later both have happened.
    private IEnumerator Start()
    {
        yield return null;

        for (int i = 0; i < courses.Length; i++)
        {
            if (courses[i] != null) courses[i].Begin(debugStartSection);
        }
    }

    private void Update()
    {
        if (loading) return;

        if (staffKeys && Keyboard.current != null)
        {
            if (Keyboard.current.f3Key.wasPressedThisFrame)
            {
                Load(nextSceneName, "staff skip (F3)");
                return;
            }

            if (Keyboard.current.f4Key.wasPressedThisFrame)
            {
                Load(mainMenuSceneName, "staff key (F4)");
                return;
            }
        }

        if (!IsCountingDown)
        {
            if (!EveryPlayerIsWaiting()) return;

            IsCountingDown = true;
            CountdownSecondsLeft = startCountdownSeconds;
            Debug.Log($"[Tutorial] Every player is waiting. '{nextSceneName}' loads in {startCountdownSeconds:F0} s.", this);
        }

        CountdownSecondsLeft -= Time.deltaTime;
        if (CountdownSecondsLeft <= 0f) Load(nextSceneName, "tutorial complete");
    }

    // Waiting: the course's last section has started and its guidebook is closed.
    // Courses without a player are not counted; with no course at all nobody is waiting.
    private bool EveryPlayerIsWaiting()
    {
        int players = 0;

        for (int i = 0; i < courses.Length; i++)
        {
            TutorialCourse course = courses[i];
            if (course == null || course.Chain == null) continue;

            players++;

            if (!course.IsRunning || course.IsReading) return false;
            if (course.SectionCount == 0 || course.LastStartedSection != course.GetSection(course.SectionCount - 1)) return false;
        }

        return players > 0;
    }

    private void Load(string sceneName, string reason)
    {
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"[Tutorial] Cannot load '{sceneName}' ({reason}). Check the name and the build's scene list.",
                this);

            // Do not try again every frame.
            IsCountingDown = false;
            staffKeys = false;
            enabled = false;
            return;
        }

        loading = true;

        // timeScale survives a scene load.
        Time.timeScale = 1f;

        Debug.Log($"[Tutorial] Loading '{sceneName}': {reason}.", this);
        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }

    private static SnakeCartManager FindChain(SnakeCartManager[] chains, int playerIndex)
    {
        for (int i = 0; i < chains.Length; i++)
        {
            if (chains[i] != null && chains[i].GetPlayerId() == playerIndex) return chains[i];
        }

        return null;
    }
}
