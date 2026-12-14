using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 土楼单件试作台。整场景 SceneBuilder 一次要二十分钟，调形体、调色根本等不起。
    /// 这里只建土楼这一件、只摆两盏灯、只渲五个角，几秒钟一轮。
    ///
    /// 注意：它写的是同一批 Mesh/.mat 资产（Assets/_Project/Meshes/*.asset），
    /// 出图满意之后必须跑一次 SceneBuilder.BuildBatch 让 Main.unity 跟着重建，
    /// 否则场景里的碰撞体和展点接线还是旧的。
    /// </summary>
    public static class TulouLab
    {
        const string OutDir = "_tmp/tulou_lab";
        const int W = 1100;
        const int H = 700;

        public static void RenderBatch()
        {
            Render();
        }

        [MenuItem("Shanhai Bamin/Lab/土楼单件出图", false, 90)]
        public static void Render()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("Lab_Tulou").transform;
            root.localPosition = new Vector3(0f, 0f, 15f);   // 与 Main.unity 里的摆位一致
            HallArtifacts.BuildTulouGeometry(root);

            var camGo = new GameObject("LabCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.70f, 0.70f, 0.71f);

            // 阴影拉满：土墙是圆柱面，平行光掠着擦过去，檐口那道投影线的边界
            // 正好落在墙的中段。默认的中等分辨率阴影贴图在这里会抖成一排锯齿，
            // 看着像墙上有条破缝——那是采样不够，不是墙面图案的问题。
            //
            // 这几个是**全局**质量设置，会写进 ProjectSettings/QualitySettings.asset。
            // 出图完必须原样放回，否则整个馆的阴影距离被留在 8 m（12/15 踩过一次，
            // 提交里差点带上一个把全馆阴影砍掉的 ProjectSettings 改动）。
            var savedShadowRes = QualitySettings.shadowResolution;
            var savedShadowProj = QualitySettings.shadowProjection;
            var savedShadowDist = QualitySettings.shadowDistance;
            var savedShadowCascades = QualitySettings.shadowCascades;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.shadowDistance = 8f;
            QualitySettings.shadowCascades = 4;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.58f, 0.60f, 0.62f);
            RenderSettings.fog = false;

            // 中性白光：先看材料的固有色，别让厅里的暖光把判断带偏
            var keyGo = new GameObject("Key");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.97f, 0.91f);
            key.intensity = 1.20f;
            // 用硬阴影：平行光贴着圆柱面掠过去，檐口影子的边界在墙上摊成几十像素宽，
            // Soft 那四个抖动采样会把这条带子抖成一片噪点，看着像墙上裂了缝。
            // 展厅里的射灯根本不投影（Quest 上关掉了），所以不需要还原软阴影。
            key.shadows = LightShadows.Hard;
            key.shadowStrength = 0.65f;
            // 圆柱面掠射光下的自阴影最容易起条纹（shadow acne）：墙的中段会浮出
            // 一条抖动带，看着像墙上裂了一道缝。把偏移和法线偏移都加大。
            key.shadowBias = 0.06f;
            key.shadowNormalBias = 0.5f;
            keyGo.transform.rotation = Quaternion.Euler(40f, -38f, 0f);

            var fillGo = new GameObject("Fill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.76f, 0.83f, 0.95f);
            fill.intensity = 0.45f;
            fillGo.transform.rotation = Quaternion.Euler(18f, 145f, 0f);

            Directory.CreateDirectory(OutDir);

            var shots = new (string name, Vector3 eye, Vector3 look)[]
            {
                ("01_front", new Vector3(2.60f, 1.42f, 12.55f), new Vector3(0.15f, 0.72f, 15f)),
                ("02_back",  new Vector3(-2.35f, 1.38f, 17.30f), new Vector3(-0.15f, 0.78f, 15f)),
                ("03_gate",  new Vector3(0.10f, 0.95f, 12.20f), new Vector3(0.05f, 0.52f, 15f)),
                ("04_wall",  new Vector3(0.42f, 1.05f, 13.30f), new Vector3(0.42f, 0.78f, 14.05f)),
                ("05_top",   new Vector3(2.05f, 3.55f, 13.15f), new Vector3(0f, 0.62f, 15f)),
                ("06_cut",   new Vector3(2.95f, 1.30f, 15.05f), new Vector3(0f, 0.68f, 15f)),
                ("07_gallery", new Vector3(0.00f, 0.78f, 14.55f), new Vector3(0.00f, 0.62f, 16.35f)),
                ("08_hall",  new Vector3(0.02f, 0.62f, 14.30f), new Vector3(0.02f, 0.38f, 15.10f)),
            };

            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

            try
            {
                foreach (var s in shots)
                {
                    cam.transform.position = s.eye;
                    cam.transform.LookAt(s.look);

                    cam.targetTexture = rt;
                    cam.Render();

                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;

                    File.WriteAllBytes($"{OutDir}/{s.name}.png", tex.EncodeToPNG());
                }
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);

                // 全局质量设置原样放回
                QualitySettings.shadowResolution = savedShadowRes;
                QualitySettings.shadowProjection = savedShadowProj;
                QualitySettings.shadowDistance = savedShadowDist;
                QualitySettings.shadowCascades = savedShadowCascades;
            }

            Debug.Log($"[TulouLab] 出图 {shots.Length} 张 → {OutDir}");
        }
    }
}
