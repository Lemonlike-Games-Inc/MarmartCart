using System.Collections;
using UnityEngine;

/// <summary>
/// One per tutorial scene. Gives each TutorialCourse its player's chain and
/// start spot before the carts spawn, then begins the courses once they have.
/// The tutorial scene has no MatchFlowDirector and no GameTimeManager.
/// See Docs/Design/onboarding-tutorial.md.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialSceneDirector : MonoBehaviour
{
    [Tooltip("Empty: every active TutorialCourse in the scene.")]
    [SerializeField] private TutorialCourse[] courses;

    [Header("Testing")]
    [Tooltip(
        "Section every course starts at, counted from 0 in course order (0 = Welcome = the normal start). " +
        "Players spawn at that section's StartSpot; earlier sections count as done. Set it back to 0 before a build.")]
    [Min(0)]
    [SerializeField] private int debugStartSection;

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

    private static SnakeCartManager FindChain(SnakeCartManager[] chains, int playerIndex)
    {
        for (int i = 0; i < chains.Length; i++)
        {
            if (chains[i] != null && chains[i].GetPlayerId() == playerIndex) return chains[i];
        }

        return null;
    }
}
