using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using ShanhaiBamin.Player;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 在场景里生成头显用的 XR Origin，并把桌面 rig 与它接成二选一。
    ///
    /// 用 <c>GameObject/XR/Device-based/XR Origin (VR)</c> 这个菜单，不手搭层级：
    /// 2.5.4 的默认绑定（相机 TrackedPoseDriver、控制器 ray、交互管理器）走菜单最稳，
    /// 手改绑定出错时不会报错，只表现为"手柄没反应"，很难查。
    ///
    /// 选设备型（Device-based）而不是动作型（Action-based）：动作型依赖
    /// "XRI Default Input Actions" 这个资产，它只在 Starter Assets 样例里，
    /// 工程没导入样例时整条链路静默失效——相机不跟头、手柄全部没输入。
    /// 设备型直接读 InputTracking 与 CommonUsages，零资产依赖。
    ///
    /// 生成后默认 SetActive(false)：桌面 Play 只该有一套相机与一个 AudioListener。
    /// 进 Play 由 PlayerRigSwitcher 按有没有 XR 设备决定开哪一套。
    /// </summary>
    public static class XrRigBuilder
    {
        public const string RigRootName = "XR Origin (XR Rig)";
        public const string LocomotionName = "Locomotion System";
        public const string SwitcherName = "PlayerRigs";

        static readonly Vector3 Spawn = new Vector3(0f, 0f, -3.2f);

        [MenuItem("Shanhai Bamin/8. 重建 XR Origin", false, 89)]
        public static void BuildFromMenu()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogWarning("[XrRigBuilder] 先打开 Main.unity");
                return;
            }
            var desktop = GameObject.Find("PlayerPreview");
            if (Build(desktop) != null)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            }
        }

        /// <summary>生成 XR Origin + 移动系统 + 切换器。桌面 rig 传进来接线用。</summary>
        public static GameObject Build(GameObject desktopRig)
        {
            ClearExisting();

            if (!EditorApplication.ExecuteMenuItem("GameObject/XR/Device-based/XR Origin (VR)"))
            {
                Debug.LogError("[XrRigBuilder] 菜单 GameObject/XR/Device-based/XR Origin (VR) 执行失败，"
                               + "检查 XRI 包是否完整");
                return null;
            }

            var rig = Selection.activeGameObject;
            if (rig == null || !rig.name.StartsWith("XR Origin"))
            {
                // 菜单不认 Selection 时按名字兜底
                rig = GameObject.Find(RigRootName);
            }
            if (rig == null)
            {
                Debug.LogError("[XrRigBuilder] 菜单执行了但没找到 XR Origin");
                return null;
            }

            rig.name = RigRootName;
            rig.transform.SetParent(null, true);

            // 菜单建出来的物体不一定落在当前活动场景里（批处理里 StageUtility 取到的
            // 舞台可能还指着上一个场景），那对它 AddComponent / 设属性会抛
            // MissingComponentException——对象在，组件挂不上去。先搬进当前场景。
            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (rig.scene != active)
            {
                Debug.LogWarning("[XrRigBuilder] rig 建在场景「" + rig.scene.name + "」，搬到「" + active.name + "」");
                UnityEditor.SceneManagement.EditorSceneManager.MoveGameObjectToScene(rig, active);
            }

            rig.transform.position = Spawn;
            rig.transform.rotation = Quaternion.identity;

            // 移动带碰撞：连续移动组件走路时若根上有 CharacterController 会走它的 Move，
            // 没有就纯平移，人能直接穿墙。
            var controller = rig.GetComponent<CharacterController>();
            if (controller == null)
            {
                controller = rig.AddComponent<CharacterController>();
            }
            if (controller == null)
            {
                Debug.LogError("[XrRigBuilder] CharacterController 加不上：rig.scene=" + rig.scene.name
                               + " activeScene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
                               + " 组件数=" + rig.GetComponents<Component>().Length);
            }
            else
            {
                controller.height = 1.7f;
                controller.radius = 0.3f;
                controller.center = new Vector3(0f, 0.85f, 0f);
                controller.slopeLimit = 45f;
                controller.stepOffset = 0.3f;
            }

            // 相机参数与桌面那台一致：远景接海面、纯色背景、无天空盒
            var cam = rig.GetComponentInChildren<Camera>(true);
            if (cam != null)
            {
                cam.farClipPlane = 200f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.659f, 0.784f, 0.855f);

                // 桌面那台相机上挂的三件：准星提示、收藏手机、俯视地图。
                // 不挂就会出现"编辑器里按 P 有手机、戴上头显什么都没有"。
                if (cam.GetComponent<ShanhaiBamin.UI.GazePromptController>() == null)
                {
                    cam.gameObject.AddComponent<ShanhaiBamin.UI.GazePromptController>();
                }
                if (cam.GetComponent<ShanhaiBamin.UI.PhonePanel>() == null)
                {
                    cam.gameObject.AddComponent<ShanhaiBamin.UI.PhonePanel>();
                }
                if (cam.GetComponent<ShanhaiBamin.UI.MapPanel>() == null)
                {
                    cam.gameObject.AddComponent<ShanhaiBamin.UI.MapPanel>();
                }
            }
            else
            {
                Debug.LogWarning("[XrRigBuilder] XR Origin 里没有相机");
            }

            var controllers = new List<XRBaseController>(rig.GetComponentsInChildren<XRBaseController>(true));
            if (controllers.Count == 0)
            {
                Debug.LogWarning("[XrRigBuilder] XR Origin 里没有控制器，移动与转向都会失效");
            }

            BuildLocomotion(rig, controllers);

            var switcher = BuildSwitcher(desktopRig, rig);
            if (switcher == null)
            {
                return rig;
            }

            // 默认关掉：场景在编辑器里只保留桌面那套相机与 AudioListener
            rig.SetActive(false);

            Debug.Log("[XrRigBuilder] XR Origin 就位：相机=" + (cam != null ? cam.name : "缺")
                      + " 控制器=" + controllers.Count + " 移动系统=" + (rig.transform.Find(LocomotionName) != null));

            // 菜单创建会把新物体塞进 Selection。批处理结束时引擎清场，
            // Selection 还指着随即被销毁的物体，Unity 会在 CleanupAllObjects 里硬崩
            // （SelectionProxy::Internal_NonSelectedObjectWasDestroyed）。清掉再返回。
            Selection.activeGameObject = null;
            Selection.objects = new Object[0];

            return rig;
        }

        /// <summary>Locomotion System 菜单本身只带传送与转向，连续行走得自己加。</summary>
        static void BuildLocomotion(GameObject rig, List<XRBaseController> controllers)
        {
            if (!EditorApplication.ExecuteMenuItem("GameObject/XR/Device-based/Locomotion System"))
            {
                Debug.LogError("[XrRigBuilder] 菜单 GameObject/XR/Device-based/Locomotion System 执行失败");
                return;
            }

            var loco = Selection.activeGameObject;
            if (loco == null || loco.GetComponent<LocomotionSystem>() == null)
            {
                Debug.LogError("[XrRigBuilder] 没拿到新建的 Locomotion System");
                return;
            }

            loco.name = LocomotionName;
            loco.transform.SetParent(rig.transform, true);
            loco.transform.localPosition = Vector3.zero;
            loco.transform.localRotation = Quaternion.identity;

            var system = loco.GetComponent<LocomotionSystem>();
            // 不在这里赋 system.xrOrigin：LocomotionSystem 的 Awake 自己
            // GetComponentInParent<XROrigin>()，而 XROrigin 的类型引用在本工程
            // 容易随 XRI/核心工具包版本变动报 CS0234，能省则省。

            // 左摇杆走、右摇杆转。都给两组控制器：OpenXR 里左右手谁是主手不一定，
            // 两个都挂上，玩家用哪只手推都能动。
            var move = loco.GetComponent<DeviceBasedContinuousMoveProvider>()
                       ?? loco.AddComponent<DeviceBasedContinuousMoveProvider>();
            move.system = system;
            move.controllers = controllers;

            var snap = loco.GetComponent<DeviceBasedSnapTurnProvider>();
            if (snap != null)
            {
                snap.system = system;
                snap.controllers = controllers;
            }
        }

        static PlayerRigSwitcher BuildSwitcher(GameObject desktopRig, GameObject xrRig)
        {
            var go = new GameObject(SwitcherName);
            var switcher = go.AddComponent<PlayerRigSwitcher>();
            var so = new SerializedObject(switcher);
            var desktop = so.FindProperty("desktopRig");
            var xr = so.FindProperty("xrRig");
            if (desktop == null || xr == null)
            {
                Debug.LogError("[XrRigBuilder] PlayerRigSwitcher 没有 desktopRig / xrRig 字段");
                return null;
            }
            desktop.objectReferenceValue = desktopRig;
            xr.objectReferenceValue = xrRig;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (desktopRig == null)
            {
                Debug.LogWarning("[XrRigBuilder] 场景里没有 PlayerPreview，切换器只挂了一半");
            }
            return switcher;
        }

        static void ClearExisting()
        {
            foreach (var t in Object.FindObjectsOfType<Transform>(true))
            {
                if (t == null)
                {
                    continue;
                }
                if (t.name.StartsWith("XR Origin") || t.name == SwitcherName
                    || t.name == "XR Interaction Manager")
                {
                    Object.DestroyImmediate(t.gameObject);
                }
            }
        }
    }
}
