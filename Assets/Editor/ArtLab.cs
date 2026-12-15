using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 画芯试作台：走廊 8 幅挂画的画芯单摆一排，逐幅正视出图。
    ///
    /// 走廊机位（HallPreview 的 corr_art / corr_art2）只拍到两三幅，而且是斜看。
    /// 画芯换成 ImageGen 生成的贴图之后要确认三件事，只有正视近景看得出来：
    /// 上下有没有倒（世系图、焙火工序图这类有明确上下方向的图最能暴露）、
    /// 左右有没有镜像、比例有没有被拉伸。
    ///
    /// 它不写任何资产，跑完场景不受影响。
    /// </summary>
    public static class ArtLab
    {
        const string OutDir = "_tmp/art_lab";
        const string TexDir = "Assets/_Project/Art/Textures/Generated";
        const int W = 820;
        const int H = 1174;

        static readonly string[] Names =
        {
            "C1_01_Nianhua", "C1_02_TulouInterior", "C2_03_Genealogy", "C2_04_TeaChart",
            "C3_05_Lacquer", "C3_06_RidgeDraft", "C4_07_RouteMap", "C4_08_Qiaopi",
        };

        public static void RenderBatch()
        {
            Render();
        }

        [MenuItem("Shanhai Bamin/Lab/画芯单件出图", false, 91)]
        public static void Render()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var shader = Shader.Find("ShanhaiBamin/ArtPlate");
            if (shader == null)
            {
                Debug.LogError("[ArtLab] 找不到 ShanhaiBamin/ArtPlate shader");
                return;
            }

            // 画芯板尺寸与走廊里一致：0.78 × 1.117，比例 0.698 = 1024/1466。
            // 这里的比例必须跟 HallArtifacts.Corridor 里那个一致，否则试作台看着对、
            // 挂进走廊就扁了。
            const float pw = 0.78f, ph = 1.117f;
            const float step = 1.02f;
            float x0 = -(Names.Length - 1) * step * 0.5f;

            for (int i = 0; i < Names.Length; i++)
            {
                var path = $"{TexDir}/CorrArt_{Names[i]}.jpg";
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null)
                {
                    Debug.LogWarning($"[ArtLab] 缺图 {path}");
                    continue;
                }

                var mat = new Material(shader) { name = $"Lab_{Names[i]}" };
                mat.SetFloat("_UsePlate", 1f);
                mat.SetFloat("_Glossiness", 0.06f);
                mat.SetTexture("_PlateTex", tex);

                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = Names[i];
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.position = new Vector3(x0 + i * step, 1.60f, 0f);
                // 必须绕 Y 转 180°，让 +z 面朝向相机。走廊里的画芯就是 +z 面朝观众：
                // 直接摆 identity 的话相机看到的是 -z 面，而 Unity 内置 Cube 的 -z 面
                // UV 是旋转 180° 的（航线图的罗盘会从左上游到右下、侨批的朱印会跑到底部）。
                // 第一次出图就是被这个骗了，以为画芯全倒了——其实是看错了面。
                go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                go.transform.localScale = new Vector3(pw, ph, 0.012f);
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }

            var camGo = new GameObject("LabCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 36f;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.72f, 0.72f, 0.73f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.72f, 0.72f, 0.72f);
            RenderSettings.fog = false;

            // 正面平光：画芯在走廊里是被射灯"藏"在框里的，试作台只要看得清。
            // 一盏朝 +z 的平行光正好照亮 Cube 的 -z 面（相机那一侧），
            // 再加一盏斜上补光提一点立体，两盏都不投影。
            var keyGo = new GameObject("Key");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.98f, 0.95f);
            key.intensity = 1.0f;
            key.shadows = LightShadows.None;
            keyGo.transform.rotation = Quaternion.identity;

            var fillGo = new GameObject("Fill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.86f, 0.90f, 1f);
            fill.intensity = 0.35f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(-25f, 20f, 0f);

            Directory.CreateDirectory(OutDir);

            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            var screen = new Texture2D(W, H, TextureFormat.RGB24, false);

            try
            {
                for (int i = 0; i < Names.Length; i++)
                {
                    float x = x0 + i * step;
                    cam.transform.position = new Vector3(x, 1.60f, -1.92f);
                    cam.transform.LookAt(new Vector3(x, 1.60f, 0f));

                    cam.targetTexture = rt;
                    cam.Render();

                    RenderTexture.active = rt;
                    screen.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                    screen.Apply();
                    RenderTexture.active = null;

                    File.WriteAllBytes($"{OutDir}/{i + 1:00}_{Names[i]}.png", screen.EncodeToPNG());
                }
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(screen);
            }

            Debug.Log($"[ArtLab] 出图 {Names.Length} 张 → {OutDir}");
        }
    }
}
