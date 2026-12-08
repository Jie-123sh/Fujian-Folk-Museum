using UnityEngine;

namespace SunkenArchive.Interaction
{
    /// <summary>
    /// 一件文物的铭牌数据。检视时右侧浮出的那块牌子就读这里。
    ///
    /// 用 ScriptableObject 而不是直接写在 MonoBehaviour 上，是因为
    /// 纪念品店里的复制品要复用同一份文案，改一处两边同步。
    /// </summary>
    [CreateAssetMenu(fileName = "InspectableInfo", menuName = "Sunken Archive/Inspectable Info", order = 2)]
    public class InspectableInfo : ScriptableObject
    {
        [Tooltip("展品名，如「黄铜船钟」")] public string displayName = "未命名展品";

        [Tooltip("年代，如「约 1780 年」")] public string period = "年代待补";

        [Tooltip("出土地点，如「沉船主桅舱，第三层淤泥」")] public string origin = "出土地点待补";

        [Tooltip("三行说明。超过三行铭牌放不下，写不下就砍，别调小字号——VR 里小字根本读不清。")]
        [TextArea(3, 6)] public string description = "说明待补。";

        [Tooltip("纪念品店里是复制品，勾上后铭牌会加一行「纪念品复制件」。")]
        public bool isReplica;

        /// <summary>铭牌上要显示的全部文字，一次拼好，UI 那边直接塞文本。</summary>
        public string BuildLabel()
        {
            var head = $"{displayName}\n{period}　|　{origin}";
            if (isReplica)
            {
                head += "\n纪念品复制件";
            }
            return $"{head}\n\n{description}";
        }
    }
}
