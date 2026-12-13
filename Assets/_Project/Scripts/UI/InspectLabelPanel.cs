using ShanhaiBamin.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 检视铭牌：拿起器物时，视野右侧浮出名称、年代、地域与一句讲解。
    ///
    /// 为什么不挂在器物上：器物被吸附到相机前，还会被摇杆转着看，
    /// 挂在它身上的面板会跟着转，读两个字就得歪头。铭牌固定在人的视野右缘，
    /// 器物怎么转都不影响阅读。
    ///
    /// 不用父子约束而每帧重算世界坐标：VR 里相机由头显驱动，
    /// 父子关系会把头部的细微抖动原样传给面板，字会一直在颤。
    /// </summary>
    public class InspectLabelPanel : MonoBehaviour
    {
        [Header("位置（相对相机，单位米）")]
        [Tooltip("右侧 0.24、前方 0.46：落在视野右缘内侧。头显水平视野约 90 度，"
                 + "0.46 米处可见范围是 ±0.46 米，面板宽度加偏移不能超过这个数，否则右边缘被裁。")]
        [SerializeField] Vector3 viewOffset = new Vector3(0.24f, -0.02f, 0.46f);

        [Header("尺寸（米）")]
        [SerializeField] Vector2 sizeMeters = new Vector2(0.34f, 0.26f);

        [Header("字号（画布单位，1 单位 = 1 毫米）")]
        [SerializeField] int titleSize = 34;
        [SerializeField] int metaSize = 19;
        [SerializeField] int bodySize = 22;

        [Header("配色")]
        [SerializeField] Color backgroundColor = new Color(0.035f, 0.04f, 0.05f, 0.90f);
        [SerializeField] Color accentColor = new Color(0.95f, 0.72f, 0.34f, 1f);
        [SerializeField] Color metaColor = new Color(0.60f, 0.65f, 0.70f, 1f);
        [SerializeField] Color bodyColor = new Color(0.93f, 0.92f, 0.89f, 1f);

        [Header("动效")]
        [SerializeField, Range(0.05f, 0.8f)] float fadeSeconds = 0.22f;

        [Tooltip("滑入距离（米）。从右往左滑进视野，比硬出现温和。")]
        [SerializeField, Range(0f, 0.15f)] float slideIn = 0.05f;

        const float UnitToMeter = 0.001f;

        Canvas canvas;
        CanvasGroup group;
        Text titleText;
        Text metaText;
        Text bodyText;
        Transform cam;
        float alpha;
        float targetAlpha;

        void Awake()
        {
            Build();
            alpha = 0f;
            targetAlpha = 0f;
            group.alpha = 0f;
            canvas.enabled = false;
        }

        void OnEnable()
        {
            Inspectable.LabelRequested += Show;
            Inspectable.LabelHidden += Hide;
        }

        void OnDisable()
        {
            Inspectable.LabelRequested -= Show;
            Inspectable.LabelHidden -= Hide;
        }

        void Build()
        {
            var canvasGo = new GameObject("LabelCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);

            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 20;

            group = canvasGo.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = sizeMeters / UnitToMeter;
            rect.localScale = Vector3.one * UnitToMeter;

            // 底色与左侧金色竖条：竖条是唯一的装饰，用来把铭牌和场景里的深色背景分开
            Stretch(MakeImage(canvasGo.transform, "BG", backgroundColor).rectTransform);

            var accent = MakeImage(canvasGo.transform, "Accent", accentColor);
            var accentRect = accent.rectTransform;
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.offsetMin = Vector2.zero;
            accentRect.offsetMax = new Vector2(6f, 0f);

            titleText = MakeText(canvasGo.transform, "Title", titleSize, accentColor, TextAnchor.UpperLeft);
            var titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.74f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(24f, 0f);
            titleRect.offsetMax = new Vector2(-22f, -16f);

            // 留 13% 给这行：19 号字的行高约 23 个画布单位，
            // 原来只给了 10%（26 单位）还带上下留白，结果整行被 Truncate 裁掉，
            // 表现是标题下面直接接了正文，年代和地域凭空消失
            metaText = MakeText(canvasGo.transform, "Meta", metaSize, metaColor, TextAnchor.UpperLeft);
            var metaRect = metaText.rectTransform;
            metaRect.anchorMin = new Vector2(0f, 0.61f);
            metaRect.anchorMax = new Vector2(1f, 0.74f);
            metaRect.offsetMin = new Vector2(24f, 0f);
            metaRect.offsetMax = new Vector2(-22f, -2f);

            var rule = MakeImage(canvasGo.transform, "Rule", new Color(1f, 0.72f, 0.34f, 0.28f));
            var ruleRect = rule.rectTransform;
            ruleRect.anchorMin = new Vector2(0f, 0.595f);
            ruleRect.anchorMax = new Vector2(1f, 0.60f);
            ruleRect.offsetMin = new Vector2(24f, 0f);
            ruleRect.offsetMax = new Vector2(-22f, 0f);

            bodyText = MakeText(canvasGo.transform, "Body", bodySize, bodyColor, TextAnchor.UpperLeft);
            bodyText.lineSpacing = 1.18f;
            var bodyRect = bodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 0.585f);
            bodyRect.offsetMin = new Vector2(24f, 14f);
            bodyRect.offsetMax = new Vector2(-22f, -4f);
        }

        Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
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
            text.verticalOverflow = VerticalWrapMode.Truncate;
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

        public void Show(InspectableInfo info)
        {
            if (info == null || titleText == null)
            {
                return;
            }

            titleText.text = info.displayName;
            metaText.text = info.isReplica
                ? $"{info.period}　·　{info.region}　·　复制件"
                : $"{info.period}　·　{info.region}";
            // 详情面板比检视铭牌多一行材质与工艺
            var craft = info.BuildCraftLine();
            bodyText.text = string.IsNullOrEmpty(craft)
                ? info.description
                : $"{craft}\n{info.description}";

            Current = info;
            targetAlpha = 1f;
        }

        /// <summary>当前展示的展品。PlateInspector 用它在"同一件再按一次 F"时收起。</summary>
        public InspectableInfo Current { get; private set; }

        public void Hide()
        {
            Current = null;
            targetAlpha = 0f;
        }

        void LateUpdate()
        {
            if (canvas == null)
            {
                return;
            }

            if (Mathf.Abs(targetAlpha - alpha) > 0.001f)
            {
                alpha = Mathf.MoveTowards(alpha, targetAlpha, Time.deltaTime / Mathf.Max(0.02f, fadeSeconds));
                group.alpha = alpha;
                canvas.enabled = alpha > 0.005f;
            }
            else if (alpha <= 0.005f)
            {
                canvas.enabled = false;
            }

            if (!canvas.enabled)
            {
                return;
            }

            if (cam == null)
            {
                cam = Camera.main != null ? Camera.main.transform : null;
                if (cam == null)
                {
                    return;
                }
            }

            float slide = Mathf.SmoothStep(1f, 0f, alpha);
            Vector3 pos = cam.position
                          + cam.right * (viewOffset.x + slideIn * slide)
                          + cam.up * viewOffset.y
                          + cam.forward * viewOffset.z;

            canvas.transform.position = pos;
            canvas.transform.rotation = Quaternion.LookRotation(pos - cam.position, cam.up);
        }
    }
}
