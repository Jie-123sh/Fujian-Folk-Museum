using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using ShanhaiBamin.Exhibits;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 场景接线自检。菜单：Shanhai Bamin/3. 检查接线。
    ///
    /// 为什么要有这个：展台、器物、交互组件全部由脚本生成，
    /// 少挂一个 XRGrabInteractable 或者 info 资产忘了绑，在编辑器里完全看不出来——
    /// 场景照样能打开、能走，只有真拿起来才发现没反应。
    /// 头显上排查一次要接数据线、重新打包，成本极高，所以先在编辑器里点一遍。
    ///
    /// 判据直接抄《大纲》5.1 与 9.3 的验收表。
    /// </summary>
    public static class SceneAudit
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";

        [MenuItem("Shanhai Bamin/3. 检查接线", false, 30)]
        public static void Run()
        {
            var report = Audit();
            EditorUtility.DisplayDialog("接线自检", report, "好");
        }

        /// <summary>批处理入口。</summary>
        public static void AuditBatch()
        {
            Audit();
        }

        static string Audit()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogError($"[SceneAudit] 找不到 {ScenePath}");
                return "场景不存在";
            }

            EditorSceneManager.OpenScene(ScenePath);

            var sb = new StringBuilder();
            var all = new List<GameObject>();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                Collect(root.transform, all);
            }

            int plinths = 0, artifacts = 0, grabbable = 0, crank = 0, labelHost = 0;
            int missing = 0;

            foreach (var go in all)
            {
                if (go.name.StartsWith("Plinth_"))
                {
                    plinths++;
                }

                if (go.name == "InspectLabel" && go.GetComponent<InspectLabelPanel>() != null)
                {
                    labelHost++;
                }

                if (!go.name.StartsWith("Artifact_"))
                {
                    continue;
                }

                artifacts++;

                // 摇转件的抓取组件挂在子物体上（擂茶钵的杵就是单独一节），
                // 所以判据要看整棵子树，不能只看根节点。
                // 注意不能用 ??：UnityEngine.Object 重载了 ==，?? 只看真正的 null，
                // 已销毁的对象会被当成"有值"，反而漏判。
                var grab = Find<XRGrabInteractable>(go);
                var inspect = Find<Inspectable>(go);
                var handCrank = Find<HandCrank>(go);
                var rb = Find<Rigidbody>(go);

                if (grab != null) grabbable++;
                if (handCrank != null) crank++;

                var problems = new List<string>();
                if (go.GetComponent<Collider>() == null) problems.Add("缺 Collider");
                if (rb == null) problems.Add("缺 Rigidbody");
                if (grab == null) problems.Add("缺 XRGrabInteractable");
                if (go.GetComponent<ProximityTrigger>() == null) problems.Add("缺 ProximityTrigger");
                if (go.GetComponent<ExhibitPoint>() == null) problems.Add("缺 ExhibitPoint");
                if (go.GetComponent<InfoPanel>() == null) problems.Add("缺 InfoPanel");
                if (inspect == null && handCrank == null) problems.Add("既不可检视也不可摇转");

                if (inspect != null)
                {
                    var so = new SerializedObject(inspect);
                    var infoProp = so.FindProperty("info");
                    if (infoProp == null || infoProp.objectReferenceValue == null)
                    {
                        problems.Add("Inspectable.info 未绑定");
                    }
                }

                // 一条硬约定：检视与摇转不能同时挂，两套逻辑会抢器物姿态
                if (inspect != null && handCrank != null)
                {
                    problems.Add("同时挂了 Inspectable 与 HandCrank");
                }

                if (problems.Count > 0)
                {
                    missing++;
                    sb.AppendLine($"  ✗ {go.name}：{string.Join("、", problems)}");
                }
            }

            sb.AppendLine($"展台 {plinths} / 器物 {artifacts} / 可抓取 {grabbable} / 摇转 {crank} / 铭牌宿主 {labelHost}");
            sb.AppendLine($"有问题的器物 {missing} 件");

            if (plinths != 20)
            {
                sb.AppendLine($"  ✗ 展台数应为 20，实际 {plinths}");
            }
            if (labelHost == 0)
            {
                sb.AppendLine("  ✗ 场景里没有 InspectLabel，拿起器物不会出铭牌");
            }

            string body = sb.ToString();
            if (missing == 0 && plinths == 20 && labelHost > 0)
            {
                Debug.Log("[SceneAudit] 通过\n" + body);
            }
            else
            {
                Debug.LogWarning("[SceneAudit] 有问题\n" + body);
            }

            return body;
        }

        /// <summary>先看自己，再看子树（含未激活）。</summary>
        static T Find<T>(GameObject go) where T : Component
        {
            var own = go.GetComponent<T>();
            if (own != null)
            {
                return own;
            }
            return go.GetComponentInChildren<T>(true);
        }

        static void Collect(Transform t, List<GameObject> sink)        {
            sink.Add(t.gameObject);
            for (int i = 0; i < t.childCount; i++)
            {
                Collect(t.GetChild(i), sink);
            }
        }
    }
}
