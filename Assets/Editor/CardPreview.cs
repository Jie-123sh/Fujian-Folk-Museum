using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.UI;
using ShanhaiBamin.Exhibits;
using ShanhaiBamin.Interaction;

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

                // 三个语言态各出一张，用真实资产（擂茶钵：有材质、有工艺、中英都齐）。
                // 改版式后一眼能比出双语卡有多高、英文有没有溢出。
                var sample = AssetDatabase.LoadAssetAtPath<InspectableInfo>(
                    "Assets/_Project/Resources/Exhibits/Z1_02_TeaMortar.asset");

                // 机位基准：展台中心 + 从走道来的方向。不追卡片自己的 anchor——
                // 卡片每帧按"人站在哪一侧"重算落点，追着它摆相机会来回漂，
                // 三种语言态的图就不是同一个机位了，比不出高低。
                Vector3 center = panel.transform.position;
                Vector3 back = approach - center;   // 指向观众所在一侧
                back.y = 0f;
                back = back.sqrMagnitude > 0.0001f ? back.normalized : Vector3.back;
                Vector3 anchor = Vector3.zero;

                // 三态用同一个机位：先站好再 Show，否则第一张按走道位置算落点、
                // 后两张按退后 3 m 的位置算，图与图之间差出一米多。
                cam.transform.position = new Vector3(center.x, 1.62f, center.z) + back * 3.0f;
                cam.transform.rotation = Quaternion.LookRotation((center - cam.transform.position).normalized, Vector3.up);

                var states = new[]
                {
                    new { mode = LanguageMode.Chinese, file = "card_preview.png" },
                    new { mode = LanguageMode.English, file = "card_preview_en.png" },
                    new { mode = LanguageMode.Both, file = "card_preview_both.png" },
                };

                for (int i = 0; i < states.Length; i++)
                {
                    LanguageDirector.PreviewSet(states[i].mode);
                    ShowSample(panel, sample, states[i].mode);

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
                        Debug.LogError($"[CardPreview] {states[i].file} 卡片没亮起来，alpha={lit}"
                                       + " —— 多半是 nearFade 判定贴脸，或者画布没建出来");
                    }
                    else
                    {
                        Debug.Log($"[CardPreview] {states[i].file} 亮起 alpha={lit}"
                                  + $" 卡高={CardHeightMeters(panel):0.00} m"
                                  + $" 正文={BodyMetrics(panel)} anchor={panel.Anchor()}");
                    }

                    // 机位：从展台中心往走道方向退 3.0 m。桌面预览 FOV 70 装不下
                    // 1.4 m 的双语卡（1.9 m 处上下缘超出画面），退到 3 m 才整卡入画；
                    // 头显垂直视野约 96°，实际观展 1.9 m 处是看得全的，这里只是拍摄距离。
                    anchor = panel.Anchor();
                    var eye = new Vector3(center.x, 1.62f, center.z) + back * 3.0f;
                    cam.transform.position = eye;
                    cam.transform.rotation = Quaternion.LookRotation((anchor - eye).normalized, Vector3.up);
                    Invoke(panel, "LateUpdate");
                    cam.transform.rotation = Quaternion.LookRotation((panel.Anchor() - eye).normalized, Vector3.up);
                    Invoke(panel, "ApplyAlpha");
                    if (Render(cam, states[i].file))
                    {
                        written++;
                    }
                }

                // 后面的近距机位与名称条检查都按中文态走，别停在双语卡上
                LanguageDirector.PreviewSet(LanguageMode.Chinese);
                ShowSample(panel, sample, LanguageMode.Chinese);

                // 12/14 实机反馈"走得越近文字越看不见"：再拍一张站到柜前的
                // （离展台中心 1.15 m，正好是玻璃罩外一步）。卡片应当全程不透明、
                // 不顶到脸上，也不再被 nearFade 压掉。
                var nearEye = new Vector3(anchor.x, 1.65f, anchor.z) + back * 1.15f;
                // 上面那个 anchor 是卡片自己的落点（已探出 0.95 m），近距机位要按
                // 展台中心算，否则会退到 2.1 m 去，等于又拍了一张远景。
                Vector3 c0 = panel.transform.position;
                nearEye = new Vector3(c0.x, 1.65f, c0.z) + back * 1.15f;
                cam.transform.position = nearEye;
                cam.transform.rotation = Quaternion.LookRotation((anchor - nearEye).normalized, Vector3.up);
                Invoke(panel, "LateUpdate");
                SetFloat(panel, "alpha", 1f);
                Invoke(panel, "ApplyAlpha");
                if (Render(cam, "card_preview_near.png"))
                {
                    written++;
                }

                // ---- 全馆卡高体检 ----
                // 卡高靠 preferredHeight 自适应，文案长短差一倍很常见：门厅导览那张
                // 中英合计四百多字，双语态必然比擂茶钵高。超过 2.0 m 就要抬头看、
                // 也容易顶到梁下，属于要动文案或字号的情况，所以全量跑一遍只报最高的。
                LanguageDirector.PreviewSet(LanguageMode.Both);
                float worst = 0f;
                string worstName = "";
                int over = 0, counted = 0;
                foreach (var guid in AssetDatabase.FindAssets("t:InspectableInfo",
                             new[] { "Assets/_Project/Resources/Exhibits" }))
                {
                    var one = AssetDatabase.LoadAssetAtPath<InspectableInfo>(AssetDatabase.GUIDToAssetPath(guid));
                    if (one == null)
                    {
                        continue;
                    }
                    ShowSample(panel, one, LanguageMode.Both);
                    float h = CardHeightMeters(panel);
                    counted++;
                    if (h > 2.0f)
                    {
                        over++;
                        Debug.LogWarning($"[CardPreview] 双语卡过高 {h:0.00} m：{one.displayName}");
                    }
                    if (h > worst)
                    {
                        worst = h;
                        worstName = one.displayName;
                    }
                }
                Debug.Log($"[CardPreview] 双语卡体检 {counted} 张，最高 {worst:0.00} m（{worstName}），超 2.0 m 的 {over} 张");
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
                tag.Show(SampleName, "清末 · 闽西客家");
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

            // ---- 3. 走近触发链路 + 语言切换链路 ----
            // 直接调 OnProximityChanged(true)，确认走近事件真的把卡顶起来了；
            // 再在三种语言态各走一遍同一条链路，把标题与正文首行打出来——
            // 只看"卡亮了"不够，切了语言还是同一段中文才是最常见的那种哑火。
            var ep = Object.FindObjectOfType<ExhibitPoint>();
            if (ep != null)
            {
                var own = ep.GetComponentInChildren<InfoPanel>(true);
                if (own != null)
                {
                    Invoke(own, "Awake");
                }
                var ownTag = ep.GetComponentInChildren<NameTag>(true);

                var modes = new[] { LanguageMode.Chinese, LanguageMode.English, LanguageMode.Both };
                foreach (var mode in modes)
                {
                    LanguageDirector.PreviewSet(mode);
                    InvokeProximity(ep, true);
                    Debug.Log($"[CardPreview] 切换 {LanguageDirector.LabelOf(mode)}"
                              + $" → 标题「{ReadText(own, "titleText")}」"
                              + $" 副题「{ReadText(own, "subtitleText")}」"
                              + $" 正文首行「{FirstLine(ReadText(own, "bodyText"))}」"
                              + $" 高 {CardHeightMeters(own):0.00} m");
                }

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
            LanguageDirector.ResetPreview();
            EditorSceneManager.OpenScene(ScenePath);
            return written;
        }

        /// <summary>读 InfoPanel 上某个 Text 字段的当前文字，用于验证切语言真的换了字。</summary>
        static string ReadText(InfoPanel panel, string field)
        {
            if (panel == null)
            {
                return "无卡";
            }
            var f = typeof(InfoPanel).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            var t = f != null ? f.GetValue(panel) as Text : null;
            return t != null ? t.text : "无";
        }

        static string FirstLine(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return "";
            }
            int i = s.IndexOf('\n');
            return i < 0 ? s : s.Substring(0, i);
        }

        /// <summary>把一张真卡顶起来。资产缺失时退回内置样例，别让预览整段哑掉。</summary>
        static void ShowSample(InfoPanel panel, InspectableInfo info, LanguageMode mode)
        {
            if (info != null)
            {
                panel.Show(info.TitleFor(mode), PlateInspector.BuildBody(info, mode), info.SubtitleFor(mode));
            }
            else
            {
                panel.Show(SampleName, SampleBody);
            }
        }

        /// <summary>卡片当前高度（米），打到日志里对比三种语言态撑到多高。</summary>
        static float CardHeightMeters(InfoPanel panel)
        {
            var f = typeof(InfoPanel).GetField("canvasRect", BindingFlags.Instance | BindingFlags.NonPublic);
            var rect = f != null ? f.GetValue(panel) as RectTransform : null;
            return rect != null ? rect.sizeDelta.y * 0.001f : -1f;
        }

        /// <summary>正文框的诊断信息：字号 / 行距 / 宽 / 首选高。排版异常时先看这四个数。</summary>
        static string BodyMetrics(InfoPanel panel)
        {
            var f = typeof(InfoPanel).GetField("bodyText", BindingFlags.Instance | BindingFlags.NonPublic);
            var t = f != null ? f.GetValue(panel) as Text : null;
            if (t == null)
            {
                return "无";
            }
            return $"{t.fontSize}号/行距{t.lineSpacing:0.00}/宽{t.rectTransform.rect.width:0}/需高{t.preferredHeight:0}";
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
