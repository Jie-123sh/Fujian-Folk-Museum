using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 打一个 Windows 独立版，用来实机验证手机、地图、灯光开关这些运行时 UI
    /// （批处理截图只能拍到场景，拍不到 Awake 里才建的界面）。
    /// </summary>
    public static class WindowsBuild
    {
        public static void Build()
        {
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(
                new[] { "Assets/_Project/Scenes/Main.unity" },
                "Builds/Museum.exe",
                BuildTarget.StandaloneWindows64,
                BuildOptions.None);

            File.WriteAllText("Builds/win_report.txt",
                $"result: {report.summary.result}\nerrors: {report.summary.totalErrors}\n" +
                $"size: {report.summary.totalSize}\noutput: {report.summary.outputPath}\n");
            Debug.Log("[WindowsBuild] " + report.summary.result + " errors=" + report.summary.totalErrors);
        }
    }
}
