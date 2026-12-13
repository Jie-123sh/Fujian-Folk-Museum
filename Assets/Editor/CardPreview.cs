using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 信息卡片预览。菜单：Shanhai Bamin/6. 卡片预览。
    ///
    /// 为什么单开一个工具：卡片由 ProximityTrigger 在运行时唤起，
    /// 批处理截图（HallPreview）永远拍不到它——巡场 33 张图里没有一张有卡片，
    /// 于是"卡片多大、字挤不挤、有没有挡出屏幕"这类问题只能靠人进 Play 目测。
    /// 这里手动把卡片顶起来再渲一张，改动卡片版式后先看这张图。
    ///
    /// 批处理不跑 Awake，组件级的画布得靠反射手动建一次。
    /// </summary>
    public static class CardPreview
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        const string OutDir = "../../03_Submission/screenshots";

        [MenuItem("Shanhai Bamin/6. 卡片预览", false, 60)]
        public static void Run()
        {
            int n = CaptureBatch();
            EditorUtility.DisplayDialog("卡片预览", n > 0 ? "已输出到 " + OutDir : "没截到，看控制台", "好");
        }

        /// <summary>
        /// 一次跑完整套：重建场景 → 自检 → 巡场截图 → 卡片预览。
        /// 分四次启动 Unity 每次都要重编译，串起来只编译一遍。
        /// </summary>
        public static void AllBatch()
        {
            SceneBuilder.BuildBatch();
            SceneAudit.AuditBatch();
            HallPreview.CaptureBatch();
            CaptureBatch();
        }

        public static int CaptureBatch()
        {
            EditorSceneManager.OpenScene(ScenePath);

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[CardPreview] 场景里没有 MainCamera");
                return 0;
            }

            var panel = Object.FindObjectOfType<InfoPanel>();
            if (panel == null)
            {
                Debug.LogError("[CardPreview] 场景里没有 InfoPanel");
                return 0;
            }

            // 批处理不跑 Awake：手动建画布
            Invoke(panel, "Awake");

            // 用一件真实展品的文案，段落结构与运行时一致：
            // 年代 · 地域 / 材质 · 工艺 / 空行 / 讲解
            panel.Show(
                "擂茶钵",
                "清末 · 闽西客家\n" +
                "陶钵·硬木擂棍 · 手工拉坯，内壁刻放射纹\n\n" +
                "茶叶、花生、芝麻同擂成糊，冲开水即是待客第一碗。进门先上擂茶，再谈事。");

            Canvas.ForceUpdateCanvases();
            Invoke(panel, "FitHeight");
            Canvas.ForceUpdateCanvases();

            // 直接把淡入跳到底，免得 Time.deltaTime 在编辑器里不推进、卡片还停在 alpha 0
            SetFloat(panel, "alpha", 1f);
            SetFloat(panel, "targetAlpha", 1f);
            Invoke(panel, "ApplyAlpha");

            // 站到茶厅展台前，视线平视
            var eye = new Vector3(0f, 1.65f, 32.2f);
            var look = new Vector3(0f, 1.40f, 34.4f);
            cam.transform.position = eye;
            cam.transform.rotation = Quaternion.LookRotation((look - eye).normalized, Vector3.up);

            // 让卡片按 LateUpdate 的逻辑钉到相机前
            Invoke(panel, "LateUpdate");

            Directory.CreateDirectory(OutDir);

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;

            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();

            string path = Path.Combine(OutDir, "card_preview.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;

            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);

            Debug.Log($"[CardPreview] 已输出 {Path.GetFullPath(path)}");

            // 重开场景，把手动建出来的画布丢掉，别留脏标记
            EditorSceneManager.OpenScene(ScenePath);
            return 1;
        }

        static void Invoke(object target, string method)
        {
            var m = target.GetType().GetMethod(method,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (m == null)
            {
                Debug.LogWarning("[CardPreview] 找不到方法 " + method);
                return;
            }
            m.Invoke(target, null);
        }

        static void SetFloat(object target, string field, float value)
        {
            var f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            if (f == null)
            {
                Debug.LogWarning("[CardPreview] 找不到字段 " + field);
                return;
            }
            f.SetValue(target, value);
        }
    }
}
