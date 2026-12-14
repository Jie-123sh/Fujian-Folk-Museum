using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 单件器物特写：给指定物件从厅心方向拍一张，用于检查形体。
    /// 厝厅 / 海厅的展台是贴墙转过的，不能按世界坐标硬摆相机（会穿墙）。
    /// </summary>
    public static class ArtifactPreview
    {
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main.unity", OpenSceneMode.Single);

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[ArtifactPreview] 没有主相机");
                return;
            }

            Directory.CreateDirectory("../../03_Submission/screenshots");

            // 名称 / 所在厅中心 z / 机位高度 / 相机距离比
            string[] names = { "Artifact_StoneLion", "Artifact_MazuStatue", "Artifact_XunpuHeaddress", "Artifact_IndigoShirt", "Artifact_RedBrick" };
            float[] hallZ = { 53f, 71f, 71f, 15f, 53f };
            float[] camY = { 1.52f, 1.62f, 1.46f, 1.52f, 1.46f };
            float[] approach = { 0.55f, 0.50f, 0.62f, 0.55f, 0.55f };
            string[] files = { "lion_detail", "mazu_detail", "xunpu_detail", "indigo_detail", "brick_detail" };

            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                antiAliasing = 4
            };

            for (int i = 0; i < names.Length; i++)
            {
                var target = GameObject.Find(names[i]);
                if (target == null)
                {
                    Debug.LogWarning($"[ArtifactPreview] 找不到 {names[i]}");
                    continue;
                }

                // 站位：从器物朝厅心方向退 1.6 m，抬到平视高度。
                // 之前按"厅心到器物的 55%"插值，在 80 m 长的馆里等于站到 20 m 外，
                // 拍出来只有一个小点。
                var center = target.transform.position + Vector3.up * 0.30f;
                var hallCenter = new Vector3(0f, 0f, hallZ[i]);
                var dir = (hallCenter - target.transform.position);
                dir.y = 0f;
                dir.Normalize();

                var pos = target.transform.position + dir * 1.55f;
                pos.y = camY[i];

                cam.transform.position = pos;
                cam.transform.LookAt(center);

                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;

                RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                tex.Apply();
                RenderTexture.active = null;

                File.WriteAllBytes($"../../03_Submission/screenshots/{files[i]}.png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Debug.Log($"[ArtifactPreview] {files[i]}.png");
            }

            rt.Release();
        }
    }
}
