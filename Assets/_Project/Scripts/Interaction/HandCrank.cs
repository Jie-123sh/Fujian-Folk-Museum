using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace ShanhaiBamin.Interaction
{
    /// <summary>
    /// 手摇机构：抓住器物后做圆周动作，器物跟着转，转过的角度累积下来可以驱动别的表现
    /// （磨茶出粉、摇筛落末、摇橹拨水）。
    ///
    /// 为什么不用 XRGrabInteractable 的直接跟随：
    /// 直接跟随会让器物随手乱飘，观众不知道自己"操作"了什么。
    /// 转轴限制之后，手只决定转速，器物只在轴上转，手感才对。
    ///
    /// 角度用 Mathf.DeltaAngle 求差值，处理 ±180 回绕。
    /// 直接用 atan2 的结果相减，在跨过 180 度时会跳 360，器物会瞬间反甩一圈。
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class HandCrank : MonoBehaviour
    {
        [Header("转轴")]
        [Tooltip("在器物本地空间里绕哪根轴转。擂茶钵用 Up，茶筛用 Up，船橹用 Right。")]
        [SerializeField] Vector3 axis = Vector3.up;

        [Header("手感")]
        [Tooltip("手的角度变化乘这个系数。小于 1 更省力，大于 1 更灵敏。")]
        [SerializeField, Range(0.2f, 3f)] float sensitivity = 1f;

        [Tooltip("累积角度的上下限，防止一直转。360 度约等于转一圈。")]
        [SerializeField] float maxAngle = 360f;

        [Tooltip("松手后是否回弹到初始角度。茶筛建议开，石磨建议关。")]
        [SerializeField] bool springBack = false;

        [Tooltip("回弹速度，度/秒。")]
        [SerializeField] float springSpeed = 180f;

        /// <summary>累积转角变化时广播，参数是当前累积角度（度）。</summary>
        public event Action<float> Rotated;

        /// <summary>累计转过多少度，带符号。</summary>
        public float Accumulated { get; private set; }

        /// <summary>归一化的转动进度 0..1，给"磨出茶粉"这类表现用。</summary>
        public float Progress01 => Mathf.Clamp01(Mathf.Abs(Accumulated) / Mathf.Max(1f, maxAngle));

        XRGrabInteractable grab;
        Transform hand;
        float lastAngle;
        bool grabbing;
        Quaternion baseRotation;
        Vector3 localAxis;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            baseRotation = transform.localRotation;
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        void OnDestroy()
        {
            if (grab != null)
            {
                grab.selectEntered.RemoveListener(OnGrabbed);
                grab.selectExited.RemoveListener(OnReleased);
            }
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            if (args.interactorObject == null)
            {
                return;
            }
            hand = args.interactorObject.transform;
            grabbing = true;
            lastAngle = AngleOf(hand.position);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            grabbing = false;
            hand = null;
        }

        void Update()
        {
            localAxis = axis.sqrMagnitude < 0.0001f ? Vector3.up : axis.normalized;

            if (grabbing && hand != null)
            {
                float angle = AngleOf(hand.position);
                float delta = Mathf.DeltaAngle(lastAngle, angle);
                lastAngle = angle;

                if (Mathf.Abs(delta) > 0.0001f)
                {
                    Accumulated = Mathf.Clamp(Accumulated + delta * sensitivity, -maxAngle, maxAngle);
                    ApplyRotation();
                    Rotated?.Invoke(Accumulated);
                }
            }
            else if (springBack && Mathf.Abs(Accumulated) > 0.01f)
            {
                // 茶筛这类器物松手要复位，否则筛子会歪着停住
                Accumulated = Mathf.MoveTowards(Accumulated, 0f, springSpeed * Time.deltaTime);
                ApplyRotation();
                Rotated?.Invoke(Accumulated);
            }
        }

        void ApplyRotation()
        {
            transform.localRotation = baseRotation * Quaternion.AngleAxis(Accumulated, localAxis);
        }

        /// <summary>
        /// 转过一步，给「不能抓」的输入用：头显里手柄没配对时靠视线停留或扳机，
        /// 每按一次推进固定角度，仍然走同一套 Accumulated / Rotated，下游表现不用区分来源。
        /// </summary>
        public void TurnStep(float degrees)
        {
            localAxis = axis.sqrMagnitude < 0.0001f ? Vector3.up : axis.normalized;
            Accumulated = Mathf.Clamp(Accumulated + degrees, -maxAngle, maxAngle);
            ApplyRotation();
            Rotated?.Invoke(Accumulated);
        }

        /// <summary>UnityEvent 用的无参入口：接在视线交互的 onActivate 上，一次一步。</summary>
        public void TurnStepDefault()
        {
            TurnStep(60f);
        }

        /// <summary>
        /// 把手的世界坐标换算到器物本地空间，投影到转轴的垂面上，取角度。
        /// 除以轴的分量是为了让 Up / Right / Forward 都能用同一套公式。
        /// </summary>
        float AngleOf(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            Vector3 projected = Vector3.ProjectOnPlane(local, localAxis);

            if (projected.sqrMagnitude < 0.0001f)
            {
                return lastAngle;
            }

            // 用两根与轴垂直的基向量求方位角
            Vector3 refA = Vector3.ProjectOnPlane(Vector3.right, localAxis).normalized;
            if (refA.sqrMagnitude < 0.0001f)
            {
                refA = Vector3.ProjectOnPlane(Vector3.forward, localAxis).normalized;
            }
            Vector3 refB = Vector3.Cross(localAxis, refA).normalized;

            return Mathf.Atan2(Vector3.Dot(projected, refB), Vector3.Dot(projected, refA)) * Mathf.Rad2Deg;
        }
    }
}
