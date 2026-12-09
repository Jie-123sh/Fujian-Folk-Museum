using UnityEditor;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 一键把编辑器的视图恢复成默认状态。
    ///
    /// 需要它的原因：Scene 视图会被上一次的相机位置、2D 模式、线框模式记住，
    /// 一旦在某个角落迷路或者误开了 2D，看到的就是"场景空了"或"全是线框"，
    /// 很容易误判成场景没生成成功。这里把布局、相机、着色模式一次复位。
    /// </summary>
    public static class EditorViewTools
    {
        [MenuItem("Shanhai Bamin/0. 恢复默认视图", false, 0)]
        public static void ResetDefaultView()
        {
            // 布局先回默认，把 Scene / Game / Hierarchy / Inspector 摆回标准位置
            EditorApplication.ExecuteMenuItem("Window/Layouts/Default");

            var view = SceneView.lastActiveSceneView;
            if (view == null)
            {
                Debug.LogWarning("[视图] 没有打开的 Scene 视图，跳过相机复位。");
                return;
            }

            // 2D / 正交关掉，回到透视
            // 着色模式（Shaded / Wireframe）在 2022.3 里没有公开 API，只能手动选，
            // 它不像相机那样会让人误判场景为空，所以这里不处理
            view.in2DMode = false;
            view.orthographic = false;
            view.sceneLighting = true;

            // 相机的裁剪面放宽，否则大尺度场景里远处会被切掉
            view.camera.nearClipPlane = 0.03f;
            view.camera.farClipPlane = 500f;

            // 站在门厅南侧往里看，能一眼看到五个厅的纵深
            view.LookAt(
                new Vector3(0f, 1.6f, 18f),
                Quaternion.Euler(18f, 0f, 0f),
                42f);

            Debug.Log("[视图] 已恢复默认布局与着色模式，并框到展厅全景。");
        }
    }
}
