using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// One click: copy everything MarmartFX from FX_TestScene into a game scene, or take it out again.
///  - Copies every FX_TestScene root whose name contains "MarmartFX" (lighting root with the main
///    light / lamps / reflection probe / post volume, material swap, VFX object, ...), plus any other
///    object that carries a MarmartFX component or is a "Special..." light, with all their values.
///  - The camera renderer (FX_Renderer), post-processing, the disabled original directional light and
///    FX_TestScene's ambient / fog / reflection settings are stored on one record object and applied
///    in Play mode only (MarmartFXSceneInstall), so no existing object of the host scene is edited.
///  - Effect / light / style parameters live in MarmartFX assets, so both scenes share them.
/// Running Install again first removes the old copy, then copies the current FX_TestScene state.
/// </summary>
public static class MarmartFXSceneInstaller
{
    public const string Gameplay4P = "Assets/Scenes/Liang/Full Indie Summit 2026/Gameplay Scene 4P.unity";
    const string RecordName = "-------MarmartFX (从 FX_TestScene 装入)--------";

    [MenuItem("Tools/MarmartFX/装入 Gameplay Scene 4P", priority = 20)]
    public static void Install4P() => Install(Gameplay4P);

    [MenuItem("Tools/MarmartFX/从 Gameplay Scene 4P 移除", priority = 21)]
    public static void Remove4P() => Remove(Gameplay4P);

    public const string Gameplay2P = "Assets/Scenes/Liang/Full Indie Summit 2026/Gameplay Scene 2P.unity";

    [MenuItem("Tools/MarmartFX/装入 Gameplay Scene 2P", priority = 22)]
    public static void Install2P() => Install(Gameplay2P);

    [MenuItem("Tools/MarmartFX/从 Gameplay Scene 2P 移除", priority = 23)]
    public static void Remove2P() => Remove(Gameplay2P);

    public const string VGXTutorial2P = "Assets/Scenes/Liang/Full Indie Summit 2026/VGX Tutorial 2P.unity";
    public const string VGXTutorial4P = "Assets/Scenes/Liang/Full Indie Summit 2026/VGX Tutorial 4P.unity";

    [MenuItem("Tools/MarmartFX/装入 VGX Tutorial 2P", priority = 24)]
    public static void InstallVGX2P() => Install(VGXTutorial2P);

    [MenuItem("Tools/MarmartFX/从 VGX Tutorial 2P 移除", priority = 25)]
    public static void RemoveVGX2P() => Remove(VGXTutorial2P);

    [MenuItem("Tools/MarmartFX/装入 VGX Tutorial 4P", priority = 26)]
    public static void InstallVGX4P() => Install(VGXTutorial4P);

    [MenuItem("Tools/MarmartFX/从 VGX Tutorial 4P 移除", priority = 27)]
    public static void RemoveVGX4P() => Remove(VGXTutorial4P);

    /// Every game scene the panel offers: button label, scene path.
    public static readonly (string label, string path)[] Targets =
    {
        ("Gameplay Scene 4P", Gameplay4P),
        ("Gameplay Scene 2P", Gameplay2P),
        ("VGX Tutorial 4P", VGXTutorial4P),
        ("VGX Tutorial 2P", VGXTutorial2P),
    };

    // ------------------------------------------------------------------

