using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiBamin.UI
{
    /// <summary>双语态里中英文两条文字怎么摆。</summary>
    public enum BothLayout
    {
        /// <summary>中文一行、英文一行往下叠，字号按 bothScale 缩。适合标题、副题、短句、厅名。</summary>
        Stack,

        /// <summary>双语态仍只显示中文。给两类文字用：编号/印章这类并列了反而乱的，
        /// 以及长段导言——牌面尺寸写死在墙里，中文一段加英文一段必然溢出去。</summary>
        ChineseOnly
    }

    /// <summary>
    /// 环境文字的双语壳。挂在任何一块牌子的 Text 上，改 chinese / english 两条，
    /// 运行时跟着 LanguageDirector 换。与 InfoPanel 卡片是两套：卡片是浮空自适应高度的，
    /// 牌子是钉在墙上、尺寸写死的，所以这里不能让字号自由长。
    ///
    /// 三个坑，写在这里免得下次重踩：
    /// 1. 英文同字号比中文宽得多（中文一字一方，英文平均 0.5 字宽），
    ///    牌宽固定时英文要单独给 englishFontSize，否则横向溢出板边。
    /// 2. 字体行高只有 0.56 倍字号，中英叠在一起时行距要单独给，不能沿用中文的。
    /// 3. Text.preferredHeight 在编辑器里能直接算（不依赖 Canvas 布局），
    ///    所以双语态"叠不下就退回中文"可以做成自动的，不必逐块手调。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public class LocalizedLabel : MonoBehaviour
    {
        [Tooltip("中文原文。中文态显示这条。")]
        public string chinese = "";

        [Tooltip("英文译文。留空表示这块牌子不翻译。")]
        public string english = "";

        [Tooltip("英文态字号。0 表示沿用中文号。牌宽固定时英文要更小，否则横向溢出。")]
        public int englishFontSize;

        [Tooltip("英文态行距倍数。0 表示沿用原值。英文没有中文方块字的字身框，行距可以更紧。")]
        public float englishLineSpacing;

        [Tooltip("双语态怎么摆。长导言用 ChineseOnly，标题/短句用 Stack。")]
        public BothLayout bothLayout = BothLayout.Stack;

        [Tooltip("双语态字号比例，乘在中文原字号上。")]
        [Range(0.35f, 1f)] public float bothScale = 0.72f;

        [Tooltip("双语态行距倍数。")]
        public float bothLineSpacing = 1.45f;

        [Tooltip("双语态中英文之间空一行。段落类用 true，标题/短句用 false——" +
                 "标题只换行不空行，否则两行之间会豁出一道口子。")]
        public bool bothParagraph;

        [Tooltip("双语态的替代文字。留空则按 bothLayout 叠中文+英文；" +
                 "填了就只显示这一条（用英文号）。给\"中文太大、叠英文必然放不下\"的牌用，\n" +
                 "例如门厅馆名匾：中文 430 号的匾上没法再塞一行英文，改由下面的副题行说出馆名。")]
        public string bothOverride = "";

        /// <summary>上一次 Apply 时双语态是否因为放不下退回中文。预览工具拿它出体检报告。</summary>
        public bool FellBackToChinese { get; private set; }

        Text label;
        int chineseSize;
        float chineseSpacing;
        bool cached;

        public static void ApplyAll(LanguageMode mode)
        {
            var all = FindObjectsOfType<LocalizedLabel>(true);
            for (int i = 0; i < all.Length; i++)
            {
                all[i].Apply(mode);
            }
        }

        void Awake()
        {
            Ensure();
        }

        void OnEnable()
        {
            Ensure();
            LanguageDirector.Changed += Apply;
            Apply(LanguageDirector.Mode);
        }

        void OnDisable()
        {
            // 工程关掉了域重载，静态事件不会自己清空，必须在这里退订。
            LanguageDirector.Changed -= Apply;
            RestoreChineseSize();
        }

        public void Apply(LanguageMode mode)
        {
            Ensure();
            if (label == null)
            {
                return;
            }

            FellBackToChinese = false;

            if (string.IsNullOrEmpty(english))
            {
                WriteChinese();
                return;
            }

            if (mode == LanguageMode.English)
            {
                label.text = english;
                label.fontSize = englishFontSize > 0 ? englishFontSize : chineseSize;
                label.lineSpacing = englishLineSpacing > 0f ? englishLineSpacing : chineseSpacing;
                return;
            }

            if (mode == LanguageMode.Both && !string.IsNullOrEmpty(bothOverride))
            {
                label.text = bothOverride;
                label.fontSize = englishFontSize > 0 ? englishFontSize : chineseSize;
                label.lineSpacing = englishLineSpacing > 0f ? englishLineSpacing : chineseSpacing;
                return;
            }

            if (mode == LanguageMode.Both && bothLayout == BothLayout.Stack)
            {
                ApplyBoth();
                return;
            }

            WriteChinese();
        }

        /// <summary>
        /// 双语态的两行版。牌面尺寸写死在墙里，叠不下没有"长高"这条路，
        /// 只能把字号往下缩——缩到装得下为止，缩过头就退回中文。
        ///
        /// 为什么不是一次定死字号：中文标题常常已经占满整条标识带，
        /// 英文一叠上去就超一点点（实测多是 4–30 px）。按 room/pref 的比例一次收敛，
        /// 两轮之内就能落位，比给 30 块牌逐个手调字号靠谱。
        /// </summary>
        void ApplyBoth()
        {
            float scale = bothScale;

            for (int pass = 0; pass < 3; pass++)
            {
                label.fontSize = Mathf.RoundToInt(chineseSize * scale);
                label.lineSpacing = bothLineSpacing;
                label.text = bothParagraph
                    ? chinese + "\n\n" + english
                    : chinese + "\n" + english;

                float room = label.rectTransform.rect.height;
                if (room <= 1f)
                {
                    return;
                }

                float pref = label.preferredHeight;
                if (pref <= room)
                {
                    return;
                }

                float next = scale * Mathf.Clamp(room / pref * 0.97f, 0.70f, 1f);
                if (next < 0.30f)
                {
                    break;
                }
                scale = next;
            }

            FellBackToChinese = true;
            Debug.Log($"[LocalizedLabel] {name} 双语放不下（缩到 {chineseSize * scale:0} 号仍超），退回中文");
            WriteChinese();
        }

        void WriteChinese()
        {
            label.text = chinese;
            RestoreChineseSize();
        }

        void RestoreChineseSize()
        {
            if (label == null || !cached)
            {
                return;
            }

            label.fontSize = chineseSize;
            label.lineSpacing = chineseSpacing;
        }

        void Ensure()
        {
            if (label == null)
            {
                label = GetComponent<Text>();
                if (label == null)
                {
                    return;
                }
            }

            if (cached)
            {
                return;
            }

            // 老场景里没有填 chinese 的，把当前显示的字当原文，不至于一进 Play 就空白。
            if (string.IsNullOrEmpty(chinese))
            {
                chinese = label.text;
            }

            chineseSize = label.fontSize;
            chineseSpacing = label.lineSpacing;
            cached = true;
        }
    }
}
