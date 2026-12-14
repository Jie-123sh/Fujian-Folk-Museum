using UnityEngine;
using UnityEngine.Events;

namespace ShanhaiBamin.Interaction
{
    /// <summary>
    /// 可以被"视线 + F"操作的东西：铭牌、灯光开关，以后新增的互动物件只要挂这个组件。
    ///
    /// 为什么用 UnityEvent 而不是给每种物件写一个接口：
    /// 铭牌要带参数（把 InspectableInfo 传给面板），开关不需要参数，
    /// UnityEvent 的持久化监听器两种都能在编辑器里配，构建脚本也能用
    /// UnityEventTools.AddPersistentListener 直接连，不必为每种情况加一个方法。
    ///
    /// 高亮：悬停时给渲染器的材质加一点自发光。用 MaterialPropertyBlock 而不是改材质，
    /// 否则会改到共享材质，二十块铭牌会一起亮。
    /// </summary>
    public class GazeInteractable : MonoBehaviour
    {
        [Header("提示")]
        [Tooltip("准星悬停时显示的提示文字，如「按 [F] 查看详细介绍」。")]
        public string prompt = "按 [F] 查看详细介绍";

        [Tooltip("英文提示。英文态优先用它；留空则沿用中文，避免出现半句英文。")]
        public string promptEn = "";

        [Tooltip("提示条相对物件的高度（米）。")]
        public float promptHeight = 0.24f;

        [Header("行为")]
        [Tooltip("按下交互键时触发。铭牌接面板 Show，开关接 Toggle。")]
        public UnityEvent onActivate = new UnityEvent();

        [Header("高亮")]
        [SerializeField] Color highlightColor = new Color(0.95f, 0.72f, 0.34f, 1f);
        [SerializeField, Range(0f, 2f)] float highlightStrength = 0.55f;

        Renderer[] renderers;
        MaterialPropertyBlock block;
        bool hovered;
        bool highlighted;

        public bool IsHovered => hovered;

        void Awake()
        {
            Cache();
            SetHovered(false);
        }

        void Cache()
        {
            if (renderers != null)
            {
                return;
            }

            renderers = GetComponentsInChildren<Renderer>(true);
            block = new MaterialPropertyBlock();
        }

        public void SetHovered(bool value)
        {
            hovered = value;
            if (value == highlighted)
            {
                return;
            }

            highlighted = value;
            Cache();

            foreach (var r in renderers)
            {
                if (r == null)
                {
                    continue;
                }

                r.GetPropertyBlock(block);
                if (value)
                {
                    block.SetColor("_EmissionColor", highlightColor * highlightStrength);
                    block.SetFloat("_EmissionStrength", highlightStrength);
                }
                else
                {
                    block.SetColor("_EmissionColor", Color.black);
                    block.SetFloat("_EmissionStrength", 0f);
                }
                r.SetPropertyBlock(block);
            }
        }

        public void Activate()
        {
            onActivate?.Invoke();
        }
    }
}
