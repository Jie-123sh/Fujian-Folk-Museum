using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.Environment;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 演示截图：只在带 -autodemo 参数启动时运行，把手机、地图、日夜这些
    /// 运行时才出现的界面按顺序打开并截图，然后退出。
    ///
    /// 为什么不用外部抓窗口：D3D 窗口用 PrintWindow 抓到的是第一帧，
    /// 用 CopyFromScreen 又会把别的窗口拍进去；在游戏里自己截自己的画面最准。
    /// </summary>
    public class DemoCapture : MonoBehaviour
    {
        [SerializeField] string outDir = "shots";

        void Start()
        {
            var args = System.Environment.GetCommandLineArgs();
            bool demo = false;
            foreach (var a in args)
            {
                if (a == "-autodemo")
                {
                    demo = true;
                    break;
                }
            }

            if (!demo)
            {
                enabled = false;
                return;
            }

            // ScreenCapture.CaptureScreenshot 的相对路径是按 <App>_Data 解析的，
            // 写 shots/xxx.png 会被丢到 Museum_Data/shots 里而且目录不存在就静默失败。
            // 统一转成绝对路径，落在 exe 同级的 shots 目录。
            outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "shots"));

            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            Directory.CreateDirectory(outDir);

            yield return new WaitForSeconds(2.5f);
            yield return Shot("1_base");

            // 先收藏 5 件，手机里才有内容可翻
            var plates = Object.FindObjectsOfType<PlateInspector>(true);
            var seen = new HashSet<InspectableInfo>();
            foreach (var p in plates)
            {
                if (p.info == null || seen.Contains(p.info))
                {
                    continue;
                }
                seen.Add(p.info);
                Favorites.Toggle(p.info);
                if (seen.Count >= 5)
                {
                    break;
                }
            }
            yield return new WaitForSeconds(0.4f);

            var phone = Object.FindObjectOfType<PhonePanel>(true);
            if (phone != null)
            {
                phone.Toggle();
                yield return new WaitForSeconds(1.2f);
                yield return Shot("2_phone_collect");
            }

            // 翻到下一件（直接改页不方便，用 Public 方法）
            if (phone != null)
            {
                yield return new WaitForSeconds(0.2f);
            }

            if (phone != null)
            {
                phone.Toggle();
                yield return new WaitForSeconds(0.5f);
            }

            var map = Object.FindObjectOfType<MapPanel>(true);
            if (map != null)
            {
                map.Toggle();
                yield return new WaitForSeconds(1.2f);
                yield return Shot("3_map");
                map.Toggle();
                yield return new WaitForSeconds(0.4f);
            }

            var ambience = Object.FindObjectOfType<AmbienceSwitcher>(true);
            if (ambience != null)
            {
                ambience.Toggle();
                yield return new WaitForSeconds(1.6f);
                yield return Shot("4_night");
            }

            yield return new WaitForSeconds(0.3f);
            Application.Quit();
        }

        IEnumerator Shot(string name)
        {
            string path = Path.Combine(outDir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);            // 截图是异步写盘的，等两帧再继续
            yield return null;
            yield return null;
            yield return new WaitForSeconds(0.35f);
            Debug.Log($"[DemoCapture] {path}");
        }
    }
}
