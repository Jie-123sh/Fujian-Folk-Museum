using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using ShanhaiBamin.Interaction;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 视线准星 + 悬停提示。整块由一个组件管，挂在主相机上。
    ///
    /// 准星不用 Screen Space Overlay 画布：那个在 VR 里只对桌面窗口有效，
    /// 头显里两只眼睛看到的位置对不上。这里用一个世界空间的小方块贴在相机前 0.42 m，
    /// 桌面和头显都能用，且大小随距离自动恒定。
    ///
    /// 提示条是世界空间画布，跟随命中的物件、始终朝向相机；
    /// 文字用 uGUI Text + UiFont（内置字体没有中文字形，直接用会全是方框）。
    /// </summary>
    public class GazePromptController : MonoBehaviour
    {
        [Header("检测")]
        [Tooltip("最远检测距离（米）。")]
        [SerializeField] float maxDistance = 6f;

        [Tooltip("层遮罩。默认全部，玻璃没有碰撞体所以不会挡视线。")]
        [SerializeField] LayerMask mask = ~0;

        [Header("准星")]
        [SerializeField] float reticleDistance = 0.42f;
        [SerializeField] float reticleSize = 0.007f;
        [SerializeField] Color reticleColor = new Color(1f, 0.95f, 0.85f, 0.85f);
        [SerializeField] Color reticleActiveColor = new Color(1f, 0.72f, 0.28f, 1f);

        [Header("提示条")]
        [Tooltip("字号与条子尺寸。条子会按距离放大（见 UpdatePrompt），这里给的是 1 m 处的基准。")]
        [SerializeField] int promptFontSize = 30;
        [SerializeField] Vector2 promptSizeMeters = new Vector2(0.34f, 0.062f);

        [Header("按键")]
        [Tooltip("交互键。VR 里换成手柄触发器时改这里或用 XR 的 Select 事件。")]
        [SerializeField] KeyCode fallbackKey = KeyCode.F;

        [Header("VR 输入")]
        [Tooltip("头显里没有键盘，靠手柄扳机触发。两只手任意一只按下即可。")]
        [SerializeField] bool useControllerTrigger = true;

        [Tooltip("手柄扳机对应 CommonUsages.triggerButton；摇杆按下对应 primary2DAxisClick（收藏用）。")]
        [SerializeField] float triggerThreshold = 0.6f;

        [Tooltip("注视停留多少秒自动触发一次。头显里手柄没配对时这是唯一能用的路。")]
        [SerializeField] float dwellSeconds = 1.1f;

        [Tooltip("自动触发后的冷却，防止盯着开关反复切换。")]
        [SerializeField] float dwellCooldown = 0.8f;

        const float UnitToMeter = 0.001f;

        Camera cam;
        Transform reticle;
        Material reticleMaterial;

        Canvas promptCanvas;
        CanvasGroup promptGroup;
        Text promptText;

        GazeInteractable current;
        float promptAlpha;

        GazeInteractable dwellTarget;
        float dwellTimer;
        float dwellCooldownLeft;
        float lastActivateTime = -10f;

        void Awake()
        {
            cam = GetComponent<Camera>();
            BuildReticle();
            BuildPrompt();
        }

        void OnEnable()
        {
            promptAlpha = 0f;
        }

        void BuildReticle()
        {
            // 12/14 实机反馈「十字准星太丑」：原来是四根黑方条拼的十字 + 一个白球，
            // 在米色墙面和深木上都是一坨黑杠，而且四根条粗细不一。
            // 换成一张程序化贴图：细环 + 中心点，后面垫一层深色晕。
            // 环给"看哪儿"、点给"打哪儿"；深色晕负责在浅色墙面上压出边界。
            //
            // 仍用 Quad 而不是 Sprite Renderer：Unlit/Transparent 是 Cull Off，
            // 贴在相机前不会像单面网格那样被背面剔除（"准星时有时无"的老坑）。
            var root = new GameObject("GazeReticle");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, 0f, reticleDistance);
            reticle = root.transform;

            var tex = MakeReticleTexture(128);
            var haloMat = MakeReticleMaterial("M_GazeHalo", new Color(0f, 0f, 0f, 0.55f), tex);
            reticleMaterial = MakeReticleMaterial("M_GazeReticle", reticleColor, tex);

            // 晕比环大 25%，往后 1.5 mm：只在环与点的外缘露出一圈深色
            MakeReticleQuad(root.transform, "Halo", haloMat, reticleSize * 3.0f, -0.0015f);
            MakeReticleQuad(root.transform, "Ring", reticleMaterial, reticleSize * 2.4f, 0f);
        }

        static Material MakeReticleMaterial(string name, Color color, Texture2D tex)
        {
            // 专用着色器在 Resources 下，随包带出去。内置 Unlit/Transparent 会在没有
            // 材质引用它时被剥掉，Shader.Find 拿到 null，准星就变成实心白环。
            var shader = Resources.Load<Shader>("Shaders/Reticle");
            if (shader == null)
            {
                shader = Shader.Find("ShanhaiBamin/Reticle");
            }
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Transparent");
            }
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }
            return mat;
        }

        static void MakeReticleQuad(Transform parent, string name, Material mat, float size, float z)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, 0f, z);
            quad.transform.localScale = new Vector3(size, size, 1f);
            Object.Destroy(quad.GetComponent<Collider>());
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        /// <summary>准星贴图：外圈细环 + 中心点。alpha 边缘 1.5 px 软过渡，硬边在头显里会闪。</summary>
        static Texture2D MakeReticleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "GazeReticle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var px = new Color32[size * size];
            float half = size * 0.5f;
            float ringR = size * 0.36f;
            float ringW = size * 0.030f;
            float dotR = size * 0.058f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);

                    float ring = 1f - Mathf.Clamp01((Mathf.Abs(d - ringR) - ringW * 0.5f) / 1.5f);
                    float dot = 1f - Mathf.Clamp01((d - dotR) / 1.5f);
                    float a = Mathf.Clamp01(Mathf.Max(ring * 0.92f, dot));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        void BuildPrompt()
        {
            var canvasGo = new GameObject("GazePrompt", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);

            promptCanvas = canvasGo.AddComponent<Canvas>();
            promptCanvas.renderMode = RenderMode.WorldSpace;
            promptCanvas.overrideSorting = true;
            promptCanvas.sortingOrder = 30;

            promptGroup = canvasGo.AddComponent<CanvasGroup>();
            promptGroup.interactable = false;
            promptGroup.blocksRaycasts = false;
            promptGroup.alpha = 0f;

            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = promptSizeMeters / UnitToMeter;
            rect.localScale = Vector3.one * UnitToMeter;

            var bgGo = new GameObject("BG", typeof(RectTransform));
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bg = bgGo.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.04f, 0.05f, 0.88f);
            bg.raycastTarget = false;
            var bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(canvasGo.transform, false);
            promptText = textGo.AddComponent<Text>();
            promptText.font = UiFont.Resolve(promptFontSize);
            promptText.fontSize = promptFontSize;
            promptText.color = new Color(1f, 0.86f, 0.55f, 1f);
            promptText.alignment = TextAnchor.MiddleCenter;
            // 单行不折行：条子宽度由 FitPromptWidth 按文字实际宽度抬上去。
            // 旧版是 Wrap + 固定 0.34 m，'按 [F] 看详情 · 按 [G] 收藏' 被折成两行，
            // 第二行直接从条子底下溢出去——截图里那半截'收藏'就是这么来的。
            promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            promptText.verticalOverflow = VerticalWrapMode.Overflow;
            promptText.supportRichText = false;
            promptText.raycastTarget = false;
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 4f);
            textRect.offsetMax = new Vector2(-8f, -4f);

            canvasGo.SetActive(false);
        }

        void Update()
        {
            var hit = FindTarget();
            var next = hit.collider != null ? hit.collider.GetComponentInParent<GazeInteractable>() : null;

            if (next != current)
            {
                if (current != null)
                {
                    current.SetHovered(false);
                }
                current = next;
                if (current != null)
                {
                    current.SetHovered(true);
                }
            }

            UpdateReticle(current != null);
            UpdatePrompt(current, hit.point);

            if (current != null && InputPressed())
            {
                current.Activate();
                ResetDwell();
            }

            // 注视停留：头显里手柄没有配对或摇杆没映射时，盯着看也能触发。
            // 只在真正接了头显时启用，桌面按 F 就够了，否则在编辑器里盯久一点
            // 会把开关反复切换，很难判断是脚本坏了还是停留判定太灵敏。
            TickDwell(current);

            // G = 收藏 / 取消收藏。挂在这里而不是铭牌上：提示条只认准星命中的物件，
            // 收藏跟着同一套命中判定走，两套射线容易不同步。
            if (current != null && FavoritePressed())
            {
                var plate = current.GetComponent<PlateInspector>();
                if (plate != null && plate.info != null)
                {
                    Favorites.Toggle(plate.info);
                }
            }
        }

        RaycastHit FindTarget()
        {
            var ray = new Ray(transform.position, transform.forward);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, maxDistance, mask, QueryTriggerInteraction.Ignore))
            {
                return hit;
            }
            return new RaycastHit();
        }

        bool InputPressed()
        {
            // 新输入系统与旧输入都试一次：工程里 Input System 包是必装的，
            // 但 DesktopPreviewWalker 用的是 Keyboard.current，这里保持一致。
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null)
            {
                switch (fallbackKey)
                {
                    case KeyCode.F: return keyboard.fKey.wasPressedThisFrame;
                    case KeyCode.E: return keyboard.eKey.wasPressedThisFrame;
                    case KeyCode.Space: return keyboard.spaceKey.wasPressedThisFrame;
                }
            }
            return ControllerTriggerPressed();
        }

        bool FavoritePressed()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.gKey.wasPressedThisFrame)
            {
                return true;
            }
            return ControllerStickPressed();
        }

        /// <summary>
        /// 手柄扳机。走 UnityEngine.XR.InputDevices 的通用 usage，不依赖
        /// XRI 的 Input Action Asset——那种资产在本工程里没有，缺了会静默失效，
        /// 头显里按扳机什么都不发生，而场景自检照样全绿。
        /// </summary>
        bool ControllerTriggerPressed()
        {
            if (!useControllerTrigger)
            {
                return false;
            }

            return ReadButton(XRNode.RightHand, CommonUsages.triggerButton)
                || ReadButton(XRNode.LeftHand, CommonUsages.triggerButton);
        }

        /// <summary>左摇杆按下＝收藏。右摇杆按下留给以后的转向，不抢。</summary>
        bool ControllerStickPressed()
        {
            if (!useControllerTrigger)
            {
                return false;
            }

            return ReadButton(XRNode.LeftHand, CommonUsages.primary2DAxisClick);
        }

        bool ReadButton(XRNode node, InputFeatureUsage<bool> usage)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (!device.isValid)
            {
                return false;
            }

            // 有的运行时装的是 float 扳机而不是布尔按键，两条都试。
            bool pressed;
            if (device.TryGetFeatureValue(usage, out pressed) && pressed)
            {
                return true;
            }

            float axis;
            if (device.TryGetFeatureValue(CommonUsages.trigger, out axis) && axis > triggerThreshold)
            {
                return true;
            }

            return false;
        }

        void TickDwell(GazeInteractable target)
        {
            if (!XRSettings.isDeviceActive || target == null || target != dwellTarget)
            {
                dwellTarget = target;
                dwellTimer = 0f;
                return;
            }

            if (dwellCooldownLeft > 0f)
            {
                dwellCooldownLeft -= Time.deltaTime;
                return;
            }

            // 点按的同一帧不要被停留判定再触发一次
            if (Time.time - lastActivateTime < 0.25f)
            {
                return;
            }

            dwellTimer += Time.deltaTime;
            if (dwellTimer >= dwellSeconds)
            {
                target.Activate();
                ResetDwell();
            }
        }

        void ResetDwell()
        {
            dwellTimer = 0f;
            dwellCooldownLeft = dwellCooldown;
            lastActivateTime = Time.time;
        }

        /// <summary>头显里没有 F 键，提示条上的按键名要换成人能按到的东西。</summary>
        string AdaptPrompt(string raw)
        {
            if (string.IsNullOrEmpty(raw) || !XRSettings.isDeviceActive)
            {
                return raw;
            }

            return raw.Replace("[F]", "[扳机]").Replace("[G]", "[左摇杆按]");
        }

        void UpdateReticle(bool active)
        {
            if (reticleMaterial == null || reticle == null)
            {
                return;
            }
            // 只改颜色与整体缩放：环与点的尺寸是贴图里的比例，用米写的绝对尺寸在
            // 子物体上，这里再乘一次会缩到看不见。
            reticleMaterial.color = active ? reticleActiveColor : reticleColor;
            reticle.localScale = Vector3.one * (active ? 1.15f : 1f);
        }

        void UpdatePrompt(GazeInteractable target, Vector3 point)
        {
            // 退出 Play 模式时场景被还原，画布先于本组件被销毁，而 Update 还会多跑一帧，
            // 于是 promptText.text 每帧抛一个空引用，Console 刷满红字——看着像卡死。
            // 这里发现画布没了就重建一个。
            if (promptCanvas == null || promptGroup == null || promptText == null)
            {
                BuildPrompt();
            }

            float wanted = target != null && !string.IsNullOrEmpty(target.prompt) ? 1f : 0f;
            promptAlpha = Mathf.MoveTowards(promptAlpha, wanted, Time.deltaTime / 0.15f);

            if (promptAlpha <= 0.001f)
            {
                if (promptCanvas.gameObject.activeSelf)
                {
                    promptCanvas.gameObject.SetActive(false);
                }
                return;
            }

            // 离开物件后 target 已清空，但提示条还在淡出（0.15 s）。
            // 这段只更新透明度，不能再取 target.prompt —— 否则每帧一个 NullReferenceException。
            if (target == null)
            {
                promptGroup.alpha = promptAlpha;
                return;
            }

            if (!promptCanvas.gameObject.activeSelf)
            {
                promptCanvas.gameObject.SetActive(true);
            }

            promptGroup.alpha = promptAlpha;
            // 英文态优先取英文提示；没写英文就退回中文（宁可读到中文，也不要空提示）
            var raw = ShanhaiBamin.UI.LanguageDirector.NeedsEnglish && !string.IsNullOrEmpty(target.promptEn)
                ? target.promptEn
                : target.prompt;
            promptText.text = AdaptPrompt(raw);
            FitPromptWidth();

            // 提示条浮在物件上方，朝相机。
            // 12/14 实机反馈「看不到提示的字」：老写法是 transform.position + up*promptHeight，
            // 绞盘、妈祖这类大件的挂点在自己几何中心，字直接埋进模型里被遮掉。
            // 改成取外接盒：横向落在盒中心，纵向落在盒顶之上。
            Vector3 anchor = PromptAnchor(target);
            promptCanvas.transform.position = anchor;
            Vector3 dir = anchor - transform.position;
            if (dir.sqrMagnitude > 0.0001f)
            {
                promptCanvas.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }

            // 按距离缩放，保持恒定的视角大小：世界高度 = 0.075 × 距离（2.2 m 处约 16.5 cm）。
            // 老写法是固定 5.5 cm 高的条子，挂在 2 m 外时 26 号字只有 0.4° 视角，
            // 相当于看不见——"走近了却没有提示字"的真正原因就在这里。
            float dist = dir.magnitude;
            float k = Mathf.Clamp(0.075f * dist / Mathf.Max(0.01f, promptSizeMeters.y), 1f, 5f);
            promptCanvas.transform.localScale = Vector3.one * (UnitToMeter * k);
        }

        /// <summary>
        /// 条子宽度跟着文字走：左右各留 13 px 内边距，下限是 promptSizeMeters.x。
        /// 高度不动——UpdatePrompt 用高度算"恒定视角"的缩放，改了高度字就会忽大忽小。
        /// </summary>
        void FitPromptWidth()
        {
            var rect = promptCanvas.GetComponent<RectTransform>();
            float need = promptText.preferredWidth + 26f;
            float minWidth = promptSizeMeters.x / UnitToMeter;
            float width = Mathf.Max(minWidth, need);
            float height = promptSizeMeters.y / UnitToMeter;
            if (Mathf.Abs(rect.sizeDelta.x - width) > 0.5f || Mathf.Abs(rect.sizeDelta.y - height) > 0.5f)
            {
                rect.sizeDelta = new Vector2(width, height);
            }
        }

        /// <summary>
        /// 提示条的挂点：目标所有渲染器的世界外接盒，落在盒顶之上。
        /// promptHeight 仍当"离表面多高"用，按 0.3 折算并夹在 5~40 cm——
        /// 老数据里写的 1.75 当年是按绝对高度用的，直接当偏移会把字顶到梁上。
        /// 再往上夹一道"不超过眼睛 +35 cm"：海厅那个舵轮有 1.84 m 高，
        /// 盒顶加 27 cm 就落到 2.1 m，得仰着头才看得见字。
        /// </summary>
        Vector3 PromptAnchor(GazeInteractable target)
        {
            var renderers = target.GetComponentsInChildren<Renderer>();
            bool has = false;
            Bounds bounds = default;
            foreach (var r in renderers)
            {
                if (r == null || !r.enabled || r is ParticleSystemRenderer || r is LineRenderer)
                {
                    continue;
                }
                if (!has)
                {
                    bounds = r.bounds;
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            if (!has)
            {
                return target.transform.position + Vector3.up * 0.6f;
            }

            float lift = Mathf.Clamp(target.promptHeight * 0.3f, 0.05f, 0.40f);
            float y = Mathf.Min(bounds.max.y + lift, transform.position.y + 0.35f);
            // 大件的盒顶可能本来就低于这个上限，夹完不往下压
            y = Mathf.Max(y, bounds.min.y);
            return new Vector3(bounds.center.x, y, bounds.center.z);
        }
    }
}
