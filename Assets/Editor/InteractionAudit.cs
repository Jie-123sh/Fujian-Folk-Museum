using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.Environment;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>交互件自检：确认开关、铭牌注视、准星都真的在场景里，且监听器连上了。</summary>
    public static class InteractionAudit
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main.unity", OpenSceneMode.Single);

            var sb = new StringBuilder();
            var switches = Object.FindObjectsOfType<LightSwitch>(true);
            var gazes = Object.FindObjectsOfType<GazeInteractable>(true);
            var plates = Object.FindObjectsOfType<PlateInspector>(true);
            var prompts = Object.FindObjectsOfType<GazePromptController>(true);

            int plateGazes = 0;
            foreach (var g in gazes)
            {
                if (g.GetComponent<PlateInspector>() != null) plateGazes++;
            }

            sb.AppendLine($"[Interact] LightSwitch={switches.Length} GazeInteractable={gazes.Length} PlateInspector={plates.Length} GazePrompt={prompts.Length} 铭牌上的交互={plateGazes}");

            foreach (var s in switches)
            {
                sb.AppendLine($"[Interact] 开关 {s.name}: 受控灯={s.controlled.Length} 拨杆={(s.lever != null ? "有" : "无")} on={s.IsOn}");
                var so = new SerializedObject(s);
                var evt = so.FindProperty("m_Controlled");
                if (evt != null)
                {
                    sb.AppendLine($"[Interact]   m_Controlled 序列化项={evt.arraySize}");
                }
            }

            // UnityEvent 的持久化监听器数量（开关和铭牌各一条）
            var switchComp = switches.Length > 0 ? switches[0] : null;
            if (switchComp != null)
            {
                var gaze = switchComp.GetComponent<GazeInteractable>();
                if (gaze != null)
                {
                    sb.AppendLine($"[Interact] 开关 onActivate 监听器={gaze.onActivate.GetPersistentEventCount()}");
                }
            }

            if (plates.Length > 0)
            {
                var g = plates[0].GetComponent<GazeInteractable>();
                if (g != null)
                {
                    sb.AppendLine($"[Interact] 铭牌 onActivate 监听器={g.onActivate.GetPersistentEventCount()} info={(plates[0].info != null ? plates[0].info.displayName : "空")}");
                }
            }

            Debug.Log(sb.ToString());
        }
    }
}
