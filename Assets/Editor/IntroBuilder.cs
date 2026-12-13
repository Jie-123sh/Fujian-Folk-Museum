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
    /// 门楣上的馆名匾（抬头就知道馆名）、西墙的导览图（动线和四厅主题一目了然）、
    /// 开馆磬加灯光渐亮（给"入馆"一个起点，像老宅开门先闻声）。
    ///
    /// 画布全部在构建期生成（Editor 里直接建好），理由同 PlateLabel：
    /// 批处理截图不跑 Awake，等运行时才建的画布在截图里永远是空的。
    /// </summary>
    public static class IntroBuilder
    {
        const string MaterialDir = "Assets/_Project/Materials";
        const string InfoDir = "Assets/_Project/Resources/Exhibits";

        // 平面图的比例：世界 1 m = 图上 0.03 m。
        // 门厅南墙(z=-5)到海面远端(z≈92) 约 97 m，压进 2.9 m 长的背板。
        const float PlanScale = 0.03f;
        const float PlanY = 0.42f;     // 图带在背板局部坐标里的高度中心

        static Material matPlate;    // 深色底：馆名匾、导览图厅块
        static Material matBoard;    // 浅色底：导览图背板
        static Material matAccent;   // 闽红：当前位置标记
        static Material matPlanSea;  // 导览图上的海

        /// <summary>在门厅（z -5..5）里放入馆序三件套。SceneBuilder.Build 末尾调用。</summary>
        public static void BuildAll(Transform museumRoot)
        {
            EnsureMaterials();
            BuildBell(museumRoot);
            BuildTitlePlaque(museumRoot);
            BuildGuideBoard(museumRoot);
        }

        static void EnsureMaterials()
        {
            matPlate = LoadSimple("M_Plate", Palette.Hex("#2E2C28"), 0.02f);
            matBoard = LoadSimple("M_Plinth", Palette.Hex("#CFC9BC"), 0.22f);
            matAccent = LoadSimple("M_IntroAccent", Palette.Hex("#97432E"), 0.1f);
            matPlanSea = LoadSimple("M_IntroPlanSea", Palette.Hex("#46687A"), 0.3f);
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
            src.playOnAwake = true;
            src.loop = false;
            src.spatialBlend = 0.15f;   // 几乎全馆可闻，只留一点方向感
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 4f;
            src.maxDistance = 22f;
            src.volume = 0.55f;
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

            var title = MakeText(canvas.transform, "Title", 430, Palette.Hex("#EDE6D6"), TextAnchor.MiddleCenter);
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.30f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(40f, 0f);
            titleRect.offsetMax = new Vector2(-40f, 0f);
            title.text = "山海八闽民俗馆";

            var sub = MakeText(canvas.transform, "Sub", 88, Palette.Hex("#C9B48A"), TextAnchor.MiddleCenter);
            var subRect = sub.rectTransform;
            subRect.anchorMin = new Vector2(0f, 0f);
            subRect.anchorMax = new Vector2(1f, 0.30f);
            subRect.offsetMin = new Vector2(40f, 8f);
            subRect.offsetMax = new Vector2(-40f, 0f);
            sub.text = "靠山吃山 · 向海而生";
        }

        // ---------- 导览图墙 ----------

        /// <summary>
        /// 西墙整面导览图：上半是全馆平面（五厅加走廊一条线，红点是当前位置），
        /// 下半是四厅一句话。走近到 2.8 米内弹出欢迎讲解卡。
        /// </summary>
        static void BuildGuideBoard(Transform museumRoot)
        {
            var root = new GameObject("IntroGuideBoard");
            root.transform.SetParent(museumRoot, false);
            // 西墙内皮 x=-5.85，背板厚 6 厘米，心让出来
            root.transform.position = new Vector3(-5.82f, 1.75f, 0.3f);
            var t = root.transform;

            Cube("Board", Vector3.zero, new Vector3(0.06f, 1.8f, 3.4f), matBoard, t);

            // 木框：背板跟墙同色，不框一圈就是"几块黑片浮在白墙上"。
            // 框压在板面上 2 cm，四边各留 10 cm 边距。
            var wood = LoadSimple("M_GuideFrame", Palette.Hex("#4A3826"), 0.12f);
            const float fw = 0.09f;
            float fxx = 0.034f;
            Cube("Guide_Frame_T", new Vector3(fxx, 0.9f + fw * 0.5f, 0f), new Vector3(0.035f, fw, 3.4f + fw * 2f), wood, t);
            Cube("Guide_Frame_B", new Vector3(fxx, -0.9f - fw * 0.5f, 0f), new Vector3(0.035f, fw, 3.4f + fw * 2f), wood, t);
            Cube("Guide_Frame_S", new Vector3(fxx, 0f, -1.7f - fw * 0.5f), new Vector3(0.035f, 1.8f, fw), wood, t);
            Cube("Guide_Frame_N", new Vector3(fxx, 0f, 1.7f + fw * 0.5f), new Vector3(0.035f, 1.8f, fw), wood, t);

            // 平面图：一块厅一个深色片，走廊一条细带。局部坐标：+Z 北、+Y 上。
            // 注意朝向：屋内在局部 +X 一侧，板厚 6 厘米，图块一律凸出板面再让半个厚度。
            const float face = 0.04f;
            Hall(t, face, "Hall_Z0", -1.30f, 0.30f, 0.36f);
            Strip(t, face, "Corr_1", -1.09f, 0.12f);
            Disc(t, face, "Hall_Z1", -0.85f, 0.36f);
            Strip(t, face, "Corr_2", -0.61f, 0.12f);
            Hall(t, face, "Hall_Z2", -0.27f, 0.54f, 0.27f);
            Strip(t, face, "Corr_3", 0.07f, 0.12f);
            Hall(t, face, "Hall_Z3", 0.31f, 0.36f, 0.48f);
            Strip(t, face, "Corr_4", 0.55f, 0.12f);
            Hall(t, face, "Hall_Z4", 0.85f, 0.48f, 0.60f);
            Cube("Plan_Sea", new Vector3(face, PlanY, 1.28f), new Vector3(0.02f, 0.60f, 0.38f), matPlanSea, t);

            // 当前位置：红点钉在门厅图块上部（下半留给厅名）
            Cube("PlanMarker", new Vector3(face + 0.005f, PlanY + 0.10f, -1.30f), new Vector3(0.03f, 0.07f, 0.07f), matAccent, t);

            // 厅名：小签贴在每块厅图下方。海面不签。
            HallTag("门厅", -1.30f);
            HallTag("山厅", -0.85f);
            HallTag("茶厅", -0.27f);
            HallTag("厝厅", 0.31f);
            HallTag("海厅", 0.85f);

            // 下半的文字带
            var canvas = MakeCanvas(t, "GuideCanvas", new Vector2(2.9f, 1.0f),
                new Vector3(0.045f, -0.44f, 0f), Quaternion.Euler(0f, -90f, 0f));

            var title = MakeText(canvas.transform, "Title", 74, Palette.Hex("#4A3728"), TextAnchor.UpperLeft);
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.80f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(16f, 0f);
            titleRect.offsetMax = new Vector2(-16f, -6f);
            title.text = "参观导览 · 一条动线，由山入海";

            var body = MakeText(canvas.transform, "Body", 54, Palette.Hex("#2E2C28"), TextAnchor.UpperLeft);
            var bodyRect = body.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 0.80f);
            bodyRect.offsetMin = new Vector2(16f, 6f);
            bodyRect.offsetMax = new Vector2(-16f, -4f);
            body.text =
                "山厅 · 闽西客家 —— 土楼、夯杵、蓝衫\n" +
                "茶厅 · 闽南茶事 —— 做茶、焙茶、吃茶\n" +
                "厝厅 · 红砖古厝 —— 一座天井里的家\n" +
                "海厅 · 向海而生 —— 福船、妈祖、送王船\n" +
                "器物可拿起细看；带摇柄的，抓住转一转。";

            // 走近出欢迎卡
            var trigger = root.gameObject.AddComponent<ProximityTrigger>();
            var soTrigger = new SerializedObject(trigger);
            soTrigger.FindProperty("radius").floatValue = 2.8f;
            soTrigger.ApplyModifiedPropertiesWithoutUndo();

            var panel = root.gameObject.AddComponent<InfoPanel>();
            var soPanel = new SerializedObject(panel);
            soPanel.FindProperty("sizeMeters").vector2Value = new Vector2(0.62f, 0.44f);
            // 卡片原来浮在图正前方 1.15 m，把整幅导览图挡掉一半。
            // 挪到图幅上缘、离墙 0.95 m——抬头看匾、低头看图的视线上方，不压图。
            soPanel.FindProperty("offset").vector3Value = new Vector3(0.95f, 0.95f, 0.6f);
            soPanel.FindProperty("titleFontSize").intValue = 30;
            soPanel.FindProperty("bodyFontSize").intValue = 19;
            soPanel.ApplyModifiedPropertiesWithoutUndo();

            var exhibit = root.gameObject.AddComponent<ExhibitPoint>();
            var so = new SerializedObject(exhibit);
            so.FindProperty("info").objectReferenceValue = MakeWelcomeInfo();
            so.FindProperty("panel").objectReferenceValue = panel;
            so.ApplyModifiedPropertiesWithoutUndo();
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

            info.displayName = "入馆导览";
            info.period = "山海八闽民俗馆";
            info.region = "门厅";
            info.description =
                "欢迎来到山海八闽民俗馆。全馆一条动线，由山入海：先上山厅看客家的土楼与蓝衫，" +
                "再到茶厅闻焙茶火气，进厝厅站一站天井底下，最后在海厅登福船、望妈祖。\n\n" +
                "展台上的器物可以拿起来细看；带摇柄的，抓住转一转。" +
                "导览图墙就在旁边，出发前先看一眼。";
            info.isReplica = false;
            EditorUtility.SetDirty(info);
            return info;
        }

        // 平面图的小件：局部坐标里摆，(厚 2 厘米, 宽×比例, 长×比例)

        static void Hall(Transform parent, float face, string name, float z, float len, float width)
        {
            Cube(name, new Vector3(face, PlanY, z), new Vector3(0.02f, width, len), matPlate, parent);
        }

        static void Strip(Transform parent, float face, string name, float z, float len)
        {
            Cube(name, new Vector3(face, PlanY, z), new Vector3(0.02f, 0.10f, len), matPlate, parent);
        }

        static void Disc(Transform parent, float face, string name, float z, float dia)
        {
            // 圆厅在图上是一个圆：圆柱默认轴是 Y，绕 Z 转 90° 让轴向 X（垂直板面），
            // 圆面就落在板平面里，厚度和厅块一致。不转的话圆柱是一根从板里
            // 戳出来 19 厘米的鼓墩，还会把「山厅」两个字的画布整个挡住。
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = name;
            disc.transform.SetParent(parent, false);
            disc.transform.localPosition = new Vector3(face, PlanY, z);
            disc.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            disc.transform.localScale = new Vector3(dia, 0.02f, dia);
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

        static void HallTag(string text, float z)
        {
            // 挂到 IntroGuideBoard 下：厅名直接印在深色厅块上（浅字深底才读得出）
            var board = GameObject.Find("IntroGuideBoard");
            if (board == null)
            {
                return;
            }

            var canvas = MakeCanvas(board.transform, $"Tag_{text}", new Vector2(0.32f, 0.12f),
                new Vector3(0.062f, PlanY, z), Quaternion.Euler(0f, -90f, 0f));

            var txt = MakeText(canvas.transform, "Name", 56, Palette.Hex("#EDE6D6"), TextAnchor.MiddleCenter);
            var r = txt.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(4f, 0f);
            r.offsetMax = new Vector2(-4f, 0f);
            txt.text = text;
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
