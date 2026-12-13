using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 展品介绍卡。走近展台自动展开、走开收回。
    ///
    /// 12/13 最后一轮：按 F 的交互在头显和桌面都触发不了（GazeInteractable 那条
    /// 链路没生效），只留走近触发。走近弹出是用户要的效果——卡片浮在展品前面，
    /// 不挡视线也不用手柄。
    ///
    /// 位置固定在世界里：挂在展台前方 offset（默认 0.95 m）处，走到台前它就在
    /// 器物/展品前面，后退、转头都留在原处。不要改成每帧钉在相机前——那样走到
    /// 哪挡到哪，站进展位范围视野正中就糊住一块。
    ///
    /// 朝向只取水平：绕 Y 轴对着观众，抬头低头不跟。竖直方向跟着相机翻，在
    /// 头显里会像贴在人脸上。世界画布的可读面在局部 -Z，所以 forward 指向
    /// 背离观众一侧。
    ///
    /// 尺寸按观看距离等比缩放（不是固定屏幕占比）：站在 1.2 m 处是基准大小，
    /// 退到三米外字样跟着变小，与挂在墙上的实物牌一致。贴到 1 m 以内会糊住
    /// 整个视野，那时收起，让观众直接看器物。
    ///
    /// 画布生成后脱离展台层级：展台有的被拉到 2.8 倍宽（燕尾脊那台），
    /// 留在父级下面 localScale 会被带歪，卡片跟着变形。
    /// </summary>
    public class InfoPanel : MonoBehaviour
    {
        [Header("尺寸")]
        [Tooltip("卡片宽度与最小高度，单位米。高度按文字实高自适应，不足最小高度时补足。")]
        [SerializeField] Vector2 sizeMeters = new Vector2(1.50f, 1.05f);

        [Header("位置")]
        [Tooltip("挂点：z 是卡片离展台中心的水平距离（米，取绝对值），y 是卡片中心的世界高度。"
                 + "方向不取展台自身的朝向——各厅展台有的转 180°，按自身 +Z 推会推到展台背面、"
                 + "被柱子和柜体挡住。落点按「打开时观众站在哪一侧」算，卡片就落在展品前面。")]
        [SerializeField] Vector3 offset = new Vector3(0f, 1.55f, 0.95f);

        [Tooltip("参考观看距离。站在这个距离上卡片保持基准大小。")]
        [SerializeField] float refDistance = 1.20f;

        [SerializeField, Range(0.4f, 1.5f)] float minScale = 0.70f;
        [SerializeField, Range(0.8f, 2f)] float maxScale = 1.15f;

        [Tooltip("站到离展台中心这么近（米）就收起。按展台中心算而不是按卡片算——"
                 + "卡片本身就在台前 0.95 m，按卡片算会把刚进范围那一段也判成太近。")]
        [SerializeField] float nearHide = 1.05f;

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

        // 卡片一旦落地就不再挪：同一次展示里观众转身、后退，它都留在展台前面。
        Vector3 anchorPos;
        bool anchored;

        const float UiToMeter = 0.001f;

        // 内边距与标题带，单位是画布像素（1 px = 1 mm）。
        // 标题带用固定像素而不用比例锚点：比例分界在加高的卡片上会被拉开，
        // 表现是标题贴顶、正文悬在卡片中段、中间一大块空白。
        const float PadX = 52f;
        const float PadTop = 40f;
        const float PadBottom = 68f;
        const float BandGap = 38f;

        // 两个展位范围重叠时两张卡都亮着会挡住走道，只留离玩家最近的那张。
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

        /// <summary>当前展示的展品名。PlateInspector 用它在"同一件再按一次 F"时收起。</summary>
        public string CurrentKey { get; private set; }

        public bool IsShowing => targetAlpha > 0.5f;

        /// <summary>
        /// 卡片在世界里的落点：从展台中心朝观众那一侧推 offset.z 米，高度取绝对高度。
        /// 第一次算完就固定，直到下一次 Show——观众转身，卡片不跟着转。
        /// </summary>
        public Vector3 Anchor()
        {
            if (!anchored)
            {
                anchorPos = ComputeAnchor();
                anchored = true;
            }
            return anchorPos;
        }

        Vector3 ComputeAnchor()
        {
            Vector3 center = transform.position;
            Vector3 dir = transform.forward;

            if (cam != null)
            {
                Vector3 toCam = cam.position - center;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.01f)
                {
                    dir = toCam.normalized;
                }
            }

            Vector3 p = center + dir * Mathf.Abs(offset.z);
            p.y = offset.y;
            return p;
        }

        public void Show(string title, string body)
        {
            if (!Shown.Contains(this))
            {
                Shown.Add(this);
            }
            // 每次重新打开都按当前站位重新落一次点：观众从走道另一头过来，
            // 卡片也该落在他这一侧。
            anchored = false;
            CurrentKey = title;
            SetContent(title, body);
            targetAlpha = 1f;
        }

        public void Hide()
        {
            Shown.Remove(this);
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
            // 批处理里 Camera.main 可能为空（预览工具手动调 LateUpdate），
            // 位置先按挂点摆好，别让画布留在原点。
            Vector3 anchor = Anchor();
            CanvasPose(anchor);

            float want = targetAlpha;
            if (want > 0f && (!IsNearestShown() || !InFront(anchor) || TooClose(anchor)))
            {
                want = 0f;
            }

            if (!Mathf.Approximately(alpha, want))
            {
                alpha = Mathf.MoveTowards(alpha, want, Time.deltaTime / Mathf.Max(0.02f, fadeSeconds));
                ApplyAlpha();
            }
        }

        /// <summary>摆到挂点、按距离缩放、水平朝向观众。</summary>
        void CanvasPose(Vector3 anchor)
        {
            canvas.transform.position = anchor;

            if (cam == null)
            {
                canvas.transform.rotation = transform.rotation * Quaternion.Euler(0f, 180f, 0f);
                canvas.transform.localScale = Vector3.one * UiToMeter;
                return;
            }

            Vector3 toCam = cam.position - anchor;
            Vector3 flat = new Vector3(toCam.x, 0f, toCam.z);

            // 可读面在局部 -Z：forward 指向背离观众的一侧
            canvas.transform.rotation = flat.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(-flat.normalized, Vector3.up)
                : transform.rotation * Quaternion.Euler(0f, 180f, 0f);

            float dist = Mathf.Max(0.2f, toCam.magnitude);
            float s = Mathf.Clamp(dist / Mathf.Max(0.1f, refDistance), minScale, maxScale);
            canvas.transform.localScale = Vector3.one * (UiToMeter * s);
        }

        /// <summary>贴到展台边就收起，别把整个视野糊住。</summary>
        bool TooClose(Vector3 anchor)
        {
            if (cam == null)
            {
                return false;
            }
            return (cam.position - transform.position).sqrMagnitude < nearHide * nearHide;
        }

        /// <summary>
        /// 人是不是还在卡片正面。绕过卡片贴到展台边时人站到了卡片背后，
        /// 正对着的是背面的镜像字，还离脸二三十厘米，这种时候收起。
        /// </summary>
        bool InFront(Vector3 anchor)
        {
            if (cam == null)
            {
                return true;
            }
            Vector3 toCam = cam.position - anchor;
            if (toCam.sqrMagnitude < 0.0001f)
            {
                return true;
            }
            return Vector3.Dot(canvas.transform.forward, toCam.normalized) > 0.15f;
        }

        bool IsNearestShown()
        {
            if (!Shown.Contains(this))
            {
                return false;
            }

            Vector3 eye = cam != null ? cam.position : Vector3.zero;
            float mine = (Anchor() - eye).sqrMagnitude;
            for (int i = 0; i < Shown.Count; i++)
            {
                var other = Shown[i];
                if (other == null || other == this)
                {
                    continue;
                }
                if ((other.Anchor() - eye).sqrMagnitude < mine)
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
