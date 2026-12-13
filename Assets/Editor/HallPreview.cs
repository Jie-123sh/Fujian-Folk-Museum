using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ShanhaiBamin.Environment;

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

            // 山厅是圆厅了：中央土楼剖面，展台沿半径 4.4 的圆周摆。
            // 站南门内侧，视线越过土楼缺口望向东北两个展台。
            new Shot { name = "hall_z1_mountain", eye = new Vector3(0f, 1.68f, 9.9f), look = new Vector3(3.4f, 1.15f, 17.4f), zone = 1 },
            // 擂茶钵在环周东北位 (3.37, 17.83)，从西南侧近看
            new Shot { name = "z1_tea_mortar", eye = new Vector3(2.1f, 1.45f, 16.4f), look = new Vector3(3.37f, 1.05f, 17.83f), zone = 1 },
            // 铭牌近检：1 号展台正南 1.2 m，验铭牌文字方向与可读性
            // 铭牌近检：展台已转向厅心，从厅内那条环形通路往回看东南位。
            // 站位在台子正面 1.6 m，视线落到铭牌中心（0.9 m 高、上仰 18°）
            // 单元说明牌近检：牌已改贴门洞右侧、面朝西，从厅内斜看正面
            new Shot { name = "z1_chapter", eye = new Vector3(-0.9f, 1.6f, 10.7f), look = new Vector3(2.15f, 1.5f, 9.95f), zone = 1 },
            new Shot { name = "z1_plate", eye = new Vector3(2.2f, 1.45f, 16.9f), look = new Vector3(2.97f, 0.95f, 17.5f), zone = 1 },
            // 蓝衫在西北位 (-3.37, 17.83)，从南侧近看
            new Shot { name = "z1_indigo_shirt", eye = new Vector3(-2.3f, 1.6f, 16.0f), look = new Vector3(-3.37f, 1.5f, 17.83f), zone = 1 },
            // 土楼剖面特写：站在东南 45°，正对剖开的缺口
            new Shot { name = "z1_tulou", eye = new Vector3(2.7f, 1.55f, 12.6f), look = new Vector3(0.2f, 1.05f, 15f), zone = 1 },
            // 土楼西北侧：验环绕卡片在背面也亮（原来走到背后就没了）
            new Shot { name = "z1_tulou_back", eye = new Vector3(-2.4f, 1.5f, 17.3f), look = new Vector3(-0.2f, 1.15f, 15f), zone = 1 },

            // 茶厅拉成 9×18 长条，站在南端往北纵深看
            new Shot { name = "hall_z2_tea", eye = new Vector3(0f, 1.7f, 26.2f), look = new Vector3(0f, 1.5f, 39f), zone = 2 },
            // 茶厅铭牌近检：两列展台改成正对中间通道后，从通道侧向看西列中位台
            new Shot { name = "z2_plate", eye = new Vector3(0.4f, 1.45f, 34f), look = new Vector3(-2.06f, 0.95f, 34f), zone = 2 },

            // 厝厅北移到 z 47..59：斜切角加中央天井，站东南角望天井与西北展台
            new Shot { name = "hall_z3_house", eye = new Vector3(4.6f, 1.7f, 50.2f), look = new Vector3(-1.5f, 1.9f, 55.5f), zone = 3 },
            // 厝厅天井仰拍：光从 4×4 洞口直灌下来
            new Shot { name = "z3_skywell", eye = new Vector3(2.2f, 1.6f, 50.6f), look = new Vector3(0f, 5.6f, 53f), zone = 3 },
            // 厝厅东墙通柜：斜看整面展墙（柜 + 背景彩绘）
            new Shot { name = "z3_vitrine", eye = new Vector3(3.4f, 1.62f, 49.3f), look = new Vector3(7.7f, 1.9f, 53.4f), zone = 3 },
            // 柜内陈列近景：验托板、器物、纸签和玻璃有没有穿模
            new Shot { name = "z3_vitrine_items", eye = new Vector3(6.55f, 1.38f, 52.15f), look = new Vector3(7.74f, 1.10f, 53.4f), zone = 3 },
            // 海厅北移到 z 63..79：福船大件在北段船台上，船头朝海
            new Shot { name = "hall_z4_sea", eye = new Vector3(0f, 1.7f, 64.4f), look = new Vector3(0f, 1.6f, 76f), zone = 4 },
            // 福船大件近景：从西南舷侧、略高处看整船，避开船台的正面大平面
            // 茶厅单元牌：窄厅，牌紧贴入口，走近即读
            new Shot { name = "z2_chapter", eye = new Vector3(-1.1f, 1.6f, 26.9f), look = new Vector3(2.15f, 1.5f, 25.95f), zone = 2 },

            // 海厅单元牌：站门内往东看，走廊机位会被门垛挡住
            new Shot { name = "z4_chapter", eye = new Vector3(-1.2f, 1.6f, 64.9f), look = new Vector3(2.15f, 1.5f, 63.95f), zone = 4 },
            new Shot { name = "z4_fuchuan", eye = new Vector3(2.6f, 1.9f, 71.9f), look = new Vector3(0f, 1.2f, 75.5f), zone = 4 },
            // 尾厅：从厅心西南望西北斜角上的结语墙、留言台与望海凳
            new Shot { name = "z4_finale", eye = new Vector3(-1.9f, 1.65f, 72.6f), look = new Vector3(-7.6f, 1.7f, 77.2f), zone = 4 },
            // 尾厅近读：站到留言台前 1.6 m，验结语文字可读
            new Shot { name = "z4_finale_text", eye = new Vector3(-5.4f, 1.6f, 74.4f), look = new Vector3(-7.6f, 1.55f, 76.6f), zone = 4 },

            // 墙图版：茶厅西墙制茶工序（六块），从通道斜看
            new Shot { name = "z2_wall", eye = new Vector3(1.5f, 1.62f, 27.4f), look = new Vector3(-4.3f, 1.75f, 31.0f), zone = 2 },
            // 墙图版：厝厅西墙红砖/燕尾脊/木雕（三块）
            new Shot { name = "z3_wall", eye = new Vector3(-5.6f, 1.68f, 52.9f), look = new Vector3(-7.82f, 1.95f, 53.0f), zone = 3 },
            // 墙图版近读：茶厅西墙一块，验字号与行距
            new Shot { name = "z2_wall_close", eye = new Vector3(-1.7f, 1.68f, 29.1f), look = new Vector3(-4.34f, 1.95f, 29.1f), zone = 2 },
            // 厝厅新展线：站南门内，看两列展台夹着中央通道
            new Shot { name = "z3_layout", eye = new Vector3(0f, 1.68f, 48.0f), look = new Vector3(0f, 1.4f, 56.5f), zone = 3 },

            // 走廊挂展：二号走廊，看东壁的世系图
            new Shot { name = "corr_art", eye = new Vector3(-0.9f, 1.62f, 24.6f), look = new Vector3(1.35f, 1.55f, 22.6f), zone = 1 },
            // 三号走廊东壁的漆线雕挂屏（图案 2，浓色），用来对照画芯渲染
            new Shot { name = "corr_art2", eye = new Vector3(-0.9f, 1.62f, 46.6f), look = new Vector3(1.35f, 1.55f, 44.4f), zone = 3 },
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

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            cam.transform.position = prevPos;
            cam.transform.rotation = prevRot;

            rt.Release();
            Object.DestroyImmediate(rt);

            Debug.Log($"[HallPreview] 已输出 {written} 张到 {Path.GetFullPath(OutDir)}");
            return written;
        }
    }
}
