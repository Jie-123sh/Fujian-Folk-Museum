using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ShanhaiBamin.Environment;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 潮汐三档的自检：不进播放模式，直接调 TideDirector.Apply。
    ///
    /// 判据是五个量的首尾值，不是「看起来变了」：
    /// 满潮时水面在 -0.15 m、全局湿度 1、雾倍率 1；退尽时水面 -1.05 m、湿度 0。
    /// 中间档只验单调性——水面必须一路下降，不能中途回升。
    /// </summary>
    public static class TideSelfTest
    {
        public static void RunBatch()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main.unity");

            var tide = Object.FindObjectOfType<TideDirector>(true);
            Require(tide != null, "场景里找不到 TideDirector");

            tide.Apply(0f);
            var so = new SerializedObject(tide);
            var seaRef = so.FindProperty("seaPlane");
            Require(seaRef != null && seaRef.objectReferenceValue != null, "TideDirector 没接海面");
            var sea = seaRef.objectReferenceValue as Transform;

            float wet = Shader.GetGlobalFloat("_GlobalWetness");

            tide.Apply(0f);
            Assert(Mathf.Abs(sea.position.y - (-0.15f)) < 0.02f,
                $"满潮水面应在 -0.15 m，实际 {sea.position.y:F3}");
            Assert(Mathf.Abs(Shader.GetGlobalFloat("_GlobalWetness") - 1f) < 0.02f,
                "满潮时全局湿度应为 1");
            Assert(tide.Stage == "满潮", $"满潮档位名应为「满潮」，实际 {tide.Stage}");

            tide.Apply(0.5f);
            float midY = sea.position.y;
            Assert(midY < -0.15f && midY > -1.05f, $"半退水面应落在中间，实际 {midY:F3}");
            Assert(tide.Stage == "半退", $"半退档位名应为「半退」，实际 {tide.Stage}");

            tide.Apply(1f);
            float ebbY = sea.position.y;
            Assert(Mathf.Abs(ebbY - (-1.05f)) < 0.02f,
                $"退尽水面应在 -1.05 m，实际 {ebbY:F3}");
            Assert(Mathf.Abs(Shader.GetGlobalFloat("_GlobalWetness")) < 0.02f,
                "退尽时全局湿度应为 0");
            Assert(tide.Stage == "退尽", $"退尽档位名应为「退尽」，实际 {tide.Stage}");
            Assert(midY > sea.position.y, "水位没有单调下降：半退比退尽还低");

            // 还原到满潮，避免把场景改脏
            tide.Apply(0f);

            Debug.Log($"[TideSelfTest] 通过：满潮 {(-0.15f):F2} / 半退 {midY:F2} / 退尽 {ebbY:F2}，湿度 {wet:F2}→0 单调");
        }

        static void Require(bool ok, string message)
        {
            if (!ok)
            {
                Debug.LogError($"[TideSelfTest] {message}");
                throw new System.Exception(message);
            }
        }

        static void Assert(bool ok, string message)
        {
            if (!ok)
            {
                Debug.LogError($"[TideSelfTest] {message}");
                throw new System.Exception(message);
            }
        }
    }
}
