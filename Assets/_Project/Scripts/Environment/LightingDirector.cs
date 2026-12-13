using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShanhaiBamin.Environment
{
    /// <summary>
    /// 全馆唯一的光照与雾的驱动源。别的脚本只许读，不许自己改 RenderSettings。
    ///
    /// 为什么必须集中：
    /// 五个展厅各有自己的射灯与环境光。如果各处自己管自己，"走进山厅但雾还没散"
    /// 这类错误会出现，而且肉眼很难指认是哪一处没跟上。
    /// 现在只由一个 Director 写四个全局量，改一处全场同步。
    ///
    /// 检测所在厅不用物理触发器，改成每帧判断玩家坐标落在哪个 GalleryZone 的包围盒里。
    /// 触发器方案要么给玩家挂 Rigidbody，要么给每面墙挂，配置点多、漏一个就不触发，
    /// 而包围盒判定只依赖厅的尺寸，没有配置之外的失败可能。
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class LightingDirector : MonoBehaviour
    {
        public static LightingDirector Instance { get; private set; }

        [Header("参数表")]
        [Tooltip("留空时会去 Resources/LightingProfile 找。")]
        [SerializeField] LightingProfile profile;

        [Header("场景引用")]
        [Tooltip("全馆唯一的方向光。色温与强度都由这里驱动。")]
        [SerializeField] Light mainLight;

        [Tooltip("留空时自动用 Camera.main。")]
        [SerializeField] Transform player;

        [Header("调试")]
        [SerializeField] bool logZoneChanges = true;

        [Header("开场")]
        [Tooltip("进馆时从暗到亮的过渡时长。配合开馆磬，给「入馆」一个起点。0 = 不做开场。")]
        [SerializeField, Range(0f, 8f)] float introFadeSeconds = 4f;

        /// <summary>玩家进入新展厅时广播，参数是厅的索引 0..4。</summary>
        public event Action<int> ZoneChanged;

        public int CurrentZone => current;
        public int TargetZone => target;
        public LightingProfile Profile => profile;

        // 全局量：不写进 shader 的 Properties，避免材质资产把值锁住
        static readonly int AmbientTintId = Shader.PropertyToID("_AmbientTint");

        GalleryZone[] zoneVolumes;
        int current = -1;   // 当前已生效的厅
        int target = -1;    // 正在前往的厅

        Snap from;
        Snap to;
        float blendT;
        bool blending;

        struct Snap
        {
            public Color ambient;
            public float ambientIntensity;
            public Color fog;
            public float fogDensity;
            public Color light;
            public float lightIntensity;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[Lighting] 场景里有多个 LightingDirector，多余的已销毁。", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (profile == null)
            {
                profile = Resources.Load<LightingProfile>("LightingProfile");
            }
            if (profile == null)
            {
                // 没配资产也不让场景炸掉，直接用代码里的默认五档。
                profile = ScriptableObject.CreateInstance<LightingProfile>();
                Debug.LogWarning("[Lighting] 未找到 LightingProfile 资产，已使用内置默认参数。");
            }
        }

        void Start()
        {
            zoneVolumes = FindObjectsOfType<GalleryZone>();
            if (zoneVolumes == null || zoneVolumes.Length == 0)
            {
                Debug.LogWarning("[Lighting] 场景里没有 GalleryZone，光照不会随厅切换。");
            }

            if (player == null && Camera.main != null)
            {
                player = Camera.main.transform;
            }

            // 开局直接落到玩家所在厅。要做开场渐亮的话，先落到一个压暗的版本，
            // 再在 introFadeSeconds 里升到正式档——渐变走的还是同一套 blending 管线，
            // 不另开一条写 RenderSettings 的路。
            int start = DetectZone();
            if (start >= 0)
            {
                current = start;
                target = start;
                if (introFadeSeconds > 0.01f)
                {
                    var full = SnapshotOf(profile.Get(start));
                    var dark = full;
                    dark.ambientIntensity *= 0.3f;
                    dark.lightIntensity *= 0.25f;
                    from = dark;
                    to = full;
                    blending = true;
                    blendT = 0f;
                    Apply(dark, true);
                }
                else
                {
                    Apply(SnapshotOf(profile.Get(start)), true);
                }
                RefreshZoneReflection(start);
            }
        }

        void Update()
        {
            if (blending)
            {
                blendT += Time.deltaTime / Mathf.Max(0.01f, profile.transitionSeconds);
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(blendT));
                Apply(LerpSnap(from, to, t), false);
                if (blendT >= 1f)
                {
                    blending = false;
                    current = target;
                    // 过渡结束再刷反射：过渡途中刷新等于把半途的光烘进 cubemap，
                    // 玩家站定后看到的是上一次插值的颜色，反而更假
                    RefreshZoneReflection(current);
                }
                return;
            }

            int detected = DetectZone();
            if (detected >= 0 && detected != target)
            {
                BeginTransition(detected);
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>手动切厅（调试用）。索引 0..4。</summary>
        public void ForceZone(int index)
        {
            if (profile == null || index < 0 || index >= profile.Count)
            {
                return;
            }
            current = index;
            target = index;
            blending = false;
            blendT = 1f;
            Apply(SnapshotOf(profile.Get(index)), true);
            RefreshZoneReflection(index);
            ZoneChanged?.Invoke(index);
        }

        /// <summary>
        /// 只刷当前厅的探针。五个厅全刷的话，每次换厅要额外渲染三十个面
        /// （5 探针 × 6 面），而玩家只看得到眼前这个厅。
        /// </summary>
        void RefreshZoneReflection(int index)
        {
            if (zoneVolumes == null)
            {
                return;
            }

            for (int i = 0; i < zoneVolumes.Length; i++)
            {
                var z = zoneVolumes[i];
                if (z != null && z.ZoneIndex == index)
                {
                    z.RefreshReflection();
                    return;
                }
            }
        }

        void BeginTransition(int index)
        {
            from = SnapshotOf(profile.Get(current >= 0 ? current : index));
            to = SnapshotOf(profile.Get(index));
            target = index;
            blending = true;
            blendT = 0f;

            ZoneChanged?.Invoke(index);
            if (logZoneChanges)
            {
                Debug.Log($"[Lighting] 进入 {profile.Get(index).zoneName}");
            }
        }

        int DetectZone()
        {
            if (zoneVolumes == null)
            {
                return -1;
            }

            // 头显相机要等 XR 子系统起来才启用，Start 那一刻 Camera.main 多半还是 null。
            // 只在 Start 找一次的话，player 会一直是空的，换厅永远不切光不切雾。
            if (player == null && Camera.main != null)
            {
                player = Camera.main.transform;
                Debug.Log("[Lighting] 补找到主相机，开始按玩家位置切厅");
            }

            if (player == null)
            {
                return -1;
            }

            Vector3 p = player.position;
            for (int i = 0; i < zoneVolumes.Length; i++)
            {
                var z = zoneVolumes[i];
                if (z != null && z.Contains(p))
                {
                    return z.ZoneIndex;
                }
            }
            return -1;
        }

        Snap SnapshotOf(LightingProfile.ZoneLighting z)
        {
            return new Snap
            {
                ambient = z.ambientColor,
                ambientIntensity = z.ambientIntensity,
                fog = z.fogColor,
                fogDensity = z.fogDensity,
                light = z.lightColor,
                lightIntensity = z.lightIntensity
            };
        }

        static Snap LerpSnap(Snap a, Snap b, float t)
        {
            return new Snap
            {
                ambient = Color.Lerp(a.ambient, b.ambient, t),
                ambientIntensity = Mathf.Lerp(a.ambientIntensity, b.ambientIntensity, t),
                fog = Color.Lerp(a.fog, b.fog, t),
                fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t),
                light = Color.Lerp(a.light, b.light, t),
                lightIntensity = Mathf.Lerp(a.lightIntensity, b.lightIntensity, t)
            };
        }

        void Apply(Snap s, bool teleport)
        {
            // 0) 全院氛围倍率：1 = 白天，<1 = 夜里（AmbienceSwitcher 改这个）
            float scale = Mathf.Clamp(AmbienceScale, 0.05f, 2f);
            Color ambient = Color.Lerp(s.ambient, NightTint, Mathf.Clamp01(1f - scale));

            // 1) 雾：密度为 0 时关掉 fog，否则渲染开销白付
            float density = s.fogDensity * scale;
            bool hasFog = density > 0.0001f;
            RenderSettings.fog = hasFog;
            if (hasFog)
            {
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogColor = Color.Lerp(s.fog, NightTint, Mathf.Clamp01(1f - scale));
                RenderSettings.fogDensity = density;
            }

            // 2) 环境光
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.ambientIntensity = s.ambientIntensity * scale;

            // 3) 主光
            if (mainLight != null)
            {
                mainLight.color = s.light;
                mainLight.intensity = s.lightIntensity * scale;
            }

            // 4) 全局染色：材质基础色乘这个，白色器物在暖厅会自然偏暖。
            //    只做 75% 的混合，全量混合会让海厅的冷蓝把器物压成灰。
            Shader.SetGlobalColor(AmbientTintId, Color.Lerp(Color.white, ambient, 0.75f));
        }

        /// <summary>全院氛围倍率。1 = 白天，0.35 = 夜里。由 AmbienceSwitcher 写入。</summary>
        public static float AmbienceScale = 1f;

        /// <summary>夜间环境色的去处：偏冷的深蓝，和馆内的暖灯形成对比。</summary>
        public static Color NightTint = new Color(0.10f, 0.13f, 0.22f);

        /// <summary>改了 AmbienceScale 之后立刻重算一次，不等下一次换厅。</summary>
        public void RefreshAmbience()
        {
            if (profile == null)
            {
                return;
            }
            Apply(SnapshotOf(profile.Get(current)), true);
        }
    }
}
