using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// XR Plug-in Management 与 Android 播放器设置一次配好。
    ///
    /// SETUP.md 里的第 2 步（勾 OpenXR、加 Oculus Touch 配置、勾 Meta Quest Support）
    /// 原来是手工点 GUI，批处理构建时没人点，所以 XRGeneralSettingsPerBuildTarget.asset
    /// 的 Keys/Values 一直是空的——加载器没启用，构出来的 APK 进头显只会黑屏。
    /// 这里用 XR Management 自己的编辑期 API 做同样的事，顺序与 GUI 一致：
    /// 先挂加载器（OpenXR 设置节点随之生成），再开特性。
    /// </summary>
    public static class XrSetup
    {
        const string LoaderTypeName = "UnityEngine.XR.OpenXR.OpenXRLoader";

        [MenuItem("Shanhai Bamin/A. 配 OpenXR 与 Android 设置", false, 88)]
        public static void ConfigureFromMenu()
        {
            Configure();
        }

        public static void ConfigureBatch()
        {
            Configure();
        }

        static void Configure()
        {
            AssignLoader(BuildTargetGroup.Android);
            AssignLoader(BuildTargetGroup.Standalone);

            // 手柄：缺这个配置的表现是"能进场景、能看，但手柄完全没反应、射线不出现"，
            // 而且不报错。
            EnableFeature<OculusTouchControllerProfile>(BuildTargetGroup.Android);
            // 头显侧的 Quest 适配（manifest 条目、注视点渲染等）
            EnableFeature<MetaQuestFeature>(BuildTargetGroup.Android);

            ConfigureAndroidPlayer();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[XrSetup] 配置完成");
        }

        static void AssignLoader(BuildTargetGroup target)
        {
            var perTarget = FindPerTargetAsset();
            if (perTarget == null)
            {
                Debug.LogError("[XrSetup] 找不到 XRGeneralSettingsPerBuildTarget.asset，"
                               + "XR Plug-in Management 没初始化过");
                return;
            }

            if (perTarget.ManagerSettingsForBuildTarget(target) == null)
            {
                perTarget.CreateDefaultManagerSettingsForBuildTarget(target);
            }

            var manager = perTarget.ManagerSettingsForBuildTarget(target);
            if (manager == null)
            {
                Debug.LogError("[XrSetup] " + target + " 拿不到 XRManagerSettings");
                return;
            }

            bool assigned = XRPackageMetadataStore.AssignLoader(manager, LoaderTypeName, target);
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(perTarget);

            Debug.Log("[XrSetup] " + target + " OpenXR 加载器=" + assigned
                      + " 已启用加载器数=" + manager.activeLoaders.Count);
        }

        static void EnableFeature<T>(BuildTargetGroup target) where T : OpenXRFeature
        {
            // OpenXR 的包设置对象是 internal 的，只能按 EditorBuildSettings 里登记的那个 key
            // 取出公开接口 IPackageSettings 来用。
            if (!EditorBuildSettings.TryGetConfigObject("com.unity.xr.openxr.settings4", out Object obj)
                || obj is not IPackageSettings packageSettings)
            {
                Debug.LogError("[XrSetup] 找不到 OpenXR 包设置对象，先确认 OpenXR 加载器已挂上");
                return;
            }

            int count = 0;
            foreach (var (group, feature) in packageSettings.GetFeatures<T>())
            {
                if (group != target)
                {
                    continue;
                }
                feature.enabled = true;
                EditorUtility.SetDirty(feature);
                count++;
            }

            Debug.Log("[XrSetup] " + target + " 特性 " + typeof(T).Name + " 启用 " + count + " 个");
            if (count == 0)
            {
                Debug.LogWarning("[XrSetup] " + typeof(T).Name + " 在该构建目标下不存在，"
                                 + "OpenXR 设置节点可能还没生成");
            }
        }

        static XRGeneralSettingsPerBuildTarget FindPerTargetAsset()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(
                    AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                {
                    return asset;
                }
            }
            return null;
        }

        /// <summary>Android 侧按 Quest 的要求配：64 位、IL2CPP、API 29 起。</summary>
        static void ConfigureAndroidPlayer()
        {
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Android, ApiCompatibilityLevel.NET_Standard);

            // Quest 只有一个方向：横屏锁定会强行改画布比例，关掉
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            Debug.Log("[XrSetup] Android: " + PlayerSettings.Android.targetArchitectures
                      + " / " + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android)
                      + " / minSdk " + PlayerSettings.Android.minSdkVersion);
        }
    }
}