    public static void Install(string targetPath)
    {
        if (!CanEdit(targetPath)) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var target = EditorSceneManager.OpenScene(targetPath, OpenSceneMode.Single);
        int removed = RemoveFrom(target);
        var src = EditorSceneManager.OpenScene(MarmartFXSetup.ScenePath, OpenSceneMode.Additive);

        // FX_TestScene's render settings and camera renderer.
        SceneManager.SetActiveScene(src);
        var rs = MarmartFXSceneInstall.RenderSettingsSnapshot.Capture();
        int rendererIndex = -1;
        bool post = true;
        foreach (var cam in src.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)))
        {
            var cd = cam.GetUniversalAdditionalCameraData();
            if (cd == null || cd.renderType != CameraRenderType.Base) continue;
            rendererIndex = new SerializedObject(cd).FindProperty("m_RendererIndex").intValue;
            post = cd.renderPostProcessing;
            break;
        }
        SceneManager.SetActiveScene(target);

        var recordGo = new GameObject(RecordName);
        SceneManager.MoveGameObjectToScene(recordGo, target);
        var record = recordGo.AddComponent<MarmartFXSceneInstall>();
        record.rendererIndex = rendererIndex;
        record.cameraPostProcessing = post;

        var map = new Dictionary<Transform, Transform>();
        var sources = CollectSources(src);
        foreach (var go in sources)
        {
            var copy = Object.Instantiate(go);
            copy.name = go.name;
            copy.transform.SetParent(null, false);
            copy.transform.SetPositionAndRotation(go.transform.position, go.transform.rotation);
            copy.transform.localScale = go.transform.lossyScale;
            copy.SetActive(go.activeSelf);
            SceneManager.MoveGameObjectToScene(copy, target);
            record.installedRoots.Add(copy);
            MapHierarchy(go.transform, copy.transform, map);
        }
        // The sun points at FX_TestScene's main light: point it at the copied one.
        rs.sun = rs.sun != null && map.TryGetValue(rs.sun.transform, out var sunCopy) ? sunCopy.GetComponent<Light>() : null;
        record.renderSettings = rs;
        var swapCopy = record.installedRoots.Where(g => g != null).Select(g => g.GetComponentInChildren<MarmartFXMaterialSwap>(true)).FirstOrDefault(s => s != null);
        int extraMats = ExtendMaterialSwap(target, swapCopy);

        string names = string.Join("\n", sources.Select(s => "• " + s.name));
        EditorSceneManager.CloseScene(src, true);
        EditorSceneManager.MarkSceneDirty(target);
        EditorSceneManager.SaveScene(target);

        Debug.Log($"[MarmartFX] 已装入 {target.name}：{sources.Count} 个物体（替换了旧的 {removed} 个），补了 {extraMats} 个这个场景独有的材质。\n{names}");
        EditorUtility.DisplayDialog("MarmartFX",
            $"已把 FX_TestScene 的 MarmartFX 内容装入「{target.name}」并保存：\n\n{names}\n\n" +
            $"另外给这个场景独有的 {extraMats} 个材质（比如新地板）生成了塑料材质。\n" +
            "相机渲染器 / 后处理 / 原方向光 / 环境光和雾只在 Play 时切换，场景里原有的物体没有被修改。\n" +
            "参数和 FX_TestScene 共用同一套 MarmartFX 设置文件。", "OK");
    }

    public static void Remove(string targetPath)
    {
        if (!CanEdit(targetPath)) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var target = EditorSceneManager.OpenScene(targetPath, OpenSceneMode.Single);
        int removed = RemoveFrom(target);
        if (removed == 0)
        {
            EditorUtility.DisplayDialog("MarmartFX", $"「{target.name}」里没有装入的 MarmartFX 内容。", "OK");
            return;
        }
        EditorSceneManager.MarkSceneDirty(target);
        EditorSceneManager.SaveScene(target);
        Debug.Log($"[MarmartFX] 已从 {target.name} 移除 {removed} 个 MarmartFX 物体。");
        EditorUtility.DisplayDialog("MarmartFX", $"已从「{target.name}」移除 MarmartFX 内容（{removed} 个物体）并保存。", "OK");
    }

    public static bool IsInstalled(string targetPath)
    {
        var s = SceneManager.GetSceneByPath(targetPath);
        return s.IsValid() && s.isLoaded && s.GetRootGameObjects().Any(g => g.GetComponent<MarmartFXSceneInstall>() != null);
    }

    // ------------------------------------------------------------------

    static bool CanEdit(string targetPath)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("MarmartFX", "请先退出 Play 模式。", "OK");
            return false;
        }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(targetPath) == null || AssetDatabase.LoadAssetAtPath<SceneAsset>(MarmartFXSetup.ScenePath) == null)
        {
            EditorUtility.DisplayDialog("MarmartFX", "找不到场景：\n" + targetPath + "\n或 " + MarmartFXSetup.ScenePath, "OK");
            return false;
        }
        return true;
    }

    /// Deletes the record object and every object it installed. Returns how many objects were removed.
    static int RemoveFrom(Scene scene)
    {
        int n = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root == null) continue; // already removed as one of the installed objects
            var rec = root.GetComponent<MarmartFXSceneInstall>();
            if (rec == null) continue;
            foreach (var go in rec.installedRoots)
                if (go != null) { Object.DestroyImmediate(go); n++; }
            Object.DestroyImmediate(root);
        }
        return n;
    }

    /// Materials used in the target scene that FX_TestScene's swap list doesn't cover (e.g. new floors)
    /// get Toy Plastic copies (current style values) and are added to the copied swap only.
    static int ExtendMaterialSwap(Scene target, MarmartFXMaterialSwap swap)
    {
        if (swap == null) return 0;
        var shader = Shader.Find("MarmartFX/ToyPlastic");
        if (shader == null) return 0;
        var mats = new HashSet<Material>();
        foreach (var root in target.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || r is SpriteRenderer) continue;
                foreach (var m in r.sharedMaterials) if (m != null) mats.Add(m);
            }
        var style = MarmartFXSetup.ActiveStyle;
        int added = 0;
        foreach (var m in mats)
        {
            if (swap.sourceMaterials.Contains(m) || swap.toyMaterials.Contains(m) || !MarmartFXSetup.IsConvertible(m)) continue;
            var toy = MarmartFXSetup.GetOrCreateToy(m, shader);
            if (style != null) { style.ApplyToMaterial(toy); EditorUtility.SetDirty(toy); }
            swap.sourceMaterials.Add(m);
            swap.toyMaterials.Add(toy);
            added++;
        }
        if (added > 0) { EditorUtility.SetDirty(swap); AssetDatabase.SaveAssets(); }
        return added;
    }

    static List<GameObject> CollectSources(Scene src)
    {
        var roots = src.GetRootGameObjects();
        var result = roots.Where(r => r.name.Contains("MarmartFX") || HasOwnComponent(r)).ToList();
        foreach (var r in roots)
        {
            if (result.Contains(r)) continue;
            foreach (var t in r.GetComponentsInChildren<Transform>(true))
            {
                var go = t.gameObject;
                bool ours = HasOwnComponent(go) ||
                            (go.GetComponent<Light>() != null && go.name.StartsWith("Special", System.StringComparison.OrdinalIgnoreCase));
                if (!ours || result.Any(x => t.IsChildOf(x.transform))) continue;
                if (go.GetComponentInChildren<Camera>(true) != null)
                {
                    Debug.LogWarning($"[MarmartFX] 跳过 '{go.name}'：它带着相机，属于场景本身，不复制。");
                    continue;
                }
                result.Add(go);
            }
        }
        return result;
    }

    static bool HasOwnComponent(GameObject go) =>
        go.GetComponents<MonoBehaviour>().Any(m => m != null && m.GetType().Name.StartsWith("MarmartFX") && !(m is MarmartFXSceneInstall));

    static void MapHierarchy(Transform a, Transform b, Dictionary<Transform, Transform> map)
    {
        map[a] = b;
        for (int i = 0; i < a.childCount && i < b.childCount; i++) MapHierarchy(a.GetChild(i), b.GetChild(i), map);
    }
}
