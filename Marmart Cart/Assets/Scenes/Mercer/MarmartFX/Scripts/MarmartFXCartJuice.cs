using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// MarmartFX cart "juice" (runtime only, nothing in the scene is modified):
///  - cart vs cart collision: star burst + shock ring at the contact, camera shake for both players
///  - boost: burst at the rear wheels when it starts, sparks from the rear wheels while held
///  - boost camera: zoom-out + a punch of shake, light rumble while boosting
///  - drift: white sparks from the two rear wheels, in the level colour once a burst level is reached,
///    a pop at each new level, and a star burst + coloured sparks during the drift burst
/// The zoom goes through CameraManager, so the HUD is placed with the zoom already in. The shake only
/// offsets a camera for the frame it renders (beginCameraRendering → endCameraRendering).
public class MarmartFXCartJuice : MonoBehaviour
{
    public MarmartFXVFXSettings settings;
    public Shader additiveShader;

    MarmartFXVFXSettings.JuiceSettings S => settings.juice;

    static readonly int ID_BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int ID_Shape = Shader.PropertyToID("_Shape");
    static readonly int ID_DstBlend = Shader.PropertyToID("_DstBlend");

    class Player
    {
        public SnakeCartManager snake;
        public int id;
        public GameObject leader;
        public CartControlScript ctrl;
        public CartDriftController drift;
        public Rigidbody rb;
        public Camera cam;
        public float trauma;          // 0..1, shake = trauma^2
        public float fovK;            // 0..1 boost zoom blend
        public CameraZoomHandle zoom;
        public bool boosting;
        public LeadingCartFeedbackRelay relay;
        public System.Action<int> levelHandler;
        public System.Action<int> burstHandler;
        public int burstLevel;        // level of the running drift burst
        public ParticleSystem[] boostSparks;
        public ParticleSystem[] driftSparks;
        public ParticleSystemRenderer[] driftRenderers;
        public bool driftSolid;       // sparks use the solid (level colour) material
        public ParticleSystem popStars, popRings;
        public Transform[] rearWheels;
        public Vector3 rearLocal;     // tail position in leader space (fallback)
        public float halfWidth;
        public float seed;
        public System.Action followerHandler;
        public int lastFollowers;
        public readonly List<GameObject> lastBody = new List<GameObject>();
        public readonly List<Vector3> lastBodyPos = new List<Vector3>();
        public float hitFlash;        // 0..1 screen flash after losing carts
        public float hitBlur;         // radial blur punch after losing carts
    }

    readonly Dictionary<SnakeCartManager, Player> m_Players = new Dictionary<SnakeCartManager, Player>();
    readonly Dictionary<Transform, Player> m_BodyOwner = new Dictionary<Transform, Player>();
    readonly Dictionary<Camera, Player> m_CamPlayer = new Dictionary<Camera, Player>();
    readonly Dictionary<long, float> m_PairTime = new Dictionary<long, float>();
    float m_NextScan;
    Material m_StarMat, m_DotMat, m_RingMat;
    Material m_LevelStarMat, m_LevelDotMat, m_LevelRingMat;

    // per-render camera override bookkeeping
    Camera m_OverCam; Vector3 m_SavedPos; Quaternion m_SavedRot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Bootstrap()
    {
        if (FindAnyObjectByType<MarmartFXCartJuice>() != null) return;
        var fx = FindAnyObjectByType<MarmartFXPlayerFX>();
        if (fx == null || fx.settings == null) return;
        var go = new GameObject("MarmartFX Cart Juice");
        var j = go.AddComponent<MarmartFXCartJuice>();
        j.settings = fx.settings;
        j.additiveShader = fx.additiveShader;
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += BeginCam;
        RenderPipelineManager.endCameraRendering += EndCam;
    }

