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
        bool scriptDriven;
        bool flying;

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
            EnterInspect(false);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            // 脚本驱动的检视没有真的手柄抓着，XRI 不会发 select 事件；
            // 万一两个入口同时生效，以脚本那一路的收尾为准，别重复触发归位。
            if (scriptDriven)
            {
                return;
            }
            ExitInspect();
        }

        void EnterInspect(bool byScript)
        {
            if (inspecting)
            {
                return;
            }

            EnsureAnchorOnCamera();

            if (returning)
            {
                StopAllCoroutines();
                returning = false;
                grab.enabled = true;
            }

            inspecting = true;
            currentScaleFactor = 1f;

            // 记录原位，松手要还回去
            originalParent = transform.parent;
            originalPosition = transform.position;
            originalRotation = transform.rotation;

            anchor.gameObject.SetActive(true);
            anchor.localRotation = Quaternion.identity;

            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }

            LabelRequested?.Invoke(info);

            if (byScript)
            {
                // 手柄之路靠 XRI 每帧把物体插值到 attachTransform，没有 interactor 就不动。
                // 所以脚本模式不设 attachTransform，自己飞过去、自己对位。
                scriptDriven = true;
                flying = true;
                StartCoroutine(FlyToAnchor());
            }
            else
            {
                grab.attachTransform = anchor;
            }
        }

        void ExitInspect()
        {
            inspecting = false;
            scriptDriven = false;
            flying = false;
            grab.attachTransform = null;
            LabelHidden?.Invoke();

            if (isActiveAndEnabled)
            {
                StartCoroutine(ReturnHome());
            }
        }

        // ---------- 演示驱动入口 ----------
        //
        // 录演示片时没有手柄：桌面 rig 里没有 XR 控制器，XRGrabInteractable 收不到
        // select 事件，检视逻辑一行都不会跑，片子就只剩第一人称漫游。
        // 所以给一套直接调用，走的是同一条状态机，不是另写一份效果。

        /// <summary>当前是否处于检视状态。</summary>
        public bool IsInspecting => inspecting;

        /// <summary>不经过手柄直接进入检视。铭牌照常浮出，归位照常。</summary>
        public void BeginInspect()
        {
            EnterInspect(true);
        }

        /// <summary>结束检视并归位。</summary>
        public void EndInspect()
        {
            if (inspecting)
            {
                ExitInspect();
            }
        }

        /// <summary>
        /// 演示用：把观察位摆到指定距离与高度。
        ///
        /// 默认 0.35 m 是按"手里托着一件小东西"调的，建盏那种口径 17 cm 的碗正好。
        /// 但蓝衫接近 1 m 高、燕尾脊 1.3 m 宽，摆在 0.35 m 处会把整个视野糊住，
        /// 连铭牌都压没了。录片子时按件调距离，正常游玩不动这个值。
        /// </summary>
        public void SetInspectView(float distance, float height = -0.04f)
        {
            anchorLocalPosition = new Vector3(0f, height, Mathf.Max(0.2f, distance));
            if (anchor != null)
            {
                anchor.localPosition = anchorLocalPosition;
            }
        }

        /// <summary>这件展品在世界里的最大边长，分镜据此决定观察距离。</summary>
        public float MaxDimension()
        {
            var rs = GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0)
            {
                return 1f;
            }
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++)
            {
                b.Encapsulate(rs[i].bounds);
            }
            return Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        }

        /// <summary>在手里转一下，参数是角度（不是速度）。左右绕世界 Y，上下绕相机右向。</summary>
        public void RotateInspect(float yawDegrees, float pitchDegrees)
        {
            if (anchor == null)
            {
                return;
            }
            anchor.Rotate(viewCamera != null ? viewCamera.transform.up : Vector3.up, yawDegrees, Space.World);
            anchor.Rotate(viewCamera != null ? viewCamera.transform.right : Vector3.right, pitchDegrees, Space.World);
            SyncToAnchor();
        }

        /// <summary>设定缩放倍率，范围与手柄一致（0.6 ~ 1.8）。</summary>
        public void SetInspectScale(float factor)
        {
            currentScaleFactor = Mathf.Clamp(factor, minScaleFactor, maxScaleFactor);
            if (scriptDriven)
            {
                transform.localScale = originalScale * currentScaleFactor;
            }
        }

        /// <summary>飞向胸前的过渡。让录出来的片子是"拿起来"而不是"瞬移"。</summary>
        IEnumerator FlyToAnchor()
        {
            Vector3 fromPos = transform.position;
            Quaternion fromRot = transform.rotation;
            Vector3 fromScale = transform.localScale;
            const float dur = 0.32f;
            float t = 0f;

            while (t < 1f && flying)
            {
                t += Time.deltaTime / dur;
                float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                transform.SetPositionAndRotation(
                    Vector3.Lerp(fromPos, anchor.position, eased),
                    Quaternion.Slerp(fromRot, anchor.rotation, eased));
                transform.localScale = Vector3.Lerp(fromScale, originalScale, eased);
                yield return null;
            }

            flying = false;
            if (inspecting)
            {
                SyncToAnchor();
            }
        }

        void SyncToAnchor()
        {
            if (!scriptDriven || flying || anchor == null)
            {
                return;
            }
            transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            transform.localScale = originalScale * currentScaleFactor;
        }

        void Update()
        {
            if (!inspecting || anchor == null)
            {
                return;
            }

            HandleRotation();
            HandleScale();
            SyncToAnchor();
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
