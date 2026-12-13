using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 把准星、手机、地图挂到 XR Origin 的相机上。
    ///
    /// 场景里的 PlayerPreview 是给桌面预览用的，真机走的是 XR Origin 那套层级，
    /// 相机是 SETUP.md 里生成的新物体，不在 SceneBuilder 的生成范围里。
    /// 没有这个菜单，就会出现"编辑器里按 P 有手机、戴上头显按 P 什么都没有"。
    /// </summary>
    public static class AttachXrUi
    {
        [MenuItem("Shanhai Bamin/9. 给 XR 相机挂准星与手机", false, 90)]
        public static void Attach()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogWarning("[AttachXrUi] 先打开 Main.unity");
                return;
            }

            Camera target = null;
            foreach (var cam in Object.FindObjectsOfType<Camera>(true))
            {
                if (cam.tag == "MainCamera" && cam.GetComponent<ShanhaiBamin.Player.DesktopPreviewWalker>() == null
                    && cam.transform.parent != null && cam.transform.parent.name != "Head")
                {
                    target = cam;
                    break;
                }
            }

            if (target == null)
            {
                Debug.LogWarning("[AttachXrUi] 没找到 XR Origin 的相机。先按 SETUP.md 生成 XR Origin (VR)。");
                return;
            }

            Ensure<ShanhaiBamin.UI.GazePromptController>(target.gameObject);
            Ensure<ShanhaiBamin.UI.PhonePanel>(target.gameObject);
            Ensure<ShanhaiBamin.UI.MapPanel>(target.gameObject);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[AttachXrUi] 已挂到 {target.name}：准星 / 手机 / 地图");
        }

        static void Ensure<T>(GameObject go) where T : Component
        {
            if (go.GetComponent<T>() == null)
            {
                go.AddComponent<T>();
            }
        }
    }
}
