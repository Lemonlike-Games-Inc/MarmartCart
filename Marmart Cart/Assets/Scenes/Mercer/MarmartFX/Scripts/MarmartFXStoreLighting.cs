using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// MarmartFX store lighting (Play mode only, nothing is saved into the scene).
///
///  - The store is dark ("lamps as mask"): MarmartFX shaders show the normal daytime look only where an
///    additional light reaches, everything else is pushed down to Dark Level.
///  - The bright zone lighting comes from the level's match-flow area indicator lights
///    (Liang's "... OutlineHighlight" prefabs, driven by MatchFlowAreaIndicatorController). They switch
///    on and fade by themselves with the match flow; this script only tints each area's lights in its
///    own colour (never touches their intensity or on/off state).
///  - Every other light is switched off (old tube grid, decoration lights, lights spawned later),
///    except directional lights, MarmartFX special lights and our own flicker lamps.
///  - Optional "闪烁的灯": a few dim lamps that stay on and stutter now and then.
/// Everything is restored when Play stops or 超市灯光 is switched off.
/// </summary>
public class MarmartFXStoreLighting : MonoBehaviour
{
    public MarmartFXVFXSettings settings;

    MarmartFXVFXSettings.StoreLightSettings S => settings.lights;

    class AreaLight { public Light light; public Color baseColor; public int area; } // area: 0 = centre, 1..4 = Zone A..D
    class FlickerLamp { public Light light; public float baseIntensity; public float seed; public float next, end; }

    readonly Dictionary<Light, AreaLight> m_Area = new Dictionary<Light, AreaLight>();
    readonly Dictionary<Transform, int> m_RootArea = new Dictionary<Transform, int>();
    readonly List<Light> m_Disabled = new List<Light>();
    readonly List<Light> m_Others = new List<Light>();
    /// False in a level without the match-flow zone lights: no dark store there.
    bool HasZones => m_Area.Count > 0;
    readonly List<Light> m_Special = new List<Light>();
    readonly List<FlickerLamp> m_Flicker = new List<FlickerLamp>();
    bool m_Applied, m_FogSaved, m_FogBase;
    float m_NextScan;
    string m_FlickerKey;

    // ------------------------------------------------------------------ start

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void BootstrapAfterLoad() => Bootstrap(FindAnyObjectByType<MarmartFXPlayerFX>());

    /// One instance per game scene. Each round reloads the scene, and the previous round's scene can
    /// still be alive for a moment, so look only at the PlayerFX's own scene.
    public static void Bootstrap(MarmartFXPlayerFX fx)
    {
        if (fx == null || fx.settings == null) return;
        var scene = fx.gameObject.scene;
        foreach (var existing in FindObjectsByType<MarmartFXStoreLighting>(FindObjectsSortMode.None))
            if (existing.gameObject.scene == scene) return;
        var go = new GameObject("MarmartFX Store Lighting");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<MarmartFXStoreLighting>().settings = fx.settings;
        MarmartFXDebugLog.Write($"StoreLighting: created in scene '{scene.name}'");
    }

    void Update()
    {
        if (settings == null) return;
        if (!S.enabled) { if (m_Applied) Restore(); return; }
        MarmartFXSpecialLight.AllowFlicker = S.flickeringLamps;

        if (!m_Applied || Time.unscaledTime >= m_NextScan)
        {
            m_NextScan = Time.unscaledTime + 0.5f;
            Scan();
            string key = $"{S.flickerLampCount}|{S.flickerLampIntensity}|{S.flickerLampRange}|{S.flickerLampHeight}|{S.flickerLampColor}|{S.seed}";
            if (key != m_FlickerKey) { BuildFlickerLamps(); m_FlickerKey = key; }
            if (!m_Applied) MarmartFXDebugLog.Write($"StoreLighting: area lights={m_Area.Count} other lights off={m_Disabled.Count} special={m_Special.Count} flicker lamps={m_Flicker.Count}");
            m_Applied = true;
        }

        if (!HasZones)
        {
            Shader.SetGlobalFloat(k_ZoneMask, 0f);
            Shader.SetGlobalFloat(k_SpecialCount, 0f);
            foreach (var l in m_Special) if (l != null) l.enabled = true;
            return;
        }
        ApplyGlobals();
        TintAreas();
        AnimateFlicker();
        UploadSpecial();
    }

    void OnDisable() { if (m_Applied) Restore(); }

    // ------------------------------------------------------------------ lights

    static bool IsSpecial(Light l) =>
        l.GetComponent<MarmartFXSpecialLight>() != null || l.name.StartsWith("Special", System.StringComparison.OrdinalIgnoreCase);

