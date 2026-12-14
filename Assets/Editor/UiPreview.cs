using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 界面三件套预览：准星、视线提示条、俯视地图。
    ///
    /// 这三样都在 Awake 里建画布/网格，批处理不跑 Awake，巡场截图（HallPreview）里
    /// 永远拍不到——"准星丑不丑、提示字看不看得见、地图画得对不对"只能靠人进 Play 目测。
    /// 这里手动把它们顶起来再渲几张，改版式后先看这几张。
    ///
    /// 菜单：Shanhai Bamin/7. 界面预览；批处理入口 UiPreview.CaptureBatch。
    /// </summary>
    public static class UiPreview
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        const string OutDir = "../../03_Submission/screenshots";

        [MenuItem("Shanhai Bamin/7. 界面预览（准星/提示条/地图）", false, 70)]
        public static void Run()
        {
            int n = CaptureBatch();
            EditorUtility.DisplayDialog("界面预览", n > 0 ? "已输出到 " + OutDir : "没截到，看控制台", "好");
        }

        public static int CaptureBatch()
        {
            EditorSceneManager.OpenScene(ScenePath);

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[UiPreview] 场景里没有 MainCamera");
                return 0;
            }

            int written = 0;

            // ---- 1. 准星：站在门厅中央朝西墙，背景是浅色墙 + 木框，最考验读不读得出 ----
            cam.transform.position = new Vector3(0.6f, 1.62f, 0.4f);
            cam.transform.rotation = Quaternion.Euler(0f, -96f, 0f);

            var gaze = cam.GetComponent<GazePromptController>();
            if (gaze == null)
            {
                gaze = cam.gameObject.AddComponent<GazePromptController>();
            }
            Invoke(gaze, "Awake");

            Invoke(gaze, "UpdateReticle", false);
            if (Render(cam, "ui_reticle_idle.png"))
            {
                written++;
            }

            Invoke(gaze, "UpdateReticle", true);
            if (Render(cam, "ui_reticle_active.png"))
            {
                written++;
            }

            // ---- 2. 提示条：造一个假目标摆在正前方 2.2 m ----
            var targetGo = new GameObject("UiPreviewTarget");
            var box = targetGo.AddComponent<BoxCollider>();
            box.size = new Vector3(0.52f, 1.20f, 0.36f);
            targetGo.transform.position = cam.transform.position + cam.transform.forward * 2.2f;

            var gazeTarget = targetGo.AddComponent<GazeInteractable>();
            gazeTarget.prompt = "按 [F] 看详情　·　按 [G] 收藏";
            gazeTarget.promptHeight = 0.22f;

            // 批处理里 Time.deltaTime 是 0，淡入推不动——先给满 alpha 再摆位
            SetField(gaze, "promptAlpha", 1f);
            Invoke(gaze, "UpdatePrompt", gazeTarget, targetGo.transform.position);
            Canvas.ForceUpdateCanvases();
            Invoke(gaze, "UpdatePrompt", gazeTarget, targetGo.transform.position);
            Canvas.ForceUpdateCanvases();
            if (Render(cam, "ui_prompt.png"))
            {
                written++;
            }

            // ---- 3. 俯视地图：M 面板 ----
            var map = cam.GetComponent<MapPanel>();
            if (map == null)
            {
                map = cam.gameObject.AddComponent<MapPanel>();
            }
            Invoke(map, "Awake");
            map.Toggle();

            var group = GetField(map, "group") as CanvasGroup;
            if (group != null)
            {
                group.alpha = 1f;
            }
            SetField(map, "alpha", 1f);
            Canvas.ForceUpdateCanvases();

            // 体检：地图画布离眼睛多远、实际多大、字号落到多少
            var mapCanvas = GetField(map, "canvas") as Canvas;
            if (mapCanvas != null)
            {
                var r = (RectTransform)mapCanvas.transform;
                Vector3 size = Vector3.Scale(r.rect.size, r.lossyScale);
                float dist = Vector3.Distance(cam.transform.position, mapCanvas.transform.position);
                Debug.Log($"[UiPreview] 地图 canvas 距眼 {dist:0.00} m，世界尺寸 {size.x * 1000f:0}×{size.y * 1000f:0} mm，"
                          + $"FOV {cam.fieldOfView:0.#}，parent={mapCanvas.transform.parent?.name}");

                Vector3 c0 = cam.WorldToScreenPoint(r.TransformPoint(new Vector3(r.rect.xMin, r.rect.yMin, 0f)));
                Vector3 c1 = cam.WorldToScreenPoint(r.TransformPoint(new Vector3(r.rect.xMax, r.rect.yMax, 0f)));
                Debug.Log($"[UiPreview] 屏幕投影 {Mathf.Abs(c1.x - c0.x):0}×{Mathf.Abs(c1.y - c0.y):0} px");
            }

            if (Render(cam, "ui_map.png"))
            {
                written++;
            }

            // 临时挂上去的组件与画布随场景关闭丢掉，不留脏标记
            Debug.Log($"[UiPreview] 已输出 {written} 张到 {Path.GetFullPath(OutDir)}");
            EditorSceneManager.OpenScene(ScenePath);
            return written;
        }

        // ---------- 小工具 ----------

        static void Invoke(object obj, string method, params object[] args)
        {
            var m = obj.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (m == null)
            {
                Debug.LogWarning($"[UiPreview] 找不到 {obj.GetType().Name}.{method}");
                return;
            }
            m.Invoke(obj, args);
        }

        static object GetField(object obj, string field)
        {
            var f = obj.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            return f != null ? f.GetValue(obj) : null;
        }

        static void SetField(object obj, string field, object value)
        {
            var f = obj.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            if (f != null)
            {
                f.SetValue(obj, value);
            }
        }

        static bool Render(Camera cam, string fileName)
        {
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;

            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();

            string path = Path.Combine(OutDir, fileName);
            File.WriteAllBytes(path, tex.EncodeToPNG());

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;

            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);

            Debug.Log($"[UiPreview] 已输出 {Path.GetFullPath(path)}");
            return true;
        }
    }
}
