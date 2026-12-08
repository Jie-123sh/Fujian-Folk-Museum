using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunkenArchive.Environment
{
    /// <summary>
    /// 全馆唯一的环境状态源。所有跟"干湿"有关的切换都从这里发出去，
    /// 别的脚本只订阅事件、不许自己改 RenderSettings。
    ///
    /// 为什么必须集中：
    /// 四个展区 × 每区 5 件展品 × 三档水位 = 60 组表现。如果各处自己管自己，
    /// 一定会有某件展品在水下还在干燥反光，而且肉眼找不出来。
    /// 现在只有一个浮点 _Wetness，改一处，全馆同步。
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class EnvironmentStateController : MonoBehaviour
    {
        public enum WetnessState
        {
            Submerged,
            Ebbing,
            Dry
        }

        public static EnvironmentStateController Instance { get; private set; }

        [Header("参数表")]
        [Tooltip("留空时会去 Resources/WetnessProfile 找，再找不到就用内置默认值。")]
        [SerializeField] WetnessProfile profile;

        [Header("当前状态")]
        [Tooltip("1 = 水下，0.5 = 退潮，0 = 出水。手轮转多少这里就是多少。")]
        [SerializeField, Range(0f, 1f)] float wetness = 1f;

        [Header("可选接线")]
        [Tooltip("挂音频听筒的物体。填了就把低通滤波挂上去，水下声音会闷。")]
        [SerializeField] Transform audioListenerRoot;

        [Tooltip("勾上后每帧检查一次（给手轮连续驱动用）；不勾只在 SetWetness 时更新。")]
        [SerializeField] bool continuousWatch;

        /// <summary>湿度变化时广播。参数就是新的 _Wetness。</summary>
        public event Action<float> WetnessChanged;

        public float Wetness => wetness;
        public WetnessProfile Profile => profile;

        static readonly int WetnessId = Shader.PropertyToID("_Wetness");

        AudioLowPassFilter lowPass;
        float lastApplied = float.NaN;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[Environment] 场景里有多个 EnvironmentStateController，多余的已销毁。", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (profile == null)
            {
                profile = Resources.Load<WetnessProfile>("WetnessProfile");
            }
            if (profile == null)
            {
                // 没配资产也不让场景炸掉，直接用代码里的默认三档。
                profile = ScriptableObject.CreateInstance<WetnessProfile>();
                Debug.LogWarning("[Environment] 未找到 WetnessProfile 资产，已使用内置默认参数。");
            }

            if (audioListenerRoot != null)
            {
                lowPass = audioListenerRoot.GetComponent<AudioLowPassFilter>();
                if (lowPass == null)
                {
                    lowPass = audioListenerRoot.gameObject.AddComponent<AudioLowPassFilter>();
                }
            }

            Apply(wetness, true);
        }

        void Update()
        {
            if (continuousWatch)
            {
                Apply(wetness, false);
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>手轮、调试按钮、剧情触发器都调这个。传 0..1。</summary>
        public void SetWetness(float value)
        {
            wetness = Mathf.Clamp01(value);
            Apply(wetness, false);
        }

        /// <summary>按档位设置，方便搭场景时一键切。</summary>
        public void SetState(WetnessState state)
        {
            switch (state)
            {
                case WetnessState.Submerged: SetWetness(1f); break;
                case WetnessState.Ebbing: SetWetness(0.5f); break;
                case WetnessState.Dry: SetWetness(0f); break;
            }
        }

        void Apply(float w, bool force)
        {
            if (!force && Mathf.Abs(w - lastApplied) < 0.0005f)
            {
                return;
            }
            lastApplied = w;

            // 1) 材质：全局浮点，所有用 Wetness.shader 的材质立刻跟着变
            Shader.SetGlobalFloat(WetnessId, w);

            // 2) 环境：雾、环境光
            var s = profile.Sample(w);
            bool hasFog = s.fogDensity > 0.0001f;
            RenderSettings.fog = hasFog;
            if (hasFog)
            {
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogColor = s.fogColor;
                RenderSettings.fogDensity = s.fogDensity;
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = s.ambientColor;
            RenderSettings.ambientIntensity = s.ambientIntensity;

            // 3) 声音：水下的闷响
            if (lowPass != null)
            {
                lowPass.cutoffFrequency = s.audioLowPass;
            }

            WetnessChanged?.Invoke(w);
        }
    }
}
