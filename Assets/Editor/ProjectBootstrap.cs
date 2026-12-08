using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using SunkenArchive.Environment;

namespace SunkenArchive.EditorTools
{
    /// <summary>
    /// 一次性把空工程配置成可打包状态。命令行走：
    ///   Unity.exe -batchmode -quit -projectPath &lt;工程&gt; -executeMethod SunkenArchive.EditorTools.ProjectBootstrap.Run
    ///
    /// 它做六件事：建三份资产、建 Main 场景、设 Player 参数、开 XR 输入、启 OpenXR、切 Android。
    /// 不负责创建 XR Origin —— 那一步用菜单 GameObject > XR > XR Origin (VR) 生成，
    /// 手动两步比脚本硬拼动作绑定可靠得多，且只做一次。
    /// </summary>
    public static class ProjectBootstrap
    {
        const string ProjectRoot = "Assets/_Project";
        const string ResourcesDir = ProjectRoot + "/Resources";
        const string MaterialsDir = ProjectRoot + "/Materials";
        const string ScenesDir = ProjectRoot + "/Scenes";
        const string WetnessShader = "SunkenArchive/Wetness";

        [MenuItem("Sunken Archive/Run Bootstrap")]
        public static void Run()
        {
            try
            {
                EnsureFolders();
                var profile = EnsureWetnessProfile();
                var palette = EnsurePalette();
                var stoneMat = EnsureMaterial("M_StoneWet", new Color(0.62f, 0.64f, 0.62f), 0.25f);
                var waterMat = EnsureWaterMaterial();

                ApplyPlayerSettings();
                EnableNewInputSystem();
                EnableOpenXrForAndroid();

                BuildMainScene(profile, stoneMat, waterMat);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[Bootstrap] 完成。下一步：菜单 GameObject > XR > XR Origin (VR)，把生成的 rig 拖到场景原点。");
            }
            catch (Exception e)
            {
                Debug.LogError("[Bootstrap] 失败：" + e);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        static void EnsureFolders()
        {
            foreach (var d in new[] { ResourcesDir, MaterialsDir, ScenesDir })
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    var parent = Path.GetDirectoryName(d).Replace('\\', '/');
                    AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
                }
            }
        }

