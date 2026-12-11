using UnityEngine;

namespace ShanhaiBamin.Core
{
    /// <summary>
    /// 全馆色板。材质、UI、灯光都从这里取色，不允许各处自己挑。
    ///
    /// 六色对应闽地的材料本身：夯土、靛蓝布、竹、木、陶、石。
    /// 展品一律去掉原生贴图、套这六色，来自不同素材库的模型才不会风格打架——
    /// 这件事在报告里是「用材质统一视觉语言」的设计决策，不是省事。
    /// </summary>
    [CreateAssetMenu(fileName = "Palette", menuName = "Shanhai Bamin/Palette", order = 0)]
    public class Palette : ScriptableObject
    {
        [Header("六色")]
        [Tooltip("夯土，山厅弧墙与土楼构件")] public Color rammedEarth = Hex("#B98B5E");
        [Tooltip("靛蓝，客家蓝衫与布类")] public Color indigoCloth = Hex("#2C4A6E");
        [Tooltip("竹黄，竹编器物")] public Color bamboo = Hex("#C6A45C");
        [Tooltip("木棕，箱柜、杵柄、橹")] public Color darkWood = Hex("#5B3B24");
        [Tooltip("陶土，钵、瓮、建盏")] public Color clay = Hex("#9C5B3C");
        [Tooltip("石青，石狮、天井石、夯杵头")] public Color stone = Hex("#7D8489");

        [Header("建筑")]
        [Tooltip("白灰墙")] public Color limeWall = Hex("#D6CFC0");
        [Tooltip("海天冷蓝，海厅远景")] public Color seaSky = Hex("#A8C8DA");

        [Header("光与界面")]
        [Tooltip("射灯暖光")] public Color spotWarm = Hex("#FFD9A0");
        [Tooltip("UI 强调色")] public Color uiAccent = Hex("#E8C87A");

        /// <summary>把 "#RRGGBB" 解析成 Color。静态方法，方便在字段初始值里直接用。</summary>
        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }
    }
}
