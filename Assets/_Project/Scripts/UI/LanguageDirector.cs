using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShanhaiBamin.UI
{
    /// <summary>全馆语言态。中文 / 英文 / 中英并置三档，一次切换所有卡片跟着变。</summary>
    public enum LanguageMode
    {
        Chinese = 0,
        English = 1,
        Both = 2
    }

    /// <summary>
    /// 语言总控。全馆只有一个，挂在 Museum 下，场景重建时由 SceneBuilder 生成。
    ///
    /// 两个入口：
    /// 1. 桌面/编辑器按 L 循环三态（门厅语言牌上写着这个键）；
    /// 2. 头显里站到门厅「语言」牌前两秒，由 LanguagePlaque 调 Cycle()。
    ///    头显没有键盘，光靠键位等于没有入口。
    ///
    /// 为什么状态放静态而不全靠实例：批处理与预览工具不进 Play，没有 Awake，
    /// 实例是空的。CardPreview 要出三态对照图，只能走静态覆盖口子。
    ///
    /// 静态事件在关闭域重载的工程里不会自己清空（本工程就设了
    /// enterPlayModeOptions = DisableDomainReload），订阅方必须在 OnDisable 退订，
    /// 否则第二次 Play 会调到已销毁的对象上。
    /// </summary>
    public class LanguageDirector : MonoBehaviour
    {
        [Tooltip("开机时的语言态。")]
        [SerializeField] LanguageMode startMode = LanguageMode.Chinese;

        [Tooltip("记住上次选择。桌面演示时省得每次进 Play 都按三下 L。")]
        [SerializeField] bool remember = true;

        [Tooltip("打开/关闭键盘切换。头显打包时关掉也不影响语言牌。")]
        [SerializeField] bool keyboardShortcut = true;

        [Tooltip("循环切换键。门厅语言牌上印着这个键名。")]
        [SerializeField] Key cycleKey = Key.L;

        const string PrefKey = "ShanhaiBamin.LanguageMode";

        public static LanguageDirector Instance { get; private set; }

        /// <summary>切换完成。参数是新语言态。</summary>
        public static event Action<LanguageMode> Changed;

        static bool previewOverride;
        static LanguageMode previewMode;

        [Tooltip("当前语言态，只读。")]
        public LanguageMode Current { get; private set; }

        /// <summary>当前语言态。没有实例时退回中文，预览覆盖优先。</summary>
        public static LanguageMode Mode
        {
            get
            {
                if (previewOverride)
                {
                    return previewMode;
                }
                return Instance != null ? Instance.Current : LanguageMode.Chinese;
            }
        }

        public static bool IsDual => Mode == LanguageMode.Both;
        public static bool NeedsEnglish => Mode != LanguageMode.Chinese;

        void Awake()
        {
            Instance = this;

            if (remember && PlayerPrefs.HasKey(PrefKey))
            {
                Current = (LanguageMode)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey), 0, 2);
            }
            else
            {
                Current = startMode;
            }

            // 恢复的记忆值可能和构建时写的默认不一样，开局广播一次，
            // 让已经建好的名称条/语言牌对上状态（它们 Awake 可能早于本组件）。
            Changed?.Invoke(Current);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            if (!keyboardShortcut)
            {
                return;
            }

            var kb = Keyboard.current;
            if (kb != null && kb[cycleKey].wasPressedThisFrame)
            {
                Cycle();
            }
        }

        public void Set(LanguageMode mode)
        {
            if (Current == mode)
            {
                return;
            }

            Current = mode;
            if (remember)
            {
                PlayerPrefs.SetInt(PrefKey, (int)mode);
                PlayerPrefs.Save();
            }
            Changed?.Invoke(Current);
        }

        public LanguageMode Cycle()
        {
            Set((LanguageMode)(((int)Current + 1) % 3));
            return Current;
        }

        /// <summary>语言态的中文标签，语言牌与调试日志共用。</summary>
        public static string LabelOf(LanguageMode mode)
        {
            switch (mode)
            {
                case LanguageMode.English: return "English";
                case LanguageMode.Both: return "双语";
                default: return "中文";
            }
        }

        /// <summary>
        /// 批处理/编辑器预览用的强制语言态。不进 Play、没有实例时也能出三种版式。
        /// 用完必须 ResetPreview()，否则后续截图会一直停在最后那一态。
        /// </summary>
        public static void PreviewSet(LanguageMode mode)
        {
            previewOverride = true;
            previewMode = mode;
        }

        public static void ResetPreview()
        {
            previewOverride = false;
        }

        /// <summary>按 L 的提示文案。写在语言牌上，键盘与语言牌是同一件事的两种入口。</summary>
        public string ShortcutHint => "L";
    }
}