    void OnDisable()
    {
        MarmartFXPostFXFeature.SpeedBlur.Clear();
        MarmartFXPostFXFeature.HitFlash.Clear();
        foreach (var p in m_Players.Values)
        {
            if (p.snake != null && p.followerHandler != null) p.snake.OnOwnedFollowersChanged -= p.followerHandler;
            UnhookRelay(p);
            SetZoom(p, 0f);
        }
        RenderPipelineManager.beginCameraRendering -= BeginCam;
        RenderPipelineManager.endCameraRendering -= EndCam;
        RestoreCam();
    }

    // ------------------------------------------------------------------ materials

    // Solid = keeps its colour on a bright floor instead of glowing towards white (drift level colours).
    Material Mat(ref Material m, float shape, string name, bool solid = false)
    {
        if (m != null) return m;
        if (additiveShader == null) additiveShader = Shader.Find("MarmartFX/VFX/Additive");
        if (additiveShader == null) return null;
        m = new Material(additiveShader) { name = name };
        m.SetFloat(ID_Shape, shape);
        m.SetColor(ID_BaseColor, Color.white);
        if (solid) m.SetFloat(ID_DstBlend, (float)BlendMode.OneMinusSrcAlpha);
        return m;
    }
    Material StarMat => Mat(ref m_StarMat, 3f, "MFX Juice Star");
    Material DotMat => Mat(ref m_DotMat, 1f, "MFX Juice Spark");
    Material RingMat => Mat(ref m_RingMat, 2f, "MFX Juice Ring");
    Material LevelStarMat => Mat(ref m_LevelStarMat, 3f, "MFX Drift Level Star", true);
    Material LevelDotMat => Mat(ref m_LevelDotMat, 1f, "MFX Drift Level Spark", true);
    Material LevelRingMat => Mat(ref m_LevelRingMat, 2f, "MFX Drift Level Ring", true);

