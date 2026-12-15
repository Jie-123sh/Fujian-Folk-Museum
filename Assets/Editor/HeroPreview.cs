using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 两件主角大件的特写：福船（海厅船台）与土楼剖面（山厅圆心）。
    /// 都是绕着走的展品，各拍三张不同角度。
    /// </summary>
    public static class HeroPreview
    {
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main.unity", OpenSceneMode.Single);

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[HeroPreview] 没有主相机");
                return;
            }

            Directory.CreateDirectory("../../03_Submission/screenshots");

            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                antiAliasing = 4
            };

            Shot(cam, rt, "Hero_Fuchuan", new Vector3(-2.6f, 2.1f, -3.6f), new Vector3(0f, 0.9f, 0f), "boat_34");
            Shot(cam, rt, "Hero_Fuchuan", new Vector3(-4.0f, 2.5f, 1.4f), new Vector3(0f, 0.95f, 0f), "boat_side");
            Shot(cam, rt, "Hero_Fuchuan", new Vector3(-1.6f, 1.7f, 3.2f), new Vector3(0f, 0.9f, 0f), "boat_bow");
            Shot(cam, rt, "Hero_Fuchuan", new Vector3(-4.8f, 2.0f, -5.2f), new Vector3(0f, 0.85f, 0f), "boat_hall");

            Shot(cam, rt, "Hero_Tulou", new Vector3(3.4f, 2.4f, -3.2f), new Vector3(0f, 1.0f, 0f), "tulou_34");
            Shot(cam, rt, "Hero_Tulou", new Vector3(4.2f, 1.6f, 0f), new Vector3(0f, 0.95f, 0f), "tulou_side");
            Shot(cam, rt, "Hero_Tulou", new Vector3(2.2f, 3.0f, 2.4f), new Vector3(0f, 1.1f, 0f), "tulou_top");

            rt.Release();
        }

        static void Shot(Camera cam, RenderTexture rt, string targetName, Vector3 offset, Vector3 lookOffset, string file)
        {
            var target = GameObject.Find(targetName);
            if (target == null)
            {
                Debug.LogWarning($"[HeroPreview] 找不到 {targetName}");
                return;
            }

            var center = target.transform.position;
            cam.transform.position = center + offset;
            cam.transform.LookAt(center + lookOffset);

            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;

            RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            File.WriteAllBytes($"../../03_Submission/screenshots/{file}.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log($"[HeroPreview] {file}.png");
        }
    }
}
