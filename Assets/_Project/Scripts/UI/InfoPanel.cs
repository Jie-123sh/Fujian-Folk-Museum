using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 展品介绍卡。走近展台自动浮在展台前方，走开收回。
    ///
    /// 定位沿用 U 形改造之前那版：画布是展台 root 的子物体，localPosition 取
    /// offset，跟着展台一起走。每帧只做三件事——水平转向相机、按距离缩放、
    /// 淡入淡出。不自己推算落点，也不做多条件联合判定。
    ///
    /// 12/13 中途改成"按相机站位算落点 + InFront/TooClose 判定"，其中
    /// InFront 的点乘符号写反，每帧都判定人在卡片背面，卡片刚 Show 就被压回 0，
    /// 表现是走近彻底不出卡。教训：显隐本来就由 ExhibitPoint 的走近/离开事件
    /// 驱动，卡片自己只负责开关，不要再叠加"最近的一张""在不在正面"这类否决条件。
    ///
    /// 画布挂在展台 root 下，root 若被整体放大（燕尾脊那台 x 2.8、几台大件 1.6），
    /// offset 的 y/z 会跟着放大，这是有意的——大件展位本来就高一个规格。
    /// </summary>
    public class InfoPanel : MonoBehaviour
    {
        [Header("尺寸")]
        [Tooltip("卡片宽度与最小高度，单位米。高度按文字实高自适应，不足最小高度时补足。")]
        [SerializeField] Vector2 sizeMeters = new Vector2(1.50f, 1.05f);

        [Header("位置")]
        [Tooltip("z 是卡片从展台中心朝观众一侧探出的距离（米）。方向每帧按「观众站在哪一侧」算，"
                 + "不取展台自身朝向——各厅展台 yaw 不同，按局部 -Z 推有几个台会推到背面。"
                 + "y 是卡片中心的世界绝对高度，不乘展台缩放。")]
        // 12/13 深夜实测：0.70 时卡片正好落在玻璃罩前沿外侧 10 cm，
        // 1.5 m 宽的卡面比 0.92 的罩子宽，左右两侧仍然压在玻璃与台体上，
        // 燕尾脊、天井石、送王船三处读字都被柜框切。抬到 0.95，
        // 卡片离开罩面约 35 cm，卡与柜之间留出空气，字不再被切。
        [SerializeField] Vector3 offset = new Vector3(0f, 1.45f, 0.95f);

        [Tooltip("参考观看距离。站在这个距离上卡片保持基准大小，退远按比例缩小。")]
        [SerializeField] float refDistance = 1.20f;

        [SerializeField, Range(0.4f, 1.5f)] float minScale = 0.55f;
        [SerializeField, Range(0.8f, 2f)] float maxScale = 1.15f;

        [Tooltip("贴到卡片近前就淡出，别把整个视野糊住（卡片到人的距离，米）。")]
        [SerializeField] float nearFadeStart = 0.30f;

        [SerializeField] float nearFadeEnd = 0.65f;

        [Header("文字")]
        [SerializeField] int titleFontSize = 84;
        [SerializeField] int bodyFontSize = 52;
        [Tooltip("正文行距倍数。中文字形挤在一起读不动，1.30 是这类字号下试出来的。")]
        [SerializeField, Range(1f, 2f)] float lineSpacing = 1.30f;

        [Header("配色")]
        [SerializeField] Color backgroundColor = new Color(0.07f, 0.06f, 0.05f, 0.86f);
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
        float nearFade = 1f;

        const float UiToMeter = 0.001f;

        // 内边距与标题带，单位是画布像素（1 px = 1 mm）。
        // 标题带用固定像素而不用比例锚点：比例分界在加高的卡片上会被拉开，
        // 表现是标题贴顶、正文悬在卡片中段、中间一大块空白。
        const float PadX = 52f;
        const float PadTop = 40f;
        const float PadBottom = 68f;
        const float BandGap = 38f;

        void Awake()
        {
            Build();
            alpha = 0f;
            targetAlpha = 0f;
            ApplyAlpha();
        }

        void OnDestroy()
        {
            if (canvas != null)
            {
                Destroy(canvas.gameObject);
                canvas = null;
            }
        }

        void Build()
        {
            // 画布脱离展台层级：燕尾脊那台 root 被拉到 1.6~2.8 倍，留在父级下面
            // localScale 会被带歪，卡片跟着变形；位置每帧自己按展台中心算。
            var canvasGo = new GameObject("InfoCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(null, false);

            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 10;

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

        /// <summary>当前展示的展品名。PlateInspector 用它在"同一件再触发"时收起。</summary>
        public string CurrentKey { get; private set; }

        public bool IsShowing => targetAlpha > 0.5f;

        /// <summary>卡片在世界里的落点。预览工具用它摆机位。</summary>
        public Vector3 Anchor()
        {
            if (canvas == null)
            {
                return transform.position;
            }
            return canvas.transform.position;
        }

        public void Show(string title, string body)
        {
            CurrentKey = title;
            SetContent(title, body);
            targetAlpha = 1f;
        }

        public void Hide()
        {
            CurrentKey = null;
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

            if (cam == null && Camera.main != null)
            {
                cam = Camera.main.transform;
            }

            Vector3 center = transform.position;
            Vector3 pos;
            if (cam != null)
            {
                Vector3 toCam = cam.position - center;
                toCam.y = 0f;
                Vector3 side = toCam.sqrMagnitude > 0.01f ? toCam.normalized : transform.forward;
                pos = center + side * Mathf.Abs(offset.z);
            }
            else
            {
                pos = center + transform.forward * Mathf.Abs(offset.z);
            }
            pos.y = offset.y;          // 世界绝对高度
            canvas.transform.position = pos;

            if (cam != null)
            {
                Vector3 dir = canvas.transform.position - cam.position;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    // 可读面在画布局部 -Z，forward 指向背离相机的一侧
                    canvas.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

                    // 按距离等比缩放：远近看到的视角尺寸基本一致
                    float dist = dir.magnitude;
                    float scale = Mathf.Clamp(dist / Mathf.Max(0.1f, refDistance), minScale, maxScale);
                    canvas.transform.localScale = Vector3.one * (UiToMeter * scale);

                    // 贴到卡片近前就淡出，让位给器物本身
                    nearFade = Mathf.InverseLerp(nearFadeStart, nearFadeEnd, dist);
                }
            }

            if (!Mathf.Approximately(alpha, targetAlpha))
            {
                alpha = Mathf.MoveTowards(alpha, targetAlpha, Time.deltaTime / Mathf.Max(0.02f, fadeSeconds));
            }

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
