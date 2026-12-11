using System;
using UnityEngine;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 中文界面字体解析，信息卡片与检视铭牌共用一份缓存。
    ///
    /// 为什么用旧版 Text 而不是 TextMeshPro：
    /// TMP 用中文得先生成 SDF Font Asset，图集小了缺字、开到 2048² 在 Quest 上要占十几兆显存；
    /// 旧版 Text 配动态字体是按需生成字形，只占真正用到的那几十个字。
    /// 代价是写不了描边发光，但这两样在头显里反而让小字更糊。
    ///
    /// 字体优先取工程内的思源黑体子集（Resources/Fonts）：
    /// Quest 跑的是 Android，系统字体列表和 Windows 完全不同，
    /// 靠字体名去猜会在真机上显示成方框，而编辑器里看不出来。
    /// </summary>
    public static class UiFont
    {
        static Font cached;

        public static Font Resolve(int size = 32)
        {
            if (cached != null)
            {
                return cached;
            }

            var bundled = Resources.Load<Font>("Fonts/NotoSansSC-Subset");
            if (bundled != null)
            {
                cached = bundled;
                return cached;
            }

            Debug.LogWarning("[UiFont] 没找到 Resources/Fonts/NotoSansSC-Subset，" +
                             "退回系统字体，Quest 上可能出现方框。");

            string[] candidates =
            {
                "Microsoft YaHei", "微软雅黑",
                "Noto Sans CJK SC", "Source Han Sans SC", "Noto Sans SC",
                "Droid Sans Fallback", "PingFang SC", "Heiti SC"
            };

            try
            {
                string[] installed = Font.GetOSInstalledFontNames();
                for (int i = 0; i < candidates.Length; i++)
                {
                    for (int j = 0; j < installed.Length; j++)
                    {
                        if (installed[j] != null &&
                            installed[j].IndexOf(candidates[i], StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            cached = Font.CreateDynamicFontFromOSFont(installed[j], size);
                            return cached;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[UiFont] 读取系统字体失败：{e.Message}");
            }

            var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (builtin == null)
            {
                builtin = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            cached = builtin;
            return cached;
        }
    }
}
