using System;
using UnityEngine;

/// <summary>
/// All gameplay-VFX settings for MarmartFX (shelf spill, boost trail, loot bubbles, store lighting,
/// cart juice). Stored as an asset so tweaks made in Play mode are kept.
/// Edited from Tools > MarmartFX > 特效面板.
/// </summary>
[CreateAssetMenu(menuName = "MarmartFX/VFX Settings", fileName = "MarmartFX_VFX")]
public class MarmartFXVFXSettings : ScriptableObject
{
    [Tooltip("把 MarmartFX 的运行日志写到 MarmartFX/Logs/runtime_log.txt（调试用，平时关掉）。")]
    public bool debugLog = false;

    [Tooltip("玩家 1~4 的颜色（轨迹、火花、撞车特效都用这个）。")]
    public Color[] playerColors =
    {
        new Color(0.20f, 0.62f, 1.00f, 1f), // P1 blue
        new Color(1.00f, 0.30f, 0.32f, 1f), // P2 red
        new Color(0.28f, 0.90f, 0.45f, 1f), // P3 green
        new Color(1.00f, 0.78f, 0.18f, 1f), // P4 yellow
    };

    public SpillSettings spill = new SpillSettings();
    public TrailSettings trail = new TrailSettings();
    public BubbleSettings bubble = new BubbleSettings();
    public StoreLightSettings lights = new StoreLightSettings();
    public JuiceSettings juice = new JuiceSettings();

    public Color PlayerColor(int playerId)
    {
        int i = Mathf.Clamp(playerId - 1, 0, playerColors.Length - 1);
        return playerColors.Length > 0 ? playerColors[i] : Color.white;
    }

    // ------------------------------------------------------------------

    [Serializable]
    public class SpillSettings
    {
        public bool enabled = true;

        [Header("触发 (Trigger)")]
        [Tooltip("货架碰撞体所在的图层（项目里货架是 Obstacles）。")]
        public LayerMask shelfLayers = 1 << 9;
        [Tooltip("撞击速度低于这个值不掉东西。")]
        public float minImpactSpeed = 2f;
        [Tooltip("同一个货架两次掉落之间的最短间隔（秒）。")]
        public float shelfCooldown = 0.6f;

        [Header("掉落数量 (Amount)")]
        public int minItemsPerHit = 2;
        public int maxItemsPerHit = 7;
        [Tooltip("达到这个撞击速度时掉最多的数量。")]
        public float fullImpactSpeed = 18f;
        [Tooltip("场上最多同时存在多少个掉落物，超过时最早的会缩小消失。")]
        public int maxItemsInScene = 80;
        [Tooltip("掉落物存在多少秒后自动消失，0 = 一直存在（只受数量上限限制）。")]
        public float itemLifetime = 0f;

        [Header("弹出 (Pop Out)")]
        public Vector2 outSpeed = new Vector2(2f, 5f);
        public Vector2 upSpeed = new Vector2(2.5f, 5f);
        [Tooltip("左右散开的角度（度）。")]
        public float spreadAngle = 70f;
        public float spinSpeed = 10f;
        [Tooltip("出现时从 0 放大的时间（秒），做出凭空冒出来的感觉。")]
        public float popInTime = 0.12f;
        [Tooltip("撞击处冒出一圈小星星（玩家颜色）。")]
        public bool hitBurst = true;
        [Tooltip("从货架上商品实际摆放的位置爆出：立式冰柜/货架从正面，卧式冰柜从上面。")]
        public bool spawnFromProductSpots = true;
        [Tooltip("高度小于占地宽度的这个比例就算卧式（从上面爆出）。")]
        [Range(0.1f, 1.5f)] public float lyingRatio = 0.6f;
        [Tooltip("比小车矮（高度 < 小车高度 × 这个倍数）的架子当作开口朝上：水果摊、矮冰柜、展示台，物品从正上方爆出。")]
        [Range(0f, 5f)] public float lowUnitCartRatio = 1.8f;

        [Header("物理 (Physics)")]
        [Tooltip("掉落物图层。Default 会和车、地面、货架都碰撞；不要用 Collectibles。")]
        public int itemLayer = 0;
        [Tooltip("每立方米质量，越小越容易被推走。")]
        public float density = 40f;
        public Vector2 massRange = new Vector2(0.05f, 0.4f);
        public float linearDamping = 0.6f;
        public float angularDamping = 0.6f;
        [Tooltip("货架里商品物体的名字前缀（如 Food_BaconBlock）。撞到货架时会随机复制这些物体弹出；找不到时退回按尺寸挑模型。")]
        public string productNamePrefix = "Food";
        [Tooltip("不会被爆出来的商品（名字开头匹配），比如缩放很大的模型。")]
        public string[] excludeProducts = { "Food_BoneInPorkChop" };
        [Tooltip("商品尺寸范围（米），超出的模型不会被当成商品。")]
        public float maxProductSize = 0.9f;
        public float minProductSize = 0.06f;
        public float itemScale = 1f;
        [Tooltip("掉落物用贴合模型形状的碰撞体（凸包）。关掉 = 用包围盒，形状不规则的蔬菜会显得碰撞体过大、浮在地上。")]
        public bool convexColliders = true;
    }

