using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 给环境文字牌挂双语。构建期一行调用，把中文、英文、英文号、双语摆法一次写进 LocalizedLabel。
    ///
    /// 为什么字号要靠在调用点上给：牌子的可读宽度由墙和板长决定，改不了。
    /// 中文一字一方、英文平均半字宽，同一块牌上英文行数通常多三到五成，
    /// 所以标题类英文要降到六成号，正文类降到八九成号，各行其是。
    /// </summary>
    public static class LocalizedText
    {
        public static LocalizedLabel Attach(Text text, string zh, string en,
            int englishFontSize = 0, float englishLineSpacing = 0f,
            BothLayout bothLayout = BothLayout.Stack,
            float bothScale = 0.72f, float bothLineSpacing = 1.45f,
            bool bothParagraph = false, string bothOverride = "")
        {
            text.text = zh;

            var loc = text.gameObject.AddComponent<LocalizedLabel>();
            loc.chinese = zh;
            loc.english = en;
            loc.englishFontSize = englishFontSize;
            loc.englishLineSpacing = englishLineSpacing;
            loc.bothLayout = bothLayout;
            loc.bothScale = bothScale;
            loc.bothLineSpacing = bothLineSpacing;
            loc.bothParagraph = bothParagraph;
            loc.bothOverride = bothOverride;
            return loc;
        }
    }
}
