using UnityEngine;
using UnityEngine.XR;

namespace ShanhaiBamin.Player
{
    /// <summary>
    /// 桌面与头显两套玩家 rig 的二选一。
    ///
    /// 场景里同时躺着 PlayerPreview（CharacterController + 相机，桌面行走用）和
    /// XR Origin（XROrigin + 跟踪相机 + 双手控制器）。两套都带 MainCamera 标签和
    /// AudioListener，同时启用会出现两个主相机抢 Camera.main、两个监听器叠声音。
    /// 所以场景里 XR Origin 默认是关掉的，进 Play 时按有没有 XR 设备决定开哪一套。
    ///
    /// 判定不用 `XRSettings.isDeviceActive` 单条：Android 上 OpenXR 初始化比 Awake 晚，
    /// 偶尔取到 false，那就会在头显里把 XR rig 关掉、只剩一个不会动的桌面相机。
    /// 所以 Android 平台一律按 VR 处理。
    /// </summary>
    public class PlayerRigSwitcher : MonoBehaviour
    {
        [Tooltip("桌面玩家：CharacterController + 相机。")]
        [SerializeField] GameObject desktopRig;

        [Tooltip("头显玩家：XR Origin 层级。场景里默认 SetActive(false)，Awake 里按需打开。")]
        [SerializeField] GameObject xrRig;

        public static PlayerRigSwitcher Instance { get; private set; }

        /// <summary>本次运行走的是头显还是桌面。</summary>
        public bool VrActive { get; private set; }

        /// <summary>当前生效的玩家根物体。传送、接近检测都该从这里取，别按名字满场景找。</summary>
        public Transform ActiveRig
        {
            get
            {
                if (VrActive)
                {
                    return xrRig != null ? xrRig.transform : null;
                }
                return desktopRig != null ? desktopRig.transform : null;
            }
        }

        void Awake()
        {
            Instance = this;

            VrActive = XRSettings.isDeviceActive || Application.platform == RuntimePlatform.Android;

            if (desktopRig != null)
            {
                desktopRig.SetActive(!VrActive);
            }
            if (xrRig != null)
            {
                xrRig.SetActive(VrActive);
            }

            Debug.Log("[PlayerRigSwitcher] VR=" + VrActive
                      + " device=" + (string.IsNullOrEmpty(XRSettings.loadedDeviceName) ? "(none)" : XRSettings.loadedDeviceName)
                      + " desktop=" + (desktopRig != null && desktopRig.activeSelf));
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
