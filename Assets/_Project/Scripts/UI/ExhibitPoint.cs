using UnityEngine;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.Exhibits
{
    /// <summary>
    /// 一个展位的总装：把"走近触发 → 出卡片 → 起声音"串起来。
    /// 20 个展台各挂一份，只改 info 与音频，逻辑共用。
    ///
    /// 重要约定：检视与摇转不能同时挂在同一件器物上。
    /// Inspectable 会把器物吸附到相机前的锚点上，HandCrank 则原地转 transform，
    /// 两者同时生效会互相覆盖姿态，表现是器物在手里乱跳。
    /// 所以每件器物只选一种：要么「拿起来看」，要么「抓住转」。
    /// </summary>
    [RequireComponent(typeof(ProximityTrigger))]
    public class ExhibitPoint : MonoBehaviour
    {
        [Header("内容")]
        [SerializeField] InspectableInfo info;

        [Header("接线")]
        [Tooltip("留空时自动在本物体或子物体里找 InfoPanel。有它就走近弹介绍卡。")]
        [SerializeField] InfoPanel panel;

        [Tooltip("没有介绍卡的展位（环绕件）才用名称条，留空时自动在本物体或子物体里找。")]
        [SerializeField] NameTag nameTag;

        [Tooltip("留空时自动取本物体上的 AudioSource。")]
        [SerializeField] AudioSource ambientAudio;

        [Tooltip("这台不弹卡片/名称条：讲解已经由旁边独立的说明立牌负责（福船）。" +
                 "勾上后走近什么都不浮出来，自检也不会再报「缺 NameTag」。")]
        public bool cardless;

        [Header("声音")]
        [Tooltip("走进范围后的目标音量。四五个展台同时在响会糊成一片，所以不要给太高。")]
        [SerializeField, Range(0f, 1f)] float targetVolume = 0.55f;

        [Tooltip("音量淡入淡出时长，避免走近时突然炸响。")]
        [SerializeField, Range(0.05f, 2f)] float fadeSeconds = 0.5f;

        [Header("调试")]
        [SerializeField] bool logProximity = false;

        ProximityTrigger trigger;
        float currentVolume;
        bool active;

        void Awake()
        {
            trigger = GetComponent<ProximityTrigger>();
            ResolveTargets();

            if (ambientAudio == null)
            {
                ambientAudio = GetComponent<AudioSource>();
            }

            if (ambientAudio != null)
            {
                ambientAudio.loop = true;
                ambientAudio.playOnAwake = false;
                ambientAudio.volume = 0f;
            }
        }

        /// <summary>
        /// 找本展位的卡片与名称条。除了 Awake 还在这里兜一次：
        /// 批处理与预览工具不跑 Awake，只靠 Awake 赋值会在那种路径下静默不出卡。
        /// </summary>
        void ResolveTargets()
        {
            if (nameTag == null)
            {
                nameTag = GetComponentInChildren<NameTag>(true);
            }
            if (panel == null)
            {
                panel = GetComponent<InfoPanel>();
            }
            if (panel == null)
            {
                panel = GetComponentInChildren<InfoPanel>(true);
            }
        }

        void OnEnable()
        {
            trigger.ProximityChanged += OnProximityChanged;
            LanguageDirector.Changed += OnLanguageChanged;
        }

        void OnDisable()
        {
            trigger.ProximityChanged -= OnProximityChanged;
            LanguageDirector.Changed -= OnLanguageChanged;
        }

        /// <summary>切语言时，正站在台前的这张卡要立刻换字，不用走开再回来。</summary>
        void OnLanguageChanged(LanguageMode mode)
        {
            if (active)
            {
                Show();
            }
        }

        void OnProximityChanged(bool inside)
        {
            active = inside;
            ResolveTargets();

            if (logProximity)
            {
                Debug.Log($"[Exhibit] {(inside ? "进入" : "离开")} {(info != null ? info.displayName : name)}", this);
            }

            // 走近直接弹介绍卡（12/13 用户定：按 F 在头显/桌面都触发不了，
            // 交互只能靠走近）。没有介绍卡的展位（环绕件）退回名称条，
            // 否则走到土楼中间会什么都没有。
            if (!inside || info == null)
            {
                if (panel != null)
                {
                    panel.Hide();
                }
                if (nameTag != null)
                {
                    nameTag.Hide();
                }
            }
            else
            {
                Show();
            }

            if (inside && ambientAudio != null && !ambientAudio.isPlaying)
            {
                ambientAudio.Play();
            }
        }

        /// <summary>按当前语言态把卡片或名称条顶起来。切语言与走近走同一条路。</summary>
        void Show()
        {
            if (info == null)
            {
                return;
            }

            var mode = LanguageDirector.Mode;

            if (panel != null)
            {
                panel.Show(info.TitleFor(mode), PlateInspector.BuildBody(info, mode), info.SubtitleFor(mode));
                if (nameTag != null)
                {
                    nameTag.Hide();
                }
                return;
            }

            if (nameTag != null)
            {
                // 名称条只有 1.2 m 宽一条，写不下中英两行名，双语态给「中文 / English」
                string title = mode == LanguageMode.Both && info.HasEnglish
                    ? info.displayName + " / " + info.displayNameEn
                    : info.TitleFor(mode);

                string meta;
                if (mode == LanguageMode.English && info.HasEnglish)
                {
                    meta = info.ShortLineFor(LanguageMode.English);
                }
                else
                {
                    meta = info.period + " \u00B7 " + info.region;
                }

                if (info.isReplica)
                {
                    meta += mode == LanguageMode.English ? "  \u00B7  replica" : "  \u00B7  复制件";
                }

                nameTag.Show(title, meta);
            }
        }

        void Update()
        {
            if (ambientAudio == null)
            {
                return;
            }

            float target = active ? targetVolume : 0f;
            if (Mathf.Approximately(currentVolume, target))
            {
                return;
            }

            currentVolume = Mathf.MoveTowards(currentVolume, target, Time.deltaTime / Mathf.Max(0.05f, fadeSeconds));
            ambientAudio.volume = currentVolume;

            // 声音完全淡出后停掉，省一点解码开销（Quest 上 20 路同时播是很贵的）
            if (!active && currentVolume <= 0.001f && ambientAudio.isPlaying)
            {
                ambientAudio.Stop();
            }
        }
    }
}