    [Serializable]
    public class TrailSettings
    {
        public bool enabled = true;
        [Tooltip("轨迹持续时间（秒）。")]
        public float time = 0.45f;
        public float width = 0.35f;
        [Tooltip("轨迹首端（贴着车的那一头）的宽度比例，越小越尖。")]
        [Range(0.05f, 1f)] public float headWidth = 0.3f;
        [Tooltip("HDR 亮度，配合 Bloom 发光。")]
        public float intensity = 2.5f;
        [Tooltip("从车中心往后、往下偏移（米）。")]
        public float backOffset = 0.6f;
        public float heightOffset = 0.15f;
        [Tooltip("两条轮迹的左右间距。")]
        public float sideSpacing = 0.45f;
        [Tooltip("可乐曼妥思道具加速时也显示轨迹。")]
        public bool includeColaBoost = true;
    }

    [Serializable]
    public class StoreLightSettings
    {
        [Tooltip("关店般的暗场景：只有灯照到的地方是正常画面。分区的亮灯用关卡里跟着比赛流程开关的区域指示灯（OutlineHighlight），这里只给它们上色。只在 Play 时生效，退出自动恢复。")]
        public bool enabled = true;
        [Tooltip("闪烁的灯：几盏暗一点的灯偶尔抖一下。关掉后它们稳定常亮（特殊灯的 Flicker 也变成常亮）。")]
        public bool flickeringLamps = true;
        [Tooltip("随机种子：换一个数字就换一套闪烁灯的位置。")]
        public int seed = 7;

        [Header("暗场景")]
        [Tooltip("灯照不到的地方保留多少亮度（0 = 全黑，1 = 不压暗）。")]
        [Range(0, 1)] public float darkLevel = 0.18f;
        [Tooltip("光斑多快达到全亮：越大光斑越大、中心越平。")]
        [Range(0.05f, 20)] public float maskGain = 2f;
        [Tooltip("灯光颜色给亮区染色的程度（0 = 完全原色）。")]
        [Range(0, 1)] public float maskTint = 0.55f;
        [Tooltip("灯光边缘：0 = 卡通硬分层，1 = 平滑渐变。")]
        [Range(0, 1)] public float lightSoftness = 1f;
        [Tooltip("保留场景的雾（雾会让画面发白发灰）。")]
        public bool fog = false;

        [Header("分区灯光（关卡的区域指示灯）")]
        [Tooltip("区域指示灯的父物体名字（包含其中任意一段文字就算）。它们由比赛流程自己开关和渐变，这里不改亮度，只上色。其他所有非方向光都会被关掉。")]
        public string[] areaLightRoots = { "Center Zone Lights", "Fresh Zone Lights", "Cold Storage Lights", "Fun and Fizz Lights", "HomeEssentials Lights", "OutlineHighlight" };
        [Tooltip("区域颜色的强度（0 = 保持指示灯原本的颜色）。")]
        [Range(0, 1)] public float areaTint = 0.6f;
        [Tooltip("中间区域。")]
        public Color centerColor = new Color(1f, 0.97f, 0.9f);
        [Tooltip("Zone A（Fresh 生鲜）。")]
        public Color zoneAColor = new Color(1f, 0.85f, 0.6f);
        [Tooltip("Zone B（Cold Storage 冷藏）。")]
        public Color zoneBColor = new Color(0.6f, 0.82f, 1f);
        [Tooltip("Zone C（HomeEssentials 家居）。")]
        public Color zoneCColor = new Color(1f, 0.78f, 0.55f);
        [Tooltip("Zone D（Fun and Fizz 零食饮料）。")]
        public Color zoneDColor = new Color(1f, 0.6f, 0.85f);
        [Tooltip("判断指示灯属于哪个 Zone 时的边界余量（米）。")]
        public float arenaPadding = 4f;
        [Tooltip("回合开始倒数时就显示第一段流程的灯光（其他区域先暗着），而不是倒数时全部亮、倒数结束才切换。")]
        public bool previewFirstSession = true;
        [Tooltip("倒数结束后其他区域的颜色恢复速度（每秒）。")]
        [Range(0.5f, 10)] public float previewFadeSpeed = 2f;

