using System.IO;
using UnityEditor;
using UnityEngine;
using ShanhaiBamin.Environment;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 工程一键配置。batchmode 下用 -executeMethod 调 Run。
    ///
    /// 做三件事：生成光照参数资产、生成材质与场景、设 Player 参数。
    /// 不碰 XR Plug-in Management —— 那一步的自动化收益极低（要在 GUI 里勾 Android 标签下的
    /// OpenXR 并添加 Oculus Touch Controller Profile），而且失败时报错含糊。
    /// 见 SETUP.md 的三步手点清单。
    /// </summary>
    public static class ProjectBootstrap
    {
        const string ProfilePath = "Assets/_Project/Resources/LightingProfile.asset";

        [MenuItem("Shanhai Bamin/1. 初始化工程", false, 10)]
        public static void RunFromMenu()
        {
            Run();
            EditorUtility.DisplayDialog("初始化", "参数资产与场景已生成。\n下一步：SETUP.md 的 XR 配置。", "好");
        }

        public static void Run()
        {
            Directory.CreateDirectory("Assets/_Project/Resources");

            // 1) 光照参数资产
            var profile = AssetDatabase.LoadAssetAtPath<LightingProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<LightingProfile>();
                profile.name = "LightingProfile";
                AssetDatabase.CreateAsset(profile, ProfilePath);
                Debug.Log("[Bootstrap] 已创建 LightingProfile.asset（五档默认值）");
            }
            else
            {
                Debug.Log("[Bootstrap] LightingProfile.asset 已存在，保留现有数值");
            }

            // 2) 材质与场景
            SceneBuilder.Build();

            // 3) Player 参数
            ApplyPlayerSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Bootstrap] 完成。场景在 Assets/_Project/Scenes/Main.unity");
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Shihan Jie";
            PlayerSettings.productName = "Shanhai Bamin";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // Android 包名：一旦装过头显，再改就要先卸载旧包
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.shihanjie.shanhaibamin");

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // VR 里必须锁横屏，否则头显中画面会跟着设备姿态翻转
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            // 单通道立体渲染，Quest 上比多通道省将近一半填充率
            PlayerSettings.stereoRenderingPath = StereoRenderingPath.Instancing;

            Debug.Log("[Bootstrap] Player 参数：Shanhai Bamin / com.shihanjie.shanhaibamin / Instancing");
        }
    }
}
