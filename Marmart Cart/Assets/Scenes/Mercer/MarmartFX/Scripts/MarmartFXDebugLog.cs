using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Optional Play-mode log for MarmartFX (MarmartFX messages, warnings, errors), written to
/// Assets/Scenes/Mercer/MarmartFX/Logs/runtime_log.txt. Off unless "Debug Log" is ticked in the
/// 特效面板 (MarmartFXVFXSettings.debugLog). Editor only; does nothing in builds.
/// </summary>
public static class MarmartFXDebugLog
{
    const string LogPath = "Assets/Scenes/Mercer/MarmartFX/Logs/runtime_log.txt";

    /// Driven by MarmartFXPlayerFX from the settings asset.
    public static bool Enabled
    {
        get => s_Enabled;
        set
        {
#if UNITY_EDITOR
            if (value == s_Enabled) return;
            s_Enabled = value;
            if (value) Open(); else Close();
#endif
        }
    }

    static bool s_Enabled;
    static StringBuilder s_Buffer;
    static float s_LastFlush;

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Close(); s_Enabled = false; }

    static void Open()
    {
        if (s_Buffer != null) return;
        s_Buffer = new StringBuilder();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            File.WriteAllText(LogPath, $"=== Play started {System.DateTime.Now} ===\n");
        }
        catch { }
        Application.logMessageReceived += OnLog;
        Application.quitting += Flush;
    }

    static void Close()
    {
        if (s_Buffer == null) return;
        Flush();
        Application.logMessageReceived -= OnLog;
        Application.quitting -= Flush;
        s_Buffer = null;
    }
#endif

    public static void Write(string msg)
    {
#if UNITY_EDITOR
        if (!s_Enabled || s_Buffer == null) return;
        s_Buffer.Append($"[{Time.time:0.00}] {msg}\n");
        if (Time.realtimeSinceStartup - s_LastFlush > 1f) Flush();
#endif
    }

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Log && !condition.Contains("MarmartFX")) return;
        string st = type == LogType.Exception || type == LogType.Error ? "\n" + stackTrace : "";
        Write($"{type}: {condition}{st}");
    }

    static void Flush()
    {
        if (s_Buffer == null || s_Buffer.Length == 0) return;
        try { File.AppendAllText(LogPath, s_Buffer.ToString()); } catch { }
        s_Buffer.Clear();
        s_LastFlush = Time.realtimeSinceStartup;
    }
}
