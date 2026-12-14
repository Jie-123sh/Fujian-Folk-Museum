using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 构建 Android APK（Quest 侧载用）。
    ///
    /// 产物落在 03_Submission/to_submit/Group/ShanhaiBamin.apk（提交目录只留 to_submit 两层）。
    /// 构建前先把 OpenXR 与 Android 播放器设置过一遍——这些设置存在 ProjectSettings 里，
    /// 谁把工程重置一次就没了，重跑这个菜单能补齐。
    ///
    /// 没配签名，走 Unity 自带的 debug keystore：侧载（adb install / SideQuest）能装，
    /// 商店发布才需要自签。
    /// </summary>
    public static class AndroidBuild
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";

        [MenuItem("Shanhai Bamin/D. 构建 Android APK", false, 86)]
        public static void BuildFromMenu()
        {
            if (!Build())
            {
                EditorUtility.DisplayDialog("构建失败", "看 Console 或 _logs 里的构建日志", "好");
            }
        }

        public static void BuildBatch()
        {
            bool ok = Build();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build()
        {
            string output = Path.GetFullPath(Path.Combine(
                Application.dataPath, "../../../03_Submission/to_submit/Group/ShanhaiBamin.apk"));
            string dir = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            XrSetup.ConfigureBatch();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.Log("[AndroidBuild] 当前平台 " + EditorUserBuildSettings.activeBuildTarget + "，切到 Android");
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                {
                    Debug.LogError("[AndroidBuild] 切平台失败，检查 Android 模块是否装好");
                    return false;
                }
            }

            // APK 而不是 AAB：Quest 侧载要 APK
            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            Debug.Log("[AndroidBuild] 结果=" + summary.result
                      + " 大小=" + (summary.totalSize / 1024f / 1024f).ToString("0.0") + " MB"
                      + " 用时=" + summary.totalTime.ToString(@"mm\:ss")
                      + " 错误=" + summary.totalErrors
                      + " 输出=" + output);

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("[AndroidBuild] 构建失败：" + summary.result);
                return false;
            }

            return File.Exists(output);
        }
    }
}
