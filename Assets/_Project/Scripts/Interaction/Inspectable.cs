using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

namespace ShanhaiBamin.Interaction
{
    /// <summary>
    /// 展品的检视行为：拿起 → 浮到胸前固定位置 → 摇杆旋转 / 扳机缩放 → 右侧浮出铭牌 → 松手归位。
    ///
    /// 实现要点（改代码前先看这三条）：
    /// 1. 物体不是跟着手走，而是吸附到一个挂在相机下的 anchor。手的抖动不会被放大，
    ///    近距离看小物件时才不晃眼。所以要动的是 anchor 的旋转，不是物体自己的旋转——
    ///    XR Grab 每帧会把物体姿态对齐到 attachTransform，直接转物体会被下一帧覆盖。
    /// 2. 松手后归位期间必须临时关掉 XRGrabInteractable，否则它的物理跟随会和归位协程抢位置。
    /// 3. pivot 错了会绕奇怪的轴打转。展品建模时把 pivot 放在重心，别放在底面中心。
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Inspectable : MonoBehaviour
    {
        /// <summary>开始检视某件展品时触发，铭牌 UI 订阅它。</summary>
        public static event Action<InspectableInfo> LabelRequested;
        /// <summary>结束检视时触发，铭牌 UI 收起来。</summary>
        public static event Action LabelHidden;

        [Header("数据")]
        [Tooltip("铭牌文案。必须填，否则检视时右侧什么都不显示。")]
        [SerializeField] InspectableInfo info;

        [Header("观察位")]
        [Tooltip("相机。留空则用 Camera.main。")]
        [SerializeField] Camera viewCamera;
        [Tooltip("相对相机的放置点。默认在眼前 35 cm、略低，正好落在视野下缘。")]
        [SerializeField] Vector3 anchorLocalPosition = new Vector3(0f, -0.12f, 0.35f);

        [Header("旋转与缩放")]
        [SerializeField] float rotateSpeed = 140f;
        [SerializeField] float minScaleFactor = 0.6f;
        [SerializeField] float maxScaleFactor = 1.8f;
        [SerializeField] float scaleSpeed = 0.9f;
        [Tooltip("右摇杆（Vector2）。不配也能跑，编辑器里用 Q/E 转。")]
        [SerializeField] InputActionProperty rotateAction;
        [Tooltip("扳机（float）。不配则无法缩放。")]
        [SerializeField] InputActionProperty scaleAction;

        [Header("归位")]
        [SerializeField] float returnDuration = 0.6f;

        public InspectableInfo Info => info;

        XRGrabInteractable grab;
        Rigidbody body;
        Transform anchor;
        bool inspecting;
        bool returning;

        Transform originalParent;
        Vector3 originalPosition;
        Quaternion originalRotation;
        Vector3 originalScale;
        float currentScaleFactor = 1f;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            if (viewCamera == null)
            {
                viewCamera = Camera.main;
            }

            originalParent = transform.parent;
            originalPosition = transform.position;
            originalRotation = transform.rotation;
            originalScale = transform.localScale;

            // 松手不掉地上，我们要自己接管归位
            grab.throwOnDetach = false;

            BuildAnchor();
        }

        void BuildAnchor()
        {
            var go = new GameObject($"{name}_InspectAnchor");
            anchor = go.transform;
            anchor.localPosition = anchorLocalPosition;
            anchor.localRotation = Quaternion.identity;
            anchor.gameObject.SetActive(false);
            EnsureAnchorOnCamera();
        }

        /// <summary>
        /// 锚点要跟着头动，所以必须挂在相机下面。
        /// 头显相机要等 XR 起来才启用，Awake 那一刻 Camera.main 常常是空的；
        /// 那时建的锚点会留在世界原点，器物一抓就飞到原点去。所以每次抓住前补挂一次。
        /// </summary>
        void EnsureAnchorOnCamera()
        {
            if (viewCamera == null)
            {
                viewCamera = Camera.main;
            }
            if (viewCamera == null || anchor == null || anchor.parent == viewCamera.transform)
            {
                return;
            }
            anchor.SetParent(viewCamera.transform, false);
            anchor.localPosition = anchorLocalPosition;
            anchor.localRotation = Quaternion.identity;
        }

