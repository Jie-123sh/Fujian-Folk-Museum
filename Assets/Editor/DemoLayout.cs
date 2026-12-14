using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ShanhaiBamin.Environment;
using ShanhaiBamin.Exhibits;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.Player;
using ShanhaiBamin.Shop;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 把场景里所有可演示对象的名字与世界坐标导成一张表，供演示分镜脚本寻址。
    ///
    /// 为什么不手写坐标：展台位置在 SceneBuilder 里是一层层父子变换叠出来的，
    /// 拿眼睛从代码里推世界坐标错一次就白录一段。让 Unity 自己算完导出来，
    /// 分镜只写「走到 Z1_02_TeaMortar 前面」这种名字，位置由表里查。
    ///
    /// 这个表不进仓库的正式资产，落在 _tmp/ 下，是录制期的辅助产物。
    /// </summary>
    public static class DemoLayout
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        const string OutDir = "_tmp";

        [MenuItem("Shanhai Bamin/Lab/导出演示布局表", false, 91)]
        public static void DumpFromMenu()
        {
            Dump();
            EditorUtility.DisplayDialog("演示布局", "已导出到 " + OutDir + "/demo_layout.txt", "好");
        }

        public static void DumpBatch()
        {
            Dump();
        }

        static void Dump()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var sb = new StringBuilder();
            sb.AppendLine("# 演示布局表（由 DemoLayout 自动导出，勿手改）");
            sb.AppendLine("# pos 是世界坐标；size 是渲染器世界包围盒尺寸；forward 是局部 +Z 的世界朝向");
            sb.AppendLine();

            var rig = GameObject.Find("PlayerPreview");
            if (rig != null)
            {
                Line(sb, "RIG", rig.name, "出生点", rig.transform.position, Vector3.zero, rig.transform.forward);
            }

            // 检视类展品：这是分镜里"走上去拿起来"的对象，坐标必须准
            sb.AppendLine("## 可检视展品（Inspectable）");
            foreach (var c in FindAll<Inspectable>())
            {
                var name = c.Info != null ? c.Info.displayName : "(无铭牌)";
                var size = SizeOf(c.gameObject);
                Line(sb, "INSPECT", c.name, name, c.transform.position, size, c.transform.forward);
            }

            sb.AppendLine();
            sb.AppendLine("## 摇转（HandCrank）");
            foreach (var c in FindAll<HandCrank>())
            {
                Line(sb, "CRANK", c.name, "", c.transform.position, SizeOf(c.gameObject), c.transform.forward);
            }

            sb.AppendLine();
            sb.AppendLine("## 灯光开关（LightSwitch）");
            foreach (var c in FindAll<LightSwitch>())
            {
                Line(sb, "SWITCH", c.name, c.IsOn ? "on" : "off", c.transform.position,
                    SizeOf(c.gameObject), c.transform.forward);
            }

            sb.AppendLine();
            sb.AppendLine("## 环境与水位（无位置，全局单例）");
            foreach (var c in FindAll<AmbienceSwitcher>())
            {
                Line(sb, "AMBIENCE", c.name, c.IsNight ? "night" : "day", c.transform.position, Vector3.zero, c.transform.forward);
            }
            foreach (var c in FindAll<TideDirector>())
            {
                Line(sb, "TIDE", c.name, c.Stage, c.transform.position, Vector3.zero, c.transform.forward);
            }

            sb.AppendLine();
            sb.AppendLine("## 商店");
            foreach (var c in FindAll<ShopItem>())
            {
                Line(sb, "SHOPITEM", c.name, $"{c.displayName} ¥{c.price}",
                    c.transform.position, SizeOf(c.gameObject), c.transform.forward);
            }
            foreach (var c in FindAll<ShoppingBasket>())
            {
                Line(sb, "BASKET", c.name, "", c.transform.position, SizeOf(c.gameObject), c.transform.forward);
            }
            foreach (var c in FindAll<CheckoutCounter>())
            {
                Line(sb, "CHECKOUT", c.name, "", c.transform.position, SizeOf(c.gameObject), c.transform.forward);
            }

            sb.AppendLine();
            sb.AppendLine("## 玩家界面（挂在相机下，运行时才有效）");
            foreach (var c in FindAll<PhonePanel>())
            {
                Line(sb, "PHONE", c.name, "", c.transform.position, Vector3.zero, c.transform.forward);
            }
            foreach (var c in FindAll<MapPanel>())
            {
                Line(sb, "MAP", c.name, "", c.transform.position, Vector3.zero, c.transform.forward);
            }
            foreach (var c in FindAll<GazePromptController>())
            {
                Line(sb, "GAZE", c.name, "", c.transform.position, Vector3.zero, c.transform.forward);
            }
            foreach (var c in FindAll<TeleportHome>())
            {
                Line(sb, "TELEPORT", c.name, "", c.transform.position, SizeOf(c.gameObject), c.transform.forward);
            }

            sb.AppendLine();
            sb.AppendLine("## 展点（ExhibitPoint，走近弹卡）");
            foreach (var c in FindAll<ExhibitPoint>())
            {
                Line(sb, "POINT", c.name, c.cardless ? "cardless" : "", c.transform.position,
                    SizeOf(c.gameObject), c.transform.forward);
            }

            Directory.CreateDirectory(OutDir);
            var path = Path.Combine(OutDir, "demo_layout.txt");
            File.WriteAllText(path, sb.ToString());
            Debug.Log("[DemoLayout] 已导出 " + Path.GetFullPath(path));
            Debug.Log(sb.ToString());
        }

        static List<T> FindAll<T>() where T : Object
        {
            // 含未激活物体：XR rig 默认关着，但里面有相机与面板
            return new List<T>(Object.FindObjectsOfType<T>(true));
        }

        static Vector3 SizeOf(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return Vector3.zero;
            }

            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }
            return b.size;
        }

        static void Line(StringBuilder sb, string kind, string name, string note,
            Vector3 pos, Vector3 size, Vector3 fwd)
        {
            sb.Append(kind).Append(" | ").Append(name);
            if (!string.IsNullOrEmpty(note))
            {
                sb.Append(" | ").Append(note);
            }
            sb.Append(" | pos=(").Append(pos.x.ToString("F2")).Append(", ")
              .Append(pos.y.ToString("F2")).Append(", ").Append(pos.z.ToString("F2")).Append(")");
            if (size != Vector3.zero)
            {
                sb.Append(" | size=(").Append(size.x.ToString("F2")).Append(", ")
                  .Append(size.y.ToString("F2")).Append(", ").Append(size.z.ToString("F2")).Append(")");
            }
            sb.Append(" | fwd=(").Append(fwd.x.ToString("F2")).Append(", ")
              .Append(fwd.z.ToString("F2")).Append(")");
            sb.AppendLine();
        }
    }
}
