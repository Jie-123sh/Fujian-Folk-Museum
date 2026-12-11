using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 铭牌离屏预览。菜单：Shanhai Bamin/4. 预览铭牌。
    ///
    /// 铭牌是运行时用代码搭的 World Space 画布，编辑器里不点 Play 根本不存在。
    /// 但它的朝向一旦算反（画布正面朝里），文字会整体镜像，只能看图才发现。
    /// 这个工具手动把面板推到"已显示"状态，再用玩家相机渲一张到 PNG，
    /// 不出编辑器就能检查字号、留白、朝向。
    ///
    /// 只用于验收截图，不进构建。
    /// </summary>
    public static class LabelPreview
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        const string InfoPath = "Assets/_Project/Resources/Exhibits/Z1_01_Rammer.asset";
        const string OutDir = "../../03_Submission/screenshots";

        [MenuItem("Shanhai Bamin/4. 预览铭牌", false, 40)]
        public static void Run()
        {
            Capture();
            EditorUtility.DisplayDialog("铭牌预览", $"已输出到 {OutDir}/label_preview.png", "好");
        }

        public static void CaptureBatch()
        {
            Capture();
        }

        static void Capture()
        {
            EditorSceneManager.OpenScene(ScenePath);

            var host = GameObject.Find("InspectLabel");
            if (host == null)
            {
                Debug.LogError("[LabelPreview] 场景里没有 InspectLabel");
                return;
            }

            var panel = host.GetComponent<InspectLabelPanel>();
            if (panel == null)
            {
                Debug.LogError("[LabelPreview] InspectLabel 上没挂 InspectLabelPanel");
                return;
            }

            var info = AssetDatabase.LoadAssetAtPath<InspectableInfo>(InfoPath);
            if (info == null)
            {
                Debug.LogError($"[LabelPreview] 找不到 {InfoPath}");
                return;
            }

            var t = typeof(InspectLabelPanel);
            const BindingFlags priv = BindingFlags.Instance | BindingFlags.NonPublic;

            // 编辑器里不会自动走生命周期：Awake 要手调，淡入的 alpha 要手推到位
            t.GetMethod("Awake", priv)?.Invoke(panel, null);
            t.GetMethod("Show", BindingFlags.Instance | BindingFlags.Public)?.Invoke(panel, new object[] { info });

            var alphaField = t.GetField("alpha", priv);
            var targetField = t.GetField("targetAlpha", priv);
            if (alphaField != null) alphaField.SetValue(panel, 1f);
            if (targetField != null) targetField.SetValue(panel, 1f);

            var group = t.GetField("group", priv)?.GetValue(panel) as CanvasGroup;
            if (group != null) group.alpha = 1f;

            var canvas = t.GetField("canvas", priv)?.GetValue(panel) as Canvas;
            if (canvas != null) canvas.enabled = true;

            // 摆位置：LateUpdate 每帧在跑，这里手动调一次即可
            t.GetMethod("LateUpdate", priv)?.Invoke(panel, null);

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[LabelPreview] 场景里没有 MainCamera");
                return;
            }

            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;

            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;

            Directory.CreateDirectory(OutDir);
            string path = Path.Combine(OutDir, "label_preview.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());

            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);

            Debug.Log($"[LabelPreview] 已输出 {Path.GetFullPath(path)}");
        }
    }
}
