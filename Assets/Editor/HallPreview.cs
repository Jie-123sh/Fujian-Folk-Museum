using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ShanhaiBamin.Environment;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 巡场截图。菜单：Shanhai Bamin/5. 巡场截图。
    ///
    /// 器物全是 Primitive 拼的，比例错了在 Hierarchy 里看不出来，
    /// 只有站到厅里看才知道——比如 1.4 米的福船摆在 1 米台面上是不是显得悬空、
    /// 门神有没有顶到射灯。这个工具按固定机位每个厅渲一张，一次看完。
    ///
    /// 每张截图前先切到该厅的光照档（雾、色温、环境光），
    /// 否则五张图全是门厅的中性白光，雾和暖光在截图里根本不存在，
    /// 也就没法拿这批图去对报告第 3 节「雾是地域质感」。
    /// </summary>
    public static class HallPreview
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        const string OutDir = "../../03_Submission/screenshots";

        struct Shot
        {
            public string name;
            public Vector3 eye;      // 机位，眼高 1.7 与玩家一致
            public Vector3 look;     // 视点中心
            public int zone;         // 对应的厅索引，决定雾与色温
        }

        static readonly Shot[] Shots =
        {
            // 门厅往北看，交代全图
            new Shot { name = "hall_z0_gate", eye = new Vector3(0f, 1.7f, -4.2f), look = new Vector3(0f, 1.5f, 5f), zone = 0 },
            // 入馆序：近看西墙导览图，验文字可读性与方向
            new Shot { name = "z0_guide", eye = new Vector3(-3.1f, 1.62f, 0.5f), look = new Vector3(-5.7f, 1.55f, 0.3f), zone = 0 },
            // 馆名匾特写：出生点视角抬头
            new Shot { name = "z0_plaque", eye = new Vector3(0f, 1.7f, -3.2f), look = new Vector3(0f, 3.95f, 4.85f), zone = 0 },
            // 馆名匾近读：走到匾下 3.4 m，验英文全称与副题在匾面里的字号与对齐
            new Shot { name = "z0_plaque_close", eye = new Vector3(0f, 1.75f, 1.45f), look = new Vector3(0f, 3.95f, 4.79f), zone = 0 },
            // 门厅仰视：匾额上方的天花梁纹（主梁 + 椽条 + 望板）在陡角度下糊不糊
            new Shot { name = "z0_ceiling", eye = new Vector3(0f, 1.60f, 1.6f), look = new Vector3(0f, 4.45f, 4.7f), zone = 0 },
            // 走廊口仰视：门厅 4.55 m 顶跌到走廊 3.45 m 顶的台阶，是匾额上方那片
            // "梁纹叠两层"的位置，改完走廊平顶后重点看这里
            new Shot { name = "z0_corridor_ceiling", eye = new Vector3(0f, 1.60f, 4.10f), look = new Vector3(0f, 3.35f, 7.20f), zone = 0 },
            // 门楣接缝：从门洞里偏东侧斜仰，看门楣左端与侧墙现在是不是一条整线、
            // 底面还有没有横着的木柱条（12/14 加长 0.5 + 两面凸 3 cm 的验收点）
            new Shot { name = "z0_lintel", eye = new Vector3(1.32f, 1.60f, 3.58f), look = new Vector3(1.58f, 3.44f, 4.92f), zone = 0 },
            // 东墙语言牌：站在牌前 2.3 m，看三行选项的字号、当前态高亮与朝向对不对
            new Shot { name = "z0_language", eye = new Vector3(3.5f, 1.62f, 0.15f), look = new Vector3(5.8f, 1.58f, 0f), zone = 0 },

            // 山厅是圆厅：中央土楼剖面，展台沿半径 4.4 的圆周摆。
            new Shot { name = "hall_z1_mountain", eye = new Vector3(0f, 1.68f, 9.9f), look = new Vector3(3.4f, 1.15f, 17.4f), zone = 1 },
            new Shot { name = "z1_tea_mortar", eye = new Vector3(2.1f, 1.45f, 16.4f), look = new Vector3(3.37f, 1.05f, 17.83f), zone = 1 },
            new Shot { name = "z1_chapter", eye = new Vector3(-0.9f, 1.6f, 10.7f), look = new Vector3(2.15f, 1.5f, 9.95f), zone = 1 },
            new Shot { name = "z1_plate", eye = new Vector3(2.2f, 1.45f, 16.9f), look = new Vector3(2.97f, 0.95f, 17.5f), zone = 1 },
            new Shot { name = "z1_indigo_shirt", eye = new Vector3(-2.3f, 1.6f, 16.0f), look = new Vector3(-3.37f, 1.5f, 17.83f), zone = 1 },
            new Shot { name = "z1_tulou", eye = new Vector3(2.7f, 1.55f, 12.6f), look = new Vector3(0.2f, 1.05f, 15f), zone = 1 },
            new Shot { name = "z1_tulou_back", eye = new Vector3(-2.4f, 1.5f, 17.3f), look = new Vector3(-0.2f, 1.15f, 15f), zone = 1 },

            // 茶厅 9×18 长条，站在南端往北纵深看
            new Shot { name = "hall_z2_tea", eye = new Vector3(0f, 1.7f, 26.2f), look = new Vector3(0f, 1.5f, 39f), zone = 2 },
            new Shot { name = "z2_plate", eye = new Vector3(0.4f, 1.45f, 34f), look = new Vector3(-2.06f, 0.95f, 34f), zone = 2 },
            // 茶厅单元牌：窄厅，牌紧贴入口，走近即读
            new Shot { name = "z2_chapter", eye = new Vector3(-1.1f, 1.6f, 26.9f), look = new Vector3(2.15f, 1.5f, 25.95f), zone = 2 },
            // 墙图版：茶厅西墙制茶工序（六块），从通道斜看
            new Shot { name = "z2_wall", eye = new Vector3(1.5f, 1.62f, 27.4f), look = new Vector3(-4.3f, 1.75f, 31.0f), zone = 2 },
            new Shot { name = "z2_wall_close", eye = new Vector3(-1.7f, 1.68f, 29.1f), look = new Vector3(-4.34f, 1.95f, 29.1f), zone = 2 },

            // 厝厅：斜切角加中央天井
            new Shot { name = "hall_z3_house", eye = new Vector3(3.6f, 1.7f, 50.4f), look = new Vector3(-7.6f, 2.4f, 52.8f), zone = 3 },
            new Shot { name = "z3_skywell", eye = new Vector3(2.2f, 1.6f, 50.6f), look = new Vector3(0f, 5.6f, 53f), zone = 3 },
            // 厝厅新展线：站南门内，看两列展台夹着中央通道
            new Shot { name = "z3_layout", eye = new Vector3(0f, 1.68f, 48.0f), look = new Vector3(0f, 1.4f, 56.5f), zone = 3 },
            // 西墙通柜 + 柜后整幅彩绘壁（U 形改造后从东墙挪到西墙）
            new Shot { name = "z3_vitrine", eye = new Vector3(1.8f, 1.62f, 54.6f), look = new Vector3(-0.4f, 1.5f, 58.5f), zone = 3 },
            new Shot { name = "z3_vitrine_items", eye = new Vector3(-2.4f, 1.42f, 57.5f), look = new Vector3(1.8f, 1.05f, 58.3f), zone = 3 },
            // 厝厅图版两块在门洞两侧（东墙）
            new Shot { name = "z3_wall", eye = new Vector3(4.4f, 1.68f, 50.55f), look = new Vector3(7.82f, 1.95f, 50.55f), zone = 3 },
            // 厝厅东门：往东看 12 m 东廊，尽头是海厅西门
            new Shot { name = "z3_eastdoor", eye = new Vector3(1.0f, 1.68f, 53.0f), look = new Vector3(14f, 1.6f, 53.0f), zone = 3 },

            // 海厅：x 20..40 / z 45..61，北面敞开对海，福船在北段船台
            new Shot { name = "hall_z4_sea", eye = new Vector3(21.6f, 1.7f, 53.6f), look = new Vector3(31f, 1.42f, 57.2f), zone = 4 },
            // 海厅单元牌：贴西门内侧南墙，站厅内回身看
            new Shot { name = "z4_chapter", eye = new Vector3(22.9f, 1.6f, 52.9f), look = new Vector3(21.4f, 1.48f, 50.2f), zone = 4 },
            // 福船近景：从西南舷侧看整船
            new Shot { name = "z4_fuchuan", eye = new Vector3(25.6f, 1.9f, 52.4f), look = new Vector3(30f, 1.2f, 57.3f), zone = 4 },
            // 海厅朝海：站船台前，看北口与海面
            new Shot { name = "z4_seaview", eye = new Vector3(30f, 1.7f, 52.0f), look = new Vector3(30f, 1.35f, 62f), zone = 4 },

            // 尾厅 14×12，中心 (27,35)：北门进、南门出，西墙结语墙
            new Shot { name = "z5_finale", eye = new Vector3(31.6f, 1.70f, 31.4f), look = new Vector3(23.8f, 1.72f, 36.2f), zone = 4 },
            // 结语墙近读：站在厅心，验两句大字与正文
            new Shot { name = "z5_finale_text", eye = new Vector3(26.8f, 1.6f, 36.0f), look = new Vector3(23.3f, 1.95f, 36.0f), zone = 4 },
            // 东墙四厅回顾
            new Shot { name = "z5_recap", eye = new Vector3(30.0f, 1.62f, 34.2f), look = new Vector3(30.0f, 1.72f, 40.85f), zone = 4 },
            // 回顾牌近读：站在「山中的家」那块前 1.4 m，验双语后字号有没有被压得太小
            new Shot { name = "z5_recap_close", eye = new Vector3(26.45f, 1.70f, 39.45f), look = new Vector3(26.45f, 1.75f, 40.83f), zone = 4 },
            // 出馆门斗：站南门内侧往南看那道关着的木门
            new Shot { name = "z5_exit", eye = new Vector3(30.0f, 1.65f, 28.6f), look = new Vector3(30.0f, 1.30f, 22.2f), zone = 4 },
            // 门斗东墙的「回到门厅」传送钮
            new Shot { name = "z5_teleport", eye = new Vector3(29.4f, 1.60f, 24.8f), look = new Vector3(31.8f, 1.32f, 23.2f), zone = 4 },
            // 门斗仰视：4×4、净高 3.65 的小顶，换成平顶望板后还糊不糊
            new Shot { name = "z5_lobby_ceiling", eye = new Vector3(30.0f, 1.60f, 25.4f), look = new Vector3(30.0f, 3.55f, 22.6f), zone = 4 },

            // 海厅观海处的潮汐绞盘，背景就是海面（截图里能看出水位档位）
            new Shot { name = "z4_tide", eye = new Vector3(33.55f, 1.55f, 57.5f), look = new Vector3(33.55f, 1.30f, 59.7f), zone = 4 },

            // 17 抄网（Z4 第 16 台）：展台已恢复标准带罩形态（台面 1.1、罩顶 1.74），
            // 站 1.4 m 外、眼高 1.6 平视罩内，才看得到菱形网兜与木柄
            new Shot { name = "z4_net", eye = new Vector3(31.9f, 1.55f, 47.1f), look = new Vector3(33.6f, 1.20f, 47.7f), zone = 4 },
            new Shot { name = "z4_net_close", eye = new Vector3(32.4f, 1.60f, 46.9f), look = new Vector3(33.58f, 1.16f, 47.66f), zone = 4 },

            // 尾厅文创店：正面看货架与柜台
            new Shot { name = "z5_shop", eye = new Vector3(31.6f, 1.62f, 34.6f), look = new Vector3(36.0f, 1.15f, 32.4f), zone = 5 },
            // 结算面板正面：文字朝向只能近距离看出来，远了字太小读不出镜像
            new Shot { name = "z5_shop_panel", eye = new Vector3(35.6f, 1.62f, 33.4f), look = new Vector3(35.6f, 1.60f, 31.4f), zone = 5 },

            // 走廊挂展：二号走廊东壁的世系图
            new Shot { name = "corr_art", eye = new Vector3(-0.9f, 1.62f, 24.6f), look = new Vector3(1.35f, 1.55f, 22.6f), zone = 1 },
            // 三号走廊东壁的漆线雕挂屏
            new Shot { name = "corr_art2", eye = new Vector3(-0.9f, 1.62f, 46.6f), look = new Vector3(1.35f, 1.55f, 44.4f), zone = 3 },
            // 东廊南北墙：海丝航线图与侨批（U 形横梁那 12 m）
            new Shot { name = "corr_east", eye = new Vector3(11.2f, 1.62f, 51.7f), look = new Vector3(14.0f, 1.55f, 54.3f), zone = 3 },

            // ---- 12/13 深夜反馈的九个点，各补一个机位，改完直接比对 ----
            // 山厅单元牌近景：12/14 合并后只剩这一块，凑近看长导言有没有溢出牌面
            new Shot { name = "z1_chapter_close", eye = new Vector3(1.10f, 1.55f, 11.10f), look = new Vector3(2.60f, 1.50f, 10.90f), zone = 1 },
            // 土楼环墙近看：段数加密后斜缝还在不在
            new Shot { name = "z1_tulou_wall", eye = new Vector3(0.35f, 1.50f, 12.90f), look = new Vector3(0.35f, 1.15f, 13.90f), zone = 1 },
            // 茶厅单元牌往西挪 0.43 之后，站在厅内往南门口看
            new Shot { name = "z2_chapter", eye = new Vector3(0.95f, 1.55f, 28.40f), look = new Vector3(1.72f, 1.50f, 25.95f), zone = 2 },
            // 海厅单元牌（12/14 用户挪到玻璃罩旁，法线朝西北）：从西门内看牌面
            new Shot { name = "z4_chapter_board", eye = new Vector3(21.10f, 1.55f, 52.10f), look = new Vector3(22.54f, 1.50f, 50.63f), zone = 4 },
            // 福船说明牌（12/14 用户挪到船台东北，法线朝南）：从厅心往北看
            new Shot { name = "z4_fuchuan_sign", eye = new Vector3(27.25f, 1.55f, 54.30f), look = new Vector3(27.25f, 1.55f, 56.66f), zone = 4 },
            // 厝厅北墙那幅壁画换成贴图后，看是不是整幅画
            new Shot { name = "z3_mural", eye = new Vector3(0f, 1.72f, 52.20f), look = new Vector3(0f, 3.90f, 58.60f), zone = 3 },
            // 西墙那幅原来只有程序化渐变（远看像块褪色遮阳布），12/14 换成天井长卷
            new Shot { name = "z3_mural_west", eye = new Vector3(-4.60f, 1.66f, 53.0f), look = new Vector3(-7.83f, 2.55f, 53.0f), zone = 3 },
            // 文创店重排后：货架、柜台、长凳三件在不在各自该在的位置
            new Shot { name = "z5_shop2", eye = new Vector3(29.50f, 1.60f, 29.80f), look = new Vector3(36.00f, 1.30f, 33.60f), zone = 5 },
            // 侨批相框从墙板上挪出来之后，和结语墙还连不连在一起
            new Shot { name = "z5_qiaopi", eye = new Vector3(24.80f, 1.60f, 30.10f), look = new Vector3(23.20f, 1.62f, 30.10f), zone = 5 },
        };

        [MenuItem("Shanhai Bamin/5. 巡场截图", false, 50)]
        public static void Run()
        {
            int n = Capture();
            EditorUtility.DisplayDialog("巡场截图", $"已输出 {n} 张到 {OutDir}", "好");
        }

        public static void CaptureBatch()
        {
            Capture();
        }

        static int Capture()
        {
            EditorSceneManager.OpenScene(ScenePath);

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[HallPreview] 场景里没有 MainCamera");
                return 0;
            }

            var director = Object.FindObjectOfType<LightingDirector>();
            if (director == null)
            {
                Debug.LogWarning("[HallPreview] 场景里没有 LightingDirector，截图将不带厅级光照");
            }
            else if (director.Profile == null)
            {
                Debug.LogWarning("[HallPreview] LightingDirector 上没有 LightingProfile，五张图会用同一档光");
                director = null;
            }

            Directory.CreateDirectory(OutDir);

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;

            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            var prevPos = cam.transform.position;
            var prevRot = cam.transform.rotation;

            int written = 0;
            foreach (var shot in Shots)
            {
                // 先切光再渲：fog 与主光色是全局状态，晚一帧就会把上一厅的光拍进去
                if (director != null)
                {
                    director.ForceZone(shot.zone);
                }

                cam.transform.position = shot.eye;
                cam.transform.rotation = Quaternion.LookRotation((shot.look - shot.eye).normalized, Vector3.up);

                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;

                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();

                string path = Path.Combine(OutDir, shot.name + ".png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                written++;

                Object.DestroyImmediate(tex);
            }

            // 环境文字的双语验收：中文态上面已经全拍过，这里只补英文与双语两张。
            written += CaptureSigns(cam, rt, director);

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            cam.transform.position = prevPos;
            cam.transform.rotation = prevRot;

            rt.Release();
            Object.DestroyImmediate(rt);

            Debug.Log($"[HallPreview] 已输出 {written} 张到 {Path.GetFullPath(OutDir)}");
            return written;
        }

        /// <summary>要出英文/双语对照的关键文字牌机位。</summary>
        static readonly string[] SignShots =
        {
            "z0_plaque", "z0_plaque_close", "z0_guide", "z0_language",
            "z1_chapter", "z1_chapter_close", "z2_chapter", "z2_wall_close",
            "z4_chapter_board", "z5_finale_text", "z5_recap", "z5_recap_close", "z5_exit",
        };

        /// <summary>
        /// 牌子的双语验收。中文态是默认态、上面那轮已经拍过；这里把语言强制到英文与双语，
        /// 对同一批机位再拍两遍，存成 xxx_en.png / xxx_both.png。
        ///
        /// 牌面和卡片不一样：牌面尺寸钉在墙里，英文长出来的部分不会"自适应高度"，
        /// 所以双语态里放不下的会在 LocalizedLabel 内部退回中文——这里把退回去的牌子列出来，
        /// 只有真的都装得下才算过。
        /// </summary>
        static int CaptureSigns(Camera cam, RenderTexture rt, LightingDirector director)
        {
            var modes = new[] { LanguageMode.English, LanguageMode.Both };
            var suffixes = new[] { "en", "both" };
            int written = 0;

            var prevPos = cam.transform.position;
            var prevRot = cam.transform.rotation;

            for (int m = 0; m < modes.Length; m++)
            {
                LanguageDirector.PreviewSet(modes[m]);
                LocalizedLabel.ApplyAll(modes[m]);

                foreach (var shot in Shots)
                {
                    if (System.Array.IndexOf(SignShots, shot.name) < 0)
                    {
                        continue;
                    }

                    if (director != null)
                    {
                        director.ForceZone(shot.zone);
                    }

                    cam.transform.position = shot.eye;
                    cam.transform.rotation = Quaternion.LookRotation((shot.look - shot.eye).normalized, Vector3.up);

                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;

                    var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    tex.Apply();

                    File.WriteAllBytes(Path.Combine(OutDir, $"{shot.name}_{suffixes[m]}.png"), tex.EncodeToPNG());
                    written++;

                    Object.DestroyImmediate(tex);
                }

                var labels = Object.FindObjectsOfType<LocalizedLabel>(true);
                var fell = new List<string>();
                var missing = new List<string>();
                foreach (var l in labels)
                {
                    if (string.IsNullOrEmpty(l.chinese))
                    {
                        continue;
                    }
                    if (string.IsNullOrEmpty(l.english))
                    {
                        missing.Add(Where(l));
                    }
                    else if (l.FellBackToChinese)
                    {
                        fell.Add(Where(l));
                    }
                }

                Debug.Log($"[HallPreview] {LanguageDirector.LabelOf(modes[m])}：牌子 {labels.Length} 块，"
                          + $"未译 {missing.Count}，双语放不下退回中文 {fell.Count}");
                if (fell.Count > 0)
                {
                    Debug.Log("[HallPreview] 退回中文的：" + string.Join(" / ", fell));
                }
                if (missing.Count > 0)
                {
                    Debug.Log("[HallPreview] 还没译的：" + string.Join(" / ", missing));
                }
            }

            // 恢复中文，别把强制态留给下一次截图
            LanguageDirector.ResetPreview();
            LocalizedLabel.ApplyAll(LanguageMode.Chinese);
            cam.targetTexture = null;
            cam.transform.position = prevPos;
            cam.transform.rotation = prevRot;
            return written;
        }

        static string Where(LocalizedLabel label)
        {
            var sb = new StringBuilder();
            var t = label.transform;
            for (int i = 0; i < 3 && t != null; i++)
            {
                sb.Insert(0, "/" + t.name);
                t = t.parent;
            }
            return sb.ToString();
        }
    }
}
