using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace ShanhaiBamin.Interaction
{
    /// <summary>
    /// 悬停高亮：视线落到器物上停留一小会儿，器物亮起来，告诉观众"这个能拿"。
    ///
    /// 为什么要加延迟：视线扫过一排展台时会连续划过五六件器物，
    /// 如果立刻高亮，整排一起闪，反而什么都看不清。0.4 秒的延迟相当于要求"停一下"。
    ///
    /// 用 MaterialPropertyBlock 而不是 material.SetFloat，
    /// 因为 20 件器物共用同一份材质实例，直接改材质会让所有器物一起亮。
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class HoverHighlight : MonoBehaviour
    {
        [Header("目标")]
        [Tooltip("留空时自动取本物体及其子物体上所有 Renderer。")]
        [SerializeField] Renderer[] targets;

        [Header("手感")]
        [Tooltip("视线停留多久后高亮。0.4 秒左右比较自然。")]
        [SerializeField, Range(0f, 2f)] float delay = 0.4f;

        [Tooltip("淡入淡出时长，避免硬切。")]
        [SerializeField, Range(0.02f, 0.5f)] float fadeSeconds = 0.12f;

        [SerializeField, Range(0f, 1f)] float peak = 1f;

        static readonly int HighlightId = Shader.PropertyToID("_Highlight");

        XRGrabInteractable grab;
        MaterialPropertyBlock block;
        float hoverTime;
        float level;
        bool hovering;
        bool wasSelected;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            block = new MaterialPropertyBlock();

            if (targets == null || targets.Length == 0)
            {
                targets = GetComponentsInChildren<Renderer>(true);
            }

            grab.hoverEntered.AddListener(OnHoverEnter);
            grab.hoverExited.AddListener(OnHoverExit);
            grab.selectEntered.AddListener(OnSelected);
            grab.selectExited.AddListener(OnDeselected);

            WriteLevel(0f);
        }

        void OnDestroy()
        {
            if (grab == null)
            {
                return;
            }
            grab.hoverEntered.RemoveListener(OnHoverEnter);
            grab.hoverExited.RemoveListener(OnHoverExit);
            grab.selectEntered.RemoveListener(OnSelected);
            grab.selectExited.RemoveListener(OnDeselected);
        }

        void OnHoverEnter(HoverEnterEventArgs args)
        {
            hovering = true;
        }

        void OnHoverExit(HoverExitEventArgs args)
        {
            hovering = false;
            hoverTime = 0f;
        }

        void OnSelected(SelectEnterEventArgs args)
        {
            // 被抓住的时候保持高亮，不然拿到手里反而暗下去，很怪
            wasSelected = true;
        }

        void OnDeselected(SelectExitEventArgs args)
        {
            wasSelected = false;
        }

        void Update()
        {
            float targetLevel = 0f;

            if (hovering || wasSelected)
            {
                hoverTime += Time.deltaTime;
                if (hoverTime >= delay)
                {
                    targetLevel = peak;
                }
            }

            if (!Mathf.Approximately(level, targetLevel))
            {
                level = Mathf.MoveTowards(level, targetLevel, Time.deltaTime / Mathf.Max(0.02f, fadeSeconds));
                WriteLevel(level);
            }
        }

        void WriteLevel(float value)
        {
            if (targets == null)
            {
                return;
            }

            for (int i = 0; i < targets.Length; i++)
            {
                var r = targets[i];
                if (r == null)
                {
                    continue;
                }
                r.GetPropertyBlock(block);
                block.SetFloat(HighlightId, value);
                r.SetPropertyBlock(block);
            }
        }
    }
}
