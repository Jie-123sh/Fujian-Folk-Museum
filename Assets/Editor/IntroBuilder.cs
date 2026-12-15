using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.Core;
using ShanhaiBamin.Exhibits;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 门厅「入馆序」：馆名匾、导览图墙、开馆磬。
    ///
    /// 为什么门厅要做一套介绍而不只放一块地图：
    /// 观众出生在门厅，前 30 秒决定他知不知道"这个馆讲什么、按什么顺序看、
    /// 东西能不能拿"。这三件事分别交给三样东西——
    /// 门楣上的馆名匾（抬头就知道馆名）、西墙的导览图（动线和六厅主题一目了然）、
    /// 开馆磬加灯光渐亮（给"入馆"一个起点，像老宅开门先闻声）。
    ///
    /// 画布全部在构建期生成（Editor 里直接建好），理由同 PlateLabel：
    /// 批处理截图不跑 Awake，等运行时才建的画布在截图里永远是空的。
    /// </summary>
    public static class IntroBuilder
    {
        const string MaterialDir = "Assets/_Project/Materials";
        const string InfoDir = "Assets/_Project/Resources/Exhibits";

        // 导览图的比例：世界 1 m = 图上 2.2 cm。
        // 全馆南北 68 m（门厅南墙 z=-6 到海面 z=62）、东西 54 m（x -10..44），
        // 压成 1.50 m × 1.20 m 的俯视图。
        const float PlanScale = 0.022f;
        const float PlanZ0 = -6f;      // 图左缘对应的世界 z
        const float PlanX0 = -10f;     // 图下缘对应的世界 x
        const float PlanFace = 0.04f;  // 图块凸出背板面的位置
        const float PlanLeft = -0.748f; // 图左缘在板面上的横向位置
        const float PlanBottom = -0.30f;

        // 背板尺寸：U 形要同时表达南北与东西，1.8 米高的老板放不下图，
        // 长高到 2.15 m（图占上半，文字带占下半）。下缘 0.98 m 落在墙裙上沿之上，
        // 整块板不许压到砖面上——压上去像"挂歪了"。
        const float BoardH = 2.15f;
        const float BoardL = 2.70f;

        static Material matPlate;    // 深色底：馆名匾、导览图厅块
        static Material matBoard;    // 浅色底：导览图背板
        static Material matAccent;   // 闽红：当前位置标记
        static Material matPlanSea;  // 导览图上的海
        static Material matConn;     // 导览图上的走廊（比厅块浅一档，图上看得出"连着但不是一个厅"）

        /// <summary>在门厅（z -5..5）里放入馆序三件套。SceneBuilder.Build 末尾调用。</summary>
        public static void BuildAll(Transform museumRoot)
        {
            EnsureMaterials();
            BuildBell(museumRoot);
            BuildTitlePlaque(museumRoot);
            BuildGuideBoard(museumRoot);
            BuildLanguagePlaque(museumRoot);
        }

        static void EnsureMaterials()
        {
            matPlate = LoadSimple("M_Plate", Palette.Hex("#2E2C28"), 0.02f);
            matBoard = LoadSimple("M_Plinth", Palette.Hex("#CFC9BC"), 0.22f);
            matAccent = LoadSimple("M_IntroAccent", Palette.Hex("#97432E"), 0.1f);
            matPlanSea = LoadSimple("M_IntroPlanSea", Palette.Hex("#46687A"), 0.3f);
            matConn = LoadSimple("M_IntroPlanConn", Palette.Hex("#8A8478"), 0.1f);
        }

        static Material LoadSimple(string name, Color color, float gloss)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("ShanhaiBamin/Gallery");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }
                mat = new Material(shader) { name = name };
                if (mat.HasProperty("_Color"))
                {
                    mat.SetColor("_Color", color);
                }
                if (mat.HasProperty("_Glossiness"))
                {
                    mat.SetFloat("_Glossiness", gloss);
                }
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        // ---------- 开馆磬 ----------

        /// <summary>
        /// 三声磬，playOnAwake 一进场就响。不做灯光戏——
        /// 光照只归 LightingDirector 写（那边的脚本里写着这条规矩），
        /// 开场渐亮由它自己的 introFadeSeconds 实现，这里只管声音。
        /// </summary>
        static void BuildBell(Transform museumRoot)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Resources/Audio/z0_bell.ogg");
            if (clip == null)
            {
                Debug.LogWarning("[IntroBuilder] 找不到 z0_bell.ogg，开馆磬未生成");
                return;
            }

            var go = new GameObject("IntroBell");
            go.transform.SetParent(museumRoot, false);
            go.transform.position = new Vector3(0f, 2.2f, 0f);   // 门厅中央上空

            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            // 12/15 换了音色：原来那版低频长尾 + 0.15 的空间混合，进门像敲丧钟。
            // 现在是铜磬一击（1 s 内衰减完），全 2D、音量 0.3，只当「可以进了」的提示音。
            src.playOnAwake = SceneAudioSwitches.IntroBell;
            src.loop = false;
            src.spatialBlend = 0f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 4f;
            src.maxDistance = 22f;
            src.volume = SceneAudioSwitches.IntroBell ? 0.22f : 0f;
        }

        // ---------- 馆名匾 ----------

        /// <summary>
        /// 北墙门楣上方的大字馆名匾。观众出生时面朝北，第一眼就是它；
        /// 离出生点 8 米，正好当"馆的封面"而不是一张要凑近读的通知。
        /// </summary>
        static void BuildTitlePlaque(Transform museumRoot)
        {
            var root = new GameObject("IntroTitlePlaque");
            root.transform.SetParent(museumRoot, false);
            // 北墙厚 0.3，内皮 z=4.85。旧值 4.88 按 6 cm 墙厚算的，整块匾埋进墙体、
            // 正面与墙面共面 z-fight——走动时被墙面深度遮挡，文字忽隐忽没。
            // 板厚 0.06：心放 4.79，板占 4.76..4.82，背面距墙面 3 cm、正面凸出 9 cm。
            root.transform.position = new Vector3(0f, 3.95f, 4.79f);

            Cube("Board", Vector3.zero, new Vector3(5.0f, 0.72f, 0.06f), matPlate, root.transform);

            // 匾面朝南（出生点方向），画布贴在匾面外 1.2 厘米。
            // 画布的可读面在局部 -Z 一侧（UI 网格按"屏幕相机从 -Z 看向 +Z"排顶点），
            // 朝南 readable 就不能再转 180°——转了文字整个镜像，第一版匾就是这么反的。
            var canvas = MakeCanvas(root.transform, "TitleCanvas", new Vector2(5.0f, 0.72f),
                new Vector3(0f, 0f, -0.042f), Quaternion.identity);

            // 字号 430。12/14 曾在 GUI 里被批量改成 300，是误伤：那次同时选了
            // 12 块墙图版的编号底纹，底纹 430 确实顶出板外、该降到 300，
            // 馆名匾跟着一起被降就成了这样——匾面 5 m、字只占 1.95 m，
            // 上下各留一大片黑，八米外读着像块告示牌而不是匾。
            // 实际换算：这个画布约 0.93 mm/号，430 号字高 0.40 m，
            // title 区（anchor 0.30~1.0）有 0.50 m，占八成——匾额就是这个比例。
            var title = MakeText(canvas.transform, "Title", 430, Palette.Hex("#EDE6D6"), TextAnchor.MiddleCenter);
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.30f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(40f, 0f);
            titleRect.offsetMax = new Vector2(-40f, 0f);
            // 匾宽 5 m：中文七字 430 号占 2.7 m，英文字面更长，同号要 5.6 m，放不进去，
            // 所以英文另降一号。双语态保持中文大字不动——馆名匾是门厅的脸面，
            // 缩到一百来号只为挤一行英文不值；馆名的英文由下面那行副题说出来。
            LocalizedText.Attach(title, "山海八闽民俗馆", "Shanhai Bamin Folk Museum",
                300, 1.05f, BothLayout.ChineseOnly);

            // 副题 88→100：按 0.93 mm/号 算，88 号只有 8 cm 高，占匾高 11%，
            // 八米外就是一条灰线（截图里几乎糊掉）。100 号约 9.3 cm，
            // 与正文 430 的比例落在 1:4.6，正是匾额正副题该有的关系。
            // 颜色也提亮一档：原来的 #C9B48A 压在 #2E2C28 深底上不够吃光。
            var sub = MakeText(canvas.transform, "Sub", 100, Palette.Hex("#D8C79F"), TextAnchor.MiddleCenter);
            var subRect = sub.rectTransform;
            subRect.anchorMin = new Vector2(0f, 0f);
            subRect.anchorMax = new Vector2(1f, 0.30f);
            subRect.offsetMin = new Vector2(40f, 8f);
            subRect.offsetMax = new Vector2(-40f, 0f);
            // 副题行在双语态兼作英文馆名，一句读两件事：这是哪儿、这馆讲什么。
            LocalizedText.Attach(sub, "靠山吃山 · 向海而生", "Live off the mountain, live off the sea",
                76, 1.05f, BothLayout.ChineseOnly,
                bothOverride: "Shanhai Bamin Folk Museum · Live off the mountain, live off the sea");
        }

        // ---------- 导览图墙 ----------

        /// <summary>
        /// 西墙整面导览图：上半是全馆俯视平面（U 形一圈，红点是当前位置），
        /// 下半是各厅一句话。走近到 2.8 米内弹出欢迎讲解卡。
        ///
        /// 图的朝向由墙决定，不能照抄"北上南下"：板面横轴是南北、竖轴是世界上下，
        /// 俯视图只能横着放——北朝右、东朝上（右上角有"北"字和方向条）。
        /// 所以厅块按 (x → 板面纵轴, z → 板面横轴) 落位，走廊表与 SceneBuilder 一一对应。
        /// </summary>
        static void BuildGuideBoard(Transform museumRoot)
        {
            var root = new GameObject("IntroGuideBoard");
            root.transform.SetParent(museumRoot, false);
            // 西墙内皮 x=-5.85，背板厚 6 厘米，心让出来
            root.transform.position = new Vector3(-5.82f, 2.05f, 0.3f);
            var t = root.transform;

            Cube("Board", Vector3.zero, new Vector3(0.06f, BoardH, BoardL), matBoard, t);

            // 木框：背板跟墙同色，不框一圈就是"几块黑片浮在白墙上"。
            // 框压在板面上 2 cm，四边各留 10 cm 边距。
            var wood = LoadSimple("M_GuideFrame", Palette.Hex("#4A3826"), 0.12f);
            const float fw = 0.09f;
            float fxx = 0.034f;
            float hy = BoardH * 0.5f, hl = BoardL * 0.5f;
            Cube("Guide_Frame_T", new Vector3(fxx, hy + fw * 0.5f, 0f), new Vector3(0.035f, fw, BoardL + fw * 2f), wood, t);
            Cube("Guide_Frame_B", new Vector3(fxx, -hy - fw * 0.5f, 0f), new Vector3(0.035f, fw, BoardL + fw * 2f), wood, t);
            Cube("Guide_Frame_S", new Vector3(fxx, 0f, -hl - fw * 0.5f), new Vector3(0.035f, BoardH, fw), wood, t);
            Cube("Guide_Frame_N", new Vector3(fxx, 0f, hl + fw * 0.5f), new Vector3(0.035f, BoardH, fw), wood, t);

            // 厅块：直接给世界 (x, z) 与平面尺寸，落位由 PV / PH 换算。
            // 顺序与 SceneBuilder 的房间表一致（0 门厅 … 5 尾厅），另加出馆门斗。
            PlanBlock(t, "Hall_Z0", 0f, 0f, 12f, 10f, matPlate);
            PlanDisc(t, "Hall_Z1", 0f, 15f, 12f);
            PlanBlock(t, "Hall_Z2", 0f, 34f, 9f, 18f, matPlate);
            PlanBlock(t, "Hall_Z3", 0f, 53f, 16f, 12f, matPlate);
            PlanBlock(t, "Hall_Z5", 30f, 35f, 14f, 12f, matPlate);
            PlanBlock(t, "Hall_Z4", 30f, 53f, 20f, 16f, matPlate);
            PlanBlock(t, "Hall_Lobby", 30f, 24f, 4f, 4f, matPlate);

            // 走廊：与 SceneBuilder.Corridors 表一一对应（西臂三段 / 北折东廊 / 东臂两段）
            PlanBlock(t, "Corr_1", 0f, 7f, 3f, 4f, matConn);
            PlanBlock(t, "Corr_2", 0f, 23f, 3f, 4f, matConn);
            PlanBlock(t, "Corr_3", 0f, 45f, 3f, 4f, matConn);
            PlanBlock(t, "Corr_4", 14f, 53f, 12f, 4f, matConn);
            PlanBlock(t, "Corr_5", 30f, 43f, 3f, 4f, matConn);
            PlanBlock(t, "Corr_6", 30f, 27.5f, 3f, 3f, matConn);

            // 海：贴着海厅北面，图上在图的最右（北在右）
            PlanBlock(t, "Plan_Sea", 30f, 68f, 20f, 14f, matPlanSea);

            // 当前位置：红点钉在门厅南半，避开厅名签（签占中间一条）
            Cube("PlanMarker", new Vector3(PlanFace + 0.012f, -0.175f, PH(-3.2f)),
                new Vector3(0.03f, 0.07f, 0.07f), matAccent, t);

            // 厅名直接印在深色厅块上（浅字深底才读得出）
            // 图上每块厅只有一两厘米，英文用短词而不是全称：长词会把厅块撑破，
            // 观众也不需要在这张 2.7 m 的图前面读 "Mountain Hall"。
            PlanLabel(t, "门厅", "Entry", PH(0f), PV(0f), new Vector2(0.19f, 0.10f), 54, 32);
            PlanLabel(t, "山厅", "Hills", PH(15f), PV(0f), new Vector2(0.19f, 0.10f), 54, 32);
            PlanLabel(t, "茶厅", "Tea", PH(34f), PV(0f), new Vector2(0.22f, 0.10f), 58, 40);
            PlanLabel(t, "厝厅", "House", PH(53f), PV(0f), new Vector2(0.20f, 0.10f), 54, 32);
            PlanLabel(t, "海厅", "Sea Hall", PH(53f), PV(30f), new Vector2(0.24f, 0.12f), 62, 34);
            PlanLabel(t, "尾厅", "End", PH(35f), PV(30f), new Vector2(0.19f, 0.10f), 54, 34);
            PlanLabel(t, "海", "Sea", PH(68f), PV(30f), new Vector2(0.16f, 0.10f), 56, 40);

            // "出馆"：门斗本身只有 4×4 m，图上是 10 厘米的小方块，字写不进去，
            // 另起一块闽红底牌贴在它左侧——浅字压在浅色背板上根本看不见。
            Cube("Plan_ExitPlate", new Vector3(PlanFace, PV(30f), -0.282f),
                new Vector3(0.02f, 0.10f, 0.30f), matAccent, t);
            PlanLabel(t, "出馆", "Exit", -0.282f, PV(30f), new Vector2(0.30f, 0.10f), 48, 34);

            // 右上角"北"：一条方向条 + 一个字，说明这张图是横着放的
            Cube("PlanNorthBar", new Vector3(PlanFace, 0.86f, 0.95f), new Vector3(0.02f, 0.024f, 0.28f), matPlate, t);
            var northCanvas = MakeCanvas(t, "Tag_北", new Vector2(0.17f, 0.12f),
                new Vector3(PlanFace + 0.022f, 0.86f, 0.72f), Quaternion.Euler(0f, -90f, 0f));
            var northTxt = MakeText(northCanvas.transform, "Name", 54, Palette.Hex("#4A3728"), TextAnchor.MiddleCenter);
            var northRect = northTxt.rectTransform;
            northRect.anchorMin = Vector2.zero;
            northRect.anchorMax = Vector2.one;
            northRect.offsetMin = Vector2.zero;
            northRect.offsetMax = Vector2.zero;
            LocalizedText.Attach(northTxt, "北", "N", 56, 0f, BothLayout.ChineseOnly);

            // 下半的文字带
            var canvas = MakeCanvas(t, "GuideCanvas", new Vector2(2.40f, 0.60f),
                new Vector3(0.045f, -0.72f, 0f), Quaternion.Euler(0f, -90f, 0f));

            var title = MakeText(canvas.transform, "Title", 70, Palette.Hex("#4A3728"), TextAnchor.UpperLeft);
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.74f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(16f, 0f);
            titleRect.offsetMax = new Vector2(-16f, -4f);
            LocalizedText.Attach(title, "参观导览 · 由山入海，一圈走完", "Guide · mountain to sea, one loop",
                62, 1.0f, BothLayout.ChineseOnly);

            var body = MakeText(canvas.transform, "Body", 50, Palette.Hex("#2E2C28"), TextAnchor.UpperLeft);
            var bodyRect = body.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 0.74f);
            bodyRect.offsetMin = new Vector2(16f, 4f);
            bodyRect.offsetMax = new Vector2(-16f, -2f);
            // 六行中文换成英文会涨到九行，字带只有 0.44 m 高，双语态就不叠了。
            LocalizedText.Attach(body,
                "顺序：门厅、山厅、茶厅、厝厅，东折过海厅，尾厅出来就是出馆门。\n" +
                "山厅 · 闽西客家 —— 土楼、夯杵、蓝衫\n" +
                "茶厅 · 闽南茶事 —— 做茶、焙茶、吃茶\n" +
                "厝厅 · 红砖古厝 —— 一座天井里的家\n" +
                "海厅 · 向海而生 —— 福船、妈祖、送王船\n" +
                "器物可拿起细看；带摇柄的，抓住转一转。",
                "Order: Entry, Hills, Tea, House, east to the Sea Hall, out by the End.\n" +
                "Hills · Hakka of West Fujian — tulou, rammed-earth pestle, indigo shirt\n" +
                "Tea · Minnan tea — making, firing, drinking\n" +
                "House · red-brick courtyard house — one family round a skywell\n" +
                "Sea · born to the sea — junk, Mazu, wangchuan boat\n" +
                "Pick up any object to look closer; those with a crank will turn.",
                42, 1.55f, BothLayout.ChineseOnly);

            // 走近出欢迎卡
            var trigger = root.gameObject.AddComponent<ProximityTrigger>();
            var soTrigger = new SerializedObject(trigger);
            soTrigger.FindProperty("radius").floatValue = 2.8f;
            soTrigger.ApplyModifiedPropertiesWithoutUndo();

            var panel = root.gameObject.AddComponent<InfoPanel>();
            // 名称条抬到图幅上缘之上：贴在板上会和画面 Z-fighting
            var tag = root.gameObject.AddComponent<NameTag>();
            var soTag = new SerializedObject(tag);
            soTag.FindProperty("localAnchor").vector3Value = new Vector3(0f, 2.35f, 0f);
            soTag.ApplyModifiedPropertiesWithoutUndo();
            var soPanel = new SerializedObject(panel);
            // 卡片原来浮在图正前方 1.15 m，把整幅导览图挡掉一半。
            // 挪到图幅上缘、离墙 0.95 m——抬头看匾、低头看图的视线上方，不压图。
            soPanel.ApplyModifiedPropertiesWithoutUndo();

            var exhibit = root.gameObject.AddComponent<ExhibitPoint>();
            var so = new SerializedObject(exhibit);
            so.FindProperty("info").objectReferenceValue = MakeWelcomeInfo();
            so.FindProperty("nameTag").objectReferenceValue = tag;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- 语言牌 ----------

        /// <summary>
        /// 门厅东墙的「语言」牌：站近两秒切一次语言态。
        ///
        /// 头显里没有键盘，L 键等于没有入口；把键位换成"站定两秒"是最不依赖手柄的做法
        /// （不用射线、不用扳机、不用点 UI）。牌面画布在构建期生成，理由同馆名匾：
        /// 批处理截图不跑 Awake，运行时建的画布在巡场图里永远是空板。
        /// </summary>
        static void BuildLanguagePlaque(Transform museumRoot)
        {
            const float pw = 1.15f;      // 牌面宽（local X）
            const float ph = 0.78f;      // 牌面高（local Y）

            var root = new GameObject("IntroLanguagePlaque");
            root.transform.SetParent(museumRoot, false);
            // 门厅东墙内皮 x=5.85，板厚 4 cm 心放 5.81；z 取门厅正中。
            // 转 90° 后 local +Z = 世界 +X，画布可读面在局部 -Z，正好朝西对着出生点。
            root.transform.position = new Vector3(5.829f, 1.58f, 0f);
            root.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var t = root.transform;

            Cube("Lang_Board", Vector3.zero, new Vector3(pw, ph, 0.04f), matPlate, t);

            var wood = LoadSimple("M_GuideFrame", Palette.Hex("#4A3826"), 0.12f);
            const float f = 0.035f;
            const float fd = 0.032f;
            Cube("Lang_Frame_T", new Vector3(0f, ph * 0.5f + f * 0.5f, -0.008f), new Vector3(pw + f * 2f, f, fd), wood, t);
            Cube("Lang_Frame_B", new Vector3(0f, -ph * 0.5f - f * 0.5f, -0.008f), new Vector3(pw + f * 2f, f, fd), wood, t);
            Cube("Lang_Frame_W", new Vector3(-pw * 0.5f - f * 0.5f, 0f, -0.008f), new Vector3(f, ph, fd), wood, t);
            Cube("Lang_Frame_E", new Vector3(pw * 0.5f + f * 0.5f, 0f, -0.008f), new Vector3(f, ph, fd), wood, t);

            var canvas = MakeCanvas(t, "LangCanvas", new Vector2(pw, ph),
                new Vector3(0f, 0f, -0.025f), Quaternion.identity);

            // 字号按"站在牌前 1.2~2.2 m 读得清"定：50 号 = 牌面上 5 cm 高的字，
            // 2.2 m 外约 1.3°，小字在头显里会糊，24 号的提示行更是看不见，所以底行给到 30。
            var title = MakeText(canvas.transform, "LangTitle", 54, Palette.Hex("#C9B48A"), TextAnchor.MiddleLeft);
            var tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 0.78f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.offsetMin = new Vector2(60f, 0f);
            tr.offsetMax = new Vector2(-24f, -10f);
            title.text = "语 言 · LANGUAGE";

            // 构建期先把"当前态"画成金色：批处理不跑 Awake，LanguagePlaque.Refresh
            // 在巡场截图里不会执行，三行都灰着就看不出这块牌是干什么的。
            var zh = MakeText(canvas.transform, "LangZh", 50, Palette.Hex("#FFD673"), TextAnchor.MiddleLeft);
            Band(zh.rectTransform, 0.56f, 0.79f, 60f);
            zh.text = "中 文  CHINESE";

            var en = MakeText(canvas.transform, "LangEn", 50, Palette.Hex("#9E9789"), TextAnchor.MiddleLeft);
            Band(en.rectTransform, 0.38f, 0.57f, 60f);
            en.text = "ENGLISH";

            var both = MakeText(canvas.transform, "LangBoth", 50, Palette.Hex("#9E9789"), TextAnchor.MiddleLeft);
            Band(both.rectTransform, 0.20f, 0.39f, 60f);
            both.text = "双 语  BOTH";

            var hint = MakeText(canvas.transform, "LangHint", 34, Palette.Hex("#B7AF9E"), TextAnchor.MiddleLeft);
            Band(hint.rectTransform, 0.02f, 0.21f, 60f);
            hint.text = "站近两秒切换  ·  桌面按 L";

            var trigger = root.gameObject.AddComponent<ProximityTrigger>();
            var soTrigger = new SerializedObject(trigger);
            // 牌子贴墙，人只能站在它前面 1 m 左右；2.2 m 让"走到门厅中间停一下"也够得着
            soTrigger.FindProperty("radius").floatValue = 2.2f;
            soTrigger.ApplyModifiedPropertiesWithoutUndo();

            var plaque = root.gameObject.AddComponent<LanguagePlaque>();
            plaque.optionZh = zh;
            plaque.optionEn = en;
            plaque.optionBoth = both;
            plaque.hintText = hint;
            EditorUtility.SetDirty(plaque);
        }

        /// <summary>语言牌上的一行：左右贴边、上下按比例给带高。</summary>
        static void Band(RectTransform rect, float bottom, float top, float left)
        {
            rect.anchorMin = new Vector2(0f, bottom);
            rect.anchorMax = new Vector2(1f, top);
            rect.offsetMin = new Vector2(left, 0f);
            rect.offsetMax = new Vector2(-24f, 0f);
        }

        static InspectableInfo MakeWelcomeInfo()
        {
            Directory.CreateDirectory(InfoDir);
            string path = $"{InfoDir}/Z0_00_Welcome.asset";
            var info = AssetDatabase.LoadAssetAtPath<InspectableInfo>(path);
            if (info == null)
            {
                info = ScriptableObject.CreateInstance<InspectableInfo>();
                AssetDatabase.CreateAsset(info, path);
            }

            // 只在空白时不填。12/14 起文案统一由 ExhibitCopyImport 从
            // 01_Docs/卡片文案_双语稿写进 asset，这里若每次都赋一遍，
            // 重建场景会把改好的中英文案冲回旧值——这正是"改了文字一重建就没了"的原因。
            if (string.IsNullOrEmpty(info.displayName))
            {
                info.displayName = "入馆导览";
                info.period = "山海八闽民俗馆";
                info.region = "门厅";
                info.description =
                    "全馆一条动线，由山入海：山厅看客家土楼与蓝衫，茶厅闻炭焙火气，" +
                    "厝厅站到天井底下，折进海厅登福船、望妈祖，尾厅收一句话，从南门出馆。";
            }
            EditorUtility.SetDirty(info);
            return info;
        }

        // 平面图的小件。
        // 板面坐标系：横轴 = 世界 z（北在右），纵轴 = 世界 x（东在上），厚 2 厘米。
        // 两个换算式是所有图元的唯一入口——改比例只改 PlanScale，别处不用动。

        static float PH(float z)
        {
            return PlanLeft + PlanScale * (z - PlanZ0);
        }

        static float PV(float x)
        {
            return PlanBottom + PlanScale * (x - PlanX0);
        }

        static void PlanBlock(Transform parent, string name, float x, float z,
            float sizeX, float sizeZ, Material mat)
        {
            Cube(name, new Vector3(PlanFace, PV(x), PH(z)),
                new Vector3(0.02f, sizeX * PlanScale, sizeZ * PlanScale), mat, parent);
        }

        static void PlanDisc(Transform parent, string name, float x, float z, float dia)
        {
            // 圆厅在图上是一个圆：圆柱默认轴是 Y，绕 Z 转 90° 让轴向 X（垂直板面），
            // 圆面就落在板平面里，厚度和厅块一致。不转的话圆柱是一根从板里
            // 戳出来 19 厘米的鼓墩，还会把「山厅」两个字的画布整个挡住。
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = name;
            disc.transform.SetParent(parent, false);
            disc.transform.localPosition = new Vector3(PlanFace, PV(x), PH(z));
            disc.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            disc.transform.localScale = new Vector3(dia * PlanScale, 0.02f, dia * PlanScale);
            var mr = disc.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = matPlate;
            }
            var col = disc.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
        }

        static void PlanLabel(Transform parent, string text, string textEn, float h, float v,
            Vector2 size, int fontSize, int fontSizeEn)
        {
            // 画布转 -90°：局部 +X 变成图上的"北"（板面横向），与文字阅读方向一致
            var canvas = MakeCanvas(parent, $"Tag_{text}", size,
                new Vector3(PlanFace + 0.022f, v, h), Quaternion.Euler(0f, -90f, 0f));

            var txt = MakeText(canvas.transform, "Name", fontSize, Palette.Hex("#EDE6D6"), TextAnchor.MiddleCenter);
            var r = txt.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(2f, 0f);
            r.offsetMax = new Vector2(-2f, 0f);
            // 厅块在图上只有十几厘米，英文名比中文长一倍，字号要单给，不然挤出方块。
            LocalizedText.Attach(txt, text, textEn, fontSizeEn, 1.0f, BothLayout.ChineseOnly);
        }

        // ---------- 通用小件 ----------

        static GameObject Cube(string name, Vector3 localPosition, Vector3 size, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null)
            {
                mr.sharedMaterial = mat;
            }

            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);   // 挂在墙上的图板不需要碰撞，别挡走近的判定
            }
            return go;
        }

        static GameObject MakeCanvas(Transform parent, string name, Vector2 sizeMeters, Vector3 localPosition, Quaternion localRotation)
        {
            var canvasGo = new GameObject(name, typeof(RectTransform));
            canvasGo.transform.SetParent(parent, false);
            canvasGo.transform.localPosition = localPosition;
            canvasGo.transform.localRotation = localRotation;

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 6;

            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = sizeMeters / 0.001f;
            rect.localScale = Vector3.one * 0.001f;
            return canvasGo;
        }

        static Text MakeText(Transform parent, string name, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            text.font = UiFont.Resolve(size);
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }
    }
}
