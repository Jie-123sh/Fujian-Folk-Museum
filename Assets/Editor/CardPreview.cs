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

            // ---- 1. 走近展台自动展开的介绍卡 ----
            // 站到茶厅展台前 2.2 m —— 玩家从走道走近时大概就是这个位置。
            // 取最近的展台，不能用 FindObjectOfType：那拿的是场景里第一个 InfoPanel，
            // 可能在五十米外的海厅，卡片落点跟着算到那边去，判定也就白测了。
            var approach = new Vector3(0f, 1.65f, 32.2f);
            var look = new Vector3(0f, 1.55f, 34.4f);
            var panel = NearestPanel(look);
            if (panel != null)
            {
                // 批处理不跑 Awake：手动建画布
                Invoke(panel, "Awake");

                // 先摆相机再 Show：卡片落点取"打开时观众站在哪一侧"
                cam.transform.position = approach;
                cam.transform.rotation = Quaternion.LookRotation(look - approach, Vector3.up);

                panel.Show(SampleName, SampleBody);
                Canvas.ForceUpdateCanvases();
                Invoke(panel, "FitHeight");
                Canvas.ForceUpdateCanvases();

                // 查一遍卡片是不是真的会亮：编辑期 Time.deltaTime 是 0，淡入推不动，
                // 所以直接给满 alpha，再跑 LateUpdate 让 nearFade 与画布姿态就位，
                // 最后读 CanvasGroup 的实际透明度。为 0 就是被 nearFade 判成贴脸了。
                Invoke(panel, "LateUpdate");
                SetFloat(panel, "alpha", 1f);
                Invoke(panel, "ApplyAlpha");
                Invoke(panel, "LateUpdate");

                var groupField = typeof(InfoPanel).GetField("group", BindingFlags.Instance | BindingFlags.NonPublic);
                var grp = groupField != null ? groupField.GetValue(panel) as CanvasGroup : null;
                float lit = grp != null ? grp.alpha : -1f;
                if (lit < 0.5f)
                {
                    Debug.LogError("[CardPreview] 卡片没亮起来，alpha=" + lit
                                   + " —— 多半是 nearFade 判定贴脸，或者画布没建出来");
                }
                else
                {
                    Debug.Log("[CardPreview] 卡片亮起来了，alpha=" + lit + " anchor=" + panel.Anchor());
                }

                // 站到卡片正前方 1.9 m、眼睛高度 1.65 m —— 玩家从走道走到台前就是这个机位。
                // 相机高度写死而不用卡片高度：展台 root 有的被放大 1.6 倍，卡片挂点跟着抬高，
                // 让相机跟着卡片走会把画面拉歪。
                var anchor = panel.Anchor();
                var cv = (Canvas)typeof(InfoPanel)
                    .GetField("canvas", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(panel);
                Vector3 back = cv.transform.forward;
                back.y = 0f;
                back = back.sqrMagnitude > 0.0001f ? back.normalized : Vector3.back;
                var eye = new Vector3(anchor.x, 1.65f, anchor.z) + back * 1.9f;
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

        /// <summary>取离给定位置最近的展台卡片。场景里二十来张，逐个比一遍足够快。</summary>
        static InfoPanel NearestPanel(Vector3 probe)
        {
            InfoPanel best = null;
            float bestSqr = float.MaxValue;
            foreach (var p in Object.FindObjectsOfType<InfoPanel>())
            {
                Vector3 d = p.transform.position - probe;
                d.y = 0f;
                float sqr = d.sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = p;
                }
            }
            return best;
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
