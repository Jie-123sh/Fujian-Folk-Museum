using System;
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
        [SerializeField] Vector2 sizeMeters = new Vector2(0.45f, 0.30f);

        [Tooltip("相对本物体的偏移。0.45 米大约在器物上方一拳处。")]
        [SerializeField] Vector3 offset = new Vector3(0f, 0.45f, 0f);

        [Header("文字")]
        [SerializeField] int titleFontSize = 26;
        [SerializeField] int bodyFontSize = 18;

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
        Text titleText;
        Text bodyText;
        Transform cam;
        float alpha;
        float targetAlpha;

        const float UiToMeter = 0.001f;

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

            var canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = sizeMeters / UiToMeter;
            canvasRect.localScale = Vector3.one * UiToMeter;

            // 背景
            var bgGo = new GameObject("BG", typeof(RectTransform));
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bg = bgGo.AddComponent<Image>();
            bg.color = backgroundColor;
            Stretch(bgGo.GetComponent<RectTransform>());

            // 标题
            titleText = MakeText(canvasGo.transform, "Title", titleFontSize, titleColor, TextAnchor.UpperLeft);
            var titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.62f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(18f, 0f);
            titleRect.offsetMax = new Vector2(-18f, -12f);

            // 正文
            bodyText = MakeText(canvasGo.transform, "Body", bodyFontSize, bodyColor, TextAnchor.UpperLeft);
            var bodyRect = bodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 0.62f);
            bodyRect.offsetMin = new Vector2(18f, 12f);
            bodyRect.offsetMax = new Vector2(-18f, -6f);
        }

        Text MakeText(Transform parent, string name, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            text.font = ResolveFont(size);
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

        static Font cachedFont;

        /// <summary>
        /// 取一款支持中文的字体。
        /// 优先用工程内的思源黑体子集（Assets/_Project/Resources/Fonts），
        /// 因为 Quest 上装的是 Android 系统，字体列表和 Windows 完全不同，
        /// 靠系统字体名去猜会在真机上缺字、显示成方框，而且编辑器里看不出来。
        /// 只有工程内字体丢失时才退回系统字体。
        /// </summary>
        static Font ResolveFont(int size)
        {
            if (cachedFont != null)
            {
                return cachedFont;
            }

            var bundled = Resources.Load<Font>("Fonts/NotoSansSC-Subset");
            if (bundled != null)
            {
                cachedFont = bundled;
                return cachedFont;
            }

            Debug.LogWarning("[InfoPanel] 没找到 Resources/Fonts/NotoSansSC-Subset，" +
                             "退回系统字体，Quest 上可能出现方框。");

            string[] candidates =
            {
                "Microsoft YaHei", "微软雅黑",
                "Noto Sans CJK SC", "Source Han Sans SC", "Noto Sans SC",
                "Droid Sans Fallback", "PingFang SC", "Heiti SC"
            };

            try
            {
                string[] installed = Font.GetOSInstalledFontNames();
                for (int i = 0; i < candidates.Length; i++)
                {
                    for (int j = 0; j < installed.Length; j++)
                    {
                        if (installed[j] != null &&
                            installed[j].IndexOf(candidates[i], StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            cachedFont = Font.CreateDynamicFontFromOSFont(installed[j], size);
                            return cachedFont;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[InfoPanel] 读取系统字体失败：{e.Message}");
            }

            var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (builtin == null)
            {
                builtin = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            cachedFont = builtin;
            return cachedFont;
        }

        public void Show(string title, string body)
        {
            if (titleText != null)
            {
                titleText.text = title;
            }
            if (bodyText != null)
            {
                bodyText.text = body;
            }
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
