using UnityEngine.XR;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 面板类界面（收藏手机、俯视地图）的头显按键。
    ///
    /// 走 UnityEngine.XR.InputDevices 的通用 usage，和 GazePromptController 同一个理由：
    /// XRI 的 Input Action Asset 本工程没有，依赖它会在头显里静默失效而场景自检全绿。
    ///
    /// 按键避让：扳机已给检视/收藏（GazePromptController），左摇杆按下已给收藏，
    /// 左右摇杆轴已给移动/转向；这里只用 ABXY 四个面键，不抢这些。
    ///
    /// 映射（Quest Touch）：左手 X = 手机开合，左手 Y = 上一件，右手 B = 下一件，
    /// 右手 A = 地图开合。
    /// </summary>
    public static class ControllerPanelInput
    {
        /// <summary>左手 X：开合收藏手机。</summary>
        public static bool PhoneToggle
        {
            get { return ReadButton(XRNode.LeftHand, CommonUsages.primaryButton); }
        }

        /// <summary>左手 Y：上一件收藏。</summary>
        public static bool PhonePrev
        {
            get { return ReadButton(XRNode.LeftHand, CommonUsages.secondaryButton); }
        }

        /// <summary>右手 B：下一件收藏。</summary>
        public static bool PhoneNext
        {
            get { return ReadButton(XRNode.RightHand, CommonUsages.secondaryButton); }
        }

        /// <summary>右手 A：开合俯视地图。</summary>
        public static bool MapToggle
        {
            get { return ReadButton(XRNode.RightHand, CommonUsages.primaryButton); }
        }

        static bool ReadButton(XRNode node, InputFeatureUsage<bool> usage)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (!device.isValid)
            {
                return false;
            }

            bool pressed;
            return device.TryGetFeatureValue(usage, out pressed) && pressed;
        }
    }
}
