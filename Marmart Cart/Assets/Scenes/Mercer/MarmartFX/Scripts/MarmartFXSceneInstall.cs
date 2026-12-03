using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Added to a game scene (e.g. Gameplay Scene 4P) by Tools > MarmartFX > 装入 Gameplay Scene 4P.
/// Lists the MarmartFX objects copied in from FX_TestScene, and in Play mode applies the rest of the
/// FX_TestScene setup at runtime only: FX_Renderer + post-processing on the scene's cameras, the
/// scene's own directional lights off, and FX_TestScene's ambient / fog / reflection settings.
/// Nothing else in the host scene is edited, so removing this object (and the listed roots)
/// restores the scene exactly. Use Tools > MarmartFX > 从 Gameplay Scene 4P 移除.
/// </summary>
[DisallowMultipleComponent]
public class MarmartFXSceneInstall : MonoBehaviour
{
    [Tooltip("从 FX_TestScene 复制进来的物体（移除时会一起删掉）。")]
    public List<GameObject> installedRoots = new List<GameObject>();

    [Header("运行时设置（只在 Play 时生效，不改场景里原有的物体）")]
    [Tooltip("相机使用的渲染器序号（FX_Renderer），-1 = 不改。")]
    public int rendererIndex = -1;
    public bool cameraPostProcessing = true;
    [Tooltip("关掉场景原有的方向光（FX_TestScene 里也是关掉的）。")]
    public bool disableSceneDirectionalLights = true;
    public bool applyRenderSettings = true;
    public RenderSettingsSnapshot renderSettings = new RenderSettingsSnapshot();

    RenderSettingsSnapshot m_Original;
    readonly HashSet<Camera> m_Cameras = new HashSet<Camera>();
    readonly List<Light> m_DisabledLights = new List<Light>();
    float m_NextScan;

    void Awake()
    {
        if (applyRenderSettings)
        {
            m_Original = RenderSettingsSnapshot.Capture();
            renderSettings.Apply();
        }
        if (disableSceneDirectionalLights)
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type != LightType.Directional || !l.enabled || l.gameObject.scene != gameObject.scene || IsInstalled(l.transform)) continue;
                l.enabled = false;
                m_DisabledLights.Add(l);
            }
        }
        ApplyCameras();
    }

    void Update()
    {
        // Player cameras can be spawned after load: keep checking for new ones.
        if (Time.unscaledTime < m_NextScan) return;
        m_NextScan = Time.unscaledTime + 0.5f;
        ApplyCameras();
    }

    void OnDestroy()
    {
        if (m_Original != null) m_Original.Apply();
        foreach (var l in m_DisabledLights) if (l != null) l.enabled = true;
    }

    void ApplyCameras()
    {
        foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (cam.gameObject.scene != gameObject.scene || !m_Cameras.Add(cam)) continue;
            var cd = cam.GetUniversalAdditionalCameraData();
            if (cd == null || cd.renderType != CameraRenderType.Base) continue;
            if (rendererIndex >= 0) cd.SetRenderer(rendererIndex);
            if (cameraPostProcessing) cd.renderPostProcessing = true;
        }
    }

    bool IsInstalled(Transform t)
    {
        foreach (var r in installedRoots)
            if (r != null && t.IsChildOf(r.transform)) return true;
        return false;
    }

    [Serializable]
    public class RenderSettingsSnapshot
    {
        public Light sun;
        public AmbientMode ambientMode = AmbientMode.Trilight;
        public Color ambientSkyColor, ambientEquatorColor, ambientGroundColor, ambientLight;
        public float ambientIntensity = 1f;
        public bool fog;
        public Color fogColor;
        public FogMode fogMode = FogMode.Linear;
        public float fogDensity, fogStartDistance, fogEndDistance;
        public float reflectionIntensity = 1f;
        public Material skybox;

        public static RenderSettingsSnapshot Capture() => new RenderSettingsSnapshot
        {
            sun = RenderSettings.sun,
            ambientMode = RenderSettings.ambientMode,
            ambientSkyColor = RenderSettings.ambientSkyColor,
            ambientEquatorColor = RenderSettings.ambientEquatorColor,
            ambientGroundColor = RenderSettings.ambientGroundColor,
            ambientLight = RenderSettings.ambientLight,
            ambientIntensity = RenderSettings.ambientIntensity,
            fog = RenderSettings.fog,
            fogColor = RenderSettings.fogColor,
            fogMode = RenderSettings.fogMode,
            fogDensity = RenderSettings.fogDensity,
            fogStartDistance = RenderSettings.fogStartDistance,
            fogEndDistance = RenderSettings.fogEndDistance,
            reflectionIntensity = RenderSettings.reflectionIntensity,
            skybox = RenderSettings.skybox,
        };

        public void Apply()
        {
            if (sun != null) RenderSettings.sun = sun;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientSkyColor = ambientSkyColor;
            RenderSettings.ambientEquatorColor = ambientEquatorColor;
            RenderSettings.ambientGroundColor = ambientGroundColor;
            RenderSettings.ambientLight = ambientLight;
            RenderSettings.ambientIntensity = ambientIntensity;
            RenderSettings.fog = fog;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogMode = fogMode;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogStartDistance = fogStartDistance;
            RenderSettings.fogEndDistance = fogEndDistance;
            RenderSettings.reflectionIntensity = reflectionIntensity;
            RenderSettings.skybox = skybox;
        }
    }
}
