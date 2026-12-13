using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 展品信息卡片。走近展台时浮在器物上方，显示器物名与一句讲解，始终转向玩家。
    ///
    /// 为什么整个 UI 用代码生成而不是做 prefab：
    /// 20 个展台要挂 20 份，prefab 一旦漏挂 RectTransform 的某个锚点，
    /// 表现是文字跑到画布外面，在 VR 里很难判断是配置错了还是代码错了。
    /// 代码生成只有一份来源，改一次 20 个一起变。
    ///
    /// 字体：Unity 内置字体不含中文字形，直接用它中文会显示成方框。
    /// 这里优先找系统里的中文字体，找不到才退回内置字体（届时需要换成导入的开源中文字体）。
    /// </summary>
    public class InfoPanel : MonoBehaviour
    {
        [Header("尺寸")]
        [Tooltip("面板实际宽度与高度，单位是米。")]
        [SerializeField] Vector2 sizeMeters = new Vector2(0.85f, 0.56f);

        [Tooltip("相对本物体的偏移。0.45 米大约在器物上方一拳处。")]
        [SerializeField] Vector3 offset = new Vector3(0f, 0.45f, 0f);

        [Header("文字")]
        [SerializeField] int titleFontSize = 44;
        [SerializeField] int bodyFontSize = 26;

        [Header("配色")]
        [SerializeField] Color backgroundColor = new Color(0.05f, 0.05f, 0.06f, 0.88f);
        [SerializeField] Color titleColor = new Color(1f, 0.85f, 0.50f, 1f);
        [SerializeField] Color bodyColor = new Color(0.90f, 0.90f, 0.88f, 1f);

        [Header("动效")]
        [Tooltip("淡入淡出时长。")]
        [SerializeField, Range(0.05f, 1f)] float fadeSeconds = 0.25f;

        [Tooltip("如果文字背对玩家，勾这个翻转 180 度。")]
        [SerializeField] bool flipFacing = false;

        Canvas canvas;
        CanvasGroup group;
        RectTransform canvasRect;
        Text titleText;
        Text bodyText;
        Transform cam;
        float alpha;
        float targetAlpha;
        float nearFade = 1f;

        const float UiToMeter = 0.001f;

        // 卡片内边距与标题带（像素）。标题带用固定像素而不用比例锚点：
        // 比例锚点（原来的 0.62 分界）在加高的卡片上会按比例拉开标题与正文，
        // 表现是标题贴顶、正文悬在卡片中段、中间一大块空白——12/13 实机即此。
        const float PadTop = 16f;
        const float BandGap = 10f;
        const float PadBottom = 18f;

        // 卡片保持"恒定视角大小"：2.2 m 以外按原尺寸（0.85 m 宽），
        // 走近了按距离等比缩小。之前固定尺寸在 0.6 m 处会占满大半个视野，
        // 把展品整个盖住——VR 里最难受的就是这个。
        const float RefDistance = 2.2f;
        const float MinScale = 0.30f;

        void Awake()
        {
            Build();
            alpha = 0f;
            targetAlpha = 0f;
            ApplyAlpha();
        }

        void Build()
        {
            // 画布
            var canvasGo = new GameObject("InfoCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localPosition = offset;

            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 10;

            group = canvasGo.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            canvasRect = canvasGo.GetComponent<RectTransform>();
            // 宽度取配置值；高度先占位，Show() 里按标题带 + 正文实高收放，
            // 内容少的卡片不会在底部留一大块空底。
            canvasRect.sizeDelta = new Vector2(sizeMeters.x / UiToMeter, 420f);
            canvasRect.localScale = Vector3.one * UiToMeter;

            // 背景
            var bgGo = new GameObject("BG", typeof(RectTransform));
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bg = bgGo.AddComponent<Image>();
            bg.color = backgroundColor;
            Stretch(bgGo.GetComponent<RectTransform>());

            // 标题：贴顶的一条固定像素带（1.5 倍字号，容得下一行）
            titleText = MakeText(canvasGo.transform, "Title", titleFontSize, titleColor, TextAnchor.MiddleLeft);
            var titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(20f, -(PadTop + TitleBand()));
            titleRect.offsetMax = new Vector2(-20f, -PadTop);

            // 正文：紧贴标题带下沿，顶对齐；底部随自适应高度自然收口
            bodyText = MakeText(canvasGo.transform, "Body", bodyFontSize, bodyColor, TextAnchor.UpperLeft);
            var bodyRect = bodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.offsetMin = new Vector2(20f, PadBottom);
            bodyRect.offsetMax = new Vector2(-20f, -(PadTop + TitleBand() + BandGap));
        }

        float TitleBand()
        {
            return titleFontSize * 1.5f;
        }

        /// <summary>按当前文字实高收放卡片总高，内容少时不留空底。</summary>
        void FitHeight()
        {
            if (canvasRect == null || titleText == null || bodyText == null)
            {
                return;
            }

            float bandH = Mathf.Max(TitleBand(), titleText.preferredHeight + 8f);
            float h = PadTop + bandH + BandGap + bodyText.preferredHeight + PadBottom;
            var size = canvasRect.sizeDelta;
            size.y = Mathf.Max(h, 240f);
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

        public void Show(string title, string body)
        {
            SetContent(title, body);
            targetAlpha = 1f;
        }

        public void Hide()
        {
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
            // 淡入淡出
            if (!Mathf.Approximately(alpha, targetAlpha))
            {
                alpha = Mathf.MoveTowards(alpha, targetAlpha, Time.deltaTime / Mathf.Max(0.02f, fadeSeconds));
                ApplyAlpha();
            }

            // 始终面向玩家
            if (canvas == null)
            {
                return;
            }

            if (cam == null && Camera.main != null)
            {
                cam = Camera.main.transform;
            }
            if (cam == null)
            {
                return;
            }

            Vector3 dir = canvas.transform.position - cam.position;
            if (dir.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Quaternion look = Quaternion.LookRotation(dir.normalized, Vector3.up);
            if (flipFacing)
            {
                look *= Quaternion.Euler(0f, 180f, 0f);
            }
            canvas.transform.rotation = look;

            // 按距离等比缩放：远近看到的视角尺寸基本一致
            float dist = dir.magnitude;
            float scale = Mathf.Clamp(dist / RefDistance, MinScale, 1.15f);
            canvas.transform.localScale = Vector3.one * (UiToMeter * scale);

            // 贴到器物跟前（<1 m）时卡片让位，让观众看清东西本身。
            // 卡片挂在器物前方 0.85 m，再走近它就转到身后去了，
            // 不淡出会突然"翻到背后"，看着像 bug。
            nearFade = Mathf.InverseLerp(0.55f, 1.05f, dist);
            ApplyAlpha();
        }

        void ApplyAlpha()
        {
            float a = alpha * nearFade;
            if (group != null)
            {
                group.alpha = a;
            }
            if (canvas != null)
            {
                canvas.enabled = a > 0.005f;
            }
        }
    }
}
