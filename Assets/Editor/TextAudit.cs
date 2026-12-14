using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 英文态下"还留着中文"的文字盘点。
    ///
    /// 用途：出一版纯英文演示片之前，先确认场上到底还有哪些牌子、面板没有英文。
    /// 只跑静态场景里的文字；手机、地图、结算台这些 Awake 里才建的界面不在此列。
    /// </summary>
    public static class TextAudit
    {
        static readonly Regex Han = new Regex("[\u4e00-\u9fff]");

        [MenuItem("Shanhai Bamin/工具/英文态中文残留盘点", false, 60)]
        public static void Audit()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main.unity");

            LanguageDirector.PreviewSet(LanguageMode.English);
            LocalizedLabel.ApplyAll(LanguageMode.English);

            var sb = new StringBuilder();
            int total = 0;

            var texts = Object.FindObjectsOfType<Text>(true);
            var meshes = Object.FindObjectsOfType<TextMesh>(true);

            sb.AppendLine($"[TextAudit] Text {texts.Length} · TextMesh {meshes.Length}（英文态）");

            foreach (var t in texts)
            {
                if (t == null || string.IsNullOrEmpty(t.text) || !Han.IsMatch(t.text))
                {
                    continue;
                }

                total++;
                var hasLoc = t.GetComponent<LocalizedLabel>() != null;
                sb.AppendLine($"  ✗ [{Path(t.transform)}] loc={(hasLoc ? "有" : "无")} 「{OneLine(t.text)}」");
            }

            foreach (var m in meshes)
            {
                if (m == null || string.IsNullOrEmpty(m.text) || !Han.IsMatch(m.text))
                {
                    continue;
                }

                total++;
                sb.AppendLine($"  ✗ TextMesh [{Path(m.transform)}] 「{OneLine(m.text)}」");
            }

            sb.AppendLine($"[TextAudit] 仍含中文 {total} 处");
            Debug.Log(sb.ToString());

            LanguageDirector.ResetPreview();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main.unity");
        }

        static string OneLine(string s)
        {
            s = s.Replace("\n", " / ").Replace("\r", "");
            return s.Length > 60 ? s.Substring(0, 60) + "…" : s;
        }

        static string Path(Transform t)
        {
            var chain = new List<string>();
            while (t != null && chain.Count < 4)
            {
                chain.Insert(0, t.name);
                t = t.parent;
            }
            return string.Join("/", chain);
        }
    }
}