        [Header("特殊灯")]
        [Tooltip("特殊灯（挂 MarmartFXSpecialLight 组件，或名字以 Special 开头的灯）在暗处的亮度倍率。它们不受压暗，自己发光。")]
        [Range(0, 5)] public float specialLightGain = 1f;

        [Header("闪烁的灯")]
        [Tooltip("几盏（0 = 不要）。")]
        [Range(0, 12)] public int flickerLampCount = 4;
        [Range(0, 10)] public float flickerLampIntensity = 1.5f;
        [Tooltip("光斑范围（米）。")]
        [Range(1, 30)] public float flickerLampRange = 7f;
        [Tooltip("离地高度（米）。")]
        [Range(1, 15)] public float flickerLampHeight = 5f;
        [Tooltip("两盏灯之间最少隔多远（米）。")]
        [Range(0, 40)] public float flickerLampSpacing = 12f;
        public Color flickerLampColor = new Color(0.9f, 0.95f, 1f);
        [Tooltip("两次闪烁之间隔几秒（随机范围）。")]
        public Vector2 flickerInterval = new Vector2(2f, 9f);
        [Tooltip("每次闪烁持续几秒（随机范围）。")]
        public Vector2 flickerDuration = new Vector2(0.15f, 1.1f);
    }

    [Serializable]
    public class BubbleSettings
    {
        [Tooltip("把可拾取商品外面的 bubble 换成手绘滴颜料风格（运行时替换，原 prefab/材质不动）。")]
        public bool enabled = true;
        [Tooltip("用原 bubble 材质的颜色；关掉就用下面的颜色。")]
        public bool useOriginalColor = true;
        public Color paintColor = new Color(0.35f, 0.8f, 1f);
        [Tooltip("描边颜色 = 颜料色乘这个亮度。")]
        [Range(0, 1)] public float rimDarken = 0.45f;
        [Range(0, 1)] public float fillAlpha = 0.18f;
        [Range(0, 0.8f)] public float rimWidth = 0.28f;
        [Tooltip("描边粗细不均匀程度。")]
        [Range(0, 1)] public float rimJitter = 0.5f;
        [Tooltip("高光大小。")]
        [Range(0, 0.5f)] public float highlightSize = 0.012f;
        [Tooltip("形状抖动。")]
        [Range(0, 0.3f)] public float wobble = 0.06f;
        [Tooltip("底部滴颜料长度。")]
        [Range(0, 1.5f)] public float dripLength = 0.45f;
        [Range(3, 40)] public float dripColumns = 14f;
        [Range(0, 3)] public float dripSpeed = 0.35f;
        [Tooltip("每秒重画几次（手绘抖动），0 = 不抖。")]
        [Range(0, 24)] public float boilFps = 6f;
        [Tooltip("原 bubble 物体的名字。")]
        public string bubbleObjectName = "Fresnel Sphere Outline";
    }

    // ------------------------------------------------------------------

    [Serializable]
    public class JuiceSettings
    {
        [Header("车车相撞")]
        public bool collisionFx = true;
        [Tooltip("两车相对速度低于这个值不触发。")]
        public float collisionMinSpeed = 4f;
        [Tooltip("撞击点爆出的星星数量（速度越快越多）。")]
        [Range(0, 120)] public int collisionBurst = 56;
        public float collisionBurstSpeed = 12f;
        public float collisionBurstSize = 1.1f;
        [Tooltip("撞击点的白色冲击环大小。")]
        public float collisionRingSize = 4.5f;
        [Tooltip("撞击瞬间的大号白色星形闪光（0 = 关）。")]
        public float collisionFlashSize = 3.5f;
        [Tooltip("撞击时两个玩家镜头的震动强度（0-1）。")]
        [Range(0, 1)] public float collisionShake = 1f;

        [Header("被撞掉车（身上的车掉下来）")]
        [Tooltip("自己身上的车被撞掉时：自己车上大爆炸 + 强烈震屏 + 屏幕闪色 + 模糊冲击，掉下来的每辆车也爆一下。")]
        public bool lossFx = true;
        public Color lossFlashColor = new Color(1f, 0.22f, 0.18f, 1f);
        [Tooltip("屏幕闪色强度（边缘最强）。")]
        [Range(0, 1)] public float lossFlashStrength = 0.5f;
        [Tooltip("闪色持续时间（秒）。")]
        public float lossFlashTime = 0.4f;
        [Tooltip("掉车瞬间的径向模糊冲击强度。")]
        [Range(0, 0.5f)] public float lossBlur = 0.2f;

