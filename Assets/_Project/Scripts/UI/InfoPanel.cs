using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 展品信息卡片。走到展台附近时出现在视线正前方，像一块举在眼前的牌子。
    ///
    /// 12/13 实机改过两次才定下来。第一版把卡片固定挂在器物上方偏一侧，
    /// 站在台前时它一半跑出画面，走近还得转头去找——用户连着两轮说"位置不对"。
    /// 现在每帧钉在相机前 panelDistance 米、与相机同姿态：视线落在哪儿，卡片就在哪儿。
    ///
    /// 为什么用世界空间画布而不是 Screen Space Overlay：
    /// 这个项目最后要出 Quest APK，Overlay 画布在头显里根本不参与双眼渲染，
    /// 桌面能看、戴上就没了。世界空间画布挂在相机前，桌面和 VR 用同一套表现。
    ///
    /// 画布生成后脱离展台层级：展台有的被拉到 2.8 倍宽（燕尾脊那台），
    /// 留在父级下面 localScale 会被带歪，卡片跟着变形。
    /// </summary>
    public class InfoPanel : MonoBehaviour
    {
        [Header("尺寸")]
        [Tooltip("卡片宽度与最小高度，单位米。高度按文字实高自适应，不足最小高度时补足。")]
        [SerializeField] Vector2 sizeMeters = new Vector2(1.60f, 1.05f);

        [Tooltip("卡片到相机的距离（米）。0.95 m 处 1.6 m 宽的卡片约占屏宽 67%。")]
        [SerializeField] float panelDistance = 0.95f;

        // 旧版把卡片当世界物件挂在器物旁，是相对器物而言的偏移。
        // 现在卡片跟着视线走，这个偏移不再参与布局；字段留着是为了构建脚本
        // 里那些 SerializedObject.FindProperty("offset") 不至于拿到 null。
        [SerializeField, HideInInspector] Vector3 offset = Vector3.zero;

        [Header("文字")]
        [SerializeField] int titleFontSize = 106;
        [SerializeField] int bodyFontSize = 54;
        [Tooltip("正文行距倍数。中文字形挤在一起读不动，1.28 是 44 号下试出来的。")]
        [SerializeField, Range(1f, 2f)] float lineSpacing = 1.30f;

        [Header("配色")]
        [SerializeField] Color backgroundColor = new Color(0.07f, 0.06f, 0.05f, 0.88f);
        [SerializeField] Color titleColor = new Color(1f, 0.84f, 0.45f, 1f);
        [SerializeField] Color bodyColor = new Color(0.93f, 0.92f, 0.89f, 1f);

        [Header("动效")]
        [Tooltip("淡入淡出时长。")]
        [SerializeField, Range(0.05f, 1f)] float fadeSeconds = 0.25f;

        Canvas canvas;
        CanvasGroup group;
        RectTransform canvasRect;
        Text titleText;
        Text bodyText;
        Transform cam;
        float alpha;
        float targetAlpha;

        const float UiToMeter = 0.001f;

        // 内边距与标题带，单位是画布像素（1 px = 1 mm）。
        // 标题带用固定像素而不用比例锚点：比例分界在加高的卡片上会被拉开，
        // 表现是标题贴顶、正文悬在卡片中段、中间一大块空白。
        const float PadX = 140f;
        const float PadTop = 62f;
        const float PadBottom = 130f;
        const float BandGap = 112f;

        // 同时站在两个展位范围内时，两张卡片会完全重叠（都钉在视线前），
        // 只留离玩家最近的那张。
        static readonly List<InfoPanel> Shown = new List<InfoPanel>();

        void Awake()
        {
            Build();
            alpha = 0f;
            targetAlpha = 0f;
            ApplyAlpha();
        }

        void OnDisable()
        {
            Shown.Remove(this);
            targetAlpha = 0f;
            alpha = 0f;
            ApplyAlpha();
        }

        void OnDestroy()
        {
            Shown.Remove(this);
            if (canvas != null)
            {
                Destroy(canvas.gameObject);
                canvas = null;
            }
        }

        void Build()
        {
            var canvasGo = new GameObject("InfoCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(null, false);

            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 20;

            group = canvasGo.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(sizeMeters.x / UiToMeter, sizeMeters.y / UiToMeter);
            canvasRect.localScale = Vector3.one * UiToMeter;

            var bgGo = new GameObject("BG", typeof(RectTransform));
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bg = bgGo.AddComponent<Image>();
            bg.color = backgroundColor;
            bg.raycastTarget = false;
            Stretch(bgGo.GetComponent<RectTransform>());

            // 标题：贴顶的一条固定像素带
            titleText = MakeText(canvasGo.transform, "Title", titleFontSize, titleColor, TextAnchor.MiddleLeft);
            var titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(PadX, -(PadTop + TitleBand()));
            titleRect.offsetMax = new Vector2(-PadX, -PadTop);

            // 正文：紧贴标题带下沿，顶对齐；底部随自适应高度自然收口
            bodyText = MakeText(canvasGo.transform, "Body", bodyFontSize, bodyColor, TextAnchor.UpperLeft);
            bodyText.lineSpacing = lineSpacing;
            var bodyRect = bodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.offsetMin = new Vector2(PadX, PadBottom);
            bodyRect.offsetMax = new Vector2(-PadX, -(PadTop + TitleBand() + BandGap));
        }

        float TitleBand()
        {
            return titleFontSize * 1.28f;
        }

        /// <summary>按当前文字实高收放卡片总高，不足最小高度时补到最小高度。</summary>
        void FitHeight()
        {
            if (canvasRect == null || titleText == null || bodyText == null)
            {
                return;
            }

            float bandH = Mathf.Max(TitleBand(), titleText.preferredHeight + 10f);
            float h = PadTop + bandH + BandGap + bodyText.preferredHeight + PadBottom;
            var size = canvasRect.sizeDelta;
            size.y = Mathf.Max(h, sizeMeters.y / UiToMeter);
            canvasRect.sizeDelta = size;
        }

        Text MakeText(Transform parent, string name, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            text.font = UiFont.Resolve(size);
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public void Show(string title, string body)
        {
            if (!Shown.Contains(this))
            {
                Shown.Add(this);
            }
            SetContent(title, body);
            targetAlpha = 1f;
        }

        public void Hide()
        {
            Shown.Remove(this);
            targetAlpha = 0f;
        }

        public void SetContent(string title, string body)
        {
            if (titleText != null)
            {
                titleText.text = title;
            }
            if (bodyText != null)
            {
                bodyText.text = body;
            }
            FitHeight();
        }

        void LateUpdate()
        {
            if (canvas == null)
            {
                return;
            }

            float want = targetAlpha;
            if (want > 0f && !IsNearestShown())
            {
                want = 0f;
            }

            if (!Mathf.Approximately(alpha, want))
            {
                alpha = Mathf.MoveTowards(alpha, want, Time.deltaTime / Mathf.Max(0.02f, fadeSeconds));
                ApplyAlpha();
            }

            if (cam == null && Camera.main != null)
            {
                cam = Camera.main.transform;
            }
            if (cam == null)
            {
                return;
            }

            // 钉在视线正前方，与相机同姿态。VR 里头部有侧倾时卡片跟着歪一点，
            // 比固定竖直看着更稳——头一歪卡片还正着，反而像贴在墙上。
            canvas.transform.position = cam.position + cam.rotation * new Vector3(0f, 0f, panelDistance);
            canvas.transform.rotation = cam.rotation;
            canvas.transform.localScale = Vector3.one * UiToMeter;
        }

        bool IsNearestShown()
        {
            if (!Shown.Contains(this))
            {
                return false;
            }

            Vector3 eye = cam != null ? cam.position : Vector3.zero;
            float mine = (transform.position - eye).sqrMagnitude;
            for (int i = 0; i < Shown.Count; i++)
            {
                var other = Shown[i];
                if (other == null || other == this)
                {
                    continue;
                }
                if ((other.transform.position - eye).sqrMagnitude < mine)
                {
                    return false;
                }
            }
            return true;
        }

        void ApplyAlpha()
        {
            if (group != null)
            {
                group.alpha = alpha;
            }
            if (canvas != null)
            {
                canvas.enabled = alpha > 0.005f;
            }
        }
    }
}
