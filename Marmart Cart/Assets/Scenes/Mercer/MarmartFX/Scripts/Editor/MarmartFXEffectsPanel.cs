using UnityEditor;
using UnityEngine;

/// <summary>
/// MarmartFX 特效面板: one place to switch every MarmartFX gameplay effect on/off (including the
/// flickering lamps) and tune its parameters. Everything is stored in
/// MarmartFX/Settings/MarmartFX_VFX.asset, so changes made in Play mode are kept.
/// Open with Tools > MarmartFX > 特效面板 (Ctrl+Shift+K).
/// </summary>
public class MarmartFXEffectsPanel : EditorWindow
{
    // Master switches: label, property path in MarmartFXVFXSettings, tooltip.
    static readonly (string label, string path, string tip)[] Switches =
    {
        ("撞货架掉落",   "spill.enabled",            "撞到货架时掉出商品。"),
        ("货架抖动",     "spill.shelfShake",         "被撞的货架抖一下。"),
        ("加速轨迹",     "trail.enabled",            "加速时车后的彩色轨迹。"),
        ("玩家高亮",     "highlight.enabled",        "玩家车的手绘描边和发光。"),
        ("吃到新车",     "eat.enabled",              "吃到新车时的爆点、冲击波和弹字。"),
        ("商品泡泡",     "bubble.enabled",           "地上商品泡泡的手绘滴颜料样式。"),
        ("车车相撞",     "juice.collisionFx",        "两车相撞的火花、冲击环和镜头震动。"),
        ("被撞掉车",     "juice.lossFx",             "身上的车被撞掉时的屏幕闪色和爆点。"),
        ("加速特效",     "juice.boostFx",            "加速时后轮的火花。"),
        ("加速镜头",     "juice.boostCamera",        "加速时镜头 FOV 拉伸、径向模糊和轻微震动。"),
        ("漂移火花",     "juice.driftSparks",        "漂移时后轮火花（按时长升级颜色）。"),
        ("超市灯光",     "lights.enabled",           "关店般的暗场景，区域指示灯跟着比赛流程把正在抢的区域照亮，并按区域上色。"),
        ("闪烁的灯",     "lights.flickeringLamps",   "几盏偶尔抖一下的暗灯。关掉后它们稳定常亮。"),
        ("Debug 日志",   "debugLog",                 "把运行日志写到 MarmartFX/Logs/runtime_log.txt（调试用，merge 前建议关掉）。"),
    };

    static readonly string[] Tabs = { "撞货架掉落", "加速轨迹", "玩家高亮", "吃到新车", "商品泡泡", "超市灯光", "撞车·加速·漂移", "玩家颜色" };
    static readonly string[] TabProps = { "spill", "trail", "highlight", "eat", "bubble", "lights", "juice", "playerColors" };

    SerializedObject m_SO;
    int m_Tab;
    Vector2 m_Scroll;

    [MenuItem("Tools/MarmartFX/特效面板 Effects Panel %#k", priority = 1)]
    public static void Open()
    {
        var w = GetWindow<MarmartFXEffectsPanel>();
        w.titleContent = new GUIContent("MarmartFX 特效");
        w.minSize = new Vector2(400, 460);
        w.Show();
    }

    void OnGUI()
    {
        var settings = MarmartFXSetup.GetOrCreateVFXSettings();
        if (m_SO == null || m_SO.targetObject != settings) m_SO = new SerializedObject(settings);
        m_SO.Update();

        m_Scroll = EditorGUILayout.BeginScrollView(m_Scroll);
        EditorGUILayout.Space(6);
        bool inScene = Object.FindObjectsByType<MarmartFXPlayerFX>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length > 0;
        if (!inScene)
        {
            EditorGUILayout.HelpBox("当前场景里没有 MarmartFX 特效物体（特效只在 FX_TestScene 里运行）。", MessageType.Info);
            if (UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path == MarmartFXSetup.ScenePath &&
                GUILayout.Button("把特效加入 FX_TestScene", GUILayout.Height(24)))
                MarmartFXSetup.VFXMenu();
        }

        DrawSwitches();
        EditorGUILayout.Space(8);
        DrawSceneInstall();
        EditorGUILayout.Space(8);
        DrawTabs();
        EditorGUILayout.EndScrollView();

        if (m_SO.ApplyModifiedProperties()) EditorUtility.SetDirty(settings);
    }

