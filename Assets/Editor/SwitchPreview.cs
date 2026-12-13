using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>单独给灯光开关拍一张近景，给报告和自检用。</summary>
    public static class SwitchPreview
    {
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main.unity", OpenSceneMode.Single);

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("no camera");
                return;
            }

            var sw = Object.FindObjectOfType<ShanhaiBamin.Environment.LightSwitch>(true);
            if (sw == null)
            {
                Debug.LogError("no LightSwitch");
                return;
            }

            var target = sw.transform.position;
            var pos = target + new Vector3(0.9f, 0.1f, 0.9f);

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                antiAliasing = 4
            };

            cam.transform.position = pos;
            cam.transform.LookAt(target);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;

            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            Directory.CreateDirectory("../../03_Submission/screenshots");
            File.WriteAllBytes("../../03_Submission/screenshots/z0_light_switch.png", tex.EncodeToPNG());

            Object.DestroyImmediate(tex);
            rt.Release();
            Debug.Log("[SwitchPreview] 已输出 z0_light_switch.png");
        }
    }
}
