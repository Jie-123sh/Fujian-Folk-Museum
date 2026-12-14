using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 字体与音频的自检。菜单：Shanhai Bamin/1. 检查素材。
    ///
    /// 为什么需要这个：中文字体缺字在编辑器里看不出来（Windows 有系统字体兜底），
    /// 但打包到 Quest 上就变成满屏方框。这个问题只有真机才暴露，
    /// 所以至少要在编辑器里确认字形确实存在。
    /// </summary>
    public static class AssetCheck
    {
        [MenuItem("Shanhai Bamin/1. 检查素材", false, 1)]
        public static void Run()
        {
            var sb = new StringBuilder();

            // ---- 字体 ----
            var font = Resources.Load<Font>("Fonts/NotoSansSC-Subset");
            if (font == null)
            {
                sb.AppendLine("[字体] 失败：Resources/Fonts/NotoSansSC-Subset 加载不到");
            }
            else
            {
                sb.AppendLine($"[字体] 已加载：{font.name}，动态字体={font.dynamic}");

                // 逐字检查字形是否存在。dynamic 字体在 Unity 里
                // 用 HasCharacter 可以问「这个码位能不能渲染」
                string probe = "山海八闽民俗馆夯杵擂茶钵客家蓝衫族谱箱竹编谷箩焙笼筛建盏则篓" +
                               "燕尾脊红砖石狮门神天井福船渔网妈祖蟳埔头饰海螺雾浪礁" +
                               "烟炙湄洲簪花围髻冕旒摇橹船舱岩炭翻焙粗细分等级" +
                               "尖底水密隔舱远洋不沉靛蓝染耐脏耐磨迁徙抬谱祖宗牌";
                int missing = 0;
                var missingChars = new StringBuilder();
                foreach (char c in probe)
                {
                    if (!font.HasCharacter(c))
                    {
                        missing++;
                        missingChars.Append(c);
                    }
                }

                if (missing == 0)
                {
                    sb.AppendLine($"[字体] 字形检查通过：{probe.Length} 个抽样汉字全部可渲染");
                }
                else
                {
                    sb.AppendLine($"[字体] 警告：{missing} 个汉字缺字形 → {missingChars}");
                }
            }

            // ---- 音频 ----
            // amb_* 是厅级循环底噪，z0_* 是门厅入馆序，z1..z4_* 是各厅器物的近距离音效。
            // 12/12 之前清单里只有 amb_*，新加的器物音效等于没被检查过。
            // 12/14 补到 15 段器物音效：z1 山厅5 + z2 茶厅5 + z3 厝厅3 + z4 海厅2。
            string[] clips = {
                "amb_sea", "amb_fire", "amb_wind", "amb_crowd", "amb_intro", "amb_rain", "amb_cave",
                "z0_bell",
                "z1_rammer", "z1_grind", "z1_cloth", "z1_box", "z1_bamboo",
                "z2_roaster", "z2_sieve", "z2_bowl", "z2_pan", "z2_basket",
                "z3_ridge", "z3_brick", "z3_stone",
                "z4_net", "z4_head",
            };
            foreach (var name in clips)
            {
                var clip = Resources.Load<AudioClip>($"Audio/{name}");
                if (clip == null)
                {
                    sb.AppendLine($"[音频] 缺失：{name}");
                    continue;
                }

                sb.AppendLine($"[音频] {name}：{clip.length:0.0}s，{clip.frequency} Hz，" +
                              $"{clip.channels} 声道，加载类型={clip.loadType}");
            }

            // ---- C1 无缝贴图 ----
            // 文件在了还不够：Wrap 要是 Repeat（否则平铺边缘直接断），mipmap 要开
            // （不然 2 m 外远处闪烁），这两条都在 ResourceImportRules 里按前缀设。
            string[] seamless = {
                "Seamless_Plaster", "Seamless_FloorTile", "Seamless_WoodPlank",
                "Seamless_RammedEarth", "Seamless_RedBrick",
            };
            foreach (var name in seamless)
            {
                string path = $"Assets/_Project/Art/Textures/Generated/{name}.png";
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null)
                {
                    sb.AppendLine($"[贴图] 缺失：{name}");
                    continue;
                }
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                sb.AppendLine($"[贴图] {name}：{tex.width}×{tex.height}，" +
                              $"Wrap={imp?.wrapMode}，Mipmap={(imp != null && imp.mipmapEnabled)}");
            }

            Debug.Log("[AssetCheck]\n" + sb);
        }
    }
}
