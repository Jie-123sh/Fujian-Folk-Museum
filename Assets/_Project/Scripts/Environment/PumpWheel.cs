using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace SunkenArchive.Environment
{
    /// <summary>
    /// 大厅中央的抽水泵手轮。抓住手轮转动，水位跟着转动角度连续下降。
    ///
    /// 为什么不做成按钮：转多少抽多少，动作和结果成正比，比"按一下切场景"有说服力，
    /// 演示时老师一眼能看懂因果。而且旋转代码在修复台那里还能再用一次。
    ///
    /// 转轴取 transform.forward（轮盘法线）。摆手轮时让它面朝玩家，
    /// 子物体 wheelVisual 负责视觉转动，父物体保持不动，否则角度基准会跟着自转，算出来是乱的。
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PumpWheel : MonoBehaviour
    {
        [Header("视觉")]
        [Tooltip("真正转起来的轮盘模型。留空则转自己。")]
        [SerializeField] Transform wheelVisual;

        [Header("行程")]
        [Tooltip("从满水位转到干底需要转多少度。720 = 两整圈。")]
        [SerializeField] float fullTurnDegrees = 720f;

        [Tooltip("初始水位。1 = 一开始在水下。")]
        [SerializeField, Range(0f, 1f)] float startWetness = 1f;

        [Tooltip("勾上则反向：顺时针抽水。取决于手轮朝向，摆完试一次再定。")]
        [SerializeField] bool reverseDirection;

        XRGrabInteractable grab;
        Transform hand;
        float lastAngle;
        float accumulated;   // 累计转过的角度，正数表示抽水
        bool initialized;

        public float Progress => Mathf.Clamp01(accumulated / Mathf.Max(1f, fullTurnDegrees));

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            if (wheelVisual == null)
            {
                wheelVisual = transform;
            }
        }

        void Start()
        {
            InitIfNeeded();
        }

        void InitIfNeeded()
        {
            if (initialized)
            {
                return;
            }
            initialized = true;
            if (EnvironmentStateController.Instance != null)
            {
                EnvironmentStateController.Instance.SetWetness(startWetness);
            }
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

        void OnGrabbed(SelectEnterEventArgs args)
        {
            hand = args.interactorObject.transform;
            lastAngle = MeasureHandAngle();
        }

        void OnReleased(SelectExitEventArgs args)
        {
            hand = null;
        }

        void Update()
        {
            if (hand == null)
            {
                return;
            }

            float angle = MeasureHandAngle();
            float delta = Mathf.DeltaAngle(lastAngle, angle);   // 自动处理 ±180 回绕
            lastAngle = angle;

            if (reverseDirection)
            {
                delta = -delta;
            }

            accumulated = Mathf.Clamp(accumulated + delta, 0f, fullTurnDegrees);

            // 轮盘视觉跟着转
            if (wheelVisual != null && Mathf.Abs(delta) > 0.0001f)
            {
                wheelVisual.Rotate(transform.forward, -delta, Space.World);
            }

            // 转满行程 = 水位从 1 降到 0
            float wetness = startWetness - accumulated / Mathf.Max(1f, fullTurnDegrees);
            if (EnvironmentStateController.Instance != null)
            {
                EnvironmentStateController.Instance.SetWetness(wetness);
            }
        }

        /// <summary>手当前相对轮心的角度，投影到轮盘平面上算。</summary>
        float MeasureHandAngle()
        {
            Vector3 axis = transform.forward;
            Vector3 toHand = hand.position - transform.position;
            toHand -= Vector3.Dot(toHand, axis) * axis;

            Vector3 reference = transform.up;
            reference -= Vector3.Dot(reference, axis) * axis;

            if (toHand.sqrMagnitude < 0.0001f)
            {
                return lastAngle;
            }
            return Vector3.SignedAngle(reference, toHand, axis);
        }
    }
}
