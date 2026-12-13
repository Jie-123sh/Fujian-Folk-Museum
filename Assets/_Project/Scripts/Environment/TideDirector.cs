using UnityEngine;
using ShanhaiBamin.Interaction;

namespace ShanhaiBamin.Environment
{
    /// <summary>
    /// 潮汐：海厅观海处那只绞盘转多少，全馆的「退潮」就推进多少。
    ///
    /// 为什么做成一个全局 0..1 的进度，而不是三段离散状态：
    /// 观众转手轮是连续的，水面如果按档跳，手停在水面半腰的位置时会看到海面瞬移，
    /// 像穿帮。连续进度下，「转一点退一点、往回转让水位回来」这条验收才成立。
    ///
    /// 五项同源：水面高度、海面材质（浊度与反光）、雾浓度、海浪声、器物湿度。
    /// 器物湿度不走逐个材质：Shader.SetGlobalFloat("_GlobalWetness") 一次写入，
    /// 全馆走 ShanhaiBamin/Gallery 的材质一起变，省掉遍历二十件器物与八十七面墙。
    ///
    /// 雾由 LightingDirector 统一写（它是全馆唯一被允许写 RenderSettings 的组件），
    /// 这里只交一个系数过去，不自己调 RenderSettings。
    /// </summary>
    public class TideDirector : MonoBehaviour
    {
        [Header("输入")]
        [Tooltip("观海处的绞盘。它的累计转角归一化成潮位进度。")]
        [SerializeField] HandCrank wheel;

        [Header("水面")]
        [SerializeField] Transform seaPlane;
        [SerializeField] MeshRenderer seaRenderer;

        [Tooltip("满潮时海面高度（米）。与水厅地板同高时是 0，比地板低 15 cm 就是 -0.15。")]
        [SerializeField] float highWaterY = -0.15f;

        [Tooltip("退尽时海面高度。退太深会露出平面边缘，1.0 m 左右刚好露出滩面又不穿帮。")]
        [SerializeField] float lowWaterY = -1.05f;

        [SerializeField] Color wetWaterColor = new Color(0.22f, 0.38f, 0.48f);
        [SerializeField] Color dryWaterColor = new Color(0.34f, 0.33f, 0.26f);

        [Header("声音")]
        [Tooltip("海厅环境声源。退潮后浪声变远，音量跟着降。")]
        [SerializeField] AudioSource seaAudio;
        [SerializeField] float wetSeaVolume = 0.28f;
        [SerializeField] float drySeaVolume = 0.08f;

        [Header("雾")]
        [Tooltip("退尽时雾浓度乘这个系数。海雾是随潮水一起来的东西，潮退雾散。")]
        [SerializeField, Range(0.1f, 1f)] float dryFogScale = 0.45f;

        /// <summary>当前潮位进度：0 = 满潮，1 = 退尽。</summary>
        public float Tide { get; private set; }

        /// <summary>满潮 / 半退 / 退尽，给铭牌文案与自检用。</summary>
        public string Stage => Tide < 0.34f ? "满潮" : (Tide < 0.67f ? "半退" : "退尽");

        MaterialPropertyBlock block;
        float applied = -1f;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            if (seaRenderer == null && seaPlane != null)
            {
                seaRenderer = seaPlane.GetComponent<MeshRenderer>();
            }
        }

        void Update()
        {
            float next = wheel != null ? Mathf.Clamp01(wheel.Progress01) : 0f;
            if (Mathf.Abs(next - applied) < 0.0005f)
            {
                return;
            }

            Apply(next);
        }

        /// <summary>直接给进度，预览与自检用（不进播放模式也能看三档长什么样）。</summary>
        public void Apply(float t)
        {
            Tide = Mathf.Clamp01(t);
            applied = Tide;

            if (seaPlane != null)
            {
                var p = seaPlane.position;
                p.y = Mathf.Lerp(highWaterY, lowWaterY, Tide);
                seaPlane.position = p;
            }

            if (seaRenderer != null)
            {
                if (block == null)
                {
                    block = new MaterialPropertyBlock();
                }

                seaRenderer.GetPropertyBlock(block);
                block.SetColor("_Color", Color.Lerp(wetWaterColor, dryWaterColor, Tide));
                // 退潮后滩面粗糙，反光收掉；满潮时海面是镜面感的
                block.SetFloat("_Glossiness", Mathf.Lerp(0.55f, 0.08f, Tide));
                seaRenderer.SetPropertyBlock(block);
            }

            Shader.SetGlobalFloat("_GlobalWetness", 1f - Tide);

            var director = LightingDirector.Instance;
            if (director != null)
            {
                director.SetTideFactor(Tide, dryFogScale);
            }

            if (seaAudio != null)
            {
                seaAudio.volume = Mathf.Lerp(wetSeaVolume, drySeaVolume, Tide);
            }
        }
    }
}
