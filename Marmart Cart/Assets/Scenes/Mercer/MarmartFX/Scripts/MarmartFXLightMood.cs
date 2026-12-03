using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// MarmartFX test-scene lighting mood (Play mode only): the ceiling tubes get different brightness and tint,
/// some are dead, some buzz, some flicker now and then; extra spotlights make bright pools; the main
/// directional light and the ambient are turned down so there is no single flat main light.
/// Everything is restored when Play stops or the effect is switched off. Nothing is saved into the scene.
///
/// Starts itself in any scene that has MarmartFXPlayerFX (i.e. only the MarmartFX test scene).
/// </summary>
public class MarmartFXLightMood : MonoBehaviour
{
    public MarmartFXVFXSettings settings;

    enum Mode { Steady, Buzz, Flicker, Dead }

    class Lamp
    {
        public Light light;
        public bool created;      // our own spotlight
        public float baseIntensity;
        public Color baseColor;
        public float mult;
        public Color tint;
        public Mode mode;
        public float seed;
        public float nextEvent;
        public float eventEnd;
        public int zone = -1;
        public Vector3 origPos;
        public bool moved;
        public int arena = -1;    // index into m_Arenas (game's ArenaZone), -1 = not in a loot zone
        public float level;       // current on/off level, faded toward the target
        public float startupEnd;  // fluorescent "turning on" stutter
        public bool warmedUp;     // already stuttered during the zone's countdown -> no second stutter
    }

    ArenaZone[] m_Arenas;
    ArenaZoneState[] m_LastArenaState;
    readonly List<Light> m_OtherLights = new List<Light>();
    readonly List<Light> m_Special = new List<Light>();
    static readonly int k_SpecialCount = Shader.PropertyToID("_MFXSpecialCount");
    static readonly int k_SpecialPos = Shader.PropertyToID("_MFXSpecialPos");
    static readonly int k_SpecialCol = Shader.PropertyToID("_MFXSpecialCol");
    static readonly int k_SpecialDir = Shader.PropertyToID("_MFXSpecialDir");
    static readonly int k_SpecialCone = Shader.PropertyToID("_MFXSpecialCone");
    readonly Vector4[] m_SP = new Vector4[16], m_SC = new Vector4[16], m_SD = new Vector4[16], m_SK = new Vector4[16];

    /// A light the user placed as a "special" light: MarmartFXSpecialLight component, or name starting with "Special".
    static bool IsSpecial(Light l) =>
        l.GetComponent<MarmartFXSpecialLight>() != null || l.name.StartsWith("Special", System.StringComparison.OrdinalIgnoreCase);

    void UploadSpecial()
    {
        int n = 0;
        bool mask = S.lampsAsMask;
        foreach (var l in m_Special)
        {
            if (l == null) continue;
            var tag = l.GetComponent<MarmartFXSpecialLight>();
            bool on = tag == null || tag.isActiveAndEnabled;
            // In mask mode the shaders draw it; the real light is off so it doesn't count as a lamp pool.
            l.enabled = !mask && on;
            if (!mask || !on || n >= 16) continue;
            float k = l.intensity * (tag != null ? tag.CurrentMultiplier() : 1f) * S.specialLightGain;
            Color c = l.color.linear * k;
            m_SP[n] = new Vector4(l.transform.position.x, l.transform.position.y, l.transform.position.z, l.range);
            m_SC[n] = new Vector4(c.r, c.g, c.b, 0f);
            if (l.type == LightType.Spot)
            {
                Vector3 f = l.transform.forward;
                m_SD[n] = new Vector4(f.x, f.y, f.z, Mathf.Cos(l.spotAngle * 0.5f * Mathf.Deg2Rad));
                m_SK[n] = new Vector4(Mathf.Cos(l.innerSpotAngle * 0.5f * Mathf.Deg2Rad), 0f, 0f, 0f);
            }
            else { m_SD[n] = new Vector4(0f, 0f, 0f, -2f); m_SK[n] = Vector4.zero; }
            n++;
        }
        Shader.SetGlobalVectorArray(k_SpecialPos, m_SP);
        Shader.SetGlobalVectorArray(k_SpecialCol, m_SC);
        Shader.SetGlobalVectorArray(k_SpecialDir, m_SD);
        Shader.SetGlobalVectorArray(k_SpecialCone, m_SK);
        Shader.SetGlobalFloat(k_SpecialCount, n);
    }

    MarmartFXVFXSettings.LightZone[] m_Zones;
    readonly List<Texture2D> m_Cookies = new List<Texture2D>();

