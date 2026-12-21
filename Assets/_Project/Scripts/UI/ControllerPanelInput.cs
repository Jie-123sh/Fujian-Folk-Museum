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
        /// <summary>左手 X：开合收藏手机。wasDown 由调用方按组件保存，只在按下的第一帧返回 true。</summary>
        public static bool PhoneTogglePressed(ref bool wasDown)
        {
            return Pressed(XRNode.LeftHand, CommonUsages.primaryButton, ref wasDown);
        }

        /// <summary>左手 Y：上一件收藏。</summary>
        public static bool PhonePrevPressed(ref bool wasDown)
        {
            return Pressed(XRNode.LeftHand, CommonUsages.secondaryButton, ref wasDown);
        }

        /// <summary>右手 B：下一件收藏。</summary>
        public static bool PhoneNextPressed(ref bool wasDown)
        {
            return Pressed(XRNode.RightHand, CommonUsages.secondaryButton, ref wasDown);
        }

        /// <summary>右手 A：开合俯视地图。</summary>
        public static bool MapTogglePressed(ref bool wasDown)
        {
            return Pressed(XRNode.RightHand, CommonUsages.primaryButton, ref wasDown);
        }

        static bool Pressed(XRNode node, InputFeatureUsage<bool> usage, ref bool wasDown)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            bool down = false;
            if (device.isValid)
            {
                if (device.TryGetFeatureValue(usage, out bool pressed))
                {
                    down = pressed;
                }
            }

            bool pressedThisFrame = down && !wasDown;
            wasDown = down;
            return pressedThisFrame;
        }
    }
}