    static Color Hdr(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

    // ------------------------------------------------------------------ scan

    void Update()
    {
        if (settings == null) return;
        if (Time.unscaledTime >= m_NextScan) { m_NextScan = Time.unscaledTime + 0.5f; Scan(); }
        float dt = Time.deltaTime;
        foreach (var p in m_Players.Values)
        {
            if (p.leader == null) continue;
            UpdateBoost(p, dt);
            UpdateDrift(p, dt);
            p.trauma = Mathf.Max(0f, p.trauma - S.shakeDecay * dt);
            p.hitFlash = Mathf.Max(0f, p.hitFlash - dt / Mathf.Max(0.05f, S.lossFlashTime));
            p.hitBlur = Mathf.Max(0f, p.hitBlur - dt * 4f);
            WriteScreenFx(p);
            SnapshotBody(p);
        }
    }

    void Scan()
    {
        m_BodyOwner.Clear();
        foreach (var snake in FindObjectsByType<SnakeCartManager>(FindObjectsSortMode.None))
        {
            if (!m_Players.TryGetValue(snake, out var p))
            {
                p = new Player { snake = snake, id = snake.GetPlayerId(), seed = Random.value * 100f };
                var pp = p;
                p.lastFollowers = snake.GetOwnedFollowerCount();
                p.followerHandler = () => OnFollowersChanged(pp);
                snake.OnOwnedFollowersChanged += p.followerHandler;
                p.levelHandler = level => OnDriftLevel(pp, level);
                p.burstHandler = level => OnDriftBurst(pp, level);
                m_Players[snake] = p;
            }
            var body = snake.GetSnakeBody();
            if (body != null) foreach (var b in body) if (b != null) m_BodyOwner[b.transform] = p;
            GameObject leader = body != null && body.Count > 0 ? body[0] : null;
            if (leader != p.leader) SetupLeader(p, leader);
            if (p.cam == null) FindCamera(p);
        }
    }

    void SetupLeader(Player p, GameObject leader)
    {
        if (p.boostSparks != null) foreach (var b in p.boostSparks) if (b != null) Destroy(b.gameObject);
        if (p.driftSparks != null) foreach (var d in p.driftSparks) if (d != null) Destroy(d.gameObject);
        if (p.popStars != null) Destroy(p.popStars.gameObject);
        if (p.popRings != null) Destroy(p.popRings.gameObject);
        UnhookRelay(p);
        p.fovK = 0f;
        SetZoom(p, 0f);
        p.leader = leader;
        p.ctrl = null; p.drift = null; p.rb = null; p.rearWheels = null;
        if (leader == null) return;
        p.relay = Find<LeadingCartFeedbackRelay>(leader);
        if (p.relay != null)
        {
            p.relay.DriftLevelReached += p.levelHandler;
            p.relay.DriftBurstStarted += p.burstHandler;
            if (p.relay.RearLeftWheel != null && p.relay.RearRightWheel != null)
                p.rearWheels = new[] { p.relay.RearLeftWheel, p.relay.RearRightWheel };
        }
        p.ctrl = Find<CartControlScript>(leader);
        p.drift = Find<CartDriftController>(leader);
        p.rb = Find<Rigidbody>(leader);
        if (p.rb != null)
        {
            var tap = p.rb.GetComponent<MarmartFXCollisionTap>();
            if (tap == null) tap = p.rb.gameObject.AddComponent<MarmartFXCollisionTap>();
            tap.juice = this;
        }

        // Tail and wheel positions in leader space from the cart's renderer bounds.
        var lt = leader.transform;
        bool first = true; Bounds lb = default;
        foreach (var r in leader.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (r.name.StartsWith("MFX_")) continue;
            var wb = r.bounds;
            for (int c = 0; c < 8; c++)
            {
                var corner = wb.center + Vector3.Scale(wb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                var lp = lt.InverseTransformPoint(corner);
                if (first) { lb = new Bounds(lp, Vector3.zero); first = false; } else lb.Encapsulate(lp);
            }
        }
        p.rearLocal = first ? new Vector3(0f, 0.2f, -1f) : new Vector3(lb.center.x, lb.min.y + 0.15f, lb.min.z);
        p.halfWidth = first ? 0.5f : lb.extents.x * 0.8f;

        p.boostSparks = new ParticleSystem[2];
        for (int i = 0; i < 2; i++) p.boostSparks[i] = MakeEmitter(lt, $"MFX_BoostSparks{i}", DotMat, true);
        p.driftSparks = new ParticleSystem[2];
        p.driftRenderers = new ParticleSystemRenderer[2];
        p.driftSolid = false;
        for (int i = 0; i < 2; i++)
        {
            p.driftSparks[i] = MakeEmitter(lt, $"MFX_DriftSparks{i}", DotMat, true);
            p.driftRenderers[i] = p.driftSparks[i].GetComponent<ParticleSystemRenderer>();
        }
        p.popStars = MakePopEmitter(lt, "MFX_DriftPopStars", LevelStarMat, false);
        p.popRings = MakePopEmitter(lt, "MFX_DriftPopRings", LevelRingMat, true);
        MarmartFXDebugLog.Write($"CartJuice P{p.id}: leader={leader.name} rb={(p.rb != null)} drift={(p.drift != null)} wheels={(p.rearWheels != null ? p.rearWheels.Length : 0)} tail={p.rearLocal}");
    }

    static T Find<T>(GameObject go) where T : Component
    {
        var c = go.GetComponentInChildren<T>(true);
        if (c == null) c = go.GetComponentInParent<T>();
        return c;
    }

    void UnhookRelay(Player p)
    {
        if (p.relay != null)
        {
            p.relay.DriftLevelReached -= p.levelHandler;
            p.relay.DriftBurstStarted -= p.burstHandler;
        }
        p.relay = null;
        p.burstLevel = 0;
    }

    void FindCamera(Player p)
    {
        foreach (var pcm in FindObjectsByType<PlayerCameraManager>(FindObjectsSortMode.None))
        {
            if (pcm.PlayerIndex != p.id) continue;
            var cam = Find<Camera>(pcm.gameObject);
            if (cam != null) { p.cam = cam; break; }
        }
        if (p.cam == null)
        {
            // Fallback: split-screen order P1 top-left, P2 top-right, P3 bottom-left, P4 bottom-right.
            var cams = new List<Camera>();
            foreach (var c in Camera.allCameras) if (c.rect.width < 0.99f || c.rect.height < 0.99f) cams.Add(c);
            cams.Sort((a, b) =>
            {
                int y = -a.rect.y.CompareTo(b.rect.y);
                return y != 0 ? y : a.rect.x.CompareTo(b.rect.x);
            });
            if (p.id - 1 >= 0 && p.id - 1 < cams.Count) p.cam = cams[p.id - 1];
            if (cams.Count == 0 && Camera.main != null && m_Players.Count == 1) p.cam = Camera.main;
        }
        if (p.cam != null)
        {
            m_CamPlayer[p.cam] = p;
            MarmartFXDebugLog.Write($"CartJuice P{p.id}: camera {p.cam.name} rect={p.cam.rect}");
        }
    }

    ParticleSystem MakeEmitter(Transform parent, string name, Material mat, bool stretch)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        main.startSize = 0.2f;
        main.gravityModifier = 1.2f;
        main.maxParticles = 300;
        var em = ps.emission; em.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 30f;
        shape.radius = 0.05f;
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));
        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = mat;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        if (stretch)
        {
            pr.renderMode = ParticleSystemRenderMode.Stretch;
            pr.velocityScale = 0.06f;
            pr.lengthScale = 1.5f;
        }
        ps.Play();
        return ps;
    }

    // ------------------------------------------------------------------ boost

    void UpdateBoost(Player p, float dt)
    {
        bool boost = p.ctrl != null && (p.ctrl.IsSpeedingUp() || p.ctrl.IsColaMentosBoostActive);
        Color pc = settings.PlayerColor(p.id);
        var lt = p.leader.transform;
        if (boost && !p.boosting)
        {
            if (S.boostFx && S.boostStartBurst > 0)
            {
                for (int i = 0; i < 2; i++)
                {
                    Burst(WheelPos(p, i), Hdr(pc, S.boostIntensity), S.boostStartBurst / 2 + 1, 6f, 0.5f, StarMat, 0.5f);
                    Burst(WheelPos(p, i) + Vector3.up * 0.1f, Hdr(Color.white, 2f), 1, 0f, 1.6f, RingMat, 0f, true);
                }
            }
            if (S.boostCamera) AddTrauma(p, S.boostStartShake);
        }
        p.boosting = boost;
        if (boost && S.boostCamera) p.trauma = Mathf.Max(p.trauma, S.boostHoldShake);
        p.fovK = Mathf.MoveTowards(p.fovK, boost && S.boostCamera ? 1f : 0f, (boost ? S.boostFovIn : S.boostFovOut) * dt);
        SetZoom(p, S.boostFovKick / 60f * Ease(p.fovK));

        if (p.boostSparks != null)
        {
            for (int i = 0; i < 2; i++)
            {
                var ps = p.boostSparks[i];
                if (ps == null) continue;
                ps.transform.position = WheelPos(p, i) + Vector3.up * 0.05f;
                ps.transform.rotation = Quaternion.LookRotation((-lt.forward + Vector3.up * 0.3f).normalized);
                var main = ps.main;
                main.startColor = new ParticleSystem.MinMaxGradient(Hdr(pc, S.boostIntensity), Hdr(Color.Lerp(pc, Color.white, 0.6f), S.boostIntensity));
                main.startSize = new ParticleSystem.MinMaxCurve(S.boostSparkSize * 0.5f, S.boostSparkSize);
                main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
                var em = ps.emission;
                em.rateOverTime = boost && S.boostFx ? S.boostSparkRate * 0.5f : 0f;
            }
        }

    }

    static float Ease(float x) => x * x * (3f - 2f * x);

    // share = how much wider the view gets, as a part of its normal size. 0 = no zoom.
    void SetZoom(Player p, float share)
    {
        var cameras = CameraManager.Instance;
        if (cameras == null) { p.zoom = null; return; }
        if (share <= 0f)
        {
            if (p.zoom != null) cameras.RemoveZoomOffset(p.zoom);
            p.zoom = null;
            return;
        }
        float offset = cameras.GetBaseOrthographicSize(p.id) * share;
        if (p.zoom == null || !p.zoom.IsActive) p.zoom = cameras.AddZoomOffset(p.id, offset);
        else p.zoom.SizeOffset = offset;
    }

    void WriteScreenFx(Player p)
    {
        if (p.cam == null || p.leader == null) return;
        float e = Ease(p.fovK);
        float amt = Mathf.Max(S.boostCamera ? S.boostBlur * e : 0f, S.lossBlur * p.hitBlur);
        if (amt > 0.0005f)
        {
            Vector3 vp = p.cam.WorldToViewportPoint(p.leader.transform.position);
            if (vp.z < 0f) vp = new Vector3(0.5f, 0.5f, 1f);
            float sharp = p.hitBlur > 0.01f ? Mathf.Lerp(S.boostBlurSharpRadius, 0.12f, p.hitBlur) : S.boostBlurSharpRadius;
            MarmartFXPostFXFeature.SpeedBlur[p.cam] = new Vector4(amt, Mathf.Clamp01(vp.x), Mathf.Clamp01(vp.y), sharp);
        }
        else MarmartFXPostFXFeature.SpeedBlur.Remove(p.cam);

        if (p.hitFlash > 0.001f)
        {
            Color c = S.lossFlashColor;
            float f = p.hitFlash * p.hitFlash;
            MarmartFXPostFXFeature.HitFlash[p.cam] = new Vector4(c.r, c.g, c.b, f * S.lossFlashStrength);
        }
        else MarmartFXPostFXFeature.HitFlash.Remove(p.cam);
    }

    void SnapshotBody(Player p)
    {
        p.lastBody.Clear(); p.lastBodyPos.Clear();
        var body = p.snake != null ? p.snake.GetSnakeBody() : null;
        if (body == null) return;
        for (int i = 1; i < body.Count; i++)
            if (body[i] != null) { p.lastBody.Add(body[i]); p.lastBodyPos.Add(body[i].transform.position); }
    }

    void OnFollowersChanged(Player p)
    {
        if (p.snake == null) return;
        int now = p.snake.GetOwnedFollowerCount();
        int lost = p.lastFollowers - now;
        p.lastFollowers = now;
        if (lost <= 0 || p.leader == null) return;

        // SnakeCartManager says why the carts left. Only a real loss (crash or cut) gets the
        // full effect: a debug/tutorial reset gets nothing, a checkout gets a lighter shake only.
        var cause = p.snake.LastFollowerChangeCause;
        if (cause == FollowerChangeCause.Reset) return;
        if (cause == FollowerChangeCause.Checkout)
        {
            p.trauma = Mathf.Max(p.trauma, S.checkoutShake);
            return;
        }
        if (!S.lossFx) return;

        // Which carts fell off: in the last snapshot but no longer in the body.
        var body = p.snake.GetSnakeBody();
        var still = new HashSet<GameObject>();
        if (body != null) foreach (var g in body) if (g != null) still.Add(g);
        Color pc = settings.PlayerColor(p.id);
        int popped = 0;
        for (int i = 0; i < p.lastBody.Count; i++)
        {
            if (p.lastBody[i] != null && still.Contains(p.lastBody[i])) continue;
            Vector3 at = p.lastBody[i] != null ? p.lastBody[i].transform.position : p.lastBodyPos[i];
            Burst(at + Vector3.up * 0.5f, Hdr(pc, 3f), 14, 7f, 0.7f, StarMat, 0.8f);
            Burst(at + Vector3.up * 0.3f, Hdr(Color.white, 2.5f), 1, 0f, 3f, RingMat, 0f, true);
            popped++;
        }

        // The player who lost carts: big hit at their own cart, hard shake, screen flash and blur punch.
        Vector3 lp = p.leader.transform.position + Vector3.up * 0.6f;
        float k = Mathf.Clamp01(0.6f + 0.2f * lost);
        Burst(lp, Hdr(Color.white, 4f), 1, 0f, S.collisionFlashSize * 1.3f * k, StarMat, 0f, true);
        Burst(lp, Hdr(S.lossFlashColor, 3f), Mathf.RoundToInt(30 * k), 13f, 1.2f, StarMat, 0.6f);
        Burst(lp, Hdr(pc, 3f), Mathf.RoundToInt(20 * k), 9f, 0.9f, StarMat, 0.6f);
        Burst(lp, Hdr(Color.white, 2.5f), 1, 0f, S.collisionRingSize * 2.2f, RingMat, 0f, true);
        p.trauma = 1f;
        p.hitFlash = 1f;
        p.hitBlur = 1f;
        MarmartFXDebugLog.Write($"CartJuice P{p.id} lost {lost} carts (popped {popped})");
    }

    Vector3 WheelPos(Player p, int i)
    {
        if (p.rearWheels != null && p.rearWheels[i] != null) return p.rearWheels[i].position;
        return p.leader.transform.TransformPoint(p.rearLocal + Vector3.right * (i == 0 ? -p.halfWidth : p.halfWidth));
    }

    // ------------------------------------------------------------------ drift

    void UpdateDrift(Player p, float dt)
    {
        if (p.driftSparks == null) return;
        bool bursting = p.relay != null && p.relay.IsDriftBursting;
        int level = p.relay == null ? 0 : bursting ? p.burstLevel : p.relay.DriftBurstLevel;
        bool sparking = S.driftSparks && ((p.drift != null && p.drift.IsDrifting) || (bursting && S.driftPops));
        Color c = level > 0 ? S.DriftLevelColor(level) : Color.white;
        float grow = S.DriftLevelScale(level);
        bool solid = level > 0;
        if (p.driftSolid != solid)
        {
            p.driftSolid = solid;
            foreach (var r in p.driftRenderers) if (r != null) r.sharedMaterial = solid ? LevelDotMat : DotMat;
        }
        var lt = p.leader.transform;
        float sign = p.drift != null ? p.drift.DriftSign : 0f;
        for (int i = 0; i < 2; i++)
        {
            var ps = p.driftSparks[i];
            if (ps == null) continue;
            Vector3 pos = WheelPos(p, i);
            ps.transform.position = pos + Vector3.up * 0.05f;
            // Sparks fly backwards and out of the slide, kicked up a little.
            Vector3 dir = -lt.forward + lt.right * (-sign * 0.6f) + Vector3.up * 0.5f;
            ps.transform.rotation = Quaternion.LookRotation(dir.normalized);
            var main = ps.main;
            // Particle colours are 8-bit: anything above 1 clips and turns white, so no brightness here.
            main.startColor = new ParticleSystem.MinMaxGradient(c, Color.Lerp(c, Color.white, 0.3f));
            main.startSize = new ParticleSystem.MinMaxCurve(S.driftSparkSize * 0.5f * grow, S.driftSparkSize * grow);
            main.startSpeed = new ParticleSystem.MinMaxCurve(S.driftSparkSpeed * 0.5f, S.driftSparkSpeed);
            var em = ps.emission;
            em.rateOverTime = sparking ? S.driftSparkRate * grow : 0f;
        }
    }

    void OnDriftLevel(Player p, int level)
    {
        if (settings == null || !S.driftPops) return;
        Pop(p, level, S.driftLevelPopStars, 5f, S.driftLevelPopRing);
    }

    void OnDriftBurst(Player p, int level)
    {
        p.burstLevel = level;
        if (settings == null || !S.driftPops) return;
        Pop(p, level, S.driftBurstStars, 8f, S.driftBurstRing);
    }

    // Stars and one ring at each rear wheel, in the level colour, bigger with every level.
    void Pop(Player p, int level, int stars, float speed, float ringSize)
    {
        if (p.leader == null || p.popStars == null || p.popRings == null) return;
        float grow = S.DriftLevelScale(level);
        var starMain = p.popStars.main;
        starMain.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        starMain.startSize = new ParticleSystem.MinMaxCurve(S.driftPopStarSize * 0.5f * grow, S.driftPopStarSize * grow);
        var ringMain = p.popRings.main;
        ringMain.startSize = ringSize * grow;
        var emit = new ParticleSystem.EmitParams { applyShapeToPosition = true, startColor = S.DriftLevelColor(level) };
        for (int i = 0; i < 2; i++)
        {
            emit.position = WheelPos(p, i) + Vector3.up * 0.15f;
            if (stars > 0) p.popStars.Emit(emit, stars);
            if (ringSize > 0f) p.popRings.Emit(emit, 1);
        }
    }

    // ------------------------------------------------------------------ collisions

    public void OnCartCollision(Rigidbody self, Collision c)
    {
        if (settings == null || !S.collisionFx || c == null || c.collider == null) return;
        Player a = null, b = null;
        foreach (var p in m_Players.Values) if (p.rb == self) { a = p; break; }
        if (a == null) return;
        for (var t = c.collider.transform; t != null && b == null; t = t.parent) m_BodyOwner.TryGetValue(t, out b);
        if (b == null || b == a) return;
        float speed = c.relativeVelocity.magnitude;
        if (speed < S.collisionMinSpeed) return;
        long key = a.id < b.id ? a.id * 16 + b.id : b.id * 16 + a.id;
        if (m_PairTime.TryGetValue(key, out float last) && Time.time - last < 0.25f) return;
        m_PairTime[key] = Time.time;

        Vector3 pos = c.contactCount > 0 ? c.GetContact(0).point : (a.leader.transform.position + c.collider.transform.position) * 0.5f;
        float k = Mathf.InverseLerp(S.collisionMinSpeed, S.collisionMinSpeed * 4f, speed);
        int n = Mathf.RoundToInt(S.collisionBurst * Mathf.Lerp(0.5f, 1f, k));
        Burst(pos, Hdr(settings.PlayerColor(a.id), 3f), n / 2, S.collisionBurstSpeed, S.collisionBurstSize, StarMat, 0.5f);
        Burst(pos, Hdr(settings.PlayerColor(b.id), 3f), n / 2, S.collisionBurstSpeed, S.collisionBurstSize, StarMat, 0.5f);
        Burst(pos, Hdr(Color.white, 3f), Mathf.Max(4, n / 3), S.collisionBurstSpeed * 1.4f, S.collisionBurstSize * 0.6f, DotMat, 0.2f);
        Burst(pos + Vector3.up * 0.2f, Hdr(Color.white, 2.5f), 1, 0f, S.collisionRingSize * Mathf.Lerp(0.7f, 1.3f, k), RingMat, 0f, true);
        // Second, wider ring a beat later in both player colours + a big comic "POW" star flash.
        Burst(pos + Vector3.up * 0.25f, Hdr(Color.Lerp(settings.PlayerColor(a.id), settings.PlayerColor(b.id), 0.5f), 2.5f), 1, 0f, S.collisionRingSize * 1.8f * Mathf.Lerp(0.7f, 1.3f, k), RingMat, 0f, true);
        if (S.collisionFlashSize > 0f)
            Burst(pos + Vector3.up * 0.4f, Hdr(Color.white, 4f), 1, 0f, S.collisionFlashSize * Mathf.Lerp(0.7f, 1.2f, k), StarMat, 0f, true);
        float shake = S.collisionShake * Mathf.Lerp(0.55f, 1f, k);
        AddTrauma(a, shake);
        AddTrauma(b, shake);
        MarmartFXDebugLog.Write($"CartJuice hit P{a.id}↔P{b.id} speed={speed:0.0}");
    }

    void AddTrauma(Player p, float amount) => p.trauma = Mathf.Clamp01(Mathf.Max(p.trauma, 0f) + amount);

    void Burst(Vector3 pos, Color col, int count, float speed, float size, Material mat, float gravity, bool growRing = false)
    {
        if (mat == null || count <= 0) return;
        var go = new GameObject("MFX_JuiceBurst");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = growRing ? new ParticleSystem.MinMaxCurve(size) : new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = col;
        main.gravityModifier = gravity;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.maxParticles = Mathf.Max(count, 1);
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(count, 1)) });
        ApplyBurstLook(ps, mat, growRing);
        ps.Play();
    }

    // Reused for every pop of one cart, so a drift creates no new objects.
    ParticleSystem MakePopEmitter(Transform parent, string name, Material mat, bool growRing)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.maxParticles = 200;
        main.startSpeed = 0f;
        main.gravityModifier = growRing ? 0f : 0.5f;
        var em = ps.emission; em.rateOverTime = 0f;
        ApplyBurstLook(ps, mat, growRing);
        // Rings lie flat, or the floor would cut them in half.
        if (growRing) ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        ps.Play();
        return ps;
    }

    static void ApplyBurstLook(ParticleSystem ps, Material mat, bool growRing)
    {
        var main = ps.main;
        main.startLifetime = growRing ? new ParticleSystem.MinMaxCurve(0.25f) : new ParticleSystem.MinMaxCurve(0.3f, 0.65f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = growRing ? 0.01f : 0.2f;
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = growRing
            ? new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(1f, 1f)))
            : new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));
        if (growRing)
        {
            var col2 = ps.colorOverLifetime;
            col2.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col2.color = g;
        }
        else
        {
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        }
        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = mat;
        pr.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ------------------------------------------------------------------ camera shake

    void BeginCam(ScriptableRenderContext ctx, Camera cam)
    {
        RestoreCam();
        if (settings == null || cam == null || !m_CamPlayer.TryGetValue(cam, out var p)) return;
        float shake = p.trauma * p.trauma;
        if (shake < 1e-4f) return;
        m_OverCam = cam;
        var t = cam.transform;
        m_SavedPos = t.position; m_SavedRot = t.rotation;
        float time = Time.time * S.shakeFrequency;
        float nx = Mathf.PerlinNoise(p.seed, time) * 2f - 1f;
        float ny = Mathf.PerlinNoise(p.seed + 17f, time) * 2f - 1f;
        float nr = Mathf.PerlinNoise(p.seed + 41f, time) * 2f - 1f;
        t.position += (t.right * nx + t.up * ny) * (S.shakeMaxOffset * shake);
        t.rotation = t.rotation * Quaternion.Euler(0f, 0f, nr * S.shakeMaxAngle * shake);
    }

    void EndCam(ScriptableRenderContext ctx, Camera cam)
    {
        if (cam == m_OverCam) RestoreCam();
    }

    void RestoreCam()
    {
        if (m_OverCam == null) return;
        var t = m_OverCam.transform;
        t.SetPositionAndRotation(m_SavedPos, m_SavedRot);
        m_OverCam = null;
    }
}

/// Added at runtime to each leading cart's rigidbody; forwards collisions to MarmartFXCartJuice.
public class MarmartFXCollisionTap : MonoBehaviour
{
    public MarmartFXCartJuice juice;
    Rigidbody m_Rb;
    void Awake() { m_Rb = GetComponent<Rigidbody>(); }
    void OnCollisionEnter(Collision c) { if (juice != null) juice.OnCartCollision(m_Rb, c); }
}
