using UnityEngine;

namespace ShanhaiBamin.Interaction
{
    /// <summary>
    /// 「回到门厅」传送钮：挂在出馆门斗的按钮牌上，注视 + 按 F 把玩家送回门厅出生点。
    ///
    /// 为什么需要它：出馆门斗的南门是关死的装饰，观众走完 U 形动线到门口，
    /// 想再看一遍就得沿原路穿过整个馆（80 多米）。真博物馆有出口通道，
    /// 虚拟馆里最省的等价物是"一步回到起点"——重新走进一遍动线正是本馆想反复讲的事。
    ///
    /// 传送分两层做：根物体（CharacterController 或 XR Origin）整体挪到出生点，
    /// 再把桌面行走的朝向也扳回来。CharacterController 必须先禁用再挪，
    /// 否则它会把自己"体贴"地推回原位（Move 时才检测碰撞，但瞬移会被安全机制拦下）。
    /// </summary>
    public class TeleportHome : MonoBehaviour
    {
        [Header("落点")]
        [Tooltip("传送回去的位置，默认是门厅出生点。")]
        [SerializeField] Vector3 spawn = new Vector3(0f, 0f, -3.2f);

        [Tooltip("回去后面朝的方向，0 度朝北，正对展厅。")]
        [SerializeField] float spawnYaw = 0f;

        [Header("玩家")]
        [Tooltip("玩家根物体的名字。找不到时按 XROrigin、CharacterController 的顺序兜底。")]
        [SerializeField] string rigName = "PlayerPreview";

        Transform rig;

        /// <summary>触发传送。接在 GazeInteractable.onActivate 上。</summary>
        public void Teleport()
        {
            if (!ResolveRig())
            {
                return;
            }

            var controller = rig.GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.enabled = false;
            }

            rig.position = spawn;
            rig.rotation = Quaternion.Euler(0f, spawnYaw, 0f);

            if (controller != null)
            {
                controller.enabled = true;
            }

            // 桌面行走自己记着 yaw / pitch / 垂直速度，一并复位，
            // 否则人已经站回门厅、视角还停在出馆时的歪头上
            var walker = rig.GetComponent<ShanhaiBamin.Player.DesktopPreviewWalker>();
            if (walker != null)
            {
                walker.Snap(spawnYaw);
            }
        }

        bool ResolveRig()
        {
            if (rig != null && rig.gameObject.activeInHierarchy)
            {
                return true;
            }

            // 场景里两套 rig 都躺着（桌面 PlayerPreview、头显 XR Origin），
            // 按名字找会撞上被关掉的那套，人送回门厅、眼前的画面却还在原处。
            // 先问切换器当前用的是哪一套。
            var switcher = ShanhaiBamin.Player.PlayerRigSwitcher.Instance;
            if (switcher != null && switcher.ActiveRig != null)
            {
                rig = switcher.ActiveRig;
                return true;
            }

            var named = GameObject.Find(rigName);
            if (named != null)
            {
                rig = named.transform;
                return true;
            }

            // XR 场景没有 PlayerPreview：XR Origin 菜单生成的根物体名字带 "(XR Rig)"，
            // 按前缀找，再不行就找光杆 CharacterController 兜底。
            // 不直接引 XROrigin 类型：它的命名空间随 XRI 版本变动，引用不上反而编译失败。
            Transform xrOrigin = null;
            foreach (var t in Object.FindObjectsOfType<Transform>())
            {
                if (t.gameObject.activeInHierarchy && t.name.StartsWith("XR Origin"))
                {
                    xrOrigin = t;
                    break;
                }
            }
            if (xrOrigin != null)
            {
                rig = xrOrigin;
                return true;
            }

            var controller = FindFirstObjectByType<CharacterController>();
            if (controller != null)
            {
                rig = controller.transform;
                return true;
            }

            return false;
        }
    }
}