    void DrawSwitches()
    {
        EditorGUILayout.LabelField("总开关", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            const int cols = 2;
            for (int i = 0; i < Switches.Length; i += cols)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (i + c >= Switches.Length) { GUILayout.FlexibleSpace(); continue; }
                        var (label, path, tip) = Switches[i + c];
                        var p = m_SO.FindProperty(path);
                        if (p == null) { GUILayout.Label("缺少 " + path); continue; }
                        p.boolValue = EditorGUILayout.ToggleLeft(new GUIContent(label, tip), p.boolValue, GUILayout.MinWidth(150));
                    }
                }
            }
            EditorGUILayout.Space(2);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("全部打开")) SetAll(true);
                if (GUILayout.Button("全部关闭")) SetAll(false);
            }
        }
    }

    static void DrawSceneInstall()
    {
        EditorGUILayout.LabelField("装进正式场景", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("把 FX_TestScene 里的 MarmartFX 内容（特效、灯光、材质替换、调色）原样复制进 Gameplay Scene 4P / 2P，或者整个拿掉。再点一次「装入」会用 FX_TestScene 当前的状态替换旧的。", EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("装入 Gameplay Scene 4P", GUILayout.Height(26)))
                    EditorApplication.delayCall += MarmartFXSceneInstaller.Install4P;
                if (GUILayout.Button("从 4P 移除", GUILayout.Height(26)))
                    EditorApplication.delayCall += MarmartFXSceneInstaller.Remove4P;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("装入 Gameplay Scene 2P", GUILayout.Height(26)))
                    EditorApplication.delayCall += MarmartFXSceneInstaller.Install2P;
                if (GUILayout.Button("从 2P 移除", GUILayout.Height(26)))
                    EditorApplication.delayCall += MarmartFXSceneInstaller.Remove2P;
            }
        }
    }
    void SetAll(bool on)
    {
        foreach (var s in Switches)
        {
            if (s.path == "debugLog") continue; // debug log is never switched by the bulk buttons
            var p = m_SO.FindProperty(s.path);
            if (p != null) p.boolValue = on;
        }
    }

    void DrawTabs()
    {
        EditorGUILayout.LabelField("参数", EditorStyles.boldLabel);
        m_Tab = GUILayout.SelectionGrid(m_Tab, Tabs, 4, GUILayout.Height(48));
        EditorGUILayout.Space(4);

        var prop = m_SO.FindProperty(TabProps[m_Tab]);
        if (prop == null) return;
        if (prop.isArray && prop.propertyType != SerializedPropertyType.String)
        {
            for (int i = 0; i < prop.arraySize; i++)
                EditorGUILayout.PropertyField(prop.GetArrayElementAtIndex(i), new GUIContent("玩家 " + (i + 1)));
        }
        else
        {
            var it = prop.Copy();
            var end = prop.GetEndProperty();
            bool enter = true;
            while (it.NextVisible(enter) && !SerializedProperty.EqualContents(it, end))
            {
                enter = false;
                EditorGUILayout.PropertyField(it, true);
            }
        }

        if (Application.isPlaying && m_Tab == 0 && GUILayout.Button("清空所有掉落物", GUILayout.Height(24)))
            foreach (var sp in Object.FindObjectsByType<MarmartFXShelfSpill>(FindObjectsSortMode.None)) sp.ClearAll();
    }

    void OnInspectorUpdate() => Repaint();
}
