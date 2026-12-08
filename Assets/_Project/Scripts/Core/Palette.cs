using UnityEngine;

namespace SunkenArchive.Core
{
    /// <summary>
    /// 全馆色板。所有材质、UI、灯光从这里取色，不允许各自挑。
    /// 用法：Assets/_Project/Resources 下建一个实例，场景里由 EnvironmentStateController 引用。
    /// </summary>
    [CreateAssetMenu(fileName = "Palette", menuName = "Sunken Archive/Palette", order = 0)]
    public class Palette : ScriptableObject
    {
        [Header("空间主色")]
        [Tooltip("水下主色，入口大厅与主廊的墙顶基色")] public Color underWater = Hex("#1B3A4B");
        [Tooltip("展墙")] public Color displayWall = Hex("#2E3B3E");
        [Tooltip("展台木色")] public Color standWood = Hex("#4A3B2A");
        [Tooltip("黄铜，航海厅金属件")] public Color brass = Hex("#B08D57");

        [Header("光与界面")]
        [Tooltip("射灯暖光")] public Color spotWarm = Hex("#FFD9A0");
        [Tooltip("UI 强调色")] public Color uiAccent = Hex("#E8C87A");

        [Header("水面")]
        public Color waterSurface = Hex("#2A5C63");
        [Range(0f, 1f)] public float waterAlpha = 0.6f;

        /// <summary>把 "#RRGGBB" 解析成 Color。写成静态方法是为了在字段初始值里直接用。</summary>
        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }
    }
}
