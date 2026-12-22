using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// MarmartFX boost trail: two glowing lines in the player's colour while speeding up. Also starts the
/// other runtime effects (store lighting, cart juice, loot bubbles) and holds the shared star burst.
/// Runtime only: listens to CartControlScript.OnSpeedupHeld and adds its own child objects; no game
/// script, prefab or material asset is modified. Settings live in a MarmartFXVFXSettings asset.
/// </summary>
[DisallowMultipleComponent]
public class MarmartFXPlayerFX : MonoBehaviour
{
    public MarmartFXVFXSettings settings;
    public Shader additiveShader;

    const string CopyPrefix = "MFX_";
    static Shader s_Additive;
    static Material s_StarMat;
    static readonly int ID_BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int ID_Shape = Shader.PropertyToID("_Shape");
    static readonly int ID_Softness = Shader.PropertyToID("_Softness");

    class PlayerState
    {
        public int id;
        public SnakeCartManager snake;
        public GameObject leader;
        public CartControlScript ctrl;
        public System.Action<bool> speedHandler;
        public bool speedHeld;
        public readonly List<TrailRenderer> trails = new List<TrailRenderer>();
        public Material trailMat;
    }

    readonly Dictionary<SnakeCartManager, PlayerState> m_Players = new Dictionary<SnakeCartManager, PlayerState>();
    float m_NextScan;

    void Awake()
    {
        if (additiveShader == null) additiveShader = Shader.Find("MarmartFX/VFX/Additive");
        s_Additive = additiveShader;
    }

    void OnDestroy()
    {
        foreach (var p in m_Players.Values)
        {
            if (p.ctrl != null && p.speedHandler != null) p.ctrl.OnSpeedupHeld -= p.speedHandler;
            ClearTrails(p);
        }
        m_Players.Clear();
    }

    void Start()
    {
        if (settings != null) MarmartFXDebugLog.Enabled = settings.debugLog;
        MarmartFXStoreLighting.Bootstrap(this);
        MarmartFXCartJuice.Bootstrap();
        MarmartFXLootBubble.Bootstrap();
        MarmartFXDebugLog.Write($"PlayerFX start: settings={(settings != null)} additive={(additiveShader != null)}");
    }

    void Update()
    {
        if (settings == null) return;
        MarmartFXDebugLog.Enabled = settings.debugLog;
        if (Time.unscaledTime >= m_NextScan)
        {
            m_NextScan = Time.unscaledTime + 1f;
            Scan();
        }
        foreach (var p in m_Players.Values)
            if (p.leader != null) UpdateTrail(p);
    }

    // ------------------------------------------------------------------
    // Player discovery
    // ------------------------------------------------------------------

    void Scan()
    {
        foreach (var snake in FindObjectsByType<SnakeCartManager>(FindObjectsSortMode.None))
        {
            var body = snake.GetSnakeBody();
            GameObject leader = body != null && body.Count > 0 ? body[0] : null;
            if (!m_Players.TryGetValue(snake, out var p))
            {
                p = new PlayerState { snake = snake, id = snake.GetPlayerId() };
                m_Players[snake] = p;
            }
            if (leader == p.leader) continue;

            ClearTrails(p);
            if (p.ctrl != null && p.speedHandler != null) p.ctrl.OnSpeedupHeld -= p.speedHandler;
            p.speedHeld = false;
            p.leader = leader;
            p.ctrl = leader != null ? leader.GetComponentInChildren<CartControlScript>(true) : null;
            if (p.ctrl == null) continue;

            var state = p;
            p.speedHandler = held =>
            {
                if (held != state.speedHeld) MarmartFXDebugLog.Write($"P{state.id} speedup {(held ? "ON" : "off")}");
                state.speedHeld = held;
            };
            p.ctrl.OnSpeedupHeld += p.speedHandler;
        }
    }

    // ------------------------------------------------------------------
    // Boost trail
    // ------------------------------------------------------------------

    bool IsBoosting(PlayerState p)
    {
        if (p.ctrl == null) return false;
        return p.speedHeld || (settings.trail.includeColaBoost && p.ctrl.IsColaMentosBoostActive);
    }

    void UpdateTrail(PlayerState p)
    {
        var s = settings.trail;
        if (!s.enabled) { ClearTrails(p); return; }
        if (p.trails.Count == 0) BuildTrails(p);

        bool boosting = IsBoosting(p);
        Color c = settings.PlayerColor(p.id);
        p.trailMat.SetColor(ID_BaseColor, new Color(c.r * s.intensity, c.g * s.intensity, c.b * s.intensity, 1f));
        for (int i = 0; i < p.trails.Count; i++)
        {
            var t = p.trails[i];
            if (t == null) continue;
            t.emitting = boosting;
            t.time = s.time;
            t.widthMultiplier = s.width;
            float side = i == 0 ? -1f : 1f;
            t.transform.localPosition = new Vector3(side * s.sideSpacing * 0.5f, s.heightOffset, -s.backOffset);
        }
    }

    void ClearTrails(PlayerState p)
    {
        foreach (var t in p.trails) if (t != null) Destroy(t.gameObject);
        p.trails.Clear();
    }

    void BuildTrails(PlayerState p)
    {
        var s = settings.trail;
        if (p.trailMat == null)
        {
            p.trailMat = new Material(additiveShader) { name = "MFX Trail P" + p.id };
            p.trailMat.SetFloat(ID_Shape, 0f);
            p.trailMat.SetFloat(ID_Softness, 0.85f);
        }

        for (int i = 0; i < 2; i++)
        {
            var go = new GameObject($"{CopyPrefix}Trail {i}");
            go.transform.SetParent(p.leader.transform, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // lies flat on the floor
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = p.trailMat;
            tr.time = s.time;
            tr.minVertexDistance = 0.08f;
            tr.emitting = false;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.alignment = LineAlignment.TransformZ;
            tr.textureMode = LineTextureMode.Stretch;
            tr.numCapVertices = 2;
            // Narrow at the cart, widest a little behind it, then tapering off.
            tr.widthCurve = new AnimationCurve(new Keyframe(0f, s.headWidth), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.15f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            p.trails.Add(tr);
        }
    }

    // ------------------------------------------------------------------
    // Shared helpers
    // ------------------------------------------------------------------

    /// <summary>One-shot burst of little stars (used by the shelf hit).</summary>
    public static void SpawnBurst(Vector3 pos, Color hdrColor, int count, float speed, float size)
    {
        if (s_Additive == null) s_Additive = Shader.Find("MarmartFX/VFX/Additive");
        if (s_Additive == null) return;
        if (s_StarMat == null)
        {
            s_StarMat = new Material(s_Additive) { name = "MFX Star" };
            s_StarMat.SetFloat(ID_Shape, 3f);
            s_StarMat.SetColor(ID_BaseColor, Color.white);
        }

        var go = new GameObject($"{CopyPrefix}Burst");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = hdrColor;
        main.gravityModifier = 0.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.maxParticles = Mathf.Max(count, 1);
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(count, 1)) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.25f;
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = s_StarMat;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }
}
