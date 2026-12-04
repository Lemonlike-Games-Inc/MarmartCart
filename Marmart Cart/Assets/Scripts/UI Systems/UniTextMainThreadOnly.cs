using LightSide;
using UnityEngine;

/// <summary>
/// Keeps UniText's text pipeline on the main thread for the whole game.
///
/// Workaround for UniText 3.5.12: when two or more texts are dirty in the same
/// frame it parses them on worker threads. A Reveal style then adds and removes
/// its per-frame callback in CoreLoop.Updating from those threads, and that list
/// is not thread-safe. One label loses its callback and its letter animation
/// freezes half way (seen on the session shoutout, one random player), or the
/// package throws IndexOutOfRangeException in Phase.Add / Phase.Remove.
///
/// The game only has a few short labels, so the main thread is enough.
/// Remove this once the package subscribes on the main thread.
/// </summary>
public static class UniTextMainThreadOnly
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        UniTextBase.UseParallel = false;
        Debug.Log("[UI] UniText threading is off: texts are built on the main thread.");
    }
}
