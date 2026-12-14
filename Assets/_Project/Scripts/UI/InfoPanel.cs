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

        [SerializeField, Range(0.4f, 1.5f)] float minScale = 0.45f;
        [SerializeField, Range(0.8f, 2f)] float maxScale = 1.15f;

        [Tooltip("卡片与观众之间至少留出的水平距离（米）。人再近，卡片就朝展台方向回收，"
                 + "不再固定在 0.95 m 处顶到脸上。")]
        [SerializeField] float keepClear = 0.70f;

        // 12/14：原来 0.30~0.65 就淡出，玩家一站到玻璃柜前（卡片距人 0.4~0.5 m）
        // 整张卡就压到快透明，看着像"走近了文字反而没有"。现在只有真的贴到眼前
        // 0.35 m 以内才让位，正常观展距离全程可读。
        [Tooltip("贴到卡片近前就淡出（卡片到人的距离，米）。")]
        [SerializeField] float nearFadeStart = 0.15f;

        [SerializeField] float nearFadeEnd = 0.35f;

        [Header("文字")]
        [SerializeField] int titleFontSize = 84;
        [SerializeField] int bodyFontSize = 52;
        [Tooltip("正文行距倍数。中文字形挤在一起读不动，1.30 是这类字号下试出来的。")]
        [SerializeField, Range(1f, 2f)] float lineSpacing = 1.30f;

        [Header("双语")]
        [Tooltip("双语态的标题字号。中英同卡时正文与标题都要让一档，否则卡片高过 1.3 m。")]
        [SerializeField] int dualTitleFontSize = 72;

        [SerializeField] int dualBodyFontSize = 44;

        [Tooltip("双语态英文副标题的字号。夹在标题与正文之间，比标题小一档。")]
        [SerializeField] int subtitleFontSize = 54;

        [Tooltip("双语态的正文行距倍数。字体子集的行高只有 0.56 倍字号，44 号配 1.30 时" +
                 "行距只有 26 px，中文方块字直接压叠；1.70 推到 35 px，接近单语卡的行距，" +
                 "再高（1.90）卡片会撑到 1.7 m。")]
        [SerializeField, Range(1f, 3f)] float dualLineSpacing = 1.70f;

        [Header("配色")]
        [SerializeField] Color backgroundColor = new Color(0.07f, 0.06f, 0.05f, 0.86f);
        [SerializeField] Color titleColor = new Color(1f, 0.84f, 0.45f, 1f);
        [Tooltip("双语态英文副标题的颜色。比标题暗一档，让中文名仍然是最先读到的那行。")]
        [SerializeField] Color subtitleColor = new Color(0.92f, 0.80f, 0.58f, 1f);
        [SerializeField] Color bodyColor = new Color(0.93f, 0.92f, 0.89f, 1f);

        [Header("动效")]
        [Tooltip("淡入淡出时长。")]
        [SerializeField, Range(0.05f, 1f)] float fadeSeconds = 0.25f;

        Canvas canvas;
        CanvasGroup group;
        RectTransform canvasRect;
        RectTransform titleRect;
        RectTransform subRect;
        RectTransform bodyRect;
        Text titleText;
        Text subtitleText;
        Text bodyText;
        Transform cam;
        float alpha;
        float targetAlpha;
        float nearFade = 1f;
        float stageRadius = -1f;

        const float UiToMeter = 0.001f;

        // 内边距与标题带，单位是画布像素（1 px = 1 mm）。
        // 标题带用固定像素而不用比例锚点：比例分界在加高的卡片上会被拉开，
        // 表现是标题贴顶、正文悬在卡片中段、中间一大块空白。
        const float PadX = 52f;
        const float PadTop = 40f;
        const float PadBottom = 68f;
        const float BandGap = 38f;
        const float SubGap = 26f;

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
            titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);

            // 双语态的英文副标题。只在双语态出现，默认关着；
            // 单独一条而不是塞进标题里：中文字体图集的行高不随字号等比放大，
            // 一个 Text 里写两行会压叠（铭牌那批 300 号字已经踩过）。
            subtitleText = MakeText(canvasGo.transform, "Subtitle", subtitleFontSize, subtitleColor, TextAnchor.MiddleLeft);
            subRect = subtitleText.rectTransform;
            subRect.anchorMin = new Vector2(0f, 1f);
            subRect.anchorMax = new Vector2(1f, 1f);
            subtitleText.gameObject.SetActive(false);

            // 正文：紧贴标题带下沿，顶对齐；底部随自适应高度自然收口
            bodyText = MakeText(canvasGo.transform, "Body", bodyFontSize, bodyColor, TextAnchor.UpperLeft);
            bodyText.lineSpacing = lineSpacing;
            bodyRect = bodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);

            Layout();
        }

        float TitleBand()
        {
            return titleText != null ? titleText.fontSize * 1.28f : titleFontSize * 1.28f;
        }

        float SubBand()
        {
            return subtitleText != null ? subtitleText.fontSize * 1.30f : subtitleFontSize * 1.30f;
        }

        /// <summary>
        /// 按当前字号与"有没有副标题"重排三条带。字号随语言态变，
        /// 若只在 Build 里算一次，双语态切回中文后标题带会留着 72 号的高度。
        /// </summary>
        void Layout()
        {
            if (titleRect == null || bodyRect == null || subRect == null)
            {
                return;
            }

            bool hasSub = subtitleText != null && subtitleText.gameObject.activeSelf;

            titleRect.offsetMin = new Vector2(PadX, -(PadTop + TitleBand()));
            titleRect.offsetMax = new Vector2(-PadX, -PadTop);

            float top = PadTop + TitleBand();
            if (hasSub)
            {
                subRect.offsetMin = new Vector2(PadX, -(top + SubGap + SubBand()));
                subRect.offsetMax = new Vector2(-PadX, -(top + SubGap));
                top += SubGap + SubBand();
            }

            bodyRect.offsetMin = new Vector2(PadX, PadBottom);
            bodyRect.offsetMax = new Vector2(-PadX, -(top + BandGap));
        }

        /// <summary>按当前文字实高收放卡片总高，不足最小高度时补到最小高度。</summary>
        void FitHeight()
        {
            if (canvasRect == null || titleText == null || bodyText == null)
            {
                return;
            }

            bool hasSub = subtitleText != null && subtitleText.gameObject.activeSelf;
            float bandH = Mathf.Max(TitleBand(), titleText.preferredHeight + 10f);
            float h = PadTop + bandH + (hasSub ? SubGap + SubBand() : 0f)
                      + BandGap + bodyText.preferredHeight + PadBottom;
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

        /// <summary>
        /// 卡片总闸。录演示片时关掉，正常游玩必须是 true。
        ///
        /// 为什么录制要关：卡片是按距离补偿缩放的（见 Update 里的 dist / refDistance），
        /// 站多远看到的大小都差不多，所以它必然占掉大半个画面，
        /// 把正在演示的那件器物挡在后面。片子里的信息由字幕承担，不需要卡片再讲一遍。
        ///
        /// 功能本身还是要演一次：DemoFilm 在门厅那一段临时放闸，让观众看见"走近就弹"。
        /// </summary>
        public static bool Suppressed { get; set; }

        /// <summary>立刻收起场上所有卡片。开闸前先收一遍，避免旧卡留在画面上。</summary>
        public static void HideAll()
        {
            foreach (var p in FindObjectsOfType<InfoPanel>(true))
            {
                p.Hide();
            }
        }

        public void Show(string title, string body)
        {
            Show(title, body, null);
        }

        /// <summary>
        /// 显示一张卡。subtitle 只在双语态有值（英文展品名），传空就是单语版式。
        /// 字号随"有没有副标题"切换：双语卡内容多，正文 52 号会撑到 1.5 m 高。
        /// </summary>
        public void Show(string title, string body, string subtitle)
        {
            if (Suppressed)
            {
                return;
            }

            CurrentKey = title;
            SetContent(title, body, subtitle);
            targetAlpha = 1f;
        }

        public void Hide()
        {
            CurrentKey = null;
            targetAlpha = 0f;
        }

        public void SetContent(string title, string body)
        {
            SetContent(title, body, null);
        }

        public void SetContent(string title, string body, string subtitle)
        {
            bool dual = !string.IsNullOrEmpty(subtitle);

            if (titleText != null)
            {
                titleText.fontSize = dual ? dualTitleFontSize : titleFontSize;
                titleText.text = title;
            }
            if (bodyText != null)
            {
                bodyText.fontSize = dual ? dualBodyFontSize : bodyFontSize;
                bodyText.lineSpacing = dual ? dualLineSpacing : lineSpacing;
                bodyText.text = body;
            }
            if (subtitleText != null)
            {
                subtitleText.gameObject.SetActive(dual);
                subtitleText.text = dual ? subtitle : "";
            }

            Layout();

            // 画布在 alpha≈0 时是关着的（ApplyAlpha 里 canvas.enabled = a > 0.005），
            // 而 Canvas.ForceUpdateCanvases 只算启用的画布——不临时开一下，
            // Text.preferredHeight 会停在上一次的旧生成器上，卡片高度算错：
            // 双语卡第一次 Show 时直接撑到 1.6 m，正文底下留一大片空。
            bool wasEnabled = canvas != null && canvas.enabled;
            if (canvas != null)
            {
                canvas.enabled = true;
            }
            Canvas.ForceUpdateCanvases();
            if (canvasRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(canvasRect);
            }
            FitHeight();
            if (canvas != null)
            {
                canvas.enabled = wasEnabled;
            }
        }

        float StageRadius()
        {
            if (stageRadius > 0f)
            {
                return stageRadius;
            }

            var rends = GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0)
            {
                stageRadius = 0.55f;
                return stageRadius;
            }

            Vector3 c = transform.position;
            float r = 0f;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null)
                {
                    continue;
                }
                Vector3 e = rends[i].bounds.extents;
                Vector3 p = rends[i].bounds.center - c;
                float dx = Mathf.Abs(p.x) + e.x;
                float dz = Mathf.Abs(p.z) + e.z;
                r = Mathf.Max(r, Mathf.Sqrt(dx * dx + dz * dz));
            }

            // 展台连玻璃罩的水平外接半径，保守取角点，再夹到合理区间
            stageRadius = Mathf.Clamp(r, 0.45f, 1.80f);
            return stageRadius;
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
            float maxOut = Mathf.Abs(offset.z);
            Vector3 pos;
            if (cam != null)
            {
                Vector3 toCam = cam.position - center;
                toCam.y = 0f;
                Vector3 side = toCam.sqrMagnitude > 0.01f ? toCam.normalized : transform.forward;

                // 卡片按"人站多远"往回收：离得远照旧探出 0.95 m，
                // 走近时落在人与展台之间，始终保持 keepClear 的阅读距离，
                // 不降到台体/玻璃罩半径以内（否则卡片会插进柜子里）。
                float distH = new Vector2(toCam.x, toCam.z).magnitude;
                float minOut = Mathf.Min(maxOut, StageRadius() + 0.09f);
                float outDist = Mathf.Clamp(distH - keepClear, minOut, maxOut);
                pos = center + side * outDist;
            }
            else
            {
                pos = center + transform.forward * maxOut;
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
