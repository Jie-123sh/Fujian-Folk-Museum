using UnityEngine;
using UnityEngine.UI;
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
        [SerializeField] int promptFontSize = 26;
        [SerializeField] Vector2 promptSizeMeters = new Vector2(0.30f, 0.055f);

        [Header("按键")]
        [Tooltip("交互键。VR 里换成手柄触发器时改这里或用 XR 的 Select 事件。")]
        [SerializeField] KeyCode fallbackKey = KeyCode.F;

        const float UnitToMeter = 0.001f;

        Camera cam;
        Transform reticle;
        Renderer reticleRenderer;
        Material reticleMaterial;

        Canvas promptCanvas;
        CanvasGroup promptGroup;
        Text promptText;

        GazeInteractable current;
        float promptAlpha;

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
            // 用球而不是 Quad：Quad 是单面网格，贴在相机前时朝向一歪就整块被背面剔除掉，
            // 表现是"准星时有时无"，很难判断是脚本没跑还是网格翻面。
            //
            // 两层：外面一圈深色的环 + 中心一个亮点。单色白点在米色墙面或浅色台面上
            // 几乎看不见（第一版实机就是这样，截图里要放大才找得到）。
            var root = new GameObject("GazeReticle");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, 0f, reticleDistance);
            reticle = root.transform;

            // 外圈用四根细方条拼成一个十字框：立方体是实体网格，不会像 Quad 那样
            // 因为朝向被背面剔除；也不会像套一层大球那样把中心点整个盖住。
            var barShader = Shader.Find("Unlit/Color");
            if (barShader == null)
            {
                barShader = Shader.Find("ShanhaiBamin/Gallery");
            }
            var barMat = new Material(barShader) { name = "M_GazeRing", color = new Color(0.05f, 0.05f, 0.06f, 1f) };

            float gap = reticleSize * 1.6f;
            float len = reticleSize * 2.2f;
            Vector3[] dirs =
            {
                new Vector3(gap + len * 0.5f, 0f, 0f),
                new Vector3(-gap - len * 0.5f, 0f, 0f),
                new Vector3(0f, gap + len * 0.5f, 0f),
                new Vector3(0f, -gap - len * 0.5f, 0f),
            };
            for (int i = 0; i < dirs.Length; i++)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = $"Bar{i}";
                bar.transform.SetParent(root.transform, false);
                bar.transform.localPosition = dirs[i];
                bool horizontal = i < 2;
                bar.transform.localScale = horizontal
                    ? new Vector3(len, reticleSize * 0.28f, reticleSize * 0.28f)
                    : new Vector3(reticleSize * 0.28f, len, reticleSize * 0.28f);
                Object.Destroy(bar.GetComponent<Collider>());
                var br = bar.GetComponent<Renderer>();
                br.sharedMaterial = barMat;
                br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                br.receiveShadows = false;
            }

            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = "Dot";
            dot.transform.SetParent(root.transform, false);
            dot.transform.localScale = Vector3.one * reticleSize;
            Object.Destroy(dot.GetComponent<Collider>());

            reticleMaterial = new Material(Shader.Find("Unlit/Color") ?? Shader.Find("ShanhaiBamin/Gallery"))
            {
                name = "M_GazeReticle",
                color = reticleColor
            };

            reticleRenderer = dot.GetComponent<Renderer>();
            reticleRenderer.sharedMaterial = reticleMaterial;
            reticleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            reticleRenderer.receiveShadows = false;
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
            promptText.horizontalOverflow = HorizontalWrapMode.Wrap;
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
            }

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
            return false;
        }

        bool FavoritePressed()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            return keyboard != null && keyboard.gKey.wasPressedThisFrame;
        }

        void UpdateReticle(bool active)
        {
            if (reticleRenderer == null)
            {
                return;
            }
            // 只改颜色与整体缩放：子物体（四根条 + 中心点）的尺寸是用米写的绝对值，
            // 如果这里再乘 reticleSize，整组会缩到 0.1 毫米，肉眼完全看不见。
            reticleRenderer.sharedMaterial.color = active ? reticleActiveColor : reticleColor;
            reticle.localScale = Vector3.one * (active ? 1.35f : 1f);
        }

        void UpdatePrompt(GazeInteractable target, Vector3 point)
        {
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

            if (!promptCanvas.gameObject.activeSelf)
            {
                promptCanvas.gameObject.SetActive(true);
            }

            promptGroup.alpha = promptAlpha;
            promptText.text = target.prompt;

            // 提示条浮在物件上方，朝相机
            Vector3 anchor = target.transform.position + Vector3.up * target.promptHeight;
            promptCanvas.transform.position = anchor;
            Vector3 dir = anchor - transform.position;
            if (dir.sqrMagnitude > 0.0001f)
            {
                promptCanvas.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }
    }
}
