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
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "GazeReticle";
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, reticleDistance);
            go.transform.localScale = Vector3.one * reticleSize;

            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            // 自发光材质：不用受光材质，否则暗厅里准星跟着变灰看不见
            var shader = Shader.Find("Unlit/Color");
            if (shader == null)
            {
                shader = Shader.Find("ShanhaiBamin/Gallery");
            }
            reticleMaterial = new Material(shader) { name = "M_GazeReticle" };
            reticleMaterial.color = reticleColor;

            reticleRenderer = go.GetComponent<Renderer>();
            reticleRenderer.sharedMaterial = reticleMaterial;
            reticleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            reticleRenderer.receiveShadows = false;

            reticle = go.transform;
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

        void UpdateReticle(bool active)
        {
            if (reticleRenderer == null)
            {
                return;
            }
            reticleRenderer.sharedMaterial.color = active ? reticleActiveColor : reticleColor;
            var s = reticleSize * (active ? 1.6f : 1f);
            reticle.localScale = Vector3.one * s;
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
