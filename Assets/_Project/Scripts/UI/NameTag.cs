using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 展台名称条。走到展台附近时在器物上方浮出一行"名称 + 年代·地域"，
    /// 走开就收回——对应教程 A6「悬停显示名称」。
    ///
    /// 为什么不沿用 InfoPanel 那张大卡：大卡把器物挡掉大半，玩家一进范围
    /// 眼前就糊住，得等它淡出才能看东西。名称条只占一条，看完抬头就知道是
    /// 哪件，想看细节再按 F 展开（教程 A7「点击出介绍」）。
    ///
    /// 卡片固定在展台上方而不是钉在相机前：钉在眼前的牌子会跟着头转，
    /// VR 里走两步就天旋地转；固定在世界里才有"这块牌子长在这件东西上"的感觉。
    /// 朝向仍然每帧对齐玩家（只转水平方向），从哪个方向走过来都能读。
    /// </summary>
    public class NameTag : MonoBehaviour
    {
        [Header("尺寸（米）")]
        [SerializeField] Vector2 sizeMeters = new Vector2(1.20f, 0.22f);

        [Tooltip("挂点：y 是世界高度（不是相对展台的偏移），xz 沿展台自身朝向偏移。"
                 + "2.05 落在玻璃罩顶（1.93）之上，再低就被罩子顶盖切掉下半截。")]
        [SerializeField] Vector3 localAnchor = new Vector3(0f, 2.05f, 0f);

        [Header("文字（画布单位，1 单位 = 1 毫米）")]
        [SerializeField] int nameSize = 64;
        [SerializeField] int metaSize = 34;

        [Header("配色")]
        [SerializeField] Color backgroundColor = new Color(0.05f, 0.05f, 0.06f, 0.82f);
        [SerializeField] Color nameColor = new Color(1f, 0.85f, 0.50f, 1f);
        [SerializeField] Color metaColor = new Color(0.74f, 0.77f, 0.80f, 1f);

        [Header("动效")]
        [SerializeField, Range(0.05f, 1f)] float fadeSeconds = 0.20f;

        const float UiToMeter = 0.001f;

        Canvas canvas;
        CanvasGroup group;
        Text nameText;
        Text metaText;
        Transform cam;
        float alpha;
        float targetAlpha;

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
            // 画布脱离展台层级：燕尾脊、大壁画那几台展台的 root 被整体放大到 1.6~1.8 倍，
            // 挂在下面 localAnchor 的 1.9 m 会变成 3 m 多，名称条直接飘到梁上去了。
            // 位置改由 AnchorWorld() 按世界米数算，缩放不参与。
            var canvasGo = new GameObject("NameTagCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(null, false);

            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 19;

            group = canvasGo.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = sizeMeters / UiToMeter;
            rect.localScale = Vector3.one * UiToMeter;

            var bgGo = new GameObject("BG", typeof(RectTransform));
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bg = bgGo.AddComponent<Image>();
            bg.color = backgroundColor;
            bg.raycastTarget = false;
            Stretch(bgGo.GetComponent<RectTransform>());

            // 名称靠左、年代地域靠下，两行分开：中文字体行高不随字号等比走，
            // 塞进一个 Text 里两行会挤成一行
            nameText = MakeText(canvasGo.transform, "Name", nameSize, nameColor);
            var nameRect = nameText.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0.42f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.offsetMin = new Vector2(26f, 0f);
            nameRect.offsetMax = new Vector2(-20f, -8f);

            metaText = MakeText(canvasGo.transform, "Meta", metaSize, metaColor);
            var metaRect = metaText.rectTransform;
            metaRect.anchorMin = new Vector2(0f, 0f);
            metaRect.anchorMax = new Vector2(1f, 0.44f);
            metaRect.offsetMin = new Vector2(26f, 6f);
            metaRect.offsetMax = new Vector2(-20f, 0f);
        }

        Text MakeText(Transform parent, string name, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            text.font = UiFont.Resolve(size);
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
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

        public void Show(string displayName, string meta)
        {
            if (nameText == null)
            {
                return;
            }

            nameText.text = displayName;
            metaText.text = meta;
            targetAlpha = 1f;
        }

        public void Hide()
        {
            targetAlpha = 0f;
        }

        void LateUpdate()
        {
            if (canvas == null)
            {
                return;
            }

            if (!Mathf.Approximately(alpha, targetAlpha))
            {
                alpha = Mathf.MoveTowards(alpha, targetAlpha, Time.deltaTime / Mathf.Max(0.02f, fadeSeconds));
                ApplyAlpha();
            }

            if (!canvas.enabled)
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

            canvas.transform.position = AnchorWorld();

            // 只转水平方向：竖直方向不跟，否则玩家一抬头牌子就跟着翻过去
            Vector3 dir = canvas.transform.position - cam.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f)
            {
                return;
            }
            canvas.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        /// <summary>
        /// 挂点的世界坐标。y 是世界高度而不是相对展台的偏移：
        /// 展台 root 有的抬到 0.95 m、有的被整体放大 1.6~1.8 倍，
        /// 一乘上去名称条就飘到梁上或者埋进柜子里。
        /// </summary>
        Vector3 AnchorWorld()
        {
            Vector3 p = transform.position
                        + transform.forward * localAnchor.z
                        + transform.right * localAnchor.x;
            p.y = localAnchor.y;
            return p;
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