        void OnEnable()
        {
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        void OnDisable()
        {
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnReleased);
        }

        void OnDestroy()
        {
            if (anchor != null)
            {
                Destroy(anchor.gameObject);
            }
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            EnsureAnchorOnCamera();

            if (returning)
            {
                StopAllCoroutines();
                returning = false;
            }

            inspecting = true;
            currentScaleFactor = 1f;

            // 记录原位，松手要还回去
            originalParent = transform.parent;
            originalPosition = transform.position;
            originalRotation = transform.rotation;

            anchor.gameObject.SetActive(true);
            anchor.localRotation = Quaternion.identity;
            grab.attachTransform = anchor;

            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }

            LabelRequested?.Invoke(info);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            inspecting = false;
            grab.attachTransform = null;
            LabelHidden?.Invoke();

            if (isActiveAndEnabled)
            {
                StartCoroutine(ReturnHome());
            }
        }

        void Update()
        {
            if (!inspecting || anchor == null)
            {
                return;
            }

            HandleRotation();
            HandleScale();
        }

        void HandleRotation()
        {
            Vector2 input = Vector2.zero;
            if (rotateAction.action != null)
            {
                input = rotateAction.action.ReadValue<Vector2>();
            }
            else
            {
                // 编辑器无手柄时的兜底，方便快速看效果
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.qKey.isPressed) input.x = -1f;
                    if (kb.eKey.isPressed) input.x = 1f;
                    if (kb.rKey.isPressed) input.y = 1f;
                    if (kb.fKey.isPressed) input.y = -1f;
                }
            }

            if (input.sqrMagnitude < 0.0001f)
            {
                return;
            }

            // 左右转绕世界 Y 轴，上下转绕相机右方向，都是"在手里翻看"的手感
            float yaw = input.x * rotateSpeed * Time.deltaTime;
            float pitch = -input.y * rotateSpeed * Time.deltaTime;

            anchor.Rotate(viewCamera != null ? viewCamera.transform.up : Vector3.up, yaw, Space.World);
            anchor.Rotate(viewCamera != null ? viewCamera.transform.right : Vector3.right, pitch, Space.World);
        }

        void HandleScale()
        {
            if (scaleAction.action == null)
            {
                return;
            }

            float trigger = scaleAction.action.ReadValue<float>();
            if (trigger <= 0.05f)
            {
                return;
            }

            currentScaleFactor = Mathf.Clamp(
                currentScaleFactor + trigger * scaleSpeed * Time.deltaTime * 0.5f,
                minScaleFactor,
                maxScaleFactor);

            transform.localScale = originalScale * currentScaleFactor;
        }

        IEnumerator ReturnHome()
        {
            returning = true;
            grab.enabled = false;

            Vector3 fromPos = transform.position;
            Quaternion fromRot = transform.rotation;
            Vector3 fromScale = transform.localScale;
            float t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.05f, returnDuration);
                float eased = Mathf.SmoothStep(0f, 1f, t);
                transform.SetPositionAndRotation(
                    Vector3.Lerp(fromPos, originalPosition, eased),
                    Quaternion.Slerp(fromRot, originalRotation, eased));
                transform.localScale = Vector3.Lerp(fromScale, originalScale, eased);
                yield return null;
            }

            transform.SetPositionAndRotation(originalPosition, originalRotation);
            transform.localScale = originalScale;
            if (originalParent != null && transform.parent != originalParent)
            {
                transform.SetParent(originalParent, true);
            }

            anchor.gameObject.SetActive(false);
            grab.enabled = true;
            returning = false;
        }
    }
}
