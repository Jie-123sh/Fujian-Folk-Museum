using UnityEngine;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.Interaction
{
    /// <summary>
    /// 一件器物的铭牌数据：名字、年代、地域、一句讲解。
    ///
    /// 用 ScriptableObject 而不是写在 MonoBehaviour 上，是因为同一件器物在
    /// 展台和「复制品」区域要复用同一份文案，改一处两边同步。
    ///
    /// description 限三行：铭牌在 VR 里就那么大，写多了读不完，
    /// 而且不能靠缩小字号解决——VR 里小字是糊的。
    /// </summary>
    [CreateAssetMenu(fileName = "ExhibitInfo", menuName = "Shanhai Bamin/Exhibit Info", order = 2)]
    public class InspectableInfo : ScriptableObject
    {
        [Tooltip("器物名，如「擂茶钵」")] public string displayName = "未命名器物";

        [Tooltip("年代，如「清末」或「民国」")] public string period = "年代待补";

        [Tooltip("地域，如「闽西客家」或「闽南沿海」")] public string region = "地域待补";

        [Tooltip("讲解，控制在一到两句。这一句是要被念出来的，写长了没人看。")]
        [TextArea(2, 4)] public string description = "说明待补。";

        [Tooltip("材质，如「杉木 / 生土 / 竹篾」。铭牌与信息卡片都会显示。")]
        public string material = "";

        [Tooltip("工艺，如「整木削制」「手工拉坯」。没有就留空，界面自动少一行。")]
        public string craft = "";

        [Tooltip("复制品标记。勾上后铭牌会加一行提示。")]
        public bool isReplica;

        [Header("English")]
        [Tooltip("展签英文名。留空则该卡片在英文态退回中文，不会出半句英文。")]
        public string displayNameEn = "";

        [Tooltip("年代英文，如「Late Qing」「Republic」。区间用半角连字符：字体子集没有 en dash。")]
        public string periodEn = "";

        [Tooltip("地域英文，如「Hakka, West Fujian」。")]
        public string regionEn = "";

        [Tooltip("英文讲解。英文是按展签写法重写的，不是中译英，不要逐句对翻。")]
        [TextArea(2, 5)] public string descriptionEn = "";

        [Tooltip("材质英文，如「Pottery bowl, hardwood pestle」。")]
        public string materialEn = "";

        [Tooltip("工艺英文，如「Thrown by hand」。没有就留空。")]
        public string craftEn = "";

        /// <summary>英文是否成套。只要讲解缺一句，这张卡在英文态就整张退回中文——
        /// 中英混排的半张卡比全中文更让人分神。</summary>
        public bool HasEnglish =>
            !string.IsNullOrEmpty(displayNameEn) && !string.IsNullOrEmpty(descriptionEn);

        static string Pick(string en, string zh)
        {
            return string.IsNullOrEmpty(en) ? zh : en;
        }

        /// <summary>卡片标题。
        /// 双语态只给中文名：英文名单独占副标题一行，塞进同一行会把
        /// 「沿墙通柜·闽南日用器 / Minnan household wares」折成两行压在标题带里。</summary>
        public string TitleFor(LanguageMode mode)
        {
            if (mode == LanguageMode.English && HasEnglish)
            {
                return displayNameEn;
            }
            return displayName;
        }

        /// <summary>双语态的英文副标题。单语态返回空串。</summary>
        public string SubtitleFor(LanguageMode mode)
        {
            if (mode != LanguageMode.Both || !HasEnglish)
            {
                return "";
            }
            return displayNameEn;
        }

        /// <summary>年代 · 地域一行。</summary>
        public string ShortLineFor(LanguageMode mode)
        {
            if (mode == LanguageMode.English && HasEnglish)
            {
                return $"{Pick(periodEn, period)} \u00B7 {Pick(regionEn, region)}";
            }
            return $"{period}\u2009\u00B7\u2009{region}";
        }

        /// <summary>双语态的第二行：英文的「年代 · 地域」。</summary>
        public string ShortLineEn()
        {
            if (!HasEnglish)
            {
                return "";
            }
            return $"{Pick(periodEn, period)} \u00B7 {Pick(regionEn, region)}";
        }

        /// <summary>材质与工艺的一行摘要，空字段自动跳过。</summary>
        public string CraftLineFor(LanguageMode mode)
        {
            if (mode == LanguageMode.English && HasEnglish)
            {
                return JoinEn();
            }
            return JoinZh();
        }

        /// <summary>双语态的第二行：英文的材质 · 工艺。</summary>
        public string CraftLineEn()
        {
            return HasEnglish ? JoinEn() : "";
        }

        public string DescriptionFor(LanguageMode mode)
        {
            if (mode == LanguageMode.English && HasEnglish)
            {
                return descriptionEn;
            }
            return description;
        }

        string JoinZh()
        {
            var parts = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrEmpty(material)) parts.Add(material);
            if (!string.IsNullOrEmpty(craft)) parts.Add(craft);
            return string.Join(" \u00B7 ", parts);
        }

        string JoinEn()
        {
            var parts = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrEmpty(materialEn)) parts.Add(materialEn);
            else if (!string.IsNullOrEmpty(material)) parts.Add(material);
            if (!string.IsNullOrEmpty(craftEn)) parts.Add(craftEn);
            else if (!string.IsNullOrEmpty(craft)) parts.Add(craft);
            return string.Join(" \u00B7 ", parts);
        }

        /// <summary>铭牌上要显示的完整文字。</summary>
        public string BuildLabel()
        {
            var head = $"{displayName}\n{period}　|　{region}";
            if (!string.IsNullOrEmpty(material))
            {
                head += $"　|　{material}";
            }
            if (isReplica)
            {
                head += "\n复制件";
            }
            return $"{head}\n\n{description}";
        }

        /// <summary>材质与工艺的一行摘要，空字段自动跳过。</summary>
        public string BuildCraftLine()
        {
            var parts = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrEmpty(material)) parts.Add(material);
            if (!string.IsNullOrEmpty(craft)) parts.Add(craft);
            return string.Join(" · ", parts);
        }

        /// <summary>只取一行，给空间有限的信息卡片用。</summary>
        public string BuildShortLine()
        {
            return $"{period} · {region}";
        }
    }
}
