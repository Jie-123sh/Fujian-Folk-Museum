using UnityEditor;
using UnityEngine;
using ShanhaiBamin.Core;
using ShanhaiBamin.Exhibits;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 厝厅北墙的沿墙通柜展墙（12/13 与北墙大壁画对调：柜上北墙，画去西墙）。
    ///
    /// 之前的二十个展台是"一物一台"，占完地面就没了，四壁大片空墙。
    /// 真实博物馆里，靠墙那一圈通常是通柜（沿墙连续展柜）：柜子贴着墙做一长条，
    /// 柜里一排小件各自坐在托板上，柜后挂一整幅画，柜下藏灯带往上洗墙。
    /// 这样一面墙能摊开十来件东西，观众沿着墙走一条线看完，不用在厅里绕。
    ///
    /// 尺寸按文博行业常规取：柜体总高 2.35（台面 1.05 + 玻璃 1.30），
    /// 进深 0.45，底座离地 0.15（防潮、方便扫地），单层陈列深度正好容得下
    /// 二十来厘米的小件。厝厅东墙切角后净长 6.8，柜做 6.4，两端各留 0.2。
    /// </summary>
    public static partial class HallArtifacts
    {
        // 厝厅几何：中心 z=53、宽 16（东墙内皮 x=7.85）、深 12，四角切 2.6
        const float Z3WallX = 7.85f;
        const float Z3VitrineLength = 6.4f;
        const float Z3VitrineDepth = 0.45f;
        const float Z3VitrineTop = 1.05f;
        const float Z3VitrineGlass = 1.30f;
        const float Z3CenterZ = 53f;

        public static void BuildZ3VitrineWall(Transform museumRoot)
        {
            if (museumRoot == null)
            {
                return;
            }

            var bodyMat = LoadOrCreate("M_VitBody", Palette.Hex("#5E564A"));
            var topMat = LoadOrCreate("M_VitTop", Palette.Hex("#2B2823"));
            var backMat = LoadOrCreate("M_VitBack", Palette.Hex("#8A8375"));
            var seamMat = LoadOrCreate("M_VitSeam", Palette.Hex("#211F1B"));
            var padMat = LoadOrCreate("M_VitPad", Palette.Hex("#A9A194"));
            var paperMat = LoadOrCreate("M_VitPaper", Palette.Hex("#F2EDE0"));
            var porc = LoadOrCreate("M_Porcelain", Palette.Hex("#DDD8CC"));
            var cobalt = LoadOrCreate("M_Cobalt", Palette.Hex("#2B4A78"));
            var lacquer = LoadOrCreate("M_LacquerRed", Palette.Hex("#7C241B"));
            var gold = LoadOrCreate("M_GoldLeaf", Palette.Hex("#B08E42"));
            var tin = LoadOrCreate("M_Tin", Palette.Hex("#9BA1A1"));
            var bamboo = LoadOrCreate("M_Bamboo", Palette.Hex("#B08A4F"));
            var woodDark = LoadOrCreate("M_WoodCarved", Palette.Hex("#4A3A2A"));
            var zhuni = LoadOrCreate("M_ZhuNi", Palette.Hex("#7E3322"));

            var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/M_GlassVitrine.mat");
            if (glass == null)
            {
                var glassShader = Shader.Find("ShanhaiBamin/Glass");
                if (glassShader != null)
                {
                    glass = new Material(glassShader) { name = "M_GlassVitrine" };
                    glass.SetColor("_Color", new Color(0.78f, 0.84f, 0.86f, 0.06f));
                    // 光滑度压到 0.45：0.95 时整面玻璃就是一面镜子，
                    // 顶上的灯全被反进去，柜里什么都看不见。
                    glass.SetFloat("_Glossiness", 0.45f);
                    glass.SetFloat("_RimStrength", 0.10f);
                    AssetDatabase.CreateAsset(glass, "Assets/_Project/Materials/M_GlassVitrine.mat");
                }
            }
            var brass = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/M_FrameBrass.mat");

            var root = new GameObject("VitrineWall_Z3");
            root.transform.SetParent(museumRoot, false);
            // 12/13 实机对调：通柜是厝厅的主展线，挪到北墙——观众从南门
            // 进来第一眼正对的就是它；原先占着的大壁画让到西墙。
            // 局部 -x 是柜前脸，转 -90° 让前脸朝南（朝进门的人），+z 沿墙向西。
            root.transform.position = new Vector3(0f, 0f, 59f - 0.15f - Z3VitrineDepth * 0.5f);
            root.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

            float halfD = Z3VitrineDepth * 0.5f;
            float halfL = Z3VitrineLength * 0.5f;

            // ---- 柜体 ----
            // 底座：离地 0.15，四面收进 5 cm，看上去柜子"浮"在地面上
            Part(root.transform, "Vitrine_Plinth", PrimitiveType.Cube,
                new Vector3(0f, 0.075f, 0f),
                new Vector3(Z3VitrineDepth - 0.10f, 0.15f, Z3VitrineLength - 0.10f), bodyMat, Vector3.zero);

            // 柜身：0.15 → 1.02
            Part(root.transform, "Vitrine_Body", PrimitiveType.Cube,
                new Vector3(0f, 0.585f, 0f),
                new Vector3(Z3VitrineDepth, 0.87f, Z3VitrineLength), bodyMat, Vector3.zero);

            // 台面：比柜身外挑 1 cm，做一道滴水线
            Part(root.transform, "Vitrine_Top", PrimitiveType.Cube,
                new Vector3(0f, Z3VitrineTop - 0.015f, 0f),
                new Vector3(Z3VitrineDepth + 0.02f, 0.03f, Z3VitrineLength + 0.02f), topMat, Vector3.zero);

            // 柜内背板：浅灰哑光，深色器物放上去才有轮廓
            Part(root.transform, "Vitrine_BackPanel", PrimitiveType.Cube,
                new Vector3(halfD - 0.015f, Z3VitrineTop + Z3VitrineGlass * 0.5f, 0f),
                new Vector3(0.025f, Z3VitrineGlass, Z3VitrineLength - 0.02f), backMat, Vector3.zero);

            // ---- 玻璃罩 ----
            const float pane = 0.008f;
            var caseRoot = new GameObject("Vitrine_Glass");
            caseRoot.transform.SetParent(root.transform, false);
            caseRoot.transform.localPosition = new Vector3(0f, Z3VitrineTop, 0f);

            Pane(caseRoot.transform, "Glass_Front", new Vector3(-halfD + pane * 0.5f, Z3VitrineGlass * 0.5f, 0f),
                new Vector3(pane, Z3VitrineGlass, Z3VitrineLength), glass);
            Pane(caseRoot.transform, "Glass_Back", new Vector3(halfD - pane * 0.5f, Z3VitrineGlass * 0.5f, 0f),
                new Vector3(pane, Z3VitrineGlass, Z3VitrineLength), glass);
            Pane(caseRoot.transform, "Glass_South", new Vector3(0f, Z3VitrineGlass * 0.5f, -halfL + pane * 0.5f),
                new Vector3(Z3VitrineDepth - pane * 2f, Z3VitrineGlass, pane), glass);
            Pane(caseRoot.transform, "Glass_North", new Vector3(0f, Z3VitrineGlass * 0.5f, halfL - pane * 0.5f),
                new Vector3(Z3VitrineDepth - pane * 2f, Z3VitrineGlass, pane), glass);
            Pane(caseRoot.transform, "Glass_Top", new Vector3(0f, Z3VitrineGlass - pane * 0.5f, 0f),
                new Vector3(Z3VitrineDepth, pane, Z3VitrineLength), glass);

            // 黄铜框：上下两道横档 + 四角立柱。通柜太长，每 1.6 m 加一道竖梃，
            // 免得一整面玻璃看着像没有边框的鱼缸。
            const float bar = 0.024f;
            Part(caseRoot.transform, "Frame_Low", PrimitiveType.Cube,
                new Vector3(-halfD + bar * 0.5f, bar * 0.5f, 0f),
                new Vector3(bar, bar, Z3VitrineLength), brass, Vector3.zero);
            Part(caseRoot.transform, "Frame_Up", PrimitiveType.Cube,
                new Vector3(-halfD + bar * 0.5f, Z3VitrineGlass - bar * 0.5f, 0f),
                new Vector3(bar, bar, Z3VitrineLength), brass, Vector3.zero);

            for (int i = 0; i < 5; i++)
            {
                float z = -halfL + i * (Z3VitrineLength / 4f);
                Part(caseRoot.transform, $"Frame_Mullion_{i}", PrimitiveType.Cube,
                    new Vector3(-halfD + bar * 0.5f, Z3VitrineGlass * 0.5f, z),
                    new Vector3(bar, Z3VitrineGlass, bar), brass, Vector3.zero);
            }

            // 柜身前脸分缝：一整条 6.4 m 的深色柜身看着像一块黑板，
            // 每 1.6 m 压一道凹缝，读成四个柜门。
            for (int i = 1; i <= 3; i++)
            {
                float z = -halfL + i * (Z3VitrineLength / 4f);
                Part(root.transform, $"Vitrine_Seam_{i}", PrimitiveType.Cube,
                    new Vector3(-halfD - 0.001f, 0.585f, z),
                    new Vector3(0.006f, 0.80f, 0.014f), seamMat, Vector3.zero);
            }

            // ---- 柜内补光 ----
            // 灯都关阴影：柜内一盏开阴影，整条柜就在地面上拖出一条硬边。
            // 三盏沿柜长匀开，射程压到柜体范围，不出玻璃。
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject($"Vitrine_Light_{i}");
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(0f, Z3VitrineTop + Z3VitrineGlass - 0.10f,
                    (i - 1) * Z3VitrineLength * 0.30f);
                var li = go.AddComponent<Light>();
                li.type = LightType.Point;
                li.range = 2.8f;
                li.intensity = 2.4f;
                li.color = new Color(1f, 0.93f, 0.82f);
                li.shadows = LightShadows.None;
            }

            // 顶部灯带：柜内常见的一整条漫射光。点光会被玻璃衰减，
            // 加一条自发光条让"柜里是亮的"这件事直接看得出来。
            var stripMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/M_VitLightStrip.mat");
            if (stripMat == null && Shader.Find("Standard") != null)
            {
                stripMat = new Material(Shader.Find("Standard")) { name = "M_VitLightStrip" };
                stripMat.EnableKeyword("_EMISSION");
                stripMat.SetColor("_Color", new Color(0.95f, 0.93f, 0.86f));
                stripMat.SetColor("_EmissionColor", new Color(1f, 0.92f, 0.76f) * 3.2f);
                AssetDatabase.CreateAsset(stripMat, "Assets/_Project/Materials/M_VitLightStrip.mat");
            }
            if (stripMat != null)
            {
                var strip = Part(root.transform, "Vitrine_LightStrip", PrimitiveType.Cube,
                    new Vector3(0f, Z3VitrineTop + Z3VitrineGlass - 0.035f, 0f),
                    new Vector3(0.30f, 0.014f, Z3VitrineLength - 0.20f), stripMat, Vector3.zero);
                var smr = strip.GetComponent<MeshRenderer>();
                if (smr != null)
                {
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    smr.receiveShadows = false;
                }
            }

            // ---- 柜后背景壁 ----
            BuildVitrineMural(root.transform);

            // ---- 柜内陈列 ----
            // 间距 0.74：原来按 1.02 排，6.4 m 的长柜只摆 6 件，一眼看去半排空托板。
            // 真实通柜的小件间距多在 0.4–0.6，这里取 0.74——留出玻璃竖梃的余地，
            // 8 件正好排满整条柜。
            for (int i = 0; i < 8; i++)
            {
                float z = -halfL + 0.72f + i * 0.74f;
                BuildVitrineItem(root.transform, i, z, padMat, paperMat,
                    porc, cobalt, lacquer, gold, tin, bamboo, woodDark, zhuni);
            }

            // 柜子要能挡住人：Part 建出来的每个部件都拆了碰撞体，
            // 这里在根上补一个包住整柜的 BoxCollider，省得玩家一头走进柜子里。
            FitCollider(root.transform);

            // ---- 整柜一张信息卡 ----
            var cardGo = new GameObject("InfoPanel_Vitrine");
            cardGo.transform.SetParent(root.transform, false);
            cardGo.transform.localPosition = new Vector3(-1.15f, 1.60f, 0f);

            var info = MakeInfo("Z3_16_Vitrine", "沿墙通柜·闽南日用器", "清—民国", "闽南",
                "柜里八件都是闽南人家的日常器用：青花盘、妆奁、锡罐、粿印、竹篮、朱泥小壶、白瓷杯、铜锁。" +
                "沿墙一长条摊开看，比一件一个台子更接近它们原本在灶间、厅堂里的摆法。",
                "瓷·漆·锡·竹·陶·铜", "沿墙通柜，柜内白托板逐件衬底");

            var card = cardGo.AddComponent<InfoPanel>();
            var tag = cardGo.AddComponent<NameTag>();
            var soTag = new SerializedObject(tag);
            soTag.FindProperty("localAnchor").vector3Value = new Vector3(0f, 1.95f, 0f);
            soTag.ApplyModifiedPropertiesWithoutUndo();
            var soCard = new SerializedObject(card);
            soCard.ApplyModifiedPropertiesWithoutUndo();

            var near = cardGo.AddComponent<ProximityTrigger>();
            var soNear = new SerializedObject(near);
            soNear.FindProperty("radius").floatValue = 2.6f;
            soNear.ApplyModifiedPropertiesWithoutUndo();

            var point = cardGo.AddComponent<ExhibitPoint>();
            var soPoint = new SerializedObject(point);
            soPoint.FindProperty("info").objectReferenceValue = info;
            soPoint.FindProperty("nameTag").objectReferenceValue = tag;
            soPoint.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[HallVitrine] 厝厅北墙通柜已建：6.4 m × 0.45 m，台面 1.05 m，柜内 8 件");
        }

        /// <summary>柜后整幅彩绘壁：6.6 × 3.0 m，贴东墙内皮上方，外加一圈木框。</summary>
        static void BuildVitrineMural(Transform parent)
        {
            const float w = 6.6f;      // 沿墙
            const float h = 3.0f;
            const float bottom = 2.52f;
            // 墙内皮在 root 局部 x = +halfD（0.225），壁板厚 0.04 往厅内凸 4.5 cm
            float x = Z3VitrineDepth * 0.5f - 0.0225f;

            // 12/13 深夜：原来用 ArtPlate 的 pattern 7 程序化画山海，贴在
            // 6.6×3.0 的墙上落成几条横向渐变带，远看像一块褪色的遮阳布。
            // 换成一张整幅长卷（1536×698，正好 2.2:1）：闽南红砖厝连片、
            // 燕尾脊起伏、远山与海雾。贴图在 Art/Textures/Generated/Mural_Z3.png，
            // 由 ImageGen 生成；找不到就退回原来的程序化版本。
            const string texPath = "Assets/_Project/Art/Textures/Generated/Mural_Z3.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null)
            {
                AssetDatabase.ImportAsset(texPath);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }

            Shader shader = tex != null ? Shader.Find("Standard") : Shader.Find("ShanhaiBamin/ArtPlate");
            if (shader == null)
            {
                Debug.LogError("[HallVitrine] 壁画的着色器都找不到，背景壁未生成");
                return;
            }

            var mat = new Material(shader) { name = "M_Mural_Z3" };
            if (tex != null)
            {
                mat.SetTexture("_MainTex", tex);
                mat.SetFloat("_Glossiness", 0.02f);
                mat.SetFloat("_Metallic", 0f);
                // 缩放不要写 -1：UV 乘成负值后越界采样会被 clamp 到左边一列，
                // 6.6 m 的墙就只剩一条竖带。风景画左右不翻也看不出来。
                mat.mainTextureScale = Vector2.one;
                mat.mainTextureOffset = Vector2.zero;
            }
            else
            {
                mat.SetFloat("_Pattern", 7f);
                mat.SetFloat("_Glossiness", 0.04f);
            }
            const string path = "Assets/_Project/Materials/M_Mural_Z3.mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mat, path);
            Debug.Log($"[HallVitrine] 壁画材质：{(tex != null ? "贴图 Mural_Z3.png" : "程序化 pattern 7")}");

            var wood = LoadOrCreate("M_MuralFrame", Palette.Hex("#4A3826"));

            Part(parent, "Mural_Panel", PrimitiveType.Cube,
                new Vector3(x, bottom + h * 0.5f, 0f), new Vector3(0.045f, h, w), mat, Vector3.zero);

            // 木框：四边各一根，压在画芯前 6 mm
            float fx = x - 0.026f;
            const float t = 0.075f;
            Part(parent, "Mural_Frame_Top", PrimitiveType.Cube,
                new Vector3(fx, bottom + h + t * 0.5f, 0f), new Vector3(0.028f, t, w + t * 2f), wood, Vector3.zero);
            Part(parent, "Mural_Frame_Bottom", PrimitiveType.Cube,
                new Vector3(fx, bottom - t * 0.5f, 0f), new Vector3(0.028f, t, w + t * 2f), wood, Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Part(parent, s < 0 ? "Mural_Frame_S" : "Mural_Frame_N", PrimitiveType.Cube,
                    new Vector3(fx, bottom + h * 0.5f, s * (w * 0.5f + t * 0.5f)),
                    new Vector3(0.028f, h, t), wood, Vector3.zero);
            }

            // 洗墙射灯：两盏从上方打墙，色温偏暖，不开阴影
            for (int i = 0; i < 2; i++)
            {
                var self = new Vector3(-0.15f, bottom + h + 0.55f, (i == 0 ? -1f : 1f) * w * 0.26f);
                var target = new Vector3(x, bottom + h * 0.52f, self.z);

                var go = new GameObject($"Mural_Spot_{i}");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = self;
                // parent 无旋转，局部方向即世界方向
                go.transform.localRotation = Quaternion.LookRotation((target - self).normalized, Vector3.up);

                var li = go.AddComponent<Light>();
                li.type = LightType.Spot;
                li.range = 7.5f;
                li.spotAngle = 70f;
                li.intensity = 1.5f;
                li.color = new Color(1f, 0.94f, 0.84f);
                li.shadows = LightShadows.None;
            }
        }

        /// <summary>柜内一件：白托板 + 器物 + 前方斜立的白纸签。</summary>
        static void BuildVitrineItem(Transform parent, int i, float z, Material padMat, Material paperMat,
            Material porc, Material cobalt, Material lacquer, Material gold,
            Material tin, Material bamboo, Material woodDark, Material zhuni)
        {
            float baseY = Z3VitrineTop;
            float front = -Z3VitrineDepth * 0.5f;

            // 托板：0.30 × 0.26，靠柜前缘摆（距前玻璃 6 cm），跟真实通柜一样
            Part(parent, $"Pad_{i}", PrimitiveType.Cube,
                new Vector3(-0.035f, baseY + 0.006f, z), new Vector3(0.30f, 0.012f, 0.26f), padMat, Vector3.zero);

            float y = baseY + 0.012f;
            var holder = new GameObject($"VitrineItem_{i}_{ItemKey(i)}");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = new Vector3(0.010f, y, z);
            // 器物统一放大 1.25：10–15 cm 的小件摆在 1.05 m 台面上，
            // 站在 1.6 m 视高、离柜 0.8 m 看过去只有指甲盖大，认不出是什么。
            holder.transform.localScale = Vector3.one * 1.25f;
            var h = holder.transform;

            switch (i)
            {
                case 0: // 青花缠枝盘：立起来支在托板上
                    Part(h, "Plate", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.135f, 0f), new Vector3(0.27f, 0.014f, 0.27f), porc,
                        new Vector3(90f, 0f, 0f));
                    Part(h, "Glaze", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.135f, -0.010f), new Vector3(0.19f, 0.006f, 0.19f), cobalt,
                        new Vector3(90f, 0f, 0f));
                    Part(h, "Stand", PrimitiveType.Cube,
                        new Vector3(0f, 0.020f, 0.045f), new Vector3(0.10f, 0.040f, 0.06f), woodDark, new Vector3(-18f, 0f, 0f));
                    break;

                case 1: // 朱漆妆奁：描金小匣
                    Part(h, "Chest", PrimitiveType.Cube,
                        new Vector3(0f, 0.070f, 0f), new Vector3(0.19f, 0.14f, 0.14f), lacquer, Vector3.zero);
                    Part(h, "Lid", PrimitiveType.Cube,
                        new Vector3(0f, 0.143f, 0f), new Vector3(0.20f, 0.014f, 0.15f), gold, Vector3.zero);
                    Part(h, "Latch", PrimitiveType.Cube,
                        new Vector3(-0.098f, 0.090f, 0f), new Vector3(0.006f, 0.030f, 0.030f), gold, Vector3.zero);
                    break;

                case 2: // 锡茶罐：四棱带盖
                    Part(h, "Can", PrimitiveType.Cube,
                        new Vector3(0f, 0.080f, 0f), new Vector3(0.095f, 0.16f, 0.095f), tin, Vector3.zero);
                    Part(h, "Cap", PrimitiveType.Cube,
                        new Vector3(0f, 0.168f, 0f), new Vector3(0.105f, 0.018f, 0.105f), tin, Vector3.zero);
                    Part(h, "Seal", PrimitiveType.Cube,
                        new Vector3(0f, 0.082f, -0.049f), new Vector3(0.040f, 0.048f, 0.004f), gold, Vector3.zero);
                    break;

                case 3: // 木雕粿印：印糕的模子，斜靠在支架上
                    Part(h, "Mold", PrimitiveType.Cube,
                        new Vector3(0f, 0.070f, 0f), new Vector3(0.21f, 0.032f, 0.135f), woodDark,
                        new Vector3(-16f, 0f, 0f));
                    Part(h, "Relief", PrimitiveType.Cube,
                        new Vector3(0f, 0.086f, -0.004f), new Vector3(0.15f, 0.008f, 0.09f), gold, new Vector3(-16f, 0f, 0f));
                    Part(h, "Handle", PrimitiveType.Cube,
                        new Vector3(0f, 0.145f, 0.052f), new Vector3(0.055f, 0.075f, 0.030f), woodDark,
                        new Vector3(-16f, 0f, 0f));
                    break;

                case 4: // 竹编提篮：细篾小篮，两道深色箍
                    Part(h, "Basket", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.068f, 0f), new Vector3(0.175f, 0.066f, 0.175f), bamboo, Vector3.zero);
                    Part(h, "Hoop_Low", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.022f, 0f), new Vector3(0.180f, 0.008f, 0.180f), woodDark, Vector3.zero);
                    Part(h, "Hoop_Top", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.126f, 0f), new Vector3(0.178f, 0.008f, 0.178f), woodDark, Vector3.zero);
                    Part(h, "Lid", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.138f, 0f), new Vector3(0.150f, 0.008f, 0.150f), bamboo, Vector3.zero);
                    break;

                case 5: // 闽南朱泥小壶：圆腹、短流、环把（壶嘴朝架左、提把朝架右，正面能看出侧影）
                    Part(h, "Foot", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.012f, 0f), new Vector3(0.090f, 0.012f, 0.090f), zhuni, Vector3.zero);
                    Part(h, "Pot", PrimitiveType.Sphere,
                        new Vector3(0f, 0.075f, 0f), new Vector3(0.150f, 0.112f, 0.150f), zhuni, Vector3.zero);
                    Part(h, "Spout", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.092f, -0.092f), new Vector3(0.020f, 0.042f, 0.020f), zhuni,
                        new Vector3(-58f, 0f, 0f));
                    Part(h, "Handle_Back", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.075f, 0.108f), new Vector3(0.016f, 0.040f, 0.016f), zhuni, Vector3.zero);
                    Part(h, "Handle_Top", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.113f, 0.084f), new Vector3(0.016f, 0.028f, 0.016f), zhuni,
                        new Vector3(90f, 0f, 0f));
                    Part(h, "Handle_Bottom", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.037f, 0.084f), new Vector3(0.016f, 0.028f, 0.016f), zhuni,
                        new Vector3(90f, 0f, 0f));
                    Part(h, "Knob", PrimitiveType.Sphere,
                        new Vector3(0f, 0.133f, 0f), new Vector3(0.028f, 0.020f, 0.028f), zhuni, Vector3.zero);
                    break;

                case 6: // 德化白瓷盖杯：白瓷"中国白"，杯身薄得透光
                    Part(h, "Cup", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.052f, 0f), new Vector3(0.105f, 0.048f, 0.105f), porc, Vector3.zero);
                    Part(h, "Foot", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.006f, 0f), new Vector3(0.060f, 0.006f, 0.060f), porc, Vector3.zero);
                    Part(h, "Lid", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.104f, 0f), new Vector3(0.098f, 0.010f, 0.098f), porc, Vector3.zero);
                    Part(h, "Knob", PrimitiveType.Sphere,
                        new Vector3(0f, 0.120f, 0f), new Vector3(0.026f, 0.020f, 0.026f), porc, Vector3.zero);
                    break;

                default: // 铜锁：簧片挂锁，搁在木枕上
                    Part(h, "Rest", PrimitiveType.Cube,
                        new Vector3(0f, 0.010f, 0f), new Vector3(0.145f, 0.020f, 0.075f), woodDark, Vector3.zero);
                    Part(h, "Body", PrimitiveType.Cube,
                        new Vector3(0f, 0.058f, 0f), new Vector3(0.110f, 0.092f, 0.048f), gold, Vector3.zero);
                    Part(h, "Shackle", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.118f, 0f), new Vector3(0.016f, 0.032f, 0.016f), gold,
                        new Vector3(0f, 0f, 90f));
                    break;
            }

            // 白纸签：柜内常见的做法是斜立一张小签，写名称年代。
            // 尺寸按真实标签取 11 × 5.5 cm，放在托板右前角、错开器物，
            // 不然一片白板挡在器物正前方，比没有标签还难看。
            Part(parent, $"Tag_{i}", PrimitiveType.Cube,
                new Vector3(front + 0.085f, baseY + 0.024f, z - 0.095f),
                new Vector3(0.006f, 0.055f, 0.115f), paperMat, new Vector3(0f, 0f, 32f));
        }

        static string ItemKey(int i)
        {
            switch (i)
            {
                case 0: return "QinghuaPlate";
                case 1: return "LacquerChest";
                case 2: return "TinCanister";
                case 3: return "RiceMold";
                case 4: return "BambooBasket";
                case 5: return "ZhuNiPot";
                case 6: return "BlancCup";
                default: return "BronzeLock";
            }
        }

        /// <summary>一片玻璃：建 Cube 后拆掉碰撞体，玻璃不该挡人也不该挡抓取射线。</summary>
        static void Pane(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = Part(parent, name, PrimitiveType.Cube, localPos, size, mat, Vector3.zero);
            if (go == null)
            {
                return;
            }

            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }
    }
}
