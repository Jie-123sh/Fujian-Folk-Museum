using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.UI;
using ShanhaiBamin.Exhibits;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 信息卡与名称条预览。菜单：Shanhai Bamin/6. 卡片预览。
    ///
    /// 为什么单开一个工具：这两样都由 ProximityTrigger / 按 F 在运行时唤起，
    /// 批处理截图（HallPreview）永远拍不到——巡场 34 张图里一张卡片都没有，
    /// 于是"卡片多大、字挤不挤、有没有挡出屏幕"只能靠人进 Play 目测。
    /// 这里手动把卡片顶起来再渲两张，版式改动后先看它们。
    ///
    /// 批处理不跑 Awake，组件级的画布得靠反射手动建一次。
    /// </summary>
    public static class CardPreview
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        const string OutDir = "../../03_Submission/screenshots";

        const string SampleName = "擂茶钵";
        const string SampleBody =
            "清末 · 闽西客家\n" +
            "陶钵·硬木擂棍 · 手工拉坯，内壁刻放射纹\n\n" +
            "茶叶、花生、芝麻同擂成糊，冲开水即是待客第一碗。进门先上擂茶，再谈事。";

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

            Directory.CreateDirectory(OutDir);
            int written = 0;

            // ---- 1. 按 F 展开的介绍卡 ----
            var panel = Object.FindObjectOfType<InfoPanel>();
            if (panel != null)
            {
                // 批处理不跑 Awake：手动建画布
                Invoke(panel, "Awake");
                panel.Show(SampleName, SampleBody);

                Canvas.ForceUpdateCanvases();
                Invoke(panel, "FitHeight");
                Canvas.ForceUpdateCanvases();

                // 直接把淡入跳到底，免得 Time.deltaTime 在编辑器里不推进、卡片还停在 alpha 0
                SetFloat(panel, "alpha", 1f);
                SetFloat(panel, "targetAlpha", 1f);
                Invoke(panel, "ApplyAlpha");

                // 卡片固定挂在展台前方，先让 LateUpdate 把它摆好，再站到卡片正面 1.2 m
                // 处看它——这个距离正好是 refDistance，拍出来的屏占比就是玩家在台前的观感。
                var eye0 = new Vector3(0f, 1.65f, 32.2f);
                cam.transform.position = eye0;
                cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.55f, 33.6f) - eye0, Vector3.up);
                Invoke(panel, "LateUpdate");

                var anchor = panel.Anchor();
                var cv = (Canvas)typeof(InfoPanel)
                    .GetField("canvas", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(panel);
                var eye = anchor - cv.transform.forward * 1.2f + new Vector3(0f, 0.10f, 0f);
                cam.transform.position = eye;
                cam.transform.rotation = Quaternion.LookRotation((anchor - eye).normalized, Vector3.up);
                Invoke(panel, "LateUpdate");
                if (Render(cam, "card_preview.png"))
                {
                    written++;
                }
            }
            else
            {
                Debug.LogError("[CardPreview] 场景里没有 InfoPanel");
            }

            // ---- 2. 走近时的名称条 ----
            var tag = Object.FindObjectOfType<NameTag>();
            if (tag != null)
            {
                // 上一张的介绍卡还亮着，会跟名称条叠在一起，先收掉
                if (panel != null)
                {
                    panel.Hide();
                    SetFloat(panel, "alpha", 0f);
                    SetFloat(panel, "targetAlpha", 0f);
                    Invoke(panel, "ApplyAlpha");
                }

                Invoke(tag, "Awake");
                tag.Show(SampleName, "清末　·　闽西客家");
                SetFloat(tag, "alpha", 1f);
                SetFloat(tag, "targetAlpha", 1f);
                Invoke(tag, "ApplyAlpha");

                // 名称条长在展台上方，相机得对着它站，不能用上面那个固定机位。
                // 先让 LateUpdate 把画布挪到挂点，再读它的世界坐标摆相机，最后再纠一次朝向。
                Invoke(tag, "LateUpdate");

                var canvasField = typeof(NameTag).GetField("canvas", BindingFlags.Instance | BindingFlags.NonPublic);
                var cv = canvasField != null ? canvasField.GetValue(tag) as Canvas : null;
                var anchor = cv != null ? cv.transform.position : tag.transform.position;
                var eye = anchor + new Vector3(0f, -0.40f, -1.9f);
                cam.transform.position = eye;
                cam.transform.rotation = Quaternion.LookRotation((anchor - eye).normalized, Vector3.up);

                Invoke(tag, "LateUpdate");

                if (Render(cam, "name_tag.png"))
                {
                    written++;
                }
            }
            else
            {
                Debug.LogWarning("[CardPreview] 场景里没有 NameTag");
            }

            // ---- 3. 走近触发链路：直接调一次 OnProximityChanged(true)，
            //          确认展位的走近事件真的把介绍卡顶起来了（改触发方式后必查） ----
            var ep = Object.FindObjectOfType<ExhibitPoint>();
            if (ep != null)
            {
                InvokeProximity(ep, true);
                var own = ep.GetComponentInChildren<InfoPanel>(true);
                var ownTag = ep.GetComponentInChildren<NameTag>(true);
                Debug.Log("[CardPreview] 走近触发 " + ep.name
                          + " → panel=" + (own != null)
                          + " showing=" + (own != null && own.IsShowing)
                          + " tag=" + (ownTag != null));
            }
            else
            {
                Debug.LogWarning("[CardPreview] 场景里没有 ExhibitPoint");
            }

            // 重开场景，把手动建出来的画布丢掉，别留脏标记
            EditorSceneManager.OpenScene(ScenePath);
            return written;
        }

        static bool Render(Camera cam, string fileName)
        {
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

            string path = Path.Combine(OutDir, fileName);
            File.WriteAllBytes(path, tex.EncodeToPNG());

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;

            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);

            Debug.Log($"[CardPreview] 已输出 {Path.GetFullPath(path)}");
            return true;
        }

        static void InvokeProximity(ExhibitPoint point, bool inside)
        {
            var m = typeof(ExhibitPoint).GetMethod("OnProximityChanged",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (m == null)
            {
                Debug.LogWarning("[CardPreview] 找不到 OnProximityChanged");
                return;
            }
            m.Invoke(point, new object[] { inside });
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
