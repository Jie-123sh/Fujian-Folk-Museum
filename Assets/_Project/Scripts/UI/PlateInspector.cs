using UnityEngine;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 铭牌的"按 F 看详情"。挂在铭牌所在的展台上，由 GazeInteractable 触发。
    ///
    /// 为什么不把 InspectLabelPanel 直接连到铭牌上：
    /// 面板实例是场景里唯一的一个（InspectLabel），而铭牌有二十块；
    /// 如果每块都持久化引用同一次序域里的实例，构建脚本里要先建面板再建铭牌，
    /// 中间任何一步顺序变了就全是空引用。这里运行时找一次，找到就缓存。
    ///
    /// 再按一次 F 收起：同一个展品再触发就是"开/关"，不要求玩家去找别处关掉。
    /// </summary>
    public class PlateInspector : MonoBehaviour
    {
        [Tooltip("这块铭牌对应的展品资料。构建期由 HallArtifacts 填。")]
        public InspectableInfo info;

        static InspectLabelPanel cachedPanel;

        public void ShowDetail()
        {
            if (info == null)
            {
                return;
            }

            var panel = ResolvePanel();
            if (panel == null)
            {
                return;
            }

            if (panel.Current == info)
            {
                panel.Hide();
                return;
            }

            panel.Show(info);
        }

        static InspectLabelPanel ResolvePanel()
        {
            if (cachedPanel != null)
            {
                return cachedPanel;
            }

            cachedPanel = Object.FindObjectOfType<InspectLabelPanel>(true);
            return cachedPanel;
        }
    }
}