    /// Irregular light-pool cookie: wobbly outline (no visible circle) with blotchy bright/dark patches.
    static Texture2D MakeCookie(int seed, float irregular, float scale)
    {
        const int N = 256;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "MFX Cookie " + seed };
        var px = new Color32[N * N];
        var rnd = new System.Random(seed);
        float ox = (float)rnd.NextDouble() * 100f, oy = (float)rnd.NextDouble() * 100f;
        float Fbm(float x, float y)
        {
            float v = 0f, a = 0.5f, f = 1f;
            for (int o = 0; o < 4; o++) { v += a * Mathf.PerlinNoise(x * f + ox, y * f + oy); a *= 0.5f; f *= 2.03f; }
            return v / 0.9375f;
        }
        for (int j = 0; j < N; j++)
        for (int i = 0; i < N; i++)
        {
            float u = i / (N - 1f) * 2f - 1f, v = j / (N - 1f) * 2f - 1f;
            float r = Mathf.Sqrt(u * u + v * v);
            float ang = Mathf.Atan2(v, u);
            // Wobbly outline: radius modulated by low-frequency noise around the circle.
            float wob = Mathf.PerlinNoise(Mathf.Cos(ang) * 1.3f + ox, Mathf.Sin(ang) * 1.3f + oy) - 0.5f;
            float edge = 0.62f + wob * 0.5f * irregular;
            float mask = 1f - Mathf.SmoothStep(edge * 0.35f, edge, r);
            if (r > 0.97f) mask = 0f;
            // Blotchy interior.
            float n = Fbm(u * scale, v * scale);
            float detail = Mathf.Lerp(1f, Mathf.SmoothStep(0.25f, 0.75f, n), irregular);
            float val = Mathf.Clamp01(mask * Mathf.Lerp(0.25f, 1.15f, detail));
            byte b = (byte)(val * 255f);
            px[j * N + i] = new Color32(b, b, b, b);
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    static string Norm(string n) =>
        n.Replace(" ", "").Replace("_", "").Replace("-", "").ToLowerInvariant();

    /// Zone whose key is in this object's (or the nearest parent's) name. Spaces, '_' and '-' are
    /// ignored, so "Cold Storage" also matches "MarketFloors_ColdStorage".
    static int ZoneOf(Transform t, MarmartFXVFXSettings.LightZone[] zones)
    {
        for (var a = t; a != null; a = a.parent)
        {
            string n = Norm(a.name);
            for (int z = 0; z < zones.Length; z++)
                if (!string.IsNullOrEmpty(zones[z].key) && n.Contains(Norm(zones[z].key)))
                    return z;
        }
        return -1;
    }

    bool m_ZonesReliable;

    /// Finds each zone's floor area by ray-casting a grid onto the Ground layer and naming the floor
    /// that was hit. Renderer bounds are not enough: some level floors are meshes whose bounds cover
    /// the whole store, which made every zone the same size and put every lamp in one zone.
    bool SampleZones(MarmartFXVFXSettings.LightZone[] zones, Bounds[] zb, bool[] has)
    {
        int mask = 1 << S.groundLayer;
        bool any = false;
        Bounds all = default;
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.gameObject.layer != S.groundLayer) continue;
            if (!any) { all = r.bounds; any = true; } else all.Encapsulate(r.bounds);
        }
        if (!any) return false;
        float step = Mathf.Max(1.5f, Mathf.Max(all.size.x, all.size.z) / 80f);
        int found = 0;
        for (float x = all.min.x + step * 0.5f; x < all.max.x; x += step)
        for (float z = all.min.z + step * 0.5f; z < all.max.z; z += step)
        {
            if (!Physics.Raycast(new Vector3(x, all.max.y + 50f, z), Vector3.down, out var hit, all.size.y + 100f, mask, QueryTriggerInteraction.Ignore)) continue;
            int k = ZoneOf(hit.collider.transform, zones);
            if (k < 0) continue;
            var cell = new Bounds(hit.point, new Vector3(step, 0.01f, step));
            if (!has[k]) { zb[k] = cell; has[k] = true; found++; }
            else zb[k].Encapsulate(cell);
        }
        return found >= 2;
    }

    static bool ZonesDistinct(Bounds[] b, bool[] has)
    {
        for (int i = 0; i < b.Length; i++)
        for (int j = i + 1; j < b.Length; j++)
            if (has[i] && has[j] && (b[i].center - b[j].center).sqrMagnitude < 1f && (b[i].size - b[j].size).sqrMagnitude < 1f)
                return false;
        return true;
    }

    static float FloorBelow(Vector3 p, Bounds[] b, bool[] has)
    {
        float y = float.MinValue;
        for (int z = 0; z < b.Length; z++) if (has[z]) y = Mathf.Max(y, b[z].max.y);
        if (y > float.MinValue) return y;
        return Physics.Raycast(p + Vector3.up * 50f, Vector3.down, out var hit, 500f) ? hit.point.y : p.y - 6.5f;
    }

    static int ZoneAt(Vector3 p, Bounds[] b, bool[] has)
    {
        int best = -1; float bestArea = float.MaxValue;
        for (int z = 0; z < b.Length; z++)
        {
            if (!has[z]) continue;
            if (p.x < b[z].min.x || p.x > b[z].max.x || p.z < b[z].min.z || p.z > b[z].max.z) continue;
            // Zones can overlap (centre square over the quadrants): the one whose middle is closest wins.
            float d = new Vector2(b[z].center.x - p.x, b[z].center.z - p.z).sqrMagnitude;
            if (d < bestArea) { bestArea = d; best = z; }
        }
        if (best >= 0) return best;
        float bestD = float.MaxValue;
        for (int z = 0; z < b.Length; z++)
        {
            if (!has[z]) continue;
            var c = b[z].ClosestPoint(new Vector3(p.x, b[z].center.y, p.z));
            float d = (new Vector2(c.x - p.x, c.z - p.z)).sqrMagnitude;
            if (d < bestD) { bestD = d; best = z; }
        }
        return best;
    }

    readonly List<Lamp> m_Lamps = new List<Lamp>();
    Light m_Main;
    float m_MainBase;
    Color m_AmbSky, m_AmbEq, m_AmbGround;
    bool m_Applied;
    string m_LastJson;
    float m_NextCheck;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Bootstrap()
    {
        if (FindAnyObjectByType<MarmartFXLightMood>() != null) return;
        var fx = FindAnyObjectByType<MarmartFXPlayerFX>();
        if (fx == null || fx.settings == null) return;
        var go = new GameObject("MarmartFX Light Mood");
        go.AddComponent<MarmartFXLightMood>().settings = fx.settings;
    }

    MarmartFXVFXSettings.LightMoodSettings S => settings.lights;

    void Update()
    {
        if (settings == null) return;
        if (!S.enabled) { if (m_Applied) Restore(); return; }
        MarmartFXSpecialLight.AllowFlicker = S.flickeringLamps;

        if (!m_Applied || Time.unscaledTime >= m_NextCheck)
        {
            m_NextCheck = Time.unscaledTime + 0.5f;
            string json = JsonUtility.ToJson(S);
            if (!m_Applied || json != m_LastJson)
            {
                if (m_Applied) Restore();
                Build();
                m_LastJson = json;
            }
        }
        if (m_Applied) ApplyGlobals();
        if (m_Applied && S.disableOtherLights && Time.unscaledTime >= m_NextOtherScan)
        {
            m_NextOtherScan = Time.unscaledTime + 0.5f;
            SwitchOffLateLights();
        }
        Animate();
    }

    void Build()
    {
        var root = GameObject.Find(MarmartFXPreset.LightingRootName);
        if (root == null) return;

        var rng = new System.Random(S.seed);
        float R() => (float)rng.NextDouble();

        // Main light + ambient turned down.
        foreach (var l in root.GetComponentsInChildren<Light>(true))
            if (l.type == LightType.Directional) { m_Main = l; m_MainBase = l.intensity; break; }
        float mainK = S.lampsAsMask ? 1f : S.mainLightScale;
        float ambK = S.lampsAsMask ? 1f : S.ambientScale;
        if (m_Main != null) m_Main.intensity = m_MainBase * mainK;
        m_AmbSky = RenderSettings.ambientSkyColor;
        m_AmbEq = RenderSettings.ambientEquatorColor;
        m_AmbGround = RenderSettings.ambientGroundColor;
        RenderSettings.ambientSkyColor = m_AmbSky * ambK;
        RenderSettings.ambientEquatorColor = m_AmbEq * ambK;
        RenderSettings.ambientGroundColor = m_AmbGround * ambK;
        ApplyGlobals();

        // Floor zones: ground renderers grouped by which zone key their name (or a parent's) contains.
        var zones = S.zones ?? new MarmartFXVFXSettings.LightZone[0];
        var zoneBounds = new Bounds[zones.Length];
        var zoneHas = new bool[zones.Length];
        bool sampled = SampleZones(zones, zoneBounds, zoneHas);
        if (!sampled)
        {
            System.Array.Clear(zoneHas, 0, zoneHas.Length);
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.layer != S.groundLayer) continue;
                int z = ZoneOf(r.transform, zones);
                if (z < 0) continue;
                if (!zoneHas[z]) { zoneBounds[z] = r.bounds; zoneHas[z] = true; }
                else zoneBounds[z].Encapsulate(r.bounds);
            }
        }
        m_ZonesReliable = sampled || ZonesDistinct(zoneBounds, zoneHas);
        var found = new System.Text.StringBuilder();
        for (int z = 0; z < zones.Length; z++)
            found.Append($" {zones[z].key}={(zoneHas[z] ? zoneBounds[z].size.x.ToString("0") + "x" + zoneBounds[z].size.z.ToString("0") + "@" + zoneBounds[z].center.x.ToString("0") + "," + zoneBounds[z].center.z.ToString("0") : "missing")}");
        found.Append(sampled ? " (floor raycast)" : " (renderer bounds)").Append(m_ZonesReliable ? "" : " UNRELIABLE: lamps use their own arena only");

        // Every other light in the level (blue accent lights etc.) would show through the dark store:
        // switch them off while the mood is on, and log what they were.
        m_OtherLights.Clear();
        if (S.disableOtherLights)
        {
            var names = new System.Text.StringBuilder();
            foreach (var ol in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (ol == null || !ol.enabled || ol == m_Main) continue;
                if (ol.transform.IsChildOf(root.transform) || ol.transform.IsChildOf(transform)) continue;
                if (IsSpecial(ol)) continue;
                if (KeepLight(ol)) continue;
                ol.enabled = false;
                m_OtherLights.Add(ol);
                if (names.Length < 1500) names.Append($"{ol.name}({ol.type},{ColorUtility.ToHtmlStringRGB(ol.color)}) ");
            }
            MarmartFXDebugLog.Write($"LightMood: switched off {m_OtherLights.Count} other lights: {names}");
        }

        // Special lights: drawn by the shaders after the darkening (glow in the dark).
        m_Special.Clear();
        foreach (var sl0 in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (sl0 != null && sl0.enabled && sl0.type != LightType.Directional && IsSpecial(sl0)) m_Special.Add(sl0);
        if (m_Special.Count > 0) MarmartFXDebugLog.Write($"LightMood: {m_Special.Count} special lights");

        // Ceiling tubes, each taking its zone's mood.
        var tubes = new List<Light>();
        foreach (var l in root.GetComponentsInChildren<Light>(false))
            if (l.type == LightType.Point) tubes.Add(l);
        var tubeY = new float[zones.Length];
        var tubeYCount = new int[zones.Length];
        foreach (var l in tubes)
        {
            int z = ZoneAt(l.transform.position, zoneBounds, zoneHas);
            var prof = z >= 0 ? zones[z] : S.fallback;
            if (z >= 0) { tubeY[z] += l.transform.position.y; tubeYCount[z]++; }
            var lamp = new Lamp { light = l, baseIntensity = l.intensity, baseColor = l.color, seed = R() * 100f, zone = z, origPos = l.transform.position };
            if (S.tubeHeight > 0f)
            {
                float floorY = z >= 0 ? zoneBounds[z].max.y : FloorBelow(l.transform.position, zoneBounds, zoneHas);
                var tp = l.transform.position;
                l.transform.position = new Vector3(tp.x, floorY + S.tubeHeight, tp.z);
                lamp.moved = true;
            }
            lamp.mult = prof.brightness * Mathf.Lerp(1f - prof.brightnessJitter * 0.75f, 1f + prof.brightnessJitter * 0.6f, Mathf.Pow(R(), 1.3f));
            lamp.tint = prof.color;
            float m = R();
            if (m < prof.deadChance) lamp.mode = Mode.Dead;
            else if (m < prof.deadChance + prof.flickerChance) lamp.mode = Mode.Flicker;
            else if (m < prof.deadChance + prof.flickerChance + prof.buzzChance) lamp.mode = Mode.Buzz;
            else lamp.mode = Mode.Steady;
            lamp.nextEvent = Time.time + Mathf.Lerp(0.5f, S.flickerInterval.y, R());
            m_Lamps.Add(lamp);
        }

        // Irregular cookies shared by the spots.
        m_Cookies.Clear();
        if (S.spotIrregularity > 0.001f)
            for (int c = 0; c < 5; c++) m_Cookies.Add(MakeCookie(S.seed * 31 + c, S.spotIrregularity, S.spotPatternScale));

        // Spot pools inside each zone.
        var spotRoot = new GameObject("MFX Spot Pools");
        spotRoot.transform.SetParent(transform, false);
        int spots = 0;
        float defaultY = m_Lamps.Count > 0 ? m_Lamps[0].origPos.y : 6.5f;
        for (int z = 0; z < zones.Length; z++)
        {
            if (!zoneHas[z]) continue;
            var prof = zones[z];
            var zb = zoneBounds[z];
            float y = zb.max.y + S.spotHeight;
            float angle = Mathf.Clamp(2f * Mathf.Atan(S.spotRadius * 1.25f / S.spotHeight) * Mathf.Rad2Deg, 5f, 170f);
            for (int i = 0; i < prof.spotCount; i++)
            {
                var go = new GameObject($"MFX Spot {prof.key} {i}");
                go.transform.SetParent(spotRoot.transform, false);
                float m = S.spotRadius + 2f;
                go.transform.position = new Vector3(Mathf.Lerp(zb.min.x + m, zb.max.x - m, R()), y, Mathf.Lerp(zb.min.z + m, zb.max.z - m, R()));
                go.transform.rotation = Quaternion.Euler(90f + (R() - 0.5f) * 12f, R() * 360f, 0f);
                var sl = go.AddComponent<Light>();
                sl.type = LightType.Spot;
                if (m_Cookies.Count > 0)
                {
                    // The cookie draws the (non-round) pool; widen the cone so its circle never shows.
                    sl.cookie = m_Cookies[rng.Next(m_Cookies.Count)];
                    sl.spotAngle = Mathf.Min(170f, angle * 1.35f);
                    sl.innerSpotAngle = sl.spotAngle * 0.95f;
                }
                else
                {
                    sl.spotAngle = angle;
                    sl.innerSpotAngle = angle * Mathf.Lerp(0.85f, 0.05f, S.spotSoftness);
                }
                sl.range = S.spotHeight * 2.2f;
                sl.shadows = LightShadows.None;
                var cols = prof.spotColors;
                int pick = rng.Next(16); // keep the random sequence stable either way
                sl.color = !S.spotsUseZoneColor && cols != null && cols.Length > 0 ? cols[pick % cols.Length] : prof.color;
                // Inverse-square falloff: scale by height² so the floor brightness stays what the slider says.
                sl.intensity = Mathf.Lerp(S.spotBrightness.x, S.spotBrightness.y, R()) * Mathf.Max(0.3f, prof.brightness) * S.spotHeight * S.spotHeight;
                m_Lamps.Add(new Lamp
                {
                    light = sl, created = true, baseIntensity = sl.intensity, baseColor = sl.color, zone = z,
                    mult = 1f, tint = Color.white, seed = R() * 100f,
                    mode = R() < S.spotFlickerChance ? Mode.Flicker : (R() < 0.3f ? Mode.Buzz : Mode.Steady),
                    nextEvent = Time.time + Mathf.Lerp(0.5f, S.flickerInterval.y, R())
                });
                spots++;
            }
        }
        m_Zones = zones;
        MapArenas();
        m_Applied = true;
        MarmartFXDebugLog.Write($"LightMood: {tubes.Count} tubes, {spots} spots, zones:{found}, floorY={(zoneHas.Length > 0 && zoneHas[0] ? zoneBounds[0].max.y : 0f):0.0}, tubeY(before)={defaultY:0.0}");
    }

    /// Links every lamp to the game's ArenaZone it hangs over (Zone A/B/C/D loot areas), so a zone's
    /// lights can switch on only while that zone's loot session is running.
    void MapArenas()
    {
        m_Arenas = FindObjectsByType<ArenaZone>(FindObjectsSortMode.None);
        if (m_Arenas.Length == 0) { MarmartFXDebugLog.Write("LightMood: no ArenaZone found, lights stay on"); return; }
        int nz = m_Zones != null ? m_Zones.Length : 0;
        var votes = new int[nz + 1, m_Arenas.Length];
        foreach (var lamp in m_Lamps)
        {
            if (lamp.light == null) continue;
            for (int a = 0; a < m_Arenas.Length; a++)
                if (m_Arenas[a] != null && m_Arenas[a].ContainsSessionGuidePoint(lamp.light.transform.position, S.arenaPadding))
                { lamp.arena = a; break; }
            int fz = lamp.zone >= 0 && lamp.zone < nz ? lamp.zone : nz;
            if (lamp.arena >= 0) votes[fz, lamp.arena]++;
        }
        // Lamps between the spawn rectangles take the arena most of their floor zone belongs to.
        var zoneArena = new int[nz + 1];
        var log = new System.Text.StringBuilder("LightMood arenas:");
        for (int z = 0; z <= nz; z++)
        {
            int best = -1, bestV = 0;
            for (int a = 0; a < m_Arenas.Length; a++) if (votes[z, a] > bestV) { bestV = votes[z, a]; best = a; }
            zoneArena[z] = best;
            if (z < nz) log.Append($" {m_Zones[z].key}->{(best >= 0 ? m_Arenas[best].ZoneId.ToString() : "none")}");
        }
        foreach (var lamp in m_Lamps)
        {
            int fz = lamp.zone >= 0 && lamp.zone < nz ? lamp.zone : nz;
            if (lamp.arena < 0) lamp.arena = zoneArena[fz];
            else if (m_ZonesReliable && zoneArena[fz] >= 0) lamp.arena = zoneArena[fz]; // keep a floor zone on one switch
        }
        var perArena = new int[m_Arenas.Length + 1];
        foreach (var lamp in m_Lamps) perArena[lamp.arena >= 0 && lamp.arena < m_Arenas.Length ? lamp.arena : m_Arenas.Length]++;
        log.Append(" | lamps per arena:");
        for (int a = 0; a < m_Arenas.Length; a++) log.Append($" {m_Arenas[a].ZoneId}={perArena[a]}");
        log.Append($" none={perArena[m_Arenas.Length]}");
        MarmartFXDebugLog.Write(log.ToString());
    }

    float TargetLevel(Lamp lamp, float t)
    {
        if (!S.followMatchFlow || m_Arenas == null || m_Arenas.Length == 0) return 1f;
        if (lamp.arena < 0 || lamp.arena >= m_Arenas.Length || m_Arenas[lamp.arena] == null) return S.unzonedLevel;
        switch (m_Arenas[lamp.arena].State)
        {
            case ArenaZoneState.Active: return 1f;
            case ArenaZoneState.Warning:
                // Countdown: the tubes try to start - sparse flickers that get more frequent, but they
                // only really come on (once) when the zone goes Active.
                lamp.warmedUp = true;
                if (!S.flickeringLamps) // no stutter: a calm breathing glow instead
                    return Mathf.Lerp(S.offLevel, S.warningLevel, 0.5f + 0.5f * Mathf.Sin(t * S.warningBlinkRate * Mathf.PI * 2f));
                return Mathf.PerlinNoise(t * S.warningBlinkRate * 4f, lamp.seed) > 0.62f ? S.warningLevel : S.offLevel;
            default: return S.offLevel;
        }
    }

    void Animate()
    {
        float t = Time.time;
        if (m_Arenas != null)
        {
            if (m_LastArenaState == null || m_LastArenaState.Length != m_Arenas.Length)
            {
                m_LastArenaState = new ArenaZoneState[m_Arenas.Length];
                for (int a = 0; a < m_Arenas.Length; a++) m_LastArenaState[a] = m_Arenas[a] != null ? m_Arenas[a].State : ArenaZoneState.Idle;
            }
            for (int a = 0; a < m_Arenas.Length; a++)
            {
                if (m_Arenas[a] == null || m_Arenas[a].State == m_LastArenaState[a]) continue;
                var md = FindAnyObjectByType<MatchFlowDirector>();
                MarmartFXDebugLog.Write($"LightMood: {m_Arenas[a].ZoneId} {m_LastArenaState[a]} -> {m_Arenas[a].State}" +
                    (md != null ? $" (session {md.CurrentSessionType} / {md.CurrentSessionPhase})" : ""));
                m_LastArenaState[a] = m_Arenas[a].State;
                if (m_Arenas[a].State == ArenaZoneState.Active) StartCoroutine(LogLevels(a));
            }
        }
        foreach (var lamp in m_Lamps)
        {
            var l = lamp.light;
            if (l == null) continue;
            float k = 1f;
            var mode = S.flickeringLamps ? lamp.mode : Mode.Steady;
            switch (mode)
            {
                case Mode.Steady:
                    k = 1f + 0.03f * Mathf.Sin(t * 1.3f + lamp.seed);
                    break;
                case Mode.Buzz:
                    k = 0.82f + 0.18f * Mathf.PerlinNoise(t * 9f, lamp.seed);
                    break;
                case Mode.Flicker:
                    if (t >= lamp.nextEvent)
                    {
                        lamp.eventEnd = t + Random.Range(S.flickerDuration.x, S.flickerDuration.y);
                        lamp.nextEvent = lamp.eventEnd + Random.Range(S.flickerInterval.x, S.flickerInterval.y);
                    }
                    if (t < lamp.eventEnd)
                    {
                        // Fluorescent stutter: hard on/off with a dim glow while off.
                        float n = Mathf.PerlinNoise(t * 28f, lamp.seed);
                        k = n > 0.55f ? 1.1f : (n > 0.4f ? 0.45f : 0.04f);
                    }
                    break;
                case Mode.Dead:
                    k = 0f;
                    if (t >= lamp.nextEvent)
                    {
                        lamp.eventEnd = t + Random.Range(0.08f, 0.3f);
                        lamp.nextEvent = lamp.eventEnd + Random.Range(8f, 25f);
                    }
                    if (t < lamp.eventEnd) k = Mathf.PerlinNoise(t * 35f, lamp.seed) > 0.5f ? 0.7f : 0f;
                    break;
            }
            if (m_Zones != null && lamp.zone >= 0 && lamp.zone < m_Zones.Length && m_Zones[lamp.zone].pulse > 0f)
            {
                var zp = m_Zones[lamp.zone];
                k *= 1f - zp.pulse * (0.5f + 0.5f * Mathf.Sin(t * zp.pulseSpeed * Mathf.PI * 2f + lamp.zone));
            }
            if (lamp.created && S.spotDrift > 0f)
                l.transform.Rotate(Vector3.up, S.spotDrift * (lamp.seed > 50f ? 1f : -1f) * Time.deltaTime, Space.World);
            // Zone on/off from the match flow, with a short fluorescent stutter when switching on.
            float target = TargetLevel(lamp, t);
            if (target > 0.99f && lamp.warmedUp) { lamp.warmedUp = false; lamp.startupEnd = 0f; }
            else if (target > 0.5f && lamp.level < 0.2f && lamp.startupEnd < t && !lamp.warmedUp) lamp.startupEnd = t + S.startupFlicker * (0.6f + (lamp.seed % 1f) * 0.8f);
            if (target < 0.01f && lamp.level < 0.01f && (lamp.arena < 0 || m_Arenas == null || lamp.arena >= m_Arenas.Length || m_Arenas[lamp.arena] == null || m_Arenas[lamp.arena].State == ArenaZoneState.Idle)) lamp.warmedUp = false;
            float speed = target > lamp.level ? S.fadeOnSpeed : S.fadeOffSpeed;
            lamp.level = Mathf.MoveTowards(lamp.level, target, speed * Time.deltaTime);
            float lv = lamp.level;
            if (S.flickeringLamps && t < lamp.startupEnd) lv *= Mathf.PerlinNoise(t * 25f, lamp.seed) > 0.45f ? 1f : 0.05f;
            k *= lv;
            l.enabled = k > 0.001f;
            l.intensity = lamp.baseIntensity * lamp.mult * k * S.lampBrightness;
            l.color = lamp.baseColor * lamp.tint;
        }
    }

    float m_NextOtherScan;

    /// Lights we must leave alone: the level's zone indicator lights (shown by the match flow on the
    /// active zone) are what light a whole zone up in mask mode.
    bool KeepLight(Light l)
    {
        if (string.IsNullOrEmpty(S.keepLightsNamed)) return false;
        for (var t = l.transform; t != null; t = t.parent)
            if (t.name.IndexOf(S.keepLightsNamed, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    /// Lights the game turns on after Build (e.g. the match-flow zone indicator spots, shown with
    /// SetActive when a zone is telegraphed) would light through the dark store and eat the
    /// additional-light budget: switch those off too. Restore() gives them back.
    void SwitchOffLateLights()
    {
        var root = GameObject.Find(MarmartFXPreset.LightingRootName);
        foreach (var ol in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (ol == null || !ol.enabled || ol == m_Main) continue;
            if ((root != null && ol.transform.IsChildOf(root.transform)) || ol.transform.IsChildOf(transform)) continue;
            if (IsSpecial(ol)) continue;
            if (KeepLight(ol)) continue;
            ol.enabled = false;
            m_OtherLights.Add(ol);
            MarmartFXDebugLog.Write($"LightMood: switched off late light {ol.name} ({ol.type})");
        }
    }

    /// Debug: two seconds after a zone goes Active, log how bright its lamps really are.
    System.Collections.IEnumerator LogLevels(int arena)
    {
        yield return new WaitForSeconds(2f);
        int n = 0, on = 0; float sum = 0f, max = 0f;
        foreach (var lamp in m_Lamps)
        {
            if (lamp.arena != arena || lamp.light == null) continue;
            n++;
            if (lamp.light.enabled) on++;
            sum += lamp.level; max = Mathf.Max(max, lamp.light.intensity);
        }
        var cams = new System.Text.StringBuilder();
        foreach (var c in Camera.allCameras)
        {
            var d = c.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cams.Append($"{c.name}[{c.gameObject.scene.name}] renderer#{(d != null ? typeof(UnityEngine.Rendering.Universal.UniversalAdditionalCameraData).GetField("m_RendererIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(d) : "-")} post={(d != null && d.renderPostProcessing)}, ");
        }
        MarmartFXDebugLog.Write($"LightMood: arena {arena} lamps={n} enabled={on} avgLevel={(n > 0 ? sum / n : 0f):0.00} maxIntensity={max:0.0} | cameras: {cams}" +
            $" | darkLevel={S.darkLevel} lampBrightness={S.lampBrightness} maskGain={S.maskGain}");
    }

    void Restore()
    {
        foreach (var lamp in m_Lamps)
        {
            if (lamp.light == null) continue;
            if (lamp.created) { Destroy(lamp.light.gameObject); continue; }
            lamp.light.intensity = lamp.baseIntensity;
            lamp.light.color = lamp.baseColor;
            lamp.light.enabled = true;
            if (lamp.moved) lamp.light.transform.position = lamp.origPos;
        }
        m_Lamps.Clear();
        foreach (var ol in m_OtherLights) if (ol != null) ol.enabled = true;
        m_OtherLights.Clear();
        foreach (var sp in m_Special) if (sp != null) sp.enabled = true;
        m_Special.Clear();
        Shader.SetGlobalFloat(k_SpecialCount, 0f);
        foreach (Transform c in transform) Destroy(c.gameObject);
        foreach (var t in m_Cookies) if (t != null) Destroy(t);
        m_Cookies.Clear();
        if (m_Main != null) m_Main.intensity = m_MainBase;
        if (m_Applied)
        {
            RenderSettings.ambientSkyColor = m_AmbSky;
            RenderSettings.ambientEquatorColor = m_AmbEq;
            RenderSettings.ambientGroundColor = m_AmbGround;
        }
        Shader.SetGlobalFloat(k_Darken, 0f);
        Shader.SetGlobalFloat(k_MaskStrength, 0f);
        Shader.SetGlobalFloat(k_NoRefl, 0f);
        Shader.SetGlobalFloat(k_Softness, 0f);
        Shader.SetGlobalFloat(k_ZoneMask, 0f);
        if (m_FogSaved) { RenderSettings.fog = m_FogBase; m_FogSaved = false; }
        m_Main = null;
        m_Applied = false;
    }

    void OnDisable() { if (m_Applied) Restore(); }
    static readonly int k_Darken = Shader.PropertyToID("_MarmartFXDarken");
    static readonly int k_MaskStrength = Shader.PropertyToID("_MarmartFXLightMaskStrength");
    static readonly int k_MaskScale = Shader.PropertyToID("_MarmartFXLightMaskScale");
    static readonly int k_MaskSpeed = Shader.PropertyToID("_MarmartFXLightMaskSpeed");

    static readonly int k_NoRefl = Shader.PropertyToID("_MarmartFXNoReflections");
    static readonly int k_Softness = Shader.PropertyToID("_MarmartFXLightSoftness");
    static readonly int k_ZoneMask = Shader.PropertyToID("_MarmartFXZoneMask");
    static readonly int k_DarkLevel = Shader.PropertyToID("_MarmartFXDarkLevel");
    static readonly int k_MaskGain = Shader.PropertyToID("_MarmartFXMaskGain");
    static readonly int k_MaskTint = Shader.PropertyToID("_MarmartFXMaskTint");
    bool m_FogSaved, m_FogBase;

    void ApplyGlobals()
    {
        UploadSpecial();
        bool mask = S.lampsAsMask;
        Shader.SetGlobalFloat(k_Darken, mask ? 0f : (S.ambientProbe ? S.storeDarkness : 1f));
        Shader.SetGlobalFloat(k_NoRefl, mask ? 0f : (S.reflections ? 0f : 1f));
        Shader.SetGlobalFloat(k_ZoneMask, mask ? 1f : 0f);
        Shader.SetGlobalFloat(k_DarkLevel, S.darkLevel);
        Shader.SetGlobalFloat(k_MaskGain, S.maskGain);
        Shader.SetGlobalFloat(k_MaskTint, S.maskTint);
        Shader.SetGlobalFloat(k_Softness, S.lightSoftness);
        if (!m_FogSaved) { m_FogBase = RenderSettings.fog; m_FogSaved = true; }
        RenderSettings.fog = S.fog && m_FogBase;
        Shader.SetGlobalFloat(k_MaskStrength, S.lightMaskStrength);
        Shader.SetGlobalFloat(k_MaskScale, S.lightMaskScale);
        Shader.SetGlobalFloat(k_MaskSpeed, S.lightMaskSpeed);
    }
}
