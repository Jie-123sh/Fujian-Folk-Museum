using UnityEditor;
using UnityEngine;
using ShanhaiBamin.Core;
using ShanhaiBamin.Exhibits;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 走廊挂展：四条走廊两壁共 8 幅带射灯的展框，框与灯程序化生成。
    ///
    /// 走廊原本只是过道，两壁空着 3 米高的白墙。挂上木版年画、剪纸、
    /// 世系图、焙茶图谱、漆线雕挂屏、燕尾脊墨线图、航线图、侨批之后，
    /// 过廊变成了第二展线，也把"展品不一定是器物"补进大纲。
    /// 展框走近弹卡片、不抓取。
    ///
    /// 画芯（12/14 晚改）：原来八幅都由 ArtPlate.shader 按 _Pattern 程序化画，
    /// 远看是色块、近看是几何体——世系图是几个红方块，门神是圆脸加两条横杠。
    /// 现在换成 ImageGen 生成的纸本画，落在 Art/Textures/Generated/CorrArt_*.jpg，
    /// 由 _UsePlate 开关接管；程序化那套留作找不到图时的兜底。
    /// 生成时的硬约束：竖幅 1024×1466、无画框无投影（框和灯是场景实物）、
    /// 无可读文字（AI 写中文必乱，字一律画成不可辨的笔迹）、无水印。
    /// 每张的工具、提示词、用途见 SOURCES.md 与 GENERATION.md 第四节。
    /// </summary>
    public static partial class HallArtifacts
    {
        /// <summary>每幅画一条记录：走廊序号、哪侧墙、纵向位置、画芯图案、文案。</summary>
        class CorridorPiece
        {
            public int corridor;      // 0..3 对应四条走廊
            public int side;          // +1 东墙（画面朝西），-1 西墙
            public float zOffset;     // 相对走廊中心的纵向偏移
            public float pattern;     // ArtPlate.shader 的 _Pattern
            public string assetName, display, period, region, description;

            public CorridorPiece(int corridor, int side, float zOffset, float pattern,
                string assetName, string display, string period, string region, string description)
            {
                this.corridor = corridor;
                this.side = side;
                this.zOffset = zOffset;
                this.pattern = pattern;
                this.assetName = assetName;
                this.display = display;
                this.period = period;
                this.region = region;
                this.description = description;
            }
        }

        // 走廊中点。U 形平面之后走廊变成六段：前三条是西臂的南北廊，
        // 第四条是厝厅通海厅的东廊（东西向，12 m），后两条短廊接尾厅与出馆门斗。
        static readonly Vector3[] CorridorMid =
        {
            new Vector3(0f, 0f, 7f),
            new Vector3(0f, 0f, 23f),
            new Vector3(0f, 0f, 45f),
            new Vector3(14f, 0f, 53f),
            new Vector3(30f, 0f, 43f),
            new Vector3(27f, 0f, 27.5f),
        };

        // 走廊轴线是否沿 X（只有东廊是），决定挂画落在哪面墙、朝哪个方向
        static readonly bool[] CorridorAlongX = { false, false, false, true, false, false };

        static readonly CorridorPiece[] Pieces =
        {
            new CorridorPiece(0, +1, -1.0f, 0f, "C1_01_Nianhua", "木版年画·门神", "清末", "闽南",
                "门神成对贴门，秦琼敬德持锏执鞭，驱邪纳福。"),
            new CorridorPiece(0, -1, +1.0f, 1f, "C1_02_TulouInterior", "土楼·天井回廊", "清代", "闽西客家",
                "站在天井抬头，三四层木廊一圈圈围拢，红灯笼与晾衣挂在廊下，一方圆天把光落进院里，一族人就住在这圈屋檐下。"),
            new CorridorPiece(1, +1, -1.0f, 5f, "C2_03_Genealogy", "族谱世系图", "清代", "闽西客家",
                "一族五代挂在墙上，谱在人在，迁徙时先抬谱箱再抬祖宗牌。"),
            new CorridorPiece(1, -1, +1.0f, 3f, "C2_04_TeaChart", "岩茶焙火工序图", "清末", "闽北武夷",
                "从采青到足火十一道工序画成一卷，双炒双揉写在最中间一栏。"),
            new CorridorPiece(2, +1, -1.0f, 2f, "C3_05_Lacquer", "漆线雕挂屏", "民国", "闽南",
                "漆线缠出龙凤浮凸在黑漆底上，一条线要绕一天。"),
            new CorridorPiece(2, -1, +1.0f, 3f, "C3_06_RidgeDraft", "燕尾脊墨线样图", "清代", "闽南",
                "匠人起样先画墨线，脊高几寸、翘角几分，图上都有定数。"),
            new CorridorPiece(3, +1, -2.4f, 4f, "C4_07_RouteMap", "海上丝路航线图", "明代", "闽南沿海",
                "从月港出发，经吕宋到马尼拉，帆影三千里。"),
            new CorridorPiece(3, -1, +2.4f, 3f, "C4_08_Qiaopi", "侨批银信", "民国", "闽南沿海",
                "一纸侨批银几元，家书抵万金，批脚走巷穿村送到灶前。"),
        };

        public static void BuildCorridorArt(Transform museumRoot)
        {
            var artShader = Shader.Find("ShanhaiBamin/ArtPlate");
            if (artShader == null)
            {
                Debug.LogError("[CorridorArt] 找不到 ShanhaiBamin/ArtPlate shader，走廊挂展未生成");
                return;
            }

            var wood = LoadOrCreate("M_ArtFrameWood", Palette.Hex("#4A3A2A"));

            int n = 0;
            foreach (var p in Pieces)
            {
                n++;
                // 走廊墙内壁在 ±1.35，挂画退到 ±1.33，留 2 mm 防闪面
                var mid = CorridorMid[p.corridor];
                bool alongX = CorridorAlongX[p.corridor];
                Vector3 pos = alongX
                    ? mid + new Vector3(p.zOffset, 0f, p.side * 1.33f)
                    : mid + new Vector3(p.side * 1.33f, 0f, p.zOffset);

                var root = new GameObject($"CorrArt_{n:00}");
                root.transform.SetParent(museumRoot, false);
                root.transform.position = pos;
                // 东西向的东廊：北墙（+z）画面朝南、南墙朝北；
                // 南北向的走廊：东墙画面朝西、西墙朝东。Plane→Cube 的 +z 面即画面。
                float yaw = alongX
                    ? (p.side > 0 ? 180f : 0f)
                    : (p.side > 0 ? -90f : 90f);
                root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

                // 背板：深木框底
                Part(root.transform, "Backboard", PrimitiveType.Cube,
                    new Vector3(0f, 1.65f, 0f), new Vector3(0.98f, 1.32f, 0.035f), wood, Vector3.zero);

                // 画芯：薄板贴在背板前，+z 面的 UV 正好上下不倒
                var artMat = new Material(artShader) { name = $"M_Art{n:00}" };
                artMat.SetFloat("_Pattern", p.pattern);
                artMat.SetFloat("_Glossiness", 0.15f);

                // 画芯贴图：ImageGen 生成的纸本画，1024×1466（已裁掉生成工具水印）。
                // 找不到图就退回程序化图案——程序化那版信息量很低（世系图是几个红方块），
                // 但空白画芯更糟，留着当兜底。
                var platePath = $"Assets/_Project/Art/Textures/Generated/CorrArt_{p.assetName}.jpg";
                var plateTex = AssetDatabase.LoadAssetAtPath<Texture2D>(platePath);
                if (plateTex != null)
                {
                    artMat.SetFloat("_UsePlate", 1f);
                    // 纸本哑光：高光压到 0.06，走廊的点光打上去只提一层温色，不出瓷面反光
                    artMat.SetFloat("_Glossiness", 0.06f);
                    artMat.SetTexture("_PlateTex", plateTex);
                }
                else
                {
                    Debug.LogWarning($"[CorridorArt] {p.assetName} 缺画芯贴图 {platePath}，退回程序化图案");
                }

                AssetDatabase.CreateAsset(artMat, $"Assets/_Project/Materials/M_Art{n:00}.mat");

                // 画芯板比例照 1024×1466 裁：0.78 / 1.117 = 0.698，与图一致，
                // 采样时既不需要裁切也不会被拉扁。背板 0.98×1.32，四周留出一圈木底当装裱。
                Part(root.transform, "Art", PrimitiveType.Cube,
                    new Vector3(0f, 1.72f, 0.028f), new Vector3(0.78f, 1.117f, 0.012f), artMat, Vector3.zero);

                // 题签：画下方一条窄木签，走 PlateLabel 印标题
                var caption = Part(root.transform, "Plate", PrimitiveType.Cube,
                    new Vector3(0f, 1.10f, 0.030f), new Vector3(0.62f, 0.13f, 0.012f),
                    LoadOrCreate("M_Plate", Palette.Hex("#2E2C28")), Vector3.zero);

                var label = root.AddComponent<PlateLabel>();
                var soLabel = new SerializedObject(label);
                soLabel.FindProperty("info").objectReferenceValue = MakeInfo(p.assetName, p.display, p.period, p.region, p.description);
                soLabel.FindProperty("plate").objectReferenceValue = caption.transform;
                soLabel.ApplyModifiedPropertiesWithoutUndo();
                label.EnsureBuilt();

                // 走近弹卡片：卡片与展柜统一到 0.85×0.56 / 44·26，
                // 位置也统一成"挂在展品前方"，走廊里抬头就是，不用凑近
                var trigger = root.AddComponent<ProximityTrigger>();
                var soTrigger = new SerializedObject(trigger);
                soTrigger.FindProperty("radius").floatValue = 2.6f;
                soTrigger.ApplyModifiedPropertiesWithoutUndo();

                var panel = root.AddComponent<InfoPanel>();
                // 名称条浮在画框上沿、离墙 0.28 m：贴墙会进到画布里看不见
                var tag = root.AddComponent<NameTag>();
                var soTag = new SerializedObject(tag);
                soTag.FindProperty("localAnchor").vector3Value = new Vector3(0f, 1.75f, 0.28f);
                soTag.ApplyModifiedPropertiesWithoutUndo();
                var soPanel = new SerializedObject(panel);
                // 12/13 实机：卡片挂在 2.2 m，站在画前一抬头才看得到，像挂在梁上。
                // 压到 1.6 m 平视高度；离墙 0.6 m 又太靠外、走到画前糊一脸，
                // 收回 0.3 m——刚好浮在画框前一掌，走廊里侧身也过得去。
                soPanel.ApplyModifiedPropertiesWithoutUndo();

                var exhibit = root.AddComponent<ExhibitPoint>();
                var soEx = new SerializedObject(exhibit);
                soEx.FindProperty("info").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InspectableInfo>($"{InfoDir}/{p.assetName}.asset");
                soEx.FindProperty("nameTag").objectReferenceValue = tag;
                soEx.ApplyModifiedPropertiesWithoutUndo();

                // 每幅一盏小灯：贴着画框上沿往画芯打，别把周围白墙照亮成灯箱
                var lampGo = new GameObject("ArtLight");
                lampGo.transform.SetParent(root.transform, false);
                lampGo.transform.localPosition = new Vector3(0f, 2.35f, 0.42f);

                var lamp = lampGo.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 2.2f;
                lamp.intensity = 1.4f;
                lamp.color = new Color(1f, 0.92f, 0.80f);
                lamp.shadows = LightShadows.None;
            }

            Debug.Log($"[CorridorArt] 走廊挂展 {n} 幅已生成");
        }
    }
}
