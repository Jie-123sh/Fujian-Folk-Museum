using System;
using UnityEngine;

namespace ShanhaiBamin.Environment
{
    /// <summary>
    /// 五个展厅的光照与雾参数表。全馆所有跟"光"有关的数值都集中在这里，
    /// 代码里不出现任何魔法数字。
    ///
    /// 为什么用光而不是水位：
    /// 水位会改变可行走区域，每个房间都要做"淹水"和"干燥"两套布置，工作量翻倍。
    /// 光照只改参数，几何不动，但观感差异同样强烈——而且能把观众的情绪从
    /// "进山"一直带到"出海"。
    ///
    /// 排序固定：0 门厅 / 1 山厅 / 2 茶厅 / 3 厝厅 / 4 海厅。
    /// 雾浓度必须单调递减（0 -> 0.045 -> 0.030 -> 0.012 -> 0），走完全程等于雾散。
    /// </summary>
    [CreateAssetMenu(fileName = "LightingProfile", menuName = "Shanhai Bamin/Lighting Profile", order = 1)]
    public class LightingProfile : ScriptableObject
    {
        [Serializable]
        public class ZoneLighting
        {
            [Header("标识")]
            [Tooltip("只用于 Inspector 里辨认，运行时不参与逻辑。")]
            public string zoneName = "门厅";

            [Header("主光")]
            [Tooltip("色温，仅作记录与报告引用。真正生效的是下面的 lightColor。")]
            [Range(2000f, 10000f)] public float colorTemperature = 5500f;
            public Color lightColor = new Color(1f, 0.98f, 0.95f);
            [Range(0f, 3f)] public float lightIntensity = 1f;

            [Header("环境光")]
            public Color ambientColor = new Color(0.55f, 0.56f, 0.58f);
            [Range(0f, 3f)] public float ambientIntensity = 0.6f;

            [Header("雾")]
            public Color fogColor = new Color(0.65f, 0.67f, 0.70f);
            [Tooltip("指数雾密度。0.045 已经很浓，超过 0.08 会看不清三米外的墙。")]
            [Range(0f, 0.12f)] public float fogDensity = 0f;
        }

        [Header("五个展厅（顺序不可改）")]
        public ZoneLighting[] zones = new ZoneLighting[]
        {
            // 0 门厅：中性白光，交代全图
            new ZoneLighting
            {
                zoneName = "门厅",
                colorTemperature = 5500f,
                lightColor = new Color(1f, 0.98f, 0.95f),
                lightIntensity = 1.00f,
                ambientColor = new Color(0.55f, 0.56f, 0.58f),
                ambientIntensity = 0.60f,
                fogColor = new Color(0.65f, 0.67f, 0.70f),
                fogDensity = 0f
            },
            // 1 山厅：暖土黄，雾最浓
            // 12/12 调过一轮：雾色原来是 (0.72,0.66,0.55)，比墙面白得多，
            // 环境光又只有 0.35，渲出来的山厅像蒙了一层奶，展台都看不清。
            // 雾是"空气里的潮气"，不该比墙还亮——雾色压到 0.46，环境光抬到 0.55，
            // 雾密度 0.045 → 0.03（指数雾在 Unity 里是 exp(-density·z)，0.045 在 10 米外就吃掉一半对比度）。
            new ZoneLighting
            {
                zoneName = "山厅",
                colorTemperature = 3200f,
                lightColor = new Color(1f, 0.82f, 0.65f),
                lightIntensity = 0.85f,
                ambientColor = new Color(0.52f, 0.45f, 0.36f),
                ambientIntensity = 0.55f,
                fogColor = new Color(0.46f, 0.41f, 0.34f),
                fogDensity = 0.030f
            },
            // 2 茶厅：深暖，只有一束顶光
            new ZoneLighting
            {
                zoneName = "茶厅",
                colorTemperature = 2800f,
                lightColor = new Color(1f, 0.76f, 0.55f),
                lightIntensity = 0.30f,
                ambientColor = new Color(0.30f, 0.26f, 0.20f),
                ambientIntensity = 0.20f,
                fogColor = new Color(0.50f, 0.45f, 0.38f),
                fogDensity = 0.018f
            },
            // 3 厝厅：暖红，红砖反光
            new ZoneLighting
            {
                zoneName = "厝厅",
                colorTemperature = 2400f,
                lightColor = new Color(1f, 0.72f, 0.50f),
                lightIntensity = 0.70f,
                ambientColor = new Color(0.50f, 0.32f, 0.26f),
                ambientIntensity = 0.45f,
                fogColor = new Color(0.80f, 0.62f, 0.55f),
                fogDensity = 0.012f
            },
            // 4 海厅：冷蓝天光，开阔无雾
            new ZoneLighting
            {
                zoneName = "海厅",
                colorTemperature = 8000f,
                lightColor = new Color(0.85f, 0.92f, 1f),
                lightIntensity = 1.30f,
                ambientColor = new Color(0.62f, 0.70f, 0.80f),
                ambientIntensity = 0.75f,
                fogColor = new Color(0.75f, 0.82f, 0.90f),
                fogDensity = 0f
            }
        };

        [Header("过渡")]
        [Tooltip("跨厅过渡时长。低于 1 秒在 VR 里会像闪一下，1.5 秒比较自然。")]
        [Range(0.2f, 5f)] public float transitionSeconds = 1.5f;

        public int Count => zones != null ? zones.Length : 0;

        public ZoneLighting Get(int index)
        {
            if (zones == null || zones.Length == 0)
            {
                return new ZoneLighting();
            }
            return zones[Mathf.Clamp(index, 0, zones.Length - 1)];
        }
    }
}