    /// Topmost ancestor whose name contains the area-light key (one indicator prefab instance = one area).
    Transform AreaRoot(Transform t)
    {
        if (S.areaLightRoots == null) return null;
        Transform found = null;
        for (var p = t; p != null; p = p.parent)
            foreach (var key in S.areaLightRoots)
                if (!string.IsNullOrEmpty(key) && p.name.Contains(key)) { found = p; break; }
        return found;
    }

    void Scan()
    {
        var arenas = FindObjectsByType<ArenaZone>(FindObjectsSortMode.None);
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l == null || m_Area.ContainsKey(l) || l.transform.IsChildOf(transform)) continue;
            if (l.gameObject.scene != gameObject.scene) continue; // only this round's scene
            if (l.type == LightType.Directional) continue;
            if (IsSpecial(l)) { if (!m_Special.Contains(l)) m_Special.Add(l); continue; }

            var root = AreaRoot(l.transform);
            if (root != null)
            {
                if (!m_RootArea.TryGetValue(root, out int area)) { area = AreaOf(root, arenas); m_RootArea[root] = area; }
                m_Area[l] = new AreaLight { light = l, baseColor = l.color, area = area };
                continue;
            }
            if (!l.enabled || !l.gameObject.activeInHierarchy) continue;
            m_Others.Add(l);
        }
        // A level without the zone indicator lights (e.g. VGX Tutorial): keep its own lights and the
        // normal look, only our copied lighting rig is switched off.
        var rig = GameObject.Find(MarmartFXPreset.LightingRootName);
        foreach (var l in m_Others)
        {
            if (!HasZones && (rig == null || !l.transform.IsChildOf(rig.transform))) continue;
            l.enabled = false;
            if (!m_Disabled.Contains(l)) m_Disabled.Add(l);
        }
        m_Others.Clear();
    }

    /// Which loot zone an indicator group lights: the ArenaZone most of its lights stand in, else the centre.
    int AreaOf(Transform root, ArenaZone[] arenas)
    {
        if (root.name.IndexOf("Center", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            MarmartFXDebugLog.Write($"StoreLighting: '{root.name}' -> Center");
            return 0;
        }
        var votes = new int[5];
        foreach (var l in root.GetComponentsInChildren<Light>(true))
            foreach (var a in arenas)
                if (a != null && a.ContainsSessionGuidePoint(l.transform.position, S.arenaPadding))
                { votes[ZoneIndex(a)]++; break; }
        int best = 0, bestV = 0;
        for (int i = 1; i < 5; i++) if (votes[i] > bestV) { bestV = votes[i]; best = i; }
        MarmartFXDebugLog.Write($"StoreLighting: '{root.name}' -> {(best == 0 ? "Center" : "Zone" + (char)('A' + best - 1))}");
        return best;
    }

    static int ZoneIndex(ArenaZone a)
    {
        string id = a.ZoneId.ToString();
        char c = id.Length > 0 ? char.ToUpperInvariant(id[id.Length - 1]) : 'X';
        return c >= 'A' && c <= 'D' ? c - 'A' + 1 : 0;
    }

    Color AreaColor(int area)
    {
        switch (area)
        {
            case 1: return S.zoneAColor;
            case 2: return S.zoneBColor;
            case 3: return S.zoneCColor;
            case 4: return S.zoneDColor;
            default: return S.centerColor;
        }
    }

    readonly float[] m_AreaLevel = { 1f, 1f, 1f, 1f, 1f };
    readonly bool[] m_Preview = new bool[5];
    bool m_LevelsStarted;
    MatchFlowDirector m_Director;

    /// Before the match flow starts (the round countdown) the level shows every area lit, so the whole
    /// store looks the same and then snaps to the real lighting at "SHOP!". Instead, show the first
    /// session's lighting already during the countdown: the other areas are faded to black (colour only;
    /// the indicator controller still owns intensity and on/off).
    bool UpdatePreview()
    {
        if (!S.previewFirstSession) return false;
        if (m_Director == null || m_Director.gameObject.scene != gameObject.scene)
        {
            m_Director = null;
            foreach (var d in FindObjectsByType<MatchFlowDirector>(FindObjectsSortMode.None))
                if (d.gameObject.scene == gameObject.scene) { m_Director = d; break; }
        }
        if (m_Director == null || m_Director.Profile == null) return false;

        // Rounds open with a short FreePlay (everything lit) under the countdown: preview the first real
        // session instead, until it starts.
        var sessions = m_Director.Profile.Sessions;
        int firstReal = -1;
        for (int i = 0; i < sessions.Count; i++)
            if (sessions[i] != null && sessions[i].type != MatchFlowSessionType.FreePlay) { firstReal = i; break; }
        if (firstReal < 0 || m_Director.CurrentSessionIndex >= firstReal) return false;
        var first = sessions[firstReal];

        for (int i = 0; i < 5; i++) m_Preview[i] = false;
        switch (first.type)
        {
            case MatchFlowSessionType.ZoneLoot:
                string id = first.zone.ToString();
                char c = id.Length > 0 ? char.ToUpperInvariant(id[id.Length - 1]) : 'X';
                if (c >= 'A' && c <= 'D') m_Preview[c - 'A' + 1] = true; else return false;
                break;
            case MatchFlowSessionType.CartRestock:
            case MatchFlowSessionType.CheckoutWindow:
            case MatchFlowSessionType.CheckoutRestock:
                m_Preview[0] = true;
                break;
            case MatchFlowSessionType.TutorialZoneLoot:
                for (int i = 1; i < 5; i++) m_Preview[i] = true;
                break;
            default:
                return false;
        }
        return true;
    }

    string m_LastPreviewLog;

    void TintAreas()
    {
        bool preview = UpdatePreview();
        string log = m_Director == null ? "no director" :
            $"profile={(m_Director.Profile != null ? m_Director.Profile.name : "-")} session={m_Director.CurrentSessionIndex} running={m_Director.IsRunning} preview={preview} " +
            $"[{m_Preview[0]},{m_Preview[1]},{m_Preview[2]},{m_Preview[3]},{m_Preview[4]}]";
        if (log != m_LastPreviewLog) { m_LastPreviewLog = log; MarmartFXDebugLog.Write("StoreLighting preview: " + log); }
        float step = Time.unscaledDeltaTime * S.previewFadeSpeed;
        for (int i = 0; i < 5; i++)
        {
            float target = !preview || m_Preview[i] ? 1f : 0f;
            m_AreaLevel[i] = m_LevelsStarted ? Mathf.MoveTowards(m_AreaLevel[i], target, step) : target;
        }
        m_LevelsStarted = true;

        foreach (var a in m_Area.Values)
            if (a.light != null)
                a.light.color = Color.Lerp(a.baseColor, AreaColor(a.area), S.areaTint) * m_AreaLevel[Mathf.Clamp(a.area, 0, 4)];
    }

    // ------------------------------------------------------------------ flicker lamps

    void BuildFlickerLamps()
    {
        foreach (var f in m_Flicker) if (f.light != null) Destroy(f.light.gameObject);
        m_Flicker.Clear();
        if (S.flickerLampCount <= 0) return;

        // Place them over the store floor: pick spread-out spots among the area indicator lights.
        var spots = new List<Vector3>();
        foreach (var a in m_Area.Values) if (a.light != null) spots.Add(a.light.transform.position);
        if (spots.Count == 0) { MarmartFXDebugLog.Write("StoreLighting: no area lights, no flicker lamps"); return; }

        var rng = new System.Random(S.seed);
        var chosen = new List<Vector3>();
        for (int tries = 0; tries < 400 && chosen.Count < S.flickerLampCount; tries++)
        {
            var p = spots[rng.Next(spots.Count)];
            bool far = true;
            foreach (var c in chosen) if ((new Vector2(c.x - p.x, c.z - p.z)).sqrMagnitude < S.flickerLampSpacing * S.flickerLampSpacing) { far = false; break; }
            if (far) chosen.Add(p);
        }
        for (int i = 0; i < chosen.Count; i++)
        {
            var go = new GameObject("Flicker Lamp " + i);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(chosen[i].x, S.flickerLampHeight, chosen[i].z);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = S.flickerLampColor;
            l.range = S.flickerLampRange;
            l.intensity = S.flickerLampIntensity;
            l.shadows = LightShadows.None;
            float seed = (float)rng.NextDouble() * 100f;
            m_Flicker.Add(new FlickerLamp
            {
                light = l, baseIntensity = S.flickerLampIntensity, seed = seed,
                next = Time.time + Mathf.Lerp(S.flickerInterval.x, S.flickerInterval.y, (float)rng.NextDouble()),
            });
        }
    }

    void AnimateFlicker()
    {
        float t = Time.time;
        foreach (var f in m_Flicker)
        {
            if (f.light == null) continue;
            f.light.color = S.flickerLampColor;
            float k = 1f;
            if (S.flickeringLamps)
            {
                if (t >= f.next)
                {
                    f.end = t + Random.Range(S.flickerDuration.x, S.flickerDuration.y);
                    f.next = f.end + Random.Range(S.flickerInterval.x, S.flickerInterval.y);
                }
                if (t < f.end) k = Mathf.PerlinNoise(t * 22f, f.seed) > 0.5f ? 1f : 0.05f;
            }
            f.light.intensity = f.baseIntensity * k;
        }
    }

    // ------------------------------------------------------------------ shader side

    static readonly int k_Darken = Shader.PropertyToID("_MarmartFXDarken");
    static readonly int k_NoRefl = Shader.PropertyToID("_MarmartFXNoReflections");
    static readonly int k_ZoneMask = Shader.PropertyToID("_MarmartFXZoneMask");
    static readonly int k_DarkLevel = Shader.PropertyToID("_MarmartFXDarkLevel");
    static readonly int k_MaskGain = Shader.PropertyToID("_MarmartFXMaskGain");
    static readonly int k_MaskTint = Shader.PropertyToID("_MarmartFXMaskTint");
    static readonly int k_Softness = Shader.PropertyToID("_MarmartFXLightSoftness");
    static readonly int k_MaskStrength = Shader.PropertyToID("_MarmartFXLightMaskStrength");
    static readonly int k_SpecialCount = Shader.PropertyToID("_MFXSpecialCount");
    static readonly int k_SpecialPos = Shader.PropertyToID("_MFXSpecialPos");
    static readonly int k_SpecialCol = Shader.PropertyToID("_MFXSpecialCol");
    static readonly int k_SpecialDir = Shader.PropertyToID("_MFXSpecialDir");
    static readonly int k_SpecialCone = Shader.PropertyToID("_MFXSpecialCone");
    readonly Vector4[] m_SP = new Vector4[16], m_SC = new Vector4[16], m_SD = new Vector4[16], m_SK = new Vector4[16];

    void ApplyGlobals()
    {
        Shader.SetGlobalFloat(k_Darken, 0f);
        Shader.SetGlobalFloat(k_NoRefl, 0f);
        Shader.SetGlobalFloat(k_ZoneMask, 1f);
        Shader.SetGlobalFloat(k_DarkLevel, S.darkLevel);
        Shader.SetGlobalFloat(k_MaskGain, S.maskGain);
        Shader.SetGlobalFloat(k_MaskTint, S.maskTint);
        Shader.SetGlobalFloat(k_Softness, S.lightSoftness);
        Shader.SetGlobalFloat(k_MaskStrength, 0f);
        if (!m_FogSaved) { m_FogBase = RenderSettings.fog; m_FogSaved = true; }
        RenderSettings.fog = S.fog && m_FogBase;
    }

    /// Special lights glow on top of the dark store: the shaders draw them, the real light stays off
    /// so it does not open a daytime hole in the mask.
    void UploadSpecial()
    {
        int n = 0;
        foreach (var l in m_Special)
        {
            if (l == null) continue;
            var tag = l.GetComponent<MarmartFXSpecialLight>();
            bool on = l.gameObject.activeInHierarchy && (tag == null || tag.isActiveAndEnabled);
            l.enabled = false;
            if (!on || n >= 16) continue;
            float k = l.intensity * (tag != null ? tag.CurrentMultiplier() : 1f) * S.specialLightGain;
            Color c = l.color.linear * k;
            var p = l.transform.position;
            m_SP[n] = new Vector4(p.x, p.y, p.z, l.range);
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

    // ------------------------------------------------------------------ restore

    void Restore()
    {
        foreach (var a in m_Area.Values) if (a.light != null) a.light.color = a.baseColor;
        m_Area.Clear();
        m_RootArea.Clear();
        foreach (var l in m_Disabled) if (l != null) l.enabled = true;
        m_Disabled.Clear();
        foreach (var l in m_Special) if (l != null) l.enabled = true;
        m_Special.Clear();
        foreach (var f in m_Flicker) if (f.light != null) Destroy(f.light.gameObject);
        m_Flicker.Clear();
        m_FlickerKey = null;

        Shader.SetGlobalFloat(k_SpecialCount, 0f);
        Shader.SetGlobalFloat(k_Darken, 0f);
        Shader.SetGlobalFloat(k_NoRefl, 0f);
        Shader.SetGlobalFloat(k_ZoneMask, 0f);
        Shader.SetGlobalFloat(k_Softness, 0f);
        Shader.SetGlobalFloat(k_MaskStrength, 0f);
        if (m_FogSaved) { RenderSettings.fog = m_FogBase; m_FogSaved = false; }
        MarmartFXSpecialLight.AllowFlicker = true;
        m_Applied = false;
    }
}
