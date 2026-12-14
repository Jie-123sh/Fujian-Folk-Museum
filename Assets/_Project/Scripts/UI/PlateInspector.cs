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

            var mode = LanguageDirector.Mode;
            var title = info.TitleFor(mode);

            // 同一件再按一次就收起，不要求玩家去找别处关
            if (panel.CurrentKey == title && panel.IsShowing)
            {
                panel.Hide();
                return;
            }

            panel.Show(title, BuildBody(info, mode), info.SubtitleFor(mode));
        }

        /// <summary>卡片正文：年代·地域 / 材质·工艺 / 空行 / 讲解。与图 2 的版式一致。</summary>
        public static string BuildBody(InspectableInfo info)
        {
            return BuildBody(info, LanguageDirector.Mode);
        }

        /// <summary>
        /// 按语言态拼正文。
        ///
        /// 双语态不把中英塞进同一行：中文 22 个字加英文 40 个字符，一行折成两截，
        /// 读起来像断句错误。改成"中文一行、英文一行"上下对照，每段各占一行。
        /// 段与段之间留空行，读者一眼能分出「元信息 / 中讲 / 英讲」三层。
        /// </summary>
        public static string BuildBody(InspectableInfo info, LanguageMode mode)
        {
            if (info == null)
            {
                return "";
            }

            if (mode != LanguageMode.Both)
            {
                var body = info.ShortLineFor(mode);
                var craft = info.CraftLineFor(mode);
                if (!string.IsNullOrEmpty(craft))
                {
                    body += "\n" + craft;
                }
                body += "\n\n" + info.DescriptionFor(mode);
                return body;
            }

            // ---- 双语态 ----
            // 元信息与材质工艺各压成一行：中文一行、英文一行。分四行写会让卡片
            // 再高 0.2 m（1.61 → 1.42），而这两条都是"看一眼就过"的背景信息，
            // 不值得占掉正文的版面。
            var sb = new System.Text.StringBuilder();
            var zhLine = info.ShortLineFor(LanguageMode.Chinese);
            var zhCraft = info.CraftLineFor(LanguageMode.Chinese);
            if (!string.IsNullOrEmpty(zhCraft))
            {
                zhLine += "  |  " + zhCraft;
            }
            sb.Append(zhLine);

            if (info.HasEnglish)
            {
                var enLine = info.ShortLineEn();
                var enCraft = info.CraftLineEn();
                if (!string.IsNullOrEmpty(enCraft))
                {
                    enLine += "  |  " + enCraft;
                }
                sb.Append('\n').Append(enLine);
                sb.Append("\n\n").Append(info.description);
                sb.Append("\n\n").Append(info.descriptionEn);
            }
            else
            {
                // 没有英文的卡（旧资产）在双语态只显示中文，不留半截英文
                sb.Append("\n\n").Append(info.description);
            }
            return sb.ToString();
        }
    }
}
