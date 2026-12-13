using UnityEngine;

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
            return string.Join("　·　", parts);
        }

        /// <summary>只取一行，给空间有限的信息卡片用。</summary>
        public string BuildShortLine()
        {
            return $"{period}　·　{region}";
        }
    }
}