        [Header("结账 (Checkout)")]
        [Tooltip("结账时每结掉一辆车的镜头震动强度（0-1，0 = 关）。被撞掉车是 1。只有震动，没有闪色和爆点。\n" +
                 "Camera shake for each cart banked at checkout (0 = off). A crash loss is 1. Shake only: no flash, no bursts.")]
        [Range(0, 1)] public float checkoutShake = 0.8f;

        [Header("镜头震动")]
        [Tooltip("最大位移（米）。")]
        public float shakeMaxOffset = 1.8f;
        [Tooltip("最大旋转（度）。")]
        public float shakeMaxAngle = 6f;
        public float shakeFrequency = 22f;
        [Tooltip("震动衰减速度（每秒）。")]
        public float shakeDecay = 1.5f;

        [Header("加速特效")]
        public bool boostFx = true;
        [Tooltip("开始加速时车尾爆一圈玩家颜色的星星。")]
        [Range(0, 60)] public int boostStartBurst = 18;
        [Tooltip("加速中车尾持续喷出的火花（每秒）。")]
        public float boostSparkRate = 45f;
        public float boostSparkSize = 0.35f;
        [Tooltip("HDR 亮度。")]
        public float boostIntensity = 3f;

        [Header("加速镜头")]
        public bool boostCamera = true;
        [Tooltip("加速时镜头拉远多少（60 = 视野放大一倍，9 = 放大 15%）。\n" +
                 "How far the camera zooms out while speeding up (60 = twice the view, 9 = 15% more).")]
        public float boostFovKick = 4f;
        [Tooltip("张开 / 收回的速度。")]
        public float boostFovIn = 6f;
        public float boostFovOut = 3f;
        [Tooltip("加速开始时镜头的一下冲击震动。")]
        [Range(0, 1)] public float boostStartShake = 0.12f;
        [Tooltip("加速中持续的轻微震动。")]
        [Range(0, 0.5f)] public float boostHoldShake = 0.02f;
        [Tooltip("加速时周围场景的径向模糊拉伸强度（车附近保持清晰）。")]
        [Range(0, 0.4f)] public float boostBlur = 0.05f;
        [Tooltip("车周围保持清晰的半径（屏幕比例）。")]
        [Range(0, 0.8f)] public float boostBlurSharpRadius = 0.3f;

        [Header("漂移火花（后轮）")]
        public bool driftSparks = true;
        public float driftSparkRate = 70f;
        public float driftSparkSize = 0.22f;
        public float driftSparkSpeed = 5f;
        [Tooltip("漂移爆发每一级的火花颜色（1、2、3 级）。未到 1 级时是白色。每个分量不要超过 1，否则会变白。\n" +
                 "Spark colour for each drift burst level (1, 2, 3). White before level 1. Keep every channel at 1 or below, or it turns white.")]
        public Color[] driftLevelColors =
        {
            new Color(0.10f, 0.50f, 1.00f, 1f), // blue
            new Color(1.00f, 0.42f, 0.05f, 1f), // orange
            new Color(1.00f, 0.20f, 0.75f, 1f), // pink
        };
        [Tooltip("每升一级，火花和爆点变大变多的比例（0 = 每级一样）。\n" +
                 "How much bigger and denser the sparks and pops get per level (0 = the same at every level).")]
        [Range(0, 1)] public float driftLevelGrowth = 0.25f;

        [Header("漂移升级 / 爆发 (Drift Level Pop / Burst)")]
        [Tooltip("升级时后轮的爆点，以及松开漂移时的星星爆发和彩色火花。\n" +
                 "The pop at the rear wheels at each new level, and the stars and coloured sparks of the burst.")]
        public bool driftPops = true;
        public float driftPopStarSize = 0.5f;
        [Tooltip("升级时每个后轮的星星数量。Stars per rear wheel at a new level.")]
        [Range(0, 60)] public int driftLevelPopStars = 8;
        [Tooltip("升级时光环大小（0 = 关）。Ring size at a new level (0 = off).")]
        public float driftLevelPopRing = 1.3f;
        [Tooltip("松开爆发时每个后轮的星星数量。Stars per rear wheel when the burst starts.")]
        [Range(0, 60)] public int driftBurstStars = 14;
        [Tooltip("松开爆发时光环大小（0 = 关）。Ring size when the burst starts (0 = off).")]
        public float driftBurstRing = 2.2f;

        /// <summary>Level 1 = the first colour. Higher levels than there are colours use the last one.</summary>
        public Color DriftLevelColor(int level)
        {
            if (driftLevelColors == null || driftLevelColors.Length == 0) return Color.white;
            return driftLevelColors[Mathf.Clamp(level, 1, driftLevelColors.Length) - 1];
        }

        public float DriftLevelScale(int level) => 1f + driftLevelGrowth * Mathf.Max(0, level);
    }
}
