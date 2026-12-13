using UnityEngine;
using ShanhaiBamin.Interaction;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 铭牌的「按 F 看介绍」。挂在铭牌所在的展台上，由 GazeInteractable 的 onActivate 触发。
    ///
    /// 12/13 收尾：这条路在头显和桌面上都触发不了（GazeInteractable 的 F 键没生效），
    /// 介绍卡已改成走近自动弹（见 ExhibitPoint）。这里保留成兼容入口——
    /// 以后修好注视交互，按 F 仍能手动开关同一张卡，不影响走近那条。
    ///
    /// 面板取本展台自己那张（构建时每个展台一张），不共用全场唯一实例：
    /// 共用的话两张卡片的显隐状态会互相打断，二十个展台的距离判定也得挤在一处。
    /// </summary>
    public class PlateInspector : MonoBehaviour
    {
        [Tooltip("这块铭牌对应的展品资料。构建期由 HallArtifacts 填。")]
        public InspectableInfo info;

        InfoPanel panel;

        public void ShowDetail()
        {
            if (info == null)
            {
                return;
            }

            if (panel == null)
            {
                panel = GetComponentInParent<InfoPanel>();
            }
            if (panel == null)
            {
                panel = GetComponentInChildren<InfoPanel>(true);
            }
            if (panel == null)
            {
                Debug.LogWarning("[PlateInspector] 展台上找不到 InfoPanel：" + info.displayName, this);
                return;
            }

            // 同一件再按一次就收起，不要求玩家去找别处关
            if (panel.CurrentKey == info.displayName && panel.IsShowing)
            {
                panel.Hide();
                return;
            }

            panel.Show(info.displayName, BuildBody(info));
        }

        /// <summary>卡片正文：年代·地域 / 材质·工艺 / 空行 / 讲解。与图 2 的版式一致。</summary>
        public static string BuildBody(InspectableInfo info)
        {
            var body = info.BuildShortLine();
            var craft = info.BuildCraftLine();
            if (!string.IsNullOrEmpty(craft))
            {
                body += "\n" + craft;
            }
            body += "\n\n" + info.description;
            return body;
        }
    }
}
