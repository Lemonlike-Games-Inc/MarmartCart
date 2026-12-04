using UnityEngine;

/// Put this on any Light (or name the light "Special...") to make it a MarmartFX special light:
/// it is not switched off by the store lighting and, in "lamps as mask" mode, it glows in its own
/// colour on top of the darkened store instead of being darkened with it.
[RequireComponent(typeof(Light))]
public class MarmartFXSpecialLight : MonoBehaviour
{
    public enum Pattern { Steady, Pulse, Flicker }
    public Pattern pattern = Pattern.Steady;
    [Tooltip("Pulse / flicker speed.")]
    public float speed = 1.5f;
    [Range(0, 1)] public float depth = 0.5f;

    /// Set by MarmartFXStoreLighting from the "闪烁的灯" toggle; false turns Flicker into Steady.
    public static bool AllowFlicker = true;

    float m_Seed;
    void Awake() { m_Seed = Random.value * 100f; }

    public float CurrentMultiplier()
    {
        float t = Time.time * speed;
        switch (pattern)
        {
            case Pattern.Pulse: return 1f - depth * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f + m_Seed));
            case Pattern.Flicker: if (!AllowFlicker) return 1f; return Mathf.PerlinNoise(t * 8f, m_Seed) > 0.35f ? 1f : 1f - depth;
            default: return 1f;
        }
    }
}
