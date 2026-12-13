using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>给燕尾脊拍特写：正面、侧面、近景三张，检查形体与玻璃柜是否套得上。</summary>
    public static class RidgePreview
    {
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main.unity", OpenSceneMode.Single);

            var cam = Camera.main;
            var t = GameObject.Find("Artifact_SwallowRidge");
            if (cam == null || t == null)
            {
                Debug.LogError("[RidgePreview] 缺相机或器物");
                return;
            }

            var center = t.transform.position + Vector3.up * 0.42f;
            Directory.CreateDirectory("../../03_Submission/screenshots");

            // 厝厅中心在 z=53；展台是转 220° 贴墙摆的，直接拿世界偏移摆相机会撞进墙里，
            // 所以改成「从厅心向展品走 62%」定机位，再左右偏移取两个角度。
            var hallCenter = new Vector3(0f, 0f, 53f);
            var approach = Vector3.Lerp(hallCenter, t.transform.position, 0.62f);
            var dir = (t.transform.position - approach).normalized;
            var right = Vector3.Cross(Vector3.up, dir).normalized;

            string[] names = { "ridge_front", "ridge_side", "ridge_detail" };
            Vector3[] offsets =
            {
                new Vector3(0.30f, 0.45f, 0.10f),
                new Vector3(0.85f, 0.35f, -0.35f),
                new Vector3(0.05f, 0.62f, 0.45f),
            };

            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                antiAliasing = 4
            };

            for (int i = 0; i < names.Length; i++)
            {
                cam.transform.position = approach + right * offsets[i].x + Vector3.up * offsets[i].y + dir * offsets[i].z;
                cam.transform.LookAt(center);

                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;

                RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                tex.Apply();
                RenderTexture.active = null;

                File.WriteAllBytes($"../../03_Submission/screenshots/{names[i]}.png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            rt.Release();
            Debug.Log("[RidgePreview] 已输出 3 张");
        }
    }
}