        static WetnessProfile EnsureWetnessProfile()
        {
            var path = ResourcesDir + "/WetnessProfile.asset";
            var asset = AssetDatabase.LoadAssetAtPath<WetnessProfile>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WetnessProfile>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        static Core.Palette EnsurePalette()
        {
            var path = ResourcesDir + "/Palette.asset";
            var asset = AssetDatabase.LoadAssetAtPath<Core.Palette>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<Core.Palette>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        static Material EnsureMaterial(string name, Color color, float gloss)
        {
            var shader = Shader.Find(WetnessShader);
            if (shader == null)
            {
                throw new Exception($"找不到 shader {WetnessShader}，检查 Assets/_Project/Art/Shader/Wetness.shader 是否导入成功。");
            }

            var path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_Color", color);
            mat.SetFloat("_Glossiness", gloss);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureWaterMaterial()
        {
            var path = $"{MaterialsDir}/M_Water.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                // 水面不走 Wetness shader：它自己不需要"被弄湿"，
                // 用内置透明材质最省事，也避免半透明表面走 Standard 的额外开销。
                var shader = Shader.Find("Legacy Shaders/Transparent/Diffuse");
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", new Color(0.165f, 0.361f, 0.388f, 0.6f));
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "The Sunken Archive";
            PlayerSettings.productName = "SunkenArchive";

            // 线性色彩空间：低多边形 + 纯色 + 局部射灯，线性下明暗过渡才自然
            PlayerSettings.colorSpace = ColorSpace.Linear;

            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.sunkenarchive.museum");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel33;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetArchitecture(BuildTargetGroup.Android, 2); // ARM64

            // 单眼分辨率上限放宽，Quest 2 默认偏保守，字会糊
            PlayerSettings.SetPropertyInt("AndroidTargetArchitectures", 2, BuildTargetGroup.Android);

            AssetDatabase.SaveAssets();
            Debug.Log("[Bootstrap] Player 参数已设置。");
        }

        static void EnableNewInputSystem()
        {
            // activeInputHandler: 0=旧, 1=新, 2=两者都启用。XRI 必须走新输入系统。
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogWarning("[Bootstrap] 读不到 ProjectSettings.asset，输入系统需手动设为 Both。");
                return;
            }
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop != null)
            {
                prop.intValue = 2;
                so.ApplyModifiedProperties();
                Debug.Log("[Bootstrap] 输入系统设为 Both（旧 + 新）。");
            }
        }

        static void EnableOpenXrForAndroid()
        {
            try
            {
                var generalSettings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
                if (generalSettings == null)
                {
                    Debug.LogWarning("[Bootstrap] Android 的 XR General Settings 还不存在，先跳过；装完 OpenXR 后重跑本脚本即可。");
                    return;
                }

                var manager = generalSettings.Manager;
                if (manager == null)
                {
                    Debug.LogWarning("[Bootstrap] XR Manager 为空，跳过 OpenXR 启用。");
                    return;
                }

                bool ok = XRPackageMetadataStore.AssignLoader(
                    manager,
                    "UnityEngine.XR.OpenXR.OpenXRLoader",
                    BuildTargetGroup.Android);

                if (ok)
                {
                    Debug.Log("[Bootstrap] OpenXR loader 已挂到 Android 组。");
                }
                else
                {
                    Debug.LogWarning("[Bootstrap] OpenXR loader 挂载失败，需在 Project Settings > XR Plug-in Management 手动勾选。");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Bootstrap] 启 OpenXR 时出错，留待手动：" + e.Message);
            }
        }

        static void BuildMainScene(WetnessProfile profile, Material stoneMat, Material waterMat)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1) 环境控制器
            var envGo = new GameObject("Environment");
            var ctrl = envGo.AddComponent<Environment.EnvironmentStateController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("profile").objectReferenceValue = profile;
            so.FindProperty("continuousWatch").boolValue = true;
            so.ApplyModifiedProperties();

            // 2) 灯光：一盏方向光当基础照明，强度压很低，主体靠房间射灯
            var lightGo = new GameObject("Key Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.72f, 0.83f, 0.9f);
            light.intensity = 0.35f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -30f, 0f);

            // 3) 地面：20×20 的方块，给一个能立刻走上去的落脚处
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor_Placeholder";
            floor.transform.localScale = new Vector3(20f, 0.2f, 20f);
            floor.transform.position = new Vector3(0f, -0.1f, 0f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;

            // 4) 水面：一开始在水下档，所以放在 2.2 m
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "WaterPlane";
            water.transform.localScale = new Vector3(4f, 1f, 4f); // Plane 默认 10m，×4 = 40m
            water.transform.position = new Vector3(0f, 2.2f, 0f);
            var wr = water.GetComponent<MeshRenderer>();
            wr.sharedMaterial = waterMat;
            wr.shadowCastingMode = ShadowCastingMode.Off;
            wr.receiveShadows = false;

            // 水面不能挡碰撞，否则人走不过去
            var wc = water.GetComponent<Collider>();
            if (wc != null)
            {
                UnityEngine.Object.DestroyImmediate(wc);
            }
            water.AddComponent<Environment.WaterPlane>();

            // 5) 相机兜底：XR Origin 还没生成时也能进 Play 看东西
            var camGo = new GameObject("Fallback Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 1.6f, -3f);

            var dir = ScenesDir;
            var scenePath = dir + "/Main.unity";
            EditorSceneManager.SaveScene(scene, scenePath);

            var buildScenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            EditorBuildSettings.scenes = buildScenes;

            Debug.Log($"[Bootstrap] 场景已保存：{scenePath}");
        }
    }
}
