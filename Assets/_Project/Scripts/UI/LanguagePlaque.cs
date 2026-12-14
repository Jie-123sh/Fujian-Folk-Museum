using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.Interaction;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 门厅「语言」牌。站到牌前两秒切一次语言态，走开不计时。
    ///
    /// 为什么头显非做这块牌：L 键在头显里根本按不到，而演示时又必须能现场切
    /// （给评委看纯英文卡、给同学看中文卡）。牌面就是把键位换成"站两秒"，
    /// 不依赖手柄、不用射线、不用点击——Quest 上最容易失手的三件事都绕开了。
    ///
    /// 牌面画布由 IntroBuilder 构建期生成（批处理截图不跑 Awake，运行时建的画布
    /// 在截图里永远是空的），这里只拿引用来换颜色与进度。
    /// </summary>
    [RequireComponent(typeof(ProximityTrigger))]
    public class LanguagePlaque : MonoBehaviour
    {
        [Header("牌面")]
        [Tooltip("三行选项，构建期绑进来。当前态高亮，正在切的那一态按停留时长渐亮。")]
        public Text optionZh;
        public Text optionEn;
        public Text optionBoth;

        [Tooltip("底部一行，显示当前状态与操作提示。")]
        public Text hintText;

        [Header("交互")]
        [Tooltip("站多久切一次（秒）。太短会被人走过路过误切，两秒是站定的时间。")]
        [SerializeField, Range(0.5f, 5f)] float holdSeconds = 2f;

        [Header("配色")]
        [SerializeField] Color activeColor = new Color(1f, 0.84f, 0.45f, 1f);
        [SerializeField] Color idleColor = new Color(0.62f, 0.58f, 0.50f, 1f);
        [SerializeField] Color pendingColor = new Color(0.95f, 0.90f, 0.76f, 1f);

        ProximityTrigger trigger;
        float hold;
        bool inside;

        void Awake()
        {
            trigger = GetComponent<ProximityTrigger>();
            Refresh();
        }

        void OnEnable()
        {
            if (trigger == null)
            {
                trigger = GetComponent<ProximityTrigger>();
            }
            trigger.ProximityChanged += OnProximityChanged;
            LanguageDirector.Changed += OnLanguageChanged;
            Refresh();      // 恢复的记忆态可能与其他组件的 Awake 顺序无关，这里主动对一次
        }

        void OnDisable()
        {
            if (trigger != null)
            {
                trigger.ProximityChanged -= OnProximityChanged;
            }
            LanguageDirector.Changed -= OnLanguageChanged;
        }

        void OnProximityChanged(bool isInside)
        {
            inside = isInside;
            if (!isInside)
            {
                hold = 0f;
                Refresh();
            }
        }

        void OnLanguageChanged(LanguageMode mode)
        {
            Refresh();
        }

        void Update()
        {
            if (!inside)
            {
                return;
            }

            hold += Time.deltaTime;

            var next = (LanguageMode)(((int)LanguageDirector.Mode + 1) % 3);
            float t = Mathf.Clamp01(hold / Mathf.Max(0.1f, holdSeconds));

            // 正在切的那一态从灰渐变到亮：站着的两秒里能看到"还在不在计时"，
            // 否则人不知道站够没有，会来回挪。
            SetColor(next, Color.Lerp(idleColor, pendingColor, t));

            if (hold >= holdSeconds)
            {
                hold = 0f;      // 切完重新计时：站着不动每两秒走一态，中文→英文→双语
                if (LanguageDirector.Instance != null)
                {
                    LanguageDirector.Instance.Cycle();
                }
                else
                {
                    Debug.LogWarning("[LanguagePlaque] 场景里没有 LanguageDirector，语言切不了");
                    inside = false;
                }
            }
        }

        void Refresh()
        {
            var mode = LanguageDirector.Mode;
            SetColor(LanguageMode.Chinese, mode == LanguageMode.Chinese ? activeColor : idleColor);
            SetColor(LanguageMode.English, mode == LanguageMode.English ? activeColor : idleColor);
            SetColor(LanguageMode.Both, mode == LanguageMode.Both ? activeColor : idleColor);

            if (hintText != null)
            {
                hintText.text = "当前：" + LanguageDirector.LabelOf(mode)
                                + "    站近两秒切换  ·  桌面按 L";
            }
        }

        void SetColor(LanguageMode mode, Color color)
        {
            var text = mode == LanguageMode.Chinese ? optionZh
                : mode == LanguageMode.English ? optionEn
                : optionBoth;
            if (text != null)
            {
                text.color = color;
            }
        }
    }
}
