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

            // 山厅：器物全在东侧。站在南门内侧朝东北看，五件都在视野里
            // （夯杵与蓝衫在近处两侧，谷箩居中，擂茶钵与族谱箱在远端）。
            // 12/12 改过两次机位：最初站在 (-1.2, 10.4)，最近那个夯杵占掉右边整条边；
            // 退到 (1.4, 12.0) 又让近排两件落到机身后面。现在贴着门口。
            new Shot { name = "hall_z1_mountain", eye = new Vector3(0f, 1.68f, 9.9f), look = new Vector3(4f, 1.05f, 16.2f), zone = 1 },
            new Shot { name = "z1_tea_mortar", eye = new Vector3(1.15f, 1.45f, 17.35f), look = new Vector3(2.6f, 1.08f, 19f), zone = 1 },
            new Shot { name = "z1_indigo_shirt", eye = new Vector3(4.25f, 1.62f, 9.55f), look = new Vector3(5.6f, 1.55f, 11f), zone = 1 },

            new Shot { name = "hall_z2_tea", eye = new Vector3(0f, 1.7f, 26.2f), look = new Vector3(0f, 1.5f, 36f), zone = 2 },
            new Shot { name = "hall_z3_house", eye = new Vector3(0f, 1.7f, 42.2f), look = new Vector3(0f, 1.5f, 52f), zone = 3 },
            new Shot { name = "hall_z4_sea", eye = new Vector3(0f, 1.7f, 58.2f), look = new Vector3(0f, 1.6f, 72f), zone = 4 },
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
