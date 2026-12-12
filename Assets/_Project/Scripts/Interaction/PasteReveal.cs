using UnityEngine;

namespace ShanhaiBamin.Interaction
{
    /// <summary>
    /// 摇转的视觉反馈：手摇进几多，钵里就长出几多茶糊，颜色由干粉的土褐转成湿糊的墨绿。
    ///
    /// 为什么必须有这一层：
    /// HandCrank 只让杵在轴上空转，观众看不出自己「做了什么」。没有产物，
    /// 摇转就只是一个会转的棍子，交互形式成立了，说服力没有。
    /// 大纲 5.1 写的是「钵内出现茶糊，颜色由干变湿」，这里就是那一句的实现。
    ///
    /// 为什么用 MaterialPropertyBlock 而不是 new Material：
    /// 每件器物各 new 一份材质会在 Quest 上多一次 draw call 与一份材质副本，
    /// 而且改完颜色后原始材质资产不会被动过。PropertyBlock 只改这次绘制的属性。
    ///
    /// 进度只涨不落：松手后茶糊留在钵里，再摇接着长。
    /// 归零会让观众以为自己白摇了，那是最伤手感的一种反馈。
    /// </summary>
    public class PasteReveal : MonoBehaviour
    {
        [Header("来源")]
        [Tooltip("摇转组件。留空时自动在子物体里找（擂茶钵的杵节上）。")]
        [SerializeField] HandCrank crank;

        [Header("茶糊")]
        [Tooltip("茶糊饼的 Transform，缩放随进度长。")]
        [SerializeField] Transform paste;

        [Tooltip("茶糊的渲染器，颜色随进度从干到湿。")]
        [SerializeField] Renderer pasteRenderer;

        [Tooltip("干粉色：擂碎但还没出浆的土褐。")]
        [SerializeField] Color dryColor = new Color(0.42f, 0.33f, 0.21f);

        [Tooltip("湿糊色：茶叶与芝麻出油后的墨绿褐。")]
        [SerializeField] Color wetColor = new Color(0.20f, 0.27f, 0.14f);

        [Header("曲线")]
        [Tooltip("长到满盘所需的进度。0.45 大约转三百多度，摇两圈就能看见。")]
        [SerializeField, Range(0.05f, 1f)] float fullAtProgress = 0.45f;

        [Tooltip("最小可见尺寸，避免完全没长出来时一闪一闪。")]
        [SerializeField, Range(0f, 0.5f)] float minScale = 0.12f;

        [Tooltip("满盘时相对原始尺寸的比例。1 = 正好铺到钵壁。")]
        [SerializeField] float maxScale = 1f;

        static readonly int ColorId = Shader.PropertyToID("_Color");

        MaterialPropertyBlock block;
        float shown;

        void Awake()
        {
            if (crank == null)
            {
                crank = GetComponentInChildren<HandCrank>(true);
            }
            if (pasteRenderer == null && paste != null)
            {
                pasteRenderer = paste.GetComponentInChildren<Renderer>(true);
            }

            block = new MaterialPropertyBlock();
            shown = 0f;
            Apply(minScale, dryColor);
        }

        void Update()
        {
            if (crank == null || paste == null)
            {
                return;
            }

            // 进度只涨不落，所以取历史最大值
            float p = Mathf.Clamp01(crank.Progress01 / Mathf.Max(0.01f, fullAtProgress));
            if (p <= shown)
            {
                return;
            }

            shown = p;
            // 先长面积再上色：一开始是薄薄一层干粉，摇到后段才出浆
            float scale = Mathf.Lerp(minScale, maxScale, Mathf.SmoothStep(0f, 1f, p));
            Color color = Color.Lerp(dryColor, wetColor, Mathf.SmoothStep(0.35f, 1f, p));
            Apply(scale, color);
        }

        void Apply(float scale, Color color)
        {
            paste.localScale = new Vector3(scale, paste.localScale.y, scale);

            if (pasteRenderer == null)
            {
                return;
            }

            pasteRenderer.GetPropertyBlock(block);
            block.SetColor(ColorId, color);
            pasteRenderer.SetPropertyBlock(block);
        }
    }
}
