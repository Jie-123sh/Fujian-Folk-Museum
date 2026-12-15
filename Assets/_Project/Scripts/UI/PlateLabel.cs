using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.Interaction;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 展台正面的铭牌：器物名 + 年代·地域，印在深色小牌上。
    ///
    /// 为什么铭牌不能只是一块空板：
    /// 大纲 2.3 定的铭牌尺寸是 0.3 × 0.15，这个尺寸在 1.5 米外刚好能读三四个字，
    /// 只够放名字。观众走到台前先看牌，再看物，牌上有字才知道自己在看什么；
    /// 牌上什么都没有，二十个展台就只是二十个白盒子。
    ///
    /// 画布在**构建期**就生成（编辑器里由 HallArtifacts 调 EnsureBuilt），
    /// 不是等 Awake：批处理截图、以及任何在编辑器里直接看场景的时候都不会执行 Awake，
    /// 只靠 Awake 建画布，渲出来的铭牌永远是空白的黑牌。运行时照样能用，
    /// 因为 Awake 里会先找已有的子画布，有就只刷新文字。
    ///
    /// 画布挂在展台根节点、位置抄牌子：牌子的 Cube 缩放是 0.42 × 0.2 × 0.02，
    /// 非等比缩放会把手底下的画布压扁，字号跟着变形，所以不能当它的子物体。
    /// </summary>
    public class PlateLabel : MonoBehaviour
    {
        [Header("内容")]
        [SerializeField] InspectableInfo info;

        [Header("位置")]
        [Tooltip("牌子本体，画布贴在它的正面。")]
        [SerializeField] Transform plate;

        [Header("尺寸")]
        [SerializeField] Vector2 sizeMeters = new Vector2(0.38f, 0.16f);
        // 12/13 实机反馈"看不到字"：34px 在 0.38 m 宽的牌上只有 2.6 cm 高，
        // 1.5 m 外约占屏幕 1/60。名字放大到 44，年代行到 22。
        [SerializeField] int nameFontSize = 44;
        [SerializeField] int metaFontSize = 22;

        [Header("配色")]
        [SerializeField] Color nameColor = new Color(0.93f, 0.90f, 0.83f, 1f);
        [SerializeField] Color metaColor = new Color(0.72f, 0.68f, 0.60f, 1f);

        const float UiToMeter = 0.001f;
        const string CanvasName = "PlateCanvas";

        Text nameText;
        Text metaText;

        void Awake()
        {
            EnsureBuilt();
        }

        /// <summary>建画布；已经建过就只刷新文字。编辑器和运行时都调这一个入口。</summary>
        public void EnsureBuilt()
        {
            var existing = transform.Find(CanvasName);
            if (existing != null)
            {
                nameText = existing.Find("Name")?.GetComponent<Text>();
                metaText = existing.Find("Meta")?.GetComponent<Text>();
                // 构建期画布可能先于牌子的旋转/位置生成，这里再对一次位。
                Align(existing);
                Refresh();
                return;
            }

            Build();
        }

        /// <summary>把画布摆到牌子的正面（局部坐标算，父节点带 yaw 也不会歪）。</summary>
        void Align(Transform canvas)
        {
            if (canvas == null || plate == null)
            {
                return;
            }

            if (canvas.parent != plate.parent)
            {
                canvas.SetParent(plate.parent, false);
            }

            canvas.localRotation = plate.localRotation;
            canvas.localPosition = plate.localPosition + plate.localRotation * new Vector3(0f, 0f, -0.013f);
        }

        void OnEnable()
        {
            LanguageDirector.Changed += ApplyMode;
            ApplyMode(LanguageDirector.Mode);
        }

        void OnDisable()
        {
            // 工程关了域重载，静态事件不会自己清空，必须退订
            LanguageDirector.Changed -= ApplyMode;
        }

        void ApplyMode(LanguageMode mode)
        {
            Refresh(mode);
        }

        /// <summary>
        /// 文字跟着语言态走。英文名/年代/地域本来就在 InspectableInfo 里
        /// （displayNameEn / periodEn / regionEn），铭牌只是没去读，一直挂着中文。
        /// </summary>
        void Refresh()
        {
            Refresh(LanguageDirector.Mode);
        }

        void Refresh(LanguageMode mode)
        {
            if (info == null)
            {
                return;
            }

            if (nameText != null)
            {
                nameText.text = info.TitleFor(mode);
            }

            if (metaText != null)
            {
                // 英文名的排面宽度是中文的两倍多，同字号会顶出牌边
                metaText.fontSize = mode == LanguageMode.English ? Mathf.RoundToInt(metaFontSize * 0.9f) : metaFontSize;
                metaText.text = info.ShortLineFor(mode);
            }
        }

        void Build()
        {
            if (info == null)
            {
                return;
            }

            var canvasGo = new GameObject(CanvasName, typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);

            // 牌子正面朝南（-Z）。画布的可读面在局部 -Z 一侧（UI 网格按
            // "屏幕相机从 -Z 看向 +Z"排顶点），所以直接用牌子的朝向即可；
            // 之前在这里又乘了一个 180°，20 块铭牌的字全部左右镜像，
            // 一直没发现是因为截图里字太小读不出来——12/12 晚做馆名匾才暴露。
            //
            // 12/16 改成**局部坐标**：展台本身带 yaw（六厅围成一圈，门朝哪都有），
            // 原来写 plate.rotation（世界），父节点一转，画布与牌子的夹角就对不上，
            // 结果画布斜插进牌子里，正面只看到一块空黑板。
            // 用 plate 的 localRotation / localPosition 算，父节点怎么转都不会错。
            Align(canvasGo.transform);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 5;

            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = sizeMeters / UiToMeter;
            rect.localScale = Vector3.one * UiToMeter;

            nameText = MakeText(canvasGo.transform, "Name", nameFontSize, nameColor, TextAnchor.UpperCenter);
            var nameRect = nameText.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0.34f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.offsetMin = new Vector2(6f, 0f);
            nameRect.offsetMax = new Vector2(-6f, -4f);

            metaText = MakeText(canvasGo.transform, "Meta", metaFontSize, metaColor, TextAnchor.UpperCenter);
            var metaRect = metaText.rectTransform;
            metaRect.anchorMin = new Vector2(0f, 0f);
            metaRect.anchorMax = new Vector2(1f, 0.36f);
            metaRect.offsetMin = new Vector2(6f, 4f);
            metaRect.offsetMax = new Vector2(-6f, 0f);

            Refresh();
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
    }
}
