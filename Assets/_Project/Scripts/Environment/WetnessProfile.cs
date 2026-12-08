using System;
using UnityEngine;

namespace SunkenArchive.Environment
{
    /// <summary>
    /// 水位的三档参数表。全馆所有跟"干湿"有关的数值都集中在这里，
    /// 场景里只挂一个实例，代码里不出现任何魔法数字。
    ///
    /// 三档的含义：
    ///   1.0 = 水下（房间还没抽水）
    ///   0.5 = 退潮（水面降下一半，展柜留水痕）
    ///   0.0 = 出水（干燥，暖光，清亮声音）
    /// 中间值是插值出来的，所以手轮可以连续转。
    /// </summary>
    [CreateAssetMenu(fileName = "WetnessProfile", menuName = "Sunken Archive/Wetness Profile", order = 1)]
    public class WetnessProfile : ScriptableObject
    {
        [Serializable]
        public class Stage
        {
            [Header("雾")]
            public Color fogColor = new Color(0.106f, 0.227f, 0.294f);
            [Range(0f, 0.2f)] public float fogDensity = 0.08f;

            [Header("水面")]
            [Tooltip("水面在世界坐标里的高度（米）。出水档设成负值，水面沉到地板以下就看不见了。")]
            public float waterHeight = 2.2f;
            [Range(0f, 1f)] public float waterAlpha = 0.6f;

            [Header("环境光")]
            public Color ambientColor = new Color(0.4f, 0.55f, 0.6f);
            [Range(0f, 3f)] public float ambientIntensity = 1f;

            [Header("声音")]
            [Tooltip("低通滤波截止频率。900Hz 左右像隔着一层水，20000 等于不滤。")]
            public float audioLowPass = 900f;

            [Header("粒子")]
            [Tooltip("气泡 / 尘埃粒子的发射速率")] public float particleRate = 40f;
        }

        public Stage submerged = new Stage
        {
            fogDensity = 0.08f,
            waterHeight = 2.2f,
            waterAlpha = 0.6f,
            ambientColor = new Color(0.29f, 0.42f, 0.47f),
            ambientIntensity = 0.7f,
            audioLowPass = 900f,
            particleRate = 40f
        };

        public Stage ebbing = new Stage
        {
            fogDensity = 0.035f,
            waterHeight = 1.0f,
            waterAlpha = 0.45f,
            ambientColor = new Color(0.42f, 0.48f, 0.48f),
            ambientIntensity = 0.9f,
            audioLowPass = 3500f,
            particleRate = 15f
        };

        public Stage dry = new Stage
        {
            fogDensity = 0f,
            waterHeight = -1f,
            waterAlpha = 0f,
            ambientColor = new Color(0.55f, 0.53f, 0.48f),
            ambientIntensity = 1.1f,
            audioLowPass = 22000f,
            particleRate = 3f
        };

        /// <summary>
        /// 按湿度取参数。wetness 会被夹到 0..1。
        /// 高于 0.5 在"退潮→水下"之间插值，低于 0.5 在"出水→退潮"之间插值。
        /// </summary>
        public Stage Sample(float wetness)
        {
            float t = Mathf.Clamp01(wetness);
            if (t >= 0.5f)
            {
                return Lerp(ebbing, submerged, (t - 0.5f) * 2f);
            }
            return Lerp(dry, ebbing, t * 2f);
        }

        static Stage Lerp(Stage a, Stage b, float t)
        {
            return new Stage
            {
                fogColor = Color.Lerp(a.fogColor, b.fogColor, t),
                fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t),
                waterHeight = Mathf.Lerp(a.waterHeight, b.waterHeight, t),
                waterAlpha = Mathf.Lerp(a.waterAlpha, b.waterAlpha, t),
                ambientColor = Color.Lerp(a.ambientColor, b.ambientColor, t),
                ambientIntensity = Mathf.Lerp(a.ambientIntensity, b.ambientIntensity, t),
                audioLowPass = Mathf.Lerp(a.audioLowPass, b.audioLowPass, t),
                particleRate = Mathf.Lerp(a.particleRate, b.particleRate, t)
            };
        }
    }
}
