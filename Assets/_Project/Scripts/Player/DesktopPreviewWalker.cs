using UnityEngine;
using UnityEngine.InputSystem;

namespace ShanhaiBamin.Player
{
    /// <summary>
    /// 桌面预览用的第一人称行走。按 Play 后用 WASD 走、鼠标看，不必戴头显。
    ///
    /// 为什么需要这个：没有它的时候场景里只有一台不动的相机，按 Play 看到的是
    /// 一张静止画面，"能不能走通"这件事在编辑器里完全无法验证。
    /// 有了它，五个展厅的空间关系、门洞宽度、走廊错台都能在桌面先查一遍，
    /// 比每次打包进头显快得多。
    ///
    /// 头显接上后这个组件会自动停用（见 IsXRActive），避免和 XR Origin 抢相机控制权。
    ///
    /// 输入用的是新输入系统（Keyboard.current / Mouse.current）。
    /// 工程里 activeInputHandler 设为 "Input System Package (New)"，
    /// 旧的 Input.GetAxis 在这个设置下会直接抛异常，所以不能用。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class DesktopPreviewWalker : MonoBehaviour
    {
        [Header("移动")]
        [Tooltip("步行速度，米/秒。真人步行约 1.4，这里给大一些，否则走完五个厅要很久。")]
        [SerializeField] float moveSpeed = 3.0f;

        [Tooltip("按住左 Shift 时的倍数。")]
        [SerializeField] float sprintMultiplier = 2.5f;

        [Header("视角")]
        [Tooltip("鼠标灵敏度，单位是度/像素。")]
        [SerializeField] float lookSensitivity = 0.12f;

        [Tooltip("俯仰限制，防止翻过头。")]
        [SerializeField] float maxPitch = 85f;

        [Header("重力")]
        [SerializeField] float gravity = -12f;

        [Tooltip("落地时的极小下沉速度，避免贴地时反复离地又被拉回。")]
        [SerializeField] float groundStick = -2f;

        [Header("朝向")]
        [Tooltip("进入 Play 时头部的朝向，单位是度。默认朝北（+Z），也就是往展厅里走。")]
        [SerializeField] float startYaw = 0f;

        CharacterController controller;
        Transform head;
        float yaw;
        float pitch;
        float verticalVelocity;
        bool xrActive;

        void Awake()
        {
            controller = GetComponent<CharacterController>();

            // 桌面预览的画质档：工程默认落在最高档（4 级联阴影、150 m 阴影距离、
            // 软粒子），Game 视图里走两步就掉帧。预览不需要这些，压到 2 档
            // （1 盏像素光、硬阴影、20 m 阴影距离）。VR 真机走 XR 分支不受影响——
            // Quest 的画质在构建时由 Android 档决定，这里只动编辑器预览。
            QualitySettings.shadowDistance = 20f;
            QualitySettings.shadowCascades = 1;
            QualitySettings.pixelLightCount = 2;
            QualitySettings.softParticles = false;
            Application.targetFrameRate = 72;

            // 头部就是相机所在的子物体。没有子相机时退化成自己看。
            var cam = GetComponentInChildren<Camera>();
            head = cam != null ? cam.transform : transform;

            yaw = startYaw;
            pitch = 0f;
            ApplyRotation();

            xrActive = IsXRActive();
            if (xrActive)
            {
                // 有头显时不该抢鼠标，交给 XR Origin
                enabled = false;
                return;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        /// <summary>
        /// 判断当前是否有活动的 XR 设备。只要是 XR 设备在跑，桌面行走就停掉。
        /// </summary>
        static bool IsXRActive()
        {
            // 全部写全限定名：InputDevice 在 UnityEngine.XR 与 UnityEngine.InputSystem 里同名，
            // 同时 using 两个命名空间会编译不过（error CS0104）
            var devices = new System.Collections.Generic.List<UnityEngine.XR.InputDevice>();
            UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
                UnityEngine.XR.InputDeviceCharacteristics.HeadMounted, devices);
            return devices.Count > 0;
        }

        void OnDisable()
        {
            if (!xrActive)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            // 鼠标看：只在指针被锁住时转视角，Esc 解锁后可以正常操作编辑器界面
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * lookSensitivity;
                pitch -= delta.y * lookSensitivity;
                pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);
                ApplyRotation();
            }

            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            // 移动：按头部朝向的水平投影走，抬头时不会飞起来
            Vector3 move = Vector3.zero;
            if (keyboard != null && Cursor.lockState == CursorLockMode.Locked)
            {
                if (keyboard.wKey.isPressed) move += Vector3.forward;
                if (keyboard.sKey.isPressed) move += Vector3.back;
                if (keyboard.aKey.isPressed) move += Vector3.left;
                if (keyboard.dKey.isPressed) move += Vector3.right;

                if (move.sqrMagnitude > 1f)
                {
                    move.Normalize();
                }

                float speed = moveSpeed;
                if (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed)
                {
                    speed *= sprintMultiplier;
                }

                Vector3 dir = transform.TransformDirection(move) * speed;
                controller.Move(dir * Time.deltaTime);
            }

            // 重力：贴地时给一个小的向下速度，保证 CharacterController 判定为着地
            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = groundStick;
            }
            else
            {
                verticalVelocity += gravity * Time.deltaTime;
            }

            controller.Move(new Vector3(0f, verticalVelocity, 0f) * Time.deltaTime);
        }

        /// <summary>
        /// 把视角与速度整体复位到给定朝向。给 TeleportHome 用：
        /// 人已经瞬移回门厅，头不能再停留在出馆时的角度上。
        /// </summary>
        public void Snap(float yawDegrees)
        {
            yaw = yawDegrees;
            pitch = 0f;
            verticalVelocity = 0f;
            ApplyRotation();
        }

        void ApplyRotation()
        {
            transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (head != null && head != transform)
            {
                head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }
    }
}
