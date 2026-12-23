using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.Environment;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.Player;
using ShanhaiBamin.Shop;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.Demo
{
    /// <summary>
    /// 演示片分段录制器。带 -autofilm:&lt;段名&gt; 启动时执行该段分镜，逐帧写出 PNG 序列，段末退出。
    ///
    /// 为什么不用外部录屏（OBS / ffmpeg 抓窗口）：
    /// 1. 抓 D3D 窗口容易拿到第一帧或黑屏，得反复试；
    /// 2. 实时抓不受控——机器卡一下，视频里那一段就跳帧，动画看起来是加速的。
    ///    分镜里"水位走到退尽要 3 秒"这种节奏就没法保证。
    /// 3. 我在同一台机器上还要编译、查日志，别的窗口弹出来会被一起录进去。
    ///
    /// 所以走引擎内捕获：相机常驻一张 RenderTexture，每帧末读一次像素。
    /// 配合 Time.captureFramerate，每帧的 deltaTime 固定为 1/30，
    /// 于是"帧数 ÷ 30 = 视频秒数"恒等，跟写盘快慢无关。
    ///
    /// 全馆界面都是 WorldSpace Canvas（见各 UI 类的 renderMode），
    /// 所以渲染到 RenderTexture 能连铭牌、手机、地图一起录进去，
    /// 不需要 ScreenCapture 去截合成后的屏幕。
    ///
    /// 用法（在 Builds 目录下）：
    ///   Museum.exe -autofilm:01_entrance
    /// 产物：
    ///   Builds/film/01_entrance/f0000.png ... 然后由 tools/film_encode.sh 合成 mp4
    /// </summary>
    public partial class DemoFilm : MonoBehaviour
    {
        // ---------- 规格 ----------

        const int Width = 1920;
        const int Height = 1080;
        const int Fps = 30;

        /// <summary>分镜表。顺序即总片的段落顺序。</summary>
        static readonly string[] Segments =
        {
            "01_entrance",   // 门厅：馆名匾、导览图、语言三态、地图、手机
            "02_mountain",   // 山厅：土楼、检视蓝衫、摇擂茶
            "03_tea",        // 茶厅：走廊挂画、顶光、摇焙茶、检视建盏
            "04_court",      // 厝厅：天井、燕尾脊、红砖
            "05_sea",        // 海厅：福船、妈祖、转手轮改水位
            "06_finale",     // 尾厅：回顾墙、结束语
            "07_shop",       // 寄售店：挑三件、篮子、结算
            "08_closing",    // 收尾：手机收藏、灯光、日夜、传送回家
            "00_preview",   // 临时：冷开场 15 s 预览（录完即删）
        };

        // ---------- 运行时 ----------

        Camera cam;
        Transform head;
        Transform rig;

        GameObject handRoot;
        LineRenderer ray;
        Transform handPivot;

        Transform subRoot;
        TextMesh subEn;
        TextMesh subZh;
        TextMesh subEnShadow;
        TextMesh subZhShadow;
        float subAlpha;

        RenderTexture rt;
        Texture2D tex;

        string outDir;
        string segment;

        // 交付要三种片子：带中英双语字幕、全英文、纯画面无字幕。
        // 字幕和场内语言都做成启动参数，同一份 exe 出三种，不必改代码重编。
        string subMode = "bi";   // bi / en / none
        string langMode = "en";  // en / zh / both
        int frame;
        bool scriptDone;
        bool abort;

        float baseYaw;
        float wantYaw;
        float wantPitch;
        float curYaw;
        float curPitch;

        // ---------- 启动 ----------

        /// <summary>
        /// 不挂进场景：Main.unity 是 SceneBuilder 全量生成的，手工加组件下次重建就没了。
        /// 这里在场景加载后自己挂上去，只有带 -autofilm 才真的干活，正常游玩零副作用。
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (!HasArg("-autofilm", out _))
            {
                return;
            }

            var go = new GameObject("DemoFilm");
            DontDestroyOnLoad(go);
            go.AddComponent<DemoFilm>();
        }

        static LanguageMode LanguageModeOf(string name)
        {
            switch (name)
            {
                case "zh": return LanguageMode.Chinese;
                case "both": return LanguageMode.Both;
                default: return LanguageMode.English;
            }
        }

        static bool HasArg(string prefix, out string value)
        {
            value = null;
            // 全限定：本文件 using 了 ShanhaiBamin.Environment，裸写 Environment 会解析到那个命名空间
            foreach (var a in System.Environment.GetCommandLineArgs())
            {
                if (a.StartsWith(prefix + ":", StringComparison.OrdinalIgnoreCase))
                {
                    value = a.Substring(prefix.Length + 1);
                    return true;
                }
                if (string.Equals(a, prefix, StringComparison.OrdinalIgnoreCase))
                {
                    value = Segments[0];
                    return true;
                }
            }
            return false;
        }

        void Start()
        {
            if (!HasArg("-autofilm", out segment))
            {
                enabled = false;
                return;
            }

            if (Array.IndexOf(Segments, segment) < 0)
            {
                Debug.LogError($"[DemoFilm] 没有这一段：{segment}。可选：{string.Join(", ", Segments)}");
                Application.Quit(2);
                return;
            }

            if (HasArg("-sub", out var subArg))
            {
                subMode = subArg.Trim().ToLowerInvariant();
            }
            if (HasArg("-lang", out var langArg))
            {
                langMode = langArg.Trim().ToLowerInvariant();
            }

            var switcher = FindObjectOfType<PlayerRigSwitcher>(true);
            if (switcher != null && switcher.VrActive)
            {
                // 头显接上了就不该走这条路：录出来的是单眼画面，而且头一动镜头就跟着乱
                Debug.LogError("[DemoFilm] 检测到 XR 设备在跑，请拔掉头显再录桌面版");
                Application.Quit(3);
                return;
            }

            rig = GameObject.Find("PlayerPreview") != null
                ? GameObject.Find("PlayerPreview").transform
                : null;

            var mainCam = Camera.main;
            if (mainCam == null)
            {
                Debug.LogError("[DemoFilm] 找不到 MainCamera");
                Application.Quit(4);
                return;
            }

            cam = mainCam;
            head = cam.transform;

            // DesktopPreviewWalker 每帧都会改 rig.rotation 与 head 的俯仰，
            // 不关掉的话分镜设的机位下一帧就被它冲掉。
            var walker = FindObjectOfType<DesktopPreviewWalker>(true);
            if (walker != null)
            {
                walker.enabled = false;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;

            // 固定步进：帧数就是时间轴。设完之后 Time.deltaTime 恒为 1/Fps。
            Time.captureFramerate = Fps;
            QualitySettings.vSyncCount = 0;

            // 同一段要出三种片（双语字幕 / 全英文 / 无字幕），帧目录按 -out 分开放，
            // 不然第二遍录制会把第一遍的帧覆盖掉，出了问题连回看的机会都没有
            string filmRoot = "film";
            if (HasArg("-out", out var outTag) && !string.IsNullOrEmpty(outTag))
            {
                filmRoot = "film_" + outTag;
            }

            outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", filmRoot, segment));
            Directory.CreateDirectory(outDir);

            rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                antiAliasing = 1,
                useMipMap = false,
                name = "DemoFilmRT",
            };
            rt.Create();
            tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);

            cam.targetTexture = rt;
            cam.enabled = true;

            // 无字幕版连字幕层都不建：Subtitles() 见到 subEn 为空就只走计时，
            // 画面干净，也省掉一层永远透明的东西跟着渲染。
            // post 模式同理：字全部挪到后期烧 ASS（更好排版、能与旁白严格同起同落）
            if (subMode == "bi" || subMode == "en")
            {
                BuildSubtitle();
            }
            BuildHand();

            StartCoroutine(Run());
        }

        void OnDestroy()
        {
            if (cam != null)
            {
                cam.targetTexture = null;
            }
            if (rt != null)
            {
                rt.Release();
            }
            if (tex != null)
            {
                Destroy(tex);
            }
        }

        // ---------- 捕获循环 ----------

        IEnumerator Run()
        {
            // 前 20 帧让所有 Awake/Start 与首帧着色器编译跑完，否则头几帧是黑的
            for (int i = 0; i < 20; i++)
            {
                yield return null;
            }

            // 机位初始状态：从当前 rig 朝向起步，分镜再改
            baseYaw = rig != null ? rig.eulerAngles.y : 0f;
            curYaw = wantYaw = baseYaw;
            curPitch = wantPitch = 0f;

            // 全片语言态：卡片、铭牌、导览图、章节牌都跟着这个总控走。
            // 放在拍摄前设，而不是让分镜自己切——分段重录时每段都得是同一个语言态。
            if (LanguageDirector.Instance != null)
            {
                LanguageDirector.Instance.Set(LanguageModeOf(langMode));
            }

            // 卡片总闸：整片关着。它按距离补偿缩放，站多远都占掉大半画面，
            // 会把正在演示的器物挡在后面。功能本身在门厅那一段单独放闸演一次。
            InfoPanel.Suppressed = true;
            InfoPanel.HideAll();

            if (segment != "00_preview")
            {
                yield return Subtitles("", "Shanhai Bamin Folk Museum · VR walkthrough", 1.8f);
            }

            StartCoroutine(Script());

            while (!scriptDone && !abort)
            {
                // 单段上限 4 分钟：分镜一卡死，这里不能陪着一直录。
                if (frame > Fps * 240)
                {
                    Debug.LogError($"[DemoFilm] {segment} 录满 4 分钟仍未结束，判定分镜卡死，强制收尾");
                    break;
                }

                yield return new WaitForEndOfFrame();
                Grab();
            }

            // 段末多留 8 帧，避免最后一帧写盘时被退出打断
            for (int i = 0; i < 8; i++)
            {
                yield return new WaitForEndOfFrame();
                Grab();
            }

            Debug.Log($"[DemoFilm] {segment} 完成，{frame} 帧 = {frame / (float)Fps:F1} 秒 → {outDir}");
            Application.Quit(abort ? 1 : 0);
        }

        void Grab()
        {
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
            tex.Apply(false);
            RenderTexture.active = null;

            File.WriteAllBytes(Path.Combine(outDir, $"f{frame:0000}.png"), tex.EncodeToPNG());
            frame++;
        }

        // ---------- 分镜 ----------

        IEnumerator Script()
        {
            // 分镜包一层 try：协程里抛异常是静默中断——外层 Run 等不到 scriptDone，
            // 就一直录帧，上一版 08 段录出 12000 多帧废片，才在日志里看到一行 NRE。
            // 现在异常当场打出来并收尾，段末照样退出进程。
            var body = SegmentRoutine();
            while (true)
            {
                object step;
                try
                {
                    if (!body.MoveNext())
                    {
                        break;
                    }
                    step = body.Current;
                }
                catch (Exception e)
                {
                    Debug.LogError($"[DemoFilm] {segment} 分镜中断：{e}");
                    abort = true;
                    break;
                }

                yield return step;
            }

            scriptDone = true;
        }

        IEnumerator SegmentRoutine()
        {
            // 每段独立一个协程，改一段不影响别的段
            switch (segment)
            {
                // v2.0 介绍片（2026-12-21 大纲）：时间轴按 §5.3 的 50 条旁白对齐，见 DemoFilm.FilmV2.cs
                case "01_entrance": yield return Seg01EntranceV2(); break;
                case "02_mountain": yield return Seg02MountainV2(); break;
                case "03_tea":      yield return Seg03TeaV2(); break;
                case "04_court":    yield return Seg04CourtV2(); break;
                case "05_sea":      yield return Seg05SeaV2(); break;
                case "06_finale":   yield return Seg06FinaleV2(); break;
                case "07_shop":     yield return Seg07ShopV2(); break;
                case "08_closing":  yield return Seg08ClosingV2(); break;
                case "00_preview":  yield return Seg00Preview(); break;
            }
        }

        // ======= 00 预览：冷开场 15 s =======

        IEnumerator Seg00Preview()
        {
            // 0:00-0:04 冷开：海厅手轮，转半圈、退一档，无字幕
            rig.position = new Vector3(33.40f, 0f, 58.30f);
            SetYawPitch(0f, 0f);
            var wheel = FindCrank("Wheel");
            yield return LookAt(new Vector3(33.55f, 1.40f, 59.6f), 0.30f);
            if (wheel != null)
            {
                yield return HandRaise(true);
                for (int i = 0; i < 5; i++)
                {
                    wheel.TurnStep(46f);
                    yield return Wait(0.14f);
                }
            }
            yield return LookAt(new Vector3(30f, 0.6f, 54f), 0.70f);
            yield return Wait(2.0f);
            if (handRoot != null)
            {
                handRoot.SetActive(false);
            }

            // 0:04-0:04.5 硬切黑场
            var savedMask = cam.cullingMask;
            var savedFlags = cam.clearFlags;
            var savedBg = cam.backgroundColor;
            cam.cullingMask = 0;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            yield return Wait(0.5f);

            // 0:04.5-0:15 门厅：匾对正、缓推、论点句 + 缓横移
            var plaque = new Vector3(0f, 2.62f, 4.9f);
            rig.position = new Vector3(0f, 0f, -1.5f);
            yield return LookAt(plaque, 0.5f);
            cam.cullingMask = savedMask;
            cam.clearFlags = savedFlags;
            cam.backgroundColor = savedBg;

            Vector3 p0 = new Vector3(0f, 0f, -1.5f);
            Vector3 p1 = new Vector3(0f, 0f, 0.25f);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 4.2f;
                rig.position = Vector3.Lerp(p0, p1, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
                ApplyPose();
                yield return null;
            }
            yield return LookAt(plaque, 0.5f);
            yield return Wait(0.3f);

            StartCoroutine(TurnTo(-14f, 0f, 3.2f));
            yield return Subtitles("八山一水一分田", "In Fujian, they say it's eight mountains, one river, and one field.", 4.6f);
            yield return Wait(1.2f);
        }

        // ======= 门厅 =======
        // ======= 门厅 =======

        IEnumerator Seg01Entrance()
        {
            rig.position = new Vector3(0f, 0f, -4.2f);
            SetYawPitch(0f, 0f);
            yield return Wait(0.8f);

            yield return Subtitles("门厅 · 一条动线由此起步", "Entrance Hall — the route starts here", 2.0f);

            // 走到门厅中间，抬头看馆名匾
            yield return WalkTo(new Vector3(0f, 0f, -1.0f), 2.4f);
            yield return LookAt(new Vector3(0f, 2.92f, 4.9f), 0.9f);
            yield return Wait(1.4f);
            yield return Subtitles("馆名匾 · 中文大字与英文副题", "Museum plaque: Chinese title, English subtitle", 1.8f);

            // 走近西墙的入馆导览。展点卡只在 1.5 m 内触发，
            // 站在 2.2 m 外看构图是好看，但卡片一辈子不弹——那是把功能漏掉。
            yield return TurnTo(-88f, 0f, 0.9f);
            yield return WalkTo(new Vector3(-4.62f, 0f, 0.30f), 2.2f);
            yield return LookAt(new Vector3(-5.82f, 1.90f, 0.30f), 0.8f);

            // 展点卡单独演一次：放闸，走近就弹出，再收闸。
            // 这一段不挂字幕：卡片本身就是画面，再加一行字会两边打架。
            InfoPanel.Suppressed = false;
            InfoPanel.HideAll();
            yield return Wait(2.2f);
            InfoPanel.Suppressed = true;
            InfoPanel.HideAll();

            // 退后半米才看得全导览图；卡片已经收回，不会再挡
            yield return WalkTo(new Vector3(-3.20f, 0f, 0.30f), 1.4f);
            yield return LookAt(new Vector3(-5.82f, 1.95f, 0.30f), 0.6f);
            yield return Subtitles("入馆导览 · 全馆动线与分区", "Orientation board: the whole route in one view", 2.0f);

            // 回厅心朝北：语言一改，匾上的字当场换。
            // 站在导览图前切语言是看不出变化的——那张图上的字在 2 m 外只有几像素。
            yield return TurnTo(0f, 0f, 0.9f);
            yield return WalkTo(new Vector3(0f, 0f, 0.60f), 2.2f);
            yield return LookAt(new Vector3(0f, 2.62f, 4.9f), 0.9f);
            yield return Subtitles("语言 · 中文 / English / 双语", "Language: Chinese / English / both", 1.8f);
            LanguageDirector.Instance.Set(LanguageMode.Chinese);
            yield return Wait(2.0f);
            LanguageDirector.Instance.Set(LanguageMode.Both);
            yield return Wait(1.8f);
            LanguageDirector.Instance.Set(LanguageMode.English);
            yield return Wait(1.6f);

            // 俯视地图：动线的全貌
            yield return Subtitles("地图 · 俯视全馆，标出当前位置", "Map — overhead plan", 1.8f);
            var map = FindActive<MapPanel>();
            if (map != null)
            {
                map.Toggle();
                yield return Wait(2.8f);
                map.Toggle();
                yield return Wait(0.5f);
            }

            // 手机：此行为空，收藏在展厅里做
            yield return Subtitles("手机 · 收藏的器物都在这里", "Phone — your collected pieces", 1.8f);
            var phone = FindActive<PhonePanel>();
            if (phone != null)
            {
                phone.Toggle();
                yield return Wait(2.4f);
                phone.Toggle();
                yield return Wait(0.6f);
            }

            yield return TurnTo(0f, -4f, 0.7f);
            yield return WalkTo(new Vector3(0f, 0f, 2.6f), 2.4f);
        }

        // ======= 山厅 =======

        IEnumerator Seg02Mountain()
        {
            rig.position = new Vector3(0f, 0f, 9.6f);
            SetYawPitch(0f, 0f);
            yield return Wait(0.6f);

            yield return Subtitles("山厅 · 客家土楼与蓝衫", "Mountain Hall — tulou and indigo", 2.0f);

            // 走近土楼（厅心 z=15，模型半径 1.74）
            yield return WalkTo(new Vector3(0f, 0f, 11.6f), 2.4f);
            yield return LookAt(new Vector3(0f, 0.82f, 15f), 0.8f);
            yield return Wait(1.4f);
            yield return Subtitles("土楼剖面 · 直径 3.1 m，通高 1.44 m", "Cutaway tulou: 3.1 m across, 1.44 m tall", 2.2f);

            // 绕东半圈看背面的墙与瓦。北侧两台展位在 (±3.37, 17.83)、东台在 (4.40, 15)，
            // 走半径 2.8~3.0 的环道——土楼(1.74)与展台外沿(3.9)之间那 2.1 m 的中线。
            yield return WalkPath(new[]
            {
                new Vector3(1.55f, 0f, 12.50f),
                new Vector3(2.75f, 0f, 14.20f),
                new Vector3(2.55f, 0f, 15.95f),
                new Vector3(1.45f, 0f, 17.00f),
                new Vector3(0f, 0f, 17.45f),
            }, 6.4f);
            yield return LookAt(new Vector3(0f, 0.90f, 15f), 0.9f);
            yield return Wait(1.2f);
            yield return Subtitles("夯土墙层层收分，墙脚干砌卵石", "Rammed earth tapering to a cobble base", 2.0f);

            // 蓝衫：展台 (-3.37, 17.83) 铭牌朝厅心。观众站到它朝厅心一侧 1.85 m，
            // 不能绕到台子背面隔着玻璃拍。
            yield return WalkTo(new Vector3(-1.95f, 0f, 16.64f), 2.0f);
            yield return LookAt(new Vector3(-3.37f, 1.24f, 17.83f), 0.8f);
            yield return Subtitles("检视 · 拿起、翻转、缩放", "Inspect — pick up, turn, scale", 1.8f);

            var shirt = FindInspectable("Artifact_IndigoShirt");
            if (shirt != null)
            {
                // 蓝衫接近 1 m 高，默认 0.35 m 的观察位会把画面全糊住
                shirt.SetInspectView(0.95f);
                yield return HandRaise(true);
                yield return Wait(0.2f);
                shirt.BeginInspect();
                yield return Wait(0.7f);
                shirt.SetInspectScale(0.72f);
                yield return null;

                // 在手里转：左右一圈、上下一点
                for (int i = 0; i < 20; i++)
                {
                    shirt.RotateInspect(6.5f, 0f);
                    yield return null;
                }
                yield return Wait(0.4f);
                for (int i = 0; i < 8; i++)
                {
                    shirt.RotateInspect(0f, 3.0f);
                    yield return null;
                }

                // 放大看细节
                for (int i = 0; i < 16; i++)
                {
                    shirt.SetInspectScale(Mathf.Lerp(1f, 1.65f, (i + 1) / 16f));
                    yield return null;
                }
                yield return Wait(1.2f);
                yield return Subtitles("右侧铭牌：名称 / 年代 / 地域 / 讲解", "Label: name, period, region, note", 1.8f);
                yield return Wait(0.8f);

                for (int i = 0; i < 12; i++)
                {
                    shirt.SetInspectScale(Mathf.Lerp(1.65f, 1f, (i + 1) / 12f));
                    yield return null;
                }

                shirt.EndInspect();
                yield return Wait(0.9f);
                yield return HandRaise(false);
            }

            // 擂茶钵：展台 (3.37, 17.83)，同样站朝厅心一侧。直线穿过去会撞土楼，
            // 沿北侧绕：两个途经点到厅心 2.9 m，到两侧展台各留 2.4 m。
            yield return WalkPath(new[]
            {
                new Vector3(-0.95f, 0f, 17.78f),
                new Vector3(0.95f, 0f, 17.78f),
                new Vector3(1.95f, 0f, 16.64f),
            }, 3.8f);
            yield return LookAt(new Vector3(3.37f, 1.20f, 17.83f), 0.9f);
            yield return Subtitles("摇转 · 杵转两圈，钵里长出茶糊", "Grind — paste rises as you turn", 2.0f);

            var pestle = FindCrank("Pestle");
            if (pestle != null)
            {
                yield return HandRaise(true);
                for (int i = 0; i < 8; i++)
                {
                    pestle.TurnStep(38f);
                    yield return Wait(0.22f);
                }
                yield return Wait(1.3f);
                yield return HandRaise(false);
            }
        }

        // ======= 茶厅 =======

        IEnumerator Seg03Tea()
        {
            // 接 02 段末尾：擂茶钵前朝厅心那一侧
            rig.position = new Vector3(1.95f, 0f, 16.64f);
            SetYawPitch(180f, 0f);
            yield return Wait(0.4f);

            // 出门沿中轴进茶厅：先回到北门中线，再走甬道
            yield return WalkPath(new[]
            {
                new Vector3(0.85f, 0f, 19.20f),
                new Vector3(0.20f, 0f, 21.20f),
                new Vector3(0.40f, 0f, 22.20f),
            }, 4.2f);

            // 走廊挂画
            yield return TurnTo(82f, 0f, 1.1f);
            yield return Wait(1.6f);
            yield return Subtitles("走廊挂画 · 八幅纸本画，走近可读", "Corridor paintings: eight paper works", 2.0f);
            yield return TurnTo(0f, 0f, 0.9f);

            yield return WalkTo(new Vector3(0f, 0f, 26.4f), 2.4f);
            yield return Subtitles("茶厅 · 炭焙火气与一束顶光", "Tea Hall — firing and a shaft of light", 2.0f);
            yield return LookAt(new Vector3(0f, 2.4f, 36.6f), 1.1f);
            yield return Wait(1.6f);
            yield return TurnTo(0f, -6f, 0.8f);

            // 焙茶摇转：展台 (-2.58, 28.96)，铭牌斜朝通道。站到它朝东南那一面 1.75 m，
            // 人在通道里，不绕到台子后面。
            yield return WalkTo(new Vector3(-1.34f, 0f, 27.72f), 1.6f);
            yield return LookAt(new Vector3(-2.58f, 1.15f, 28.96f), 0.8f);
            yield return Subtitles("摇转 · 焙笼鼓风，火气上来", "Turn: the roaster draws its fire", 1.8f);

            var roaster = FindCrank("Artifact_TeaRoaster");
            if (roaster != null)
            {
                yield return HandRaise(true);
                for (int i = 0; i < 6; i++)
                {
                    roaster.TurnStep(42f);
                    yield return Wait(0.2f);
                }
                yield return Wait(1.0f);
                yield return HandRaise(false);
            }

            // 建盏：展台 (-2.58, 34.00)。先退到通道中线再走，不在展柜边贴着擦过去；
            // 到了再斜一步站到正面 1.75 m。
            yield return WalkPath(new[]
            {
                new Vector3(-0.60f, 0f, 29.80f),
                new Vector3(-0.60f, 0f, 31.90f),
                new Vector3(-1.34f, 0f, 32.76f),
            }, 4.2f);
            yield return LookAt(new Vector3(-2.58f, 1.14f, 34.00f), 0.9f);
            yield return Subtitles("检视 · 小件放大到 1.8 倍看兔毫", "Inspect — zoom to 1.8x", 1.8f);

            var bowl = FindInspectable("Artifact_JianBowl");
            if (bowl != null)
            {
                // 口径 17 cm 的小盏，摆近一点才看得清兔毫
                bowl.SetInspectView(0.45f, -0.02f);
                yield return HandRaise(true);
                bowl.BeginInspect();
                yield return Wait(0.7f);
                for (int i = 0; i < 18; i++)
                {
                    bowl.RotateInspect(5.5f, 1.2f);
                    yield return null;
                }
                for (int i = 0; i < 14; i++)
                {
                    bowl.SetInspectScale(Mathf.Lerp(1f, 1.8f, (i + 1) / 14f));
                    yield return null;
                }
                yield return Wait(1.6f);
                bowl.EndInspect();
                yield return Wait(0.8f);
                yield return HandRaise(false);
            }
        }

        // ======= 厝厅 =======

        IEnumerator Seg04Court()
        {
            // 接 03 段末尾：建盏前朝通道那一侧
            rig.position = new Vector3(-1.34f, 0f, 32.76f);
            SetYawPitch(0f, 0f);
            yield return Wait(0.4f);

            // 回中轴出北门，沿甬道进厝厅，一直走到天井前的站位
            yield return WalkTo(new Vector3(0f, 0f, 37.0f), 2.9f);
            yield return TurnTo(0f, 0f, 0.5f);
            yield return WalkTo(new Vector3(0f, 0f, 44.0f), 4.4f);
            yield return WalkTo(new Vector3(0f, 0f, 49.4f), 3.4f);

            yield return Subtitles("厝厅 · 红砖白石，抬头是天井", "Minnan Hall — look up to the skywell", 2.0f);
            yield return LookAt(new Vector3(0f, 5.4f, 53.0f), 1.2f);
            yield return Wait(2.0f);
            yield return TurnTo(0f, 0f, 1.0f);

            // 燕尾脊：展台 (-3.744, 48.68)，站朝厅心一侧 1.95 m，人在通道这一边
            yield return WalkTo(new Vector3(-2.47f, 0f, 50.15f), 2.0f);
            yield return LookAt(new Vector3(-3.744f, 1.32f, 48.68f), 0.8f);
            yield return Subtitles("燕尾脊 · 闽南屋顶起翘的脊头", "Swallowtail ridge", 1.8f);
            var ridge = FindInspectable("Artifact_SwallowRidge");
            if (ridge != null)
            {
                // 1.3 m 宽的脊件，退到 1.15 m 才装得下
                ridge.SetInspectView(1.15f, -0.06f);
                yield return HandRaise(true);
                ridge.BeginInspect();
                yield return Wait(0.7f);
                ridge.SetInspectScale(0.74f);
                yield return null;
                for (int i = 0; i < 16; i++)
                {
                    ridge.RotateInspect(-5.0f, 1.5f);
                    yield return null;
                }
                yield return Wait(0.9f);
                ridge.EndInspect();
                yield return Wait(0.7f);
                yield return HandRaise(false);
            }

            // 红砖：展台 (3.744, 48.68)，横穿中轴到对面同距离站位
            yield return WalkTo(new Vector3(2.47f, 0f, 50.15f), 3.2f);
            yield return LookAt(new Vector3(3.744f, 1.16f, 48.68f), 0.8f);
            yield return Wait(1.4f);
            yield return Subtitles("烟炙红砖 · 砖面经烟熏出深浅", "Smoke-fired red brick", 1.8f);
            yield return Wait(1.0f);
        }

        // ======= 海厅 =======

        IEnumerator Seg05Sea()
        {
            // 接 04 段末尾：红砖台前朝厅心那一侧
            rig.position = new Vector3(2.47f, 0f, 50.15f);
            SetYawPitch(90f, 0f);
            yield return Wait(0.4f);

            // 从通道里折向东门，沿东廊走到海厅（不再贴着展柜背面起手）
            yield return WalkPath(new[]
            {
                new Vector3(5.20f, 0f, 52.60f),
                new Vector3(8.20f, 0f, 53.00f),
                new Vector3(14.00f, 0f, 53.00f),
                new Vector3(20.60f, 0f, 53.00f),
            }, 11.5f);

            yield return Subtitles("海厅 · 向海而生", "Sea Hall: built to face the strait", 1.8f);
            // 福船：船台 (30, 57.3)，从厅西南侧 4.4 m 外看船身与桅帆
            yield return WalkTo(new Vector3(27.30f, 0f, 53.80f), 4.6f);
            yield return LookAt(new Vector3(30f, 1.25f, 57.3f), 1.0f);
            yield return Wait(1.8f);
            yield return Subtitles("福船 · 水密隔舱，十二帆位", "Fuchuan — watertight bulkheads", 2.0f);

            // 妈祖：展台 (33.6, 50.6)，铭牌朝西，走到台子正西 1.95 m 看正面
            yield return WalkTo(new Vector3(31.65f, 0f, 50.60f), 4.2f);
            yield return LookAt(new Vector3(33.6f, 1.40f, 50.6f), 0.9f);
            yield return Wait(1.6f);
            yield return Subtitles("妈祖像 · 出海人的第一炷香", "Mazu: the first incense before a voyage", 1.6f);

            // 水位手轮：从妈祖台前绕过展台北侧（离柜 1.5 m），沿船台东侧的窄道走到轮前 2 m
            yield return WalkPath(new[]
            {
                new Vector3(31.30f, 0f, 52.20f),
                new Vector3(32.40f, 0f, 55.20f),
                new Vector3(33.35f, 0f, 57.55f),
            }, 5.4f);
            yield return LookAt(new Vector3(33.55f, 1.40f, 59.6f), 0.9f);
            yield return Subtitles("改变环境 · 转手轮，全馆水位跟着退", "Turn the wheel — the tide recedes", 2.2f);

            var wheel = FindCrank("Wheel");
            if (wheel != null)
            {
                yield return HandRaise(true);
                for (int i = 0; i < 10; i++)
                {
                    wheel.TurnStep(46f);
                    yield return Wait(0.18f);
                }
                yield return Wait(1.6f);

                // 停在退尽处看一眼：雾、水面、气泡都该没了
                yield return LookAt(new Vector3(30f, 0.6f, 54.0f), 1.0f);
                yield return Wait(1.4f);
                yield return Subtitles("退尽 · 水面退去，墙上留水痕", "Low tide: the water leaves a mark on the wall", 1.8f);

                // 往回转让水回升，验证因果是双向的
                yield return LookAt(new Vector3(33.55f, 1.40f, 59.6f), 0.9f);
                for (int i = 0; i < 5; i++)
                {
                    wheel.TurnStep(-46f);
                    yield return Wait(0.22f);
                }
                yield return Wait(1.2f);
                yield return Subtitles("往回转 · 水位原路回升", "Turn back — the water returns", 1.8f);
                yield return HandRaise(false);
            }

            // 北面开口看海
            yield return LookAt(new Vector3(30f, 1.7f, 66f), 1.2f);
            yield return Wait(1.6f);
        }

        // ======= 尾厅 =======

        IEnumerator Seg06Finale()
        {
            // 接 05 段末尾：水位手轮前
            rig.position = new Vector3(33.35f, 0f, 57.55f);
            SetYawPitch(180f, 0f);
            yield return Wait(0.4f);

            yield return WalkPath(new[]
            {
                new Vector3(30.4f, 0f, 51.0f),
                new Vector3(30.0f, 0f, 44.5f),
                new Vector3(30.0f, 0f, 40.0f),
                new Vector3(30.0f, 0f, 36.6f),
            }, 5.4f);

            yield return Subtitles("尾厅 · 把一路看到的收成一句话", "Finale Hall: one line to close the route", 2.0f);
            yield return LookAt(new Vector3(30f, 1.55f, 41f), 1.0f);
            yield return Wait(2.0f);

            // 回顾墙
            yield return TurnTo(90f, 0f, 1.2f);
            yield return Wait(1.6f);
            yield return Subtitles("回顾墙 · 一路的器与话", "Recap wall", 1.8f);

            yield return TurnTo(0f, 0f, 1.0f);
            yield return Wait(1.2f);
        }

        // ======= 寄售店 =======

        IEnumerator Seg07Shop()
        {
            rig.position = new Vector3(32.9f, 0f, 35.2f);
            SetYawPitch(90f, 0f);
            yield return Wait(0.6f);

            yield return Subtitles("寄售店 · 选择在这里发生，不在展厅", "Shop — choosing happens here", 2.0f);

            // 退到 2 m 外看整架：上一版站在 1.2 m，隔板当面糊住整个画面，
            // 商品反倒成了角落里的几个小点，抬头低头都是板。
            yield return WalkTo(new Vector3(34.15f, 0f, 35.2f), 2.9f);
            yield return LookAt(new Vector3(36.05f, 1.05f, 35.2f), 0.9f);
            yield return Wait(1.2f);
            yield return Subtitles("五件文创 · 价签就在货架上", "Five pieces, each with a price tag", 1.8f);

            var basket = FindObjectOfType<ShoppingBasket>(true);
            var items = FindObjectsOfType<ShopItem>(true);

            // 挑三件：看向商品 → 抬手 → 收进篮子。
            // 不逐件挪步：三件只差 0.8 m，走一步就得把镜头掰到行进方向再掰回来，
            // 剪出来是一串左右甩头。站定一处，转头看，反而像人在挑东西。
            // 走 CollectForDemo，不是 PlaceInBasket：后者只把物体挪进篮子，
            // 不登记进清单，件数与合计会一直是 0（上一版就栽在这里，
            // 结算面板写着"篮子 0 件 · 合计 ¥0"，等于整段演示是空的）。
            string[] picks = { "福船模型", "漆线雕小盘", "蓝衫书签" };
            foreach (var name in picks)
            {
                var item = Array.Find(items, x => x.displayName == name);
                if (item == null)
                {
                    Debug.LogWarning($"[DemoFilm] 货架上没有 {name}");
                    continue;
                }

                yield return LookAt(item.transform.position + new Vector3(0f, 0.05f, 0f), 0.7f);
                yield return HandRaise(true);
                yield return Wait(0.35f);

                if (basket == null || !basket.CollectForDemo(item))
                {
                    Debug.LogWarning($"[DemoFilm] {name} 没能收进篮子");
                }

                yield return Wait(0.9f);
                yield return HandRaise(false);
                yield return Wait(0.15f);
            }

            if (basket != null)
            {
                yield return Subtitles($"篮子 · {basket.Count} 件，合计 ¥{basket.Total:F0}",
                    $"Basket — {basket.Count} items, ¥{basket.Total:F0}", 2.0f);
            }

            // 结算台：面板上的件数与合计就是篮子的实时数据，不看这里等于没验证。
            // 站到柜台正北 1.7 m：上一版从西北斜着看，面板几乎侧对镜头，字全糊成一片。
            yield return WalkPath(new[]
            {
                new Vector3(34.30f, 0f, 33.90f),
                new Vector3(35.60f, 0f, 32.95f),
            }, 2.6f);
            yield return LookAt(new Vector3(36.0f, 1.42f, 30.70f), 0.9f);
            yield return HandRaise(true);
            yield return Wait(0.6f);

            var counter = FindObjectOfType<CheckoutCounter>(true);
            if (counter != null)
            {
                float paid = basket != null ? basket.Total : 0f;
                counter.Checkout();
                yield return Wait(2.2f);
                yield return Subtitles($"结账 ¥{paid:F0} · 商品自动归架",
                    $"Checkout ¥{paid:F0} — everything back on the shelf", 2.2f);
            }
            else
            {
                yield return Wait(2.2f);
            }

            yield return HandRaise(false);
            yield return Wait(0.8f);
        }

        // ======= 收尾 =======

        IEnumerator Seg08Closing()
        {
            rig.position = new Vector3(35.2f, 0f, 32.9f);
            SetYawPitch(180f, 0f);

            // 手机里那叠收藏是静态数据，而分段录制是一段一个进程，
            // 前面几段点过的收藏带不过来——不补种子，收尾一掏手机就是"还没有收藏"。
            // 补的这五件就是片子里真看过的那几件，和 S7 的 CollectForDemo 同一类东西。
            SeedFavorites("Artifact_IndigoShirt", "Artifact_JianBowl", "Artifact_SwallowRidge",
                "Artifact_MazuStatue", "Artifact_FishingNet");

            yield return Wait(0.4f);
            yield return Subtitles("出馆 · 沿原路回到门斗", "Leaving — back to the exit anteroom", 1.6f);

            // 出店门沿尾厅南墙走到南门（门洞在 x=30），再拐进门斗。
            // 门斗只有 4×4，传送牌贴在东墙 (31.83)，站到它西侧 1.3 m 才读得清。
            yield return WalkPath(new[]
            {
                new Vector3(33.8f, 0f, 31.6f),
                new Vector3(30.4f, 0f, 30.0f),
                new Vector3(30.0f, 0f, 26.8f),
                new Vector3(30.45f, 0f, 23.7f),
            }, 4.4f);
            yield return LookAt(new Vector3(31.83f, 1.15f, 23.28f), 0.8f);
            yield return Wait(0.8f);

            // 传送：回到门厅。
            // 上一版在寄售店里就把后面的开关、日夜全演了——开关在门厅西墙，
            // 隔了四十多米，画面里只有一片墙莫名变暗，观众看不出是开关在起作用。
            // 收尾整段挪回门厅，开关、日夜、手机都在原地演，因果才连得上。
            yield return Subtitles("传送点 · 一步回到门厅", "Teleport — one step back to the entrance", 1.5f);
            yield return HandRaise(true);
            yield return Wait(0.4f);

            var tp = FindObjectOfType<TeleportHome>(true);
            if (tp != null)
            {
                tp.Teleport();
                yield return Wait(0.5f);
                SetYawPitch(0f, 0f);   // 落点朝向由分镜接管，别和传送里扳的朝向打架
                yield return Wait(0.8f);
            }
            yield return HandRaise(false);

            // 门厅西墙的灯光总开关：开关本体要在画面里，明暗变化才是"按下去了"
            yield return TurnTo(-88f, 0f, 0.8f);
            yield return WalkTo(new Vector3(-4.45f, 0f, -1.80f), 2.0f);
            yield return LookAt(new Vector3(-5.84f, 1.35f, -1.80f), 0.7f);
            yield return Wait(0.5f);
            yield return Subtitles("灯光 · 一处总开关管全场", "One master switch for the whole hall", 1.5f);

            var ls = FindObjectOfType<LightSwitch>(true);
            if (ls != null)
            {
                ls.Set(false);
                yield return Wait(1.9f);
                ls.Set(true);
                yield return Wait(1.1f);
            }

            // 日夜：退到厅心，匾与地面同时在画面里
            yield return TurnTo(0f, 0f, 0.8f);
            yield return WalkTo(new Vector3(-2.2f, 0f, 0.6f), 1.8f);
            yield return LookAt(new Vector3(0f, 2.55f, 4.9f), 0.8f);
            yield return Subtitles("环境 · 日与夜两套光", "Day and night: two lighting states", 1.5f);

            var amb = FindObjectOfType<AmbienceSwitcher>(true);
            if (amb != null)
            {
                amb.Toggle();
                yield return Wait(2.2f);
                amb.Toggle();
                yield return Wait(1.0f);
            }

            // 手机：这一趟收藏的器物，方向键翻页
            yield return Subtitles("手机 · 这一趟收藏的器物", "Phone — everything you collected", 1.8f);
            var phone = FindActive<PhonePanel>();
            if (phone != null)
            {
                phone.Toggle();
                yield return Wait(1.3f);
                phone.Step(1);
                yield return Wait(1.2f);
                phone.Step(1);
                yield return Wait(1.2f);
                phone.Toggle();
                yield return Wait(0.5f);
            }

            yield return Subtitles("山海八闽民俗馆 · 由山入海", "From the mountains to the sea", 2.2f);
        }

        // ---------- 找对象 ----------

        /// <summary>
        /// 只在激活的层级里找组件。
        ///
        /// 场景里躺着两套 rig（桌面 PlayerPreview 与头显 XR Origin），各挂一份手机、地图。
        /// FindObjectOfType(..., true) 会连未激活那套一起返回，先拿到谁看运气：
        /// 拿到未激活那套时它的 Awake 从没跑过，界面根本没建出来，一调用就 NRE。
        /// </summary>
        static T FindActive<T>() where T : Component
        {
            foreach (var c in FindObjectsOfType<T>(true))
            {
                if (c.gameObject.activeInHierarchy)
                {
                    return c;
                }
            }

            return null;
        }

        static Inspectable FindInspectable(string name)
        {
            foreach (var c in FindObjectsOfType<Inspectable>(true))
            {
                if (c.name == name)
                {
                    return c;
                }
            }
            Debug.LogWarning($"[DemoFilm] 没找到 Inspectable {name}");
            return null;
        }

        static HandCrank FindCrank(string name)
        {
            foreach (var c in FindObjectsOfType<HandCrank>(true))
            {
                if (c.name == name)
                {
                    return c;
                }
            }
            Debug.LogWarning($"[DemoFilm] 没找到 HandCrank {name}");
            return null;
        }

        /// <summary>
        /// 演示驱动：把几件器物直接记进收藏夹。
        ///
        /// 分段录制时每段是一个新进程，Favorites 是静态类，进程一退就空了；
        /// 而 08 段要演"手机里这一趟看过的东西"，不补就是空列表。
        /// 传的是场景里的物体名（Artifact_xxx），不是器物中文名——
        /// Inspectable 组件的 name 就是物体名，中文名在 info 里。
        /// </summary>
        static void SeedFavorites(params string[] names)
        {
            foreach (var n in names)
            {
                var c = FindInspectable(n);
                if (c == null || c.Info == null)
                {
                    continue;
                }

                if (!Favorites.Contains(c.Info))
                {
                    Favorites.Toggle(c.Info);
                }
            }
        }

        // ---------- 机位原语 ----------

        IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                ApplyPose();
                yield return null;
            }
        }

        /// <summary>平滑走直线。y 恒为 0，靠 CharacterController 之外直接设位置——分镜不该被地面碰撞卡住。</summary>
        IEnumerator WalkTo(Vector3 target, float duration)
        {
            Vector3 from = rig.position;
            float fromYaw = curYaw;

            // 走路时人朝行进方向看
            Vector3 d = target - from;
            float moveYaw = d.sqrMagnitude > 0.0004f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : fromYaw;
            float deltaYaw = Mathf.DeltaAngle(fromYaw, moveYaw);

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.05f, duration);
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

                rig.position = Vector3.Lerp(from, target, e);
                wantYaw = fromYaw + deltaYaw * e;
                wantPitch = Mathf.Lerp(wantPitch, 0f, Mathf.Clamp01(t * 3f));
                ApplyPose();
                yield return null;
            }

            rig.position = target;
            wantYaw = moveYaw + Mathf.DeltaAngle(moveYaw, fromYaw) * 0f;
            ApplyPose();
        }

        /// <summary>沿折线走，段间自动切朝向，整体匀速。</summary>
        IEnumerator WalkPath(Vector3[] points, float duration)
        {
            float total = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                total += Vector3.Distance(i == 0 ? rig.position : points[i - 1], points[i]);
            }
            if (total < 0.001f)
            {
                yield break;
            }

            float speed = total / Mathf.Max(0.05f, duration);
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 from = rig.position;
                float len = Vector3.Distance(from, points[i]);
                if (len < 0.02f)
                {
                    continue;
                }
                yield return WalkTo(points[i], len / speed);
            }
        }

        IEnumerator TurnTo(float yaw, float pitch, float duration)
        {
            float fromYaw = curYaw;
            float fromPitch = curPitch;
            float dYaw = Mathf.DeltaAngle(fromYaw, yaw);
            float t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.05f, duration);
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                wantYaw = fromYaw + dYaw * e;
                wantPitch = Mathf.Lerp(fromPitch, pitch, e);
                ApplyPose();
                yield return null;
            }

            wantYaw = yaw;
            wantPitch = pitch;
            ApplyPose();
        }

        IEnumerator LookAt(Vector3 worldPoint, float duration)
        {
            Vector3 eye = rig.position + new Vector3(0f, EyeHeight, 0f);
            Vector3 d = worldPoint - eye;

            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(pitch, -80f, 80f);

            yield return TurnTo(yaw, pitch, duration);
        }

        const float EyeHeight = 1.6f;

        void SetYawPitch(float yaw, float pitch)
        {
            wantYaw = curYaw = yaw;
            wantPitch = curPitch = pitch;
            ApplyPose();
        }

        /// <summary>
        /// 只设姿态，不带时间推进：分镜每帧都在推进，姿态必须每帧落到物体上，
        /// 否则 captureFramerate 下会出现"数值变了但没渲染"的一帧。
        /// </summary>
        void ApplyPose()
        {
            if (rig == null || head == null)
            {
                return;
            }

            // 平滑跟随：直接赋值在快速转身时会一段一段顿
            curYaw = Mathf.LerpAngle(curYaw, wantYaw, 0.5f);
            curPitch = Mathf.LerpAngle(curPitch, wantPitch, 0.5f);

            rig.rotation = Quaternion.Euler(0f, curYaw, 0f);

            // 呼吸：站着不动时画面不能是死的。上下 4 mm，很轻，但一眼能看出是人在戴着头显。
            float breath = Mathf.Sin(Time.time * 1.9f) * 0.004f
                         + Mathf.Sin(Time.time * 0.7f + 1.3f) * 0.002f;
            head.localPosition = new Vector3(0f, EyeHeight + breath, 0f);
            head.localRotation = Quaternion.Euler(curPitch, 0f, 0f);

            // 射线终点跟着头转，每帧都要重算——只在抬手那一下算，
            // 镜头一转线就指到画面外去了（上一版正是这样）
            if (ray != null && ray.enabled)
            {
                UpdateRay();
            }
        }

        // ---------- 字幕 ----------
        void BuildSubtitle()
        {
            var root = new GameObject("FilmSubtitle");
            root.transform.SetParent(head, false);
            root.transform.localPosition = new Vector3(0f, -0.300f, 0.80f);
            root.transform.localRotation = Quaternion.identity;
            subRoot = root.transform;

            // 英文主行在上，中文副行在下；每行都带一个深色描边副本。
            // 不用半透明底条：Quad 走 Sprites/Default，颜色在离屏渲染里不按预期混合，
            // 出来是一块比背景还亮的浅灰，白字压上去等于没字。
            // 描边用两个 TextMesh 就够了——深色那份往右下偏 1.6 mm、往远 1 mm，
            // 先渲染，正文盖在上面，浅色地砖上也读得清。
            subEnShadow = MakeTextMesh(root.transform, "EnShadow", 64, 0.0062f,
                new Color(0.02f, 0.02f, 0.03f, 0.92f), new Vector3(0.0016f, 0.0244f, 0.0012f));
            subEn = MakeTextMesh(root.transform, "En", 64, 0.0062f,
                new Color(0.98f, 0.96f, 0.92f), new Vector3(0f, 0.026f, -0.0012f));

            subZhShadow = MakeTextMesh(root.transform, "ZhShadow", 52, 0.0042f,
                new Color(0.02f, 0.02f, 0.03f, 0.92f), new Vector3(0.0014f, -0.0356f, 0.0012f));
            subZh = MakeTextMesh(root.transform, "Zh", 52, 0.0042f,
                new Color(0.86f, 0.82f, 0.72f), new Vector3(0f, -0.034f, -0.0012f));

            SetSubtitleAlpha(0f);
        }

        TextMesh MakeTextMesh(Transform parent, string name, int fontSize, float charSize,
            Color color, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            // TextMesh 的字面朝 -Z，相机也在 -Z 侧，identity 就是正字。
            // 转 180 度反而翻到背面，渲染出来是镜像（试过）。
            go.transform.localRotation = Quaternion.identity;

            var tm = go.AddComponent<TextMesh>();
            tm.font = UiFont.Resolve(fontSize);
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.richText = false;
            tm.text = "";

            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = tm.font.material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return tm;
        }

        void SetSubtitleAlpha(float a)
        {
            subAlpha = Mathf.Clamp01(a);

            Tint(subEn, subAlpha);
            Tint(subZh, subAlpha * 0.92f);
            Tint(subEnShadow, subAlpha * 0.92f);
            Tint(subZhShadow, subAlpha * 0.92f);
        }

        static void Tint(TextMesh tm, float a)
        {
            if (tm == null)
            {
                return;
            }
            var c = tm.color;
            c.a = a;
            tm.color = c;
        }

        /// <summary>显示一条字幕并停留。英文作主行，中文作副行——片子面向英文评审。</summary>
        IEnumerator Subtitles(string zh, string en, float hold)
        {
            if (subEn == null)
            {
                yield return Wait(hold);
                yield break;
            }

            subEn.text = en ?? "";
            subEnShadow.text = subEn.text;

            // 全英文版不要中文副行；纯画面版根本不进这里（subEn 为空时上面已短路）
            string zhLine = subMode == "en" ? "" : (zh ?? "");
            subZh.text = zhLine;
            subZhShadow.text = zhLine;

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.25f;
                SetSubtitleAlpha(t);
                yield return null;
            }
            SetSubtitleAlpha(1f);

            float rest = hold - 0.25f;
            while (rest > 0f)
            {
                rest -= Time.deltaTime;
                yield return null;
            }

            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.35f;
                SetSubtitleAlpha(1f - t);
                yield return null;
            }
            SetSubtitleAlpha(0f);
        }

        // ---------- 演示手 ----------

        void BuildHand()
        {
            handRoot = new GameObject("DemoHand");
            handRoot.transform.SetParent(head, false);
            handRoot.transform.localPosition = new Vector3(0.255f, -0.44f, 0.40f);
            handRoot.transform.localRotation = Quaternion.Euler(16f, -14f, 0f);

            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(handRoot.transform, false);
            handPivot = pivot;

            // 手柄实体挂在 Shape 下，单独缩放：射线是 pivot 的子物体，
            // 直接缩 pivot 会把线宽一起缩掉，1 像素的线在 1080p 里等于消失。
            var shape = new GameObject("Shape").transform;
            shape.SetParent(pivot, false);
            shape.localScale = Vector3.one * 0.70f;   // 上一版按真实手柄尺寸做，出画太大，像贴在地上的黑块

            var mat = new Material(Shader.Find("Standard"))
            {
                name = "M_DemoHand",
                color = new Color(0.13f, 0.14f, 0.16f),
            };
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Glossiness", 0.55f);

            // 握把
            var grip = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            grip.name = "Grip";
            Destroy(grip.GetComponent<Collider>());
            grip.transform.SetParent(shape, false);
            grip.transform.localPosition = new Vector3(0f, -0.012f, 0.03f);
            grip.transform.localRotation = Quaternion.Euler(74f, 0f, 0f);
            grip.transform.localScale = new Vector3(0.030f, 0.052f, 0.030f);
            grip.GetComponent<Renderer>().sharedMaterial = mat;

            // 追踪环：压扁的圆盘，是 Quest 手柄最强的识别特征
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Ring";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(shape, false);
            ring.transform.localPosition = new Vector3(0f, 0.028f, -0.052f);
            ring.transform.localRotation = Quaternion.Euler(0f, 0f, 74f);
            ring.transform.localScale = new Vector3(0.058f, 0.004f, 0.058f);
            ring.GetComponent<Renderer>().sharedMaterial = mat;

            // 食指：抓握时弯
            var finger = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            finger.name = "Finger";
            Destroy(finger.GetComponent<Collider>());
            finger.transform.SetParent(shape, false);
            finger.transform.localPosition = new Vector3(0.004f, 0.026f, 0.028f);
            finger.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            finger.transform.localScale = new Vector3(0.011f, 0.026f, 0.011f);
            finger.GetComponent<Renderer>().sharedMaterial = mat;

            // 指向射线
            var rayGo = new GameObject("Ray");
            rayGo.transform.SetParent(pivot, false);
            ray = rayGo.AddComponent<LineRenderer>();
            ray.positionCount = 2;
            ray.useWorldSpace = true;
            ray.startWidth = 0.0035f;
            ray.endWidth = 0.0012f;
            ray.numCapVertices = 2;
            ray.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ray.receiveShadows = false;

            var rayMat = new Material(Shader.Find("Sprites/Default"))
            {
                name = "M_DemoRay",
            };
            rayMat.color = new Color(0.70f, 0.88f, 1f, 0.62f);
            ray.material = rayMat;
            ray.enabled = false;

            handRoot.SetActive(false);
        }

        /// <summary>抬手/收手。收手是藏到画面外，不是关掉——关掉会有硬切。</summary>
        IEnumerator HandRaise(bool up)
        {
            if (handRoot == null)
            {
                yield break;
            }

            if (up)
            {
                handRoot.SetActive(true);
            }

            Vector3 from = handRoot.transform.localPosition;
            Vector3 to = up ? new Vector3(0.225f, -0.215f, 0.42f) : new Vector3(0.255f, -0.50f, 0.40f);

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.30f;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                handRoot.transform.localPosition = Vector3.Lerp(from, to, e);
                yield return null;
            }

            handRoot.transform.localPosition = to;

            if (up)
            {
                // 抬手时开射线；终点每帧由 UpdateRay 按注视方向重算
                ray.enabled = true;
                UpdateRay();
            }
            else
            {
                ray.enabled = false;
                handRoot.SetActive(false);
            }
        }

        /// <summary>
        /// 指向射线：从手柄打到眼睛正前方命中的那一点。
        ///
        /// 上一版是抬手时朝前打一条固定长度 2.2 m 的线，看着像一根斜着甩出去的光棍，
        /// 指哪都不断——观众一眼就知道是假的。现在每帧跟着注视点走，指到器物就停在器物上。
        /// </summary>
        void UpdateRay()
        {
            if (ray == null || head == null)
            {
                return;
            }

            Vector3 a = handPivot != null ? handPivot.position : transform.position;
            Vector3 b = head.position + head.forward * 3.2f;

            // 起点前移 0.25 m：射线从头顶出发会落在玩家的 CharacterController 内部，
            // 从胶囊里起射是拿不到命中点的（会得到零长度或穿过去）
            Vector3 origin = head.position + head.forward * 0.25f;

            RaycastHit hit;
            if (Physics.Raycast(origin, head.forward, out hit, 5f, ~0, QueryTriggerInteraction.Ignore))
            {
                b = hit.point;
            }

            ray.SetPosition(0, a);
            ray.SetPosition(1, b);
        }
    }
}
