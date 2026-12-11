using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 五个厅的巡场截图。菜单：Shanhai Bamin/5. 巡场截图。
    ///
    /// 器物全是 Primitive 拼的，比例错了在 Hierarchy 里看不出来，
    /// 只有站到厅里看才知道——比如 1.4 米的福船摆在 1 米台面上是不是显得悬空、
    /// 门神有没有顶到射灯。这个工具按固定机位每个厅渲一张，一次看完。
    /// </summary>
    public static class HallPreview
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        const string OutDir = "../../03_Submission/screenshots";

        // 机位：厅南侧往北看，眼高 1.7，略低头 8 度，FOV 70 与玩家一致
        static readonly (string name, Vector3 pos)[] Shots =
        {
            ("hall_z0_gate", new Vector3(0f, 1.7f, -4.2f)),
            ("hall_z1_mountain", new Vector3(0f, 1.7f, 10.2f)),
            ("hall_z2_tea", new Vector3(0f, 1.7f, 26.2f)),
            ("hall_z3_house", new Vector3(0f, 1.7f, 42.2f)),
            ("hall_z4_sea", new Vector3(0f, 1.7f, 58.2f)),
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
                cam.transform.position = shot.pos;
                cam.transform.rotation = Quaternion.Euler(8f, 0f, 0f);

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
