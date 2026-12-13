using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using ShanhaiBamin.Core;
using ShanhaiBamin.Interaction;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 茶厅（Z2）、厝厅（Z3）、海厅（Z4）的十五件器物，全部 Primitive 自拼。
    ///
    /// 分离成 partial 文件只是为了让一个文件别过千行，用的还是同一套
    /// Part / FitCollider / WireExhibit / MakeInfo 辅助，所以尺寸口径与山厅完全一致。
    ///
    /// 交互分配（每件只选一种，细则见大纲 5 节）：
    /// - 摇转两件：茶筛（绕竖轴摇）、焙茶笼（绕竖轴翻焙）
    /// - 其余十三件：检视，拿起可转、可缩放，松手归位
    ///
    /// 尺寸都按"放得进展台"来：展台台面 1.0 × 1.0 米，器物最大边长控制在 1.5 米内，
    /// 超出的（福船、燕尾脊、渔网）用托架或斜靠，不悬空。
    /// </summary>
    public static partial class HallArtifacts
    {
        static Material matGlaze, matBrick, matGold, matSail;

        static void EnsureFarMaterials()
        {
            if (matGlaze != null)
            {
                return;
            }

            // 建盏的兔毫釉几乎全黑，只有高光处泛褐，所以底色压到接近纯黑
            matGlaze = LoadOrCreate("M_ArtGlaze", Palette.Hex("#1F1B19"));
            // 烟炙砖：闽南红砖烧到发暗紫，不是鲜艳的朱红
            matBrick = LoadOrCreate("M_ArtBrick", Palette.Hex("#9A4A3A"));
            matGold = LoadOrCreate("M_ArtGold", Palette.Hex("#B08A3E"));
            matSail = LoadOrCreate("M_ArtSail", Palette.Hex("#D8CCB2"));
            // 12/12 换件新增：炒茶锅的铸铁与王船的船体、灯笼
            matIron = LoadOrCreate("M_ArtIron", Palette.Hex("#3A3A3C"));
            matIronDark = LoadOrCreate("M_ArtIronDark", Palette.Hex("#26262A"));
            matHull = LoadOrCreate("M_ArtHull", Palette.Hex("#6B4A2F"));
            matMast = LoadOrCreate("M_ArtMast", Palette.Hex("#8A6A42"));
            matLantern = LoadOrCreate("M_ArtLantern", Palette.Hex("#C4402E"));
        }

        static Material matIron, matIronDark, matHull, matMast, matLantern;

        // ================= 茶厅 · 闽北武夷 =================

        public static void BuildZ2(Transform museumRoot)
        {
            var plinthRoot = museumRoot.Find("Plinths");
            if (plinthRoot == null)
            {
                Debug.LogError("[HallArtifacts] 找不到 Plinths 根节点，茶厅器物未生成");
                return;
            }

            EnsureFarMaterials();

            BuildTeaRoaster(plinthRoot);
            BuildTeaSieve(plinthRoot);
            BuildJianBowl(plinthRoot);
            BuildTeaPan(plinthRoot);
            BuildTeaBasket(plinthRoot);

            Debug.Log("[HallArtifacts] 茶厅 5 件器物已就位");
        }

        /// <summary>6 焙茶笼：竹笼套在焙坑上，抓住整个笼子绕竖轴翻。</summary>
        static void BuildTeaRoaster(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 5, 2, "Artifact_TeaRoaster");

            Part(root, "Body", PrimitiveType.Cylinder,
                new Vector3(0f, 0.26f, 0f), new Vector3(0.5f, 0.26f, 0.5f), matBamboo, Vector3.zero);
            Part(root, "RimTop", PrimitiveType.Cylinder,
                new Vector3(0f, 0.5f, 0f), new Vector3(0.53f, 0.02f, 0.53f), matWood, Vector3.zero);
            Part(root, "RimBottom", PrimitiveType.Cylinder,
                new Vector3(0f, 0.04f, 0f), new Vector3(0.53f, 0.02f, 0.53f), matWood, Vector3.zero);
            Part(root, "Cap", PrimitiveType.Cylinder,
                new Vector3(0f, 0.555f, 0f), new Vector3(0.34f, 0.035f, 0.34f), matBamboo, Vector3.zero);

            // 四条竖骨：竹笼是靠骨架撑起来的，光有圆柱看着像纸筒
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI * 0.25f + i * Mathf.PI * 0.5f;
                Part(root, $"Rib_{i}", PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(a) * 0.24f, 0.27f, Mathf.Sin(a) * 0.24f),
                    new Vector3(0.025f, 0.46f, 0.025f), matWood, Vector3.zero);
            }

            FitCollider(root);
            var info = MakeInfo("Z2_06_TeaRoaster", "焙茶笼", "清末", "闽北武夷",
                "岩茶炭焙，笼置焙坑上，翻焙三次，火候差一分味道就变。",
                "毛竹", "竹篾编制，笼底留炭火孔");
            WireExhibit(root, info, 2.0f);
            MakeCrank(root, Vector3.up, 540f, springBack: false);
        }

        /// <summary>7 茶筛：平放的大筛，抓住绕竖轴摇，筛面微微倾斜。</summary>
        static void BuildTeaSieve(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 6, 2, "Artifact_TeaSieve");

            Part(root, "Mesh", PrimitiveType.Cylinder,
                new Vector3(0f, 0.12f, 0f), new Vector3(0.5f, 0.012f, 0.5f), matBamboo, new Vector3(4f, 0f, 0f));
            Part(root, "Hoop", PrimitiveType.Cylinder,
                new Vector3(0f, 0.13f, 0f), new Vector3(0.53f, 0.03f, 0.53f), matWood, new Vector3(4f, 0f, 0f));

            // 筛下的接末盘，没有它筛子看着是悬空的
            Part(root, "Tray", PrimitiveType.Cylinder,
                new Vector3(0f, 0.03f, 0f), new Vector3(0.44f, 0.02f, 0.44f), matClay, Vector3.zero);
            Part(root, "Foot", PrimitiveType.Cylinder,
                new Vector3(0f, 0.008f, 0f), new Vector3(0.3f, 0.008f, 0.3f), matWood, Vector3.zero);

            FitCollider(root);
            var info = MakeInfo("Z2_07_TeaSieve", "茶筛", "民国", "闽北武夷",
                "筛分茶末，粗的留，细的走，一筛分出三个等级。",
                "竹篾·细绢", "双层篾圈绷绢，按筛目分级");
            WireExhibit(root, info, 2.0f);
            MakeCrank(root, Vector3.up, 360f, springBack: true);
        }

        /// <summary>8 建盏：口径 12 cm 的束口盏，黑釉，只能拿起来看。</summary>
        static void BuildJianBowl(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 7, 2, "Artifact_JianBowl");

            Part(root, "Body", PrimitiveType.Cylinder,
                new Vector3(0f, 0.045f, 0f), new Vector3(0.11f, 0.035f, 0.11f), matGlaze, Vector3.zero);
            Part(root, "Lip", PrimitiveType.Cylinder,
                new Vector3(0f, 0.082f, 0f), new Vector3(0.122f, 0.007f, 0.122f), matGlaze, Vector3.zero);
            Part(root, "Foot", PrimitiveType.Cylinder,
                new Vector3(0f, 0.006f, 0f), new Vector3(0.05f, 0.006f, 0.05f), matGlaze, Vector3.zero);

            // 盏内一道浅色的釉线，是建盏最好认的特征
            Part(root, "GlazeLine", PrimitiveType.Cylinder,
                new Vector3(0f, 0.078f, 0f), new Vector3(0.094f, 0.002f, 0.094f), matBrick, Vector3.zero);

            FitCollider(root);
            var info = MakeInfo("Z2_08_JianBowl", "建盏", "宋代", "闽北建阳",
                "宋代斗茶首选，兔毫、油滴都是窑变，一窑难得几只好盏。",
                "铁胎黑釉", "龙窑柴烧，窑变出兔毫油滴");
            WireExhibit(root, info, 1.6f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.28f);
        }

        /// <summary>9 茶则：量茶的竹片，一则为一次冲泡的量。</summary>
        /// <summary>9 炒茶锅：岩茶「双炒双揉」的第一道火候。12/12 网络核对后替换原茶则（瑞泉岩茶博物馆古法工具清单有实物）。</summary>
        static void BuildTeaPan(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 8, 2, "Artifact_TeaFryingPan");

            // 厚壁浅盆：锅身 + 口沿一圈卷边，内膛是一块略沉的深色锅底
            Part(root, "Bowl", PrimitiveType.Cylinder,
                new Vector3(0f, 0.085f, 0f), new Vector3(0.44f, 0.17f, 0.44f), matIron, Vector3.zero);
            Part(root, "Inner", PrimitiveType.Cylinder,
                new Vector3(0f, 0.11f, 0f), new Vector3(0.38f, 0.03f, 0.38f), matIronDark, Vector3.zero);
            Part(root, "Rim", PrimitiveType.Cylinder,
                new Vector3(0f, 0.18f, 0f), new Vector3(0.48f, 0.02f, 0.48f), matIron, Vector3.zero);

            // 木柄斜插在锅沿一侧，热锅不烫手
            Part(root, "Handle", PrimitiveType.Cylinder,
                new Vector3(0.29f, 0.21f, 0f), new Vector3(0.035f, 0.40f, 0.035f), matWood, new Vector3(0f, 0f, -70f));

            FitCollider(root);
            var info = MakeInfo("Z2_09_TeaFryingPan", "炒茶锅", "清末", "闽北武夷",
                "岩茶看青做青、双炒双揉，高温锁香全在这一口锅，火候差一分味道就变。",
                "生铁", "翻砂浇铸，锅底厚、锅沿薄");
            WireExhibit(root, info, 1.8f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.35f);
        }

        /// <summary>10 竹焙篓：装茶运输的长竹篓，透气防潮。</summary>
        static void BuildTeaBasket(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 9, 2, "Artifact_TeaBasket");

            Part(root, "Body", PrimitiveType.Cylinder,
                new Vector3(0f, 0.38f, 0f), new Vector3(0.3f, 0.38f, 0.3f), matBamboo, Vector3.zero);
            Part(root, "Base", PrimitiveType.Cylinder,
                new Vector3(0f, 0.02f, 0f), new Vector3(0.32f, 0.02f, 0.32f), matWood, Vector3.zero);
            // 三道竹箍，竹器的箍间距比看起来重要，等差排下来才像活干过的
            Part(root, "Hoop1", PrimitiveType.Cylinder,
                new Vector3(0f, 0.12f, 0f), new Vector3(0.315f, 0.012f, 0.315f), matWood, Vector3.zero);
            Part(root, "Hoop2", PrimitiveType.Cylinder,
                new Vector3(0f, 0.38f, 0f), new Vector3(0.315f, 0.012f, 0.315f), matWood, Vector3.zero);
            Part(root, "Hoop3", PrimitiveType.Cylinder,
                new Vector3(0f, 0.64f, 0f), new Vector3(0.315f, 0.012f, 0.315f), matWood, Vector3.zero);
            Part(root, "Handle", PrimitiveType.Cylinder,
                new Vector3(0f, 0.8f, 0f), new Vector3(0.035f, 0.09f, 0.035f), matWood, new Vector3(0f, 0f, 90f));

            FitCollider(root);
            var info = MakeInfo("Z2_10_TeaBasket", "竹焙篓", "民国", "闽北武夷",
                "装茶运输，竹壁透气防潮，一篓装到山下不返青。",
                "毛竹", "六角眼编法，篓口加盖");
            WireExhibit(root, info, 2.0f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.55f);
        }

        // ================= 厝厅 · 闽南 =================

        public static void BuildZ3(Transform museumRoot)
        {
            var plinthRoot = museumRoot.Find("Plinths");
            if (plinthRoot == null)
            {
                Debug.LogError("[HallArtifacts] 找不到 Plinths 根节点，厝厅器物未生成");
                return;
            }

            EnsureFarMaterials();

            BuildSwallowRidge(plinthRoot);
            BuildRedBrick(plinthRoot);
            BuildStoneLion(plinthRoot);
            BuildDoorGod(plinthRoot);
            BuildCourtyardStone(plinthRoot);

            Debug.Log("[HallArtifacts] 厝厅 5 件器物已就位");
        }

        /// <summary>
        /// 11 燕尾脊：屋脊两头上翘分叉，形似燕尾。
        ///
        /// 12/13 之前是五块 Cube 拼的示意件，放大到 1.6 倍还顶穿了玻璃罩，
        /// 最后被 FitGlassCases 判成"过大件"，连罩子都删了。
        ///
        /// 这一版照闽南"鼎盖脊"实构重做，全长控制在 1.55 m 以内，
        /// 由 FitGlassCases 配一个 1.65 × 0.6 的大玻璃柜。
        ///
        /// 形体依据（闽南红砖厝实构）：
        /// - 正脊断面呈「工」字：下枋、束腰（脊堵）、上枋三层叠砌，脊顶压白灰
        /// - 脊堵正面贴剪瓷雕（剪黏）花卉卷草，中央置风狮爷
        /// - 屋面红板瓦，檐口有瓦当（圆头）与滴水（尖头）
        /// - 尾端不是折角上去，而是一段弧：瓦作一层层叠出弧度，末端再分叉成燕尾
        /// </summary>
        static void BuildSwallowRidge(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 10, 3, "Artifact_SwallowRidge");
            if (root == null)
            {
                return;
            }

            EnsureCeramicMaterials();

            // 脊身直段 0.92 + 两端各 0.26 的圆弧 = 全长约 1.5 m。
            // FitGlassCases 的"过大件"线是 2.0 m，这件仍能配玻璃柜。
            const float span = 0.92f;
            const float half = span * 0.5f;
            const float roofDrop = 0.26f;   // 单坡进深
            const float slopeDeg = 20f;

            // ---------- 1) 石座 ----------
            Part(root, "Base", PrimitiveType.Cube,
                new Vector3(0f, 0.035f, 0f), new Vector3(span + 0.34f, 0.07f, 0.46f),
                matStone, Vector3.zero);

            var upper = new GameObject("Upper").transform;
            upper.SetParent(root, false);
            upper.localPosition = new Vector3(0f, 0.07f, 0f);

            // ---------- 2) 两坡屋面 ----------
            for (int s = -1; s <= 1; s += 2)
            {
                var slope = new GameObject(s < 0 ? "Roof_South" : "Roof_North").transform;
                slope.SetParent(upper, false);
                slope.localPosition = new Vector3(0f, 0.13f, s * 0.04f);
                slope.localRotation = Quaternion.Euler(s * slopeDeg, 0f, 0f);

                Part(slope, "Deck", PrimitiveType.Cube,
                    new Vector3(0f, 0f, s * roofDrop * 0.5f),
                    new Vector3(span + 0.20f, 0.022f, roofDrop),
                    matTileRed, Vector3.zero);

                // 筒瓦垄
                for (int i = 0; i < 7; i++)
                {
                    float x = -0.45f + i * 0.15f;
                    Part(slope, $"Tile_{i}", PrimitiveType.Cube,
                        new Vector3(x, 0.020f, s * roofDrop * 0.5f),
                        new Vector3(0.05f, 0.020f, roofDrop - 0.02f),
                        matTileRed, new Vector3(s * 4f, 0f, 0f));
                }

                // 檐口瓦当（圆片）+ 滴水（菱形，转 45°）
                for (int i = 0; i < 6; i++)
                {
                    float x = -0.42f + i * 0.17f;
                    Part(slope, $"Wadang_{i}", PrimitiveType.Cylinder,
                        new Vector3(x, 0.004f, s * (roofDrop - 0.006f)),
                        new Vector3(0.055f, 0.004f, 0.055f),
                        matTileRed, new Vector3(90f, 0f, 0f));

                    Part(slope, $"Dishui_{i}", PrimitiveType.Cube,
                        new Vector3(x + 0.085f, -0.004f, s * (roofDrop + 0.012f)),
                        new Vector3(0.05f, 0.05f, 0.008f),
                        matTileRed, new Vector3(0f, 0f, 45f));
                }
            }

            // ---------- 3) 正脊：工字断面 ----------
            const float ridgeBase = 0.30f;

            Part(upper, "Ridge_Lower", PrimitiveType.Cube,
                new Vector3(0f, ridgeBase, 0f), new Vector3(span, 0.05f, 0.26f),
                matBrick, Vector3.zero);

            // 束腰（脊堵）：窄一圈，正面贴剪瓷雕
            Part(upper, "Ridge_Waist", PrimitiveType.Cube,
                new Vector3(0f, ridgeBase + 0.048f, 0f), new Vector3(span - 0.06f, 0.058f, 0.19f),
                matBrick, Vector3.zero);

            Part(upper, "Ridge_Upper", PrimitiveType.Cube,
                new Vector3(0f, ridgeBase + 0.10f, 0f), new Vector3(span, 0.046f, 0.25f),
                matBrick, Vector3.zero);

            // 脊顶白灰压条
            Part(upper, "Ridge_Cap", PrimitiveType.Cube,
                new Vector3(0f, ridgeBase + 0.128f, 0f), new Vector3(span, 0.012f, 0.27f),
                matStone, Vector3.zero);

            // ---------- 4) 脊堵剪瓷雕 ----------
            BuildRidgeOrnaments(upper, ridgeBase + 0.048f);

            // ---------- 5) 燕尾：圆弧起翘 + 分叉 ----------
            BuildSwallowTails(upper, ridgeBase + 0.08f, half);

            FitCollider(root);

            var info = MakeInfo("Z3_11_SwallowRidge", "燕尾脊构件", "清代", "闽南",
                "屋脊两端上翘分叉，像燕子尾；脊越高，说明这家人出的举人越多。",
                "红砖·板瓦·剪瓷",
                "工字脊三层叠砌，束腰贴剪瓷雕，尾端起翘约 80° 后分叉成燕尾");
            WireExhibit(root, info, 2.2f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.55f);
        }

        /// <summary>
        /// 脊堵上的剪瓷雕：中央风狮爷，两侧卷草。
        /// 剪黏是把彩瓷碗敲成小片贴上去，所以用大小不一、深浅错落的小块拼，
        /// 不做规整等距的圆球——等距排一排会看成"led 灯条"。
        /// </summary>
        static void BuildRidgeOrnaments(Transform upper, float y)
        {
            // 中央风狮爷：身 + 头 + 耳 + 尾，坐在脊堵正面上
            Part(upper, "Lion_Body", PrimitiveType.Cube,
                new Vector3(0f, y + 0.022f, -0.085f), new Vector3(0.085f, 0.062f, 0.055f),
                matCeramicGreen, Vector3.zero);
            Part(upper, "Lion_Head", PrimitiveType.Sphere,
                new Vector3(0f, y + 0.072f, -0.088f), new Vector3(0.070f, 0.065f, 0.058f),
                matCeramicGreen, Vector3.zero);
            Part(upper, "Lion_EarL", PrimitiveType.Cube,
                new Vector3(-0.032f, y + 0.098f, -0.088f), new Vector3(0.020f, 0.026f, 0.016f),
                matCeramicGreen, new Vector3(0f, 0f, 20f));
            Part(upper, "Lion_EarR", PrimitiveType.Cube,
                new Vector3(0.032f, y + 0.098f, -0.088f), new Vector3(0.020f, 0.026f, 0.016f),
                matCeramicGreen, new Vector3(0f, 0f, -20f));
            Part(upper, "Lion_Tail", PrimitiveType.Cube,
                new Vector3(0f, y + 0.070f, -0.062f), new Vector3(0.018f, 0.05f, 0.018f),
                matCeramicGreen, new Vector3(-30f, 0f, 0f));

            // 两侧卷草：一列错落小块，越靠外越小，深浅不一
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float t = i / 3f;
                    float x = s * (0.09f + t * 0.30f);
                    float size = 0.072f - t * 0.026f;
                    float lift = Mathf.Sin(t * Mathf.PI) * 0.016f;
                    Part(upper, $"Scroll_{s}_{i}", PrimitiveType.Sphere,
                        new Vector3(x, y + 0.014f + lift, -0.082f - t * 0.004f),
                        new Vector3(size, size * 0.85f, size * 0.55f),
                        i % 2 == 0 ? matCeramicBlue : matGold,
                        new Vector3(0f, 0f, (i % 2 == 0 ? 1f : -1f) * (18f + t * 20f)));
                }

                // 卷草下的白灰线脚
                Part(upper, $"Filigree_{s}", PrimitiveType.Cube,
                    new Vector3(s * 0.22f, y - 0.022f, -0.088f), new Vector3(0.40f, 0.009f, 0.012f),
                    matStone, Vector3.zero);
            }
        }

        /// <summary>
        /// 燕尾：以脊端为圆心、半径 0.26 m 的圆弧，8 段等分走到 80°，
        /// 末端再分叉成两片。
        ///
        /// 为什么用圆弧而不是几段折线：
        /// 折线会露出棱角（第一版实机截图里就是三段错开的方块，像摔断的砖），
        /// 而燕尾的"飞"恰恰来自那条连续上翘的弧。分段之间用 1.3 倍段长互相压住，
        /// 接缝不可见。
        /// </summary>
        static void BuildSwallowTails(Transform upper, float y, float half)
        {
            const int steps = 14;
            const float radius = 0.26f;
            const float sweep = 80f;    // 从水平起翘到 80°

            for (int s = -1; s <= 1; s += 2)
            {
                // 脊端收头块：把直段与圆弧接上，避免端头是个尖角
                Part(upper, $"TailBase_{s}", PrimitiveType.Cube,
                    new Vector3(s * (half - 0.01f), y + 0.02f, 0f),
                    new Vector3(0.09f, 0.19f, 0.25f),
                    matBrick, Vector3.zero);

                float cx = s * half;
                float cy = y;

                for (int i = 0; i < steps; i++)
                {
                    float t0 = sweep * i / steps;
                    float t1 = sweep * (i + 1) / steps;
                    float mid = (t0 + t1) * 0.5f;
                    float rad = mid * Mathf.Deg2Rad;
                    float segLen = radius * (t1 - t0) * Mathf.Deg2Rad * 1.6f;

                    // 圆心在脊端内侧，弧点从圆心沿半径方向量出去
                    float px = s * half + s * radius * Mathf.Sin(rad);
                    float py = y + radius * (1f - Mathf.Cos(rad));

                    float taper = 1f - i / (float)steps * 0.55f;

                    Part(upper, $"Tail_{s}_{i}", PrimitiveType.Cube,
                        new Vector3(px, py, 0f),
                        new Vector3(segLen, 0.11f * taper, 0.23f * taper),
                        matBrick, new Vector3(0f, 0f, -mid * s));

                    // 段上的瓦线
                    Part(upper, $"TailTile_{s}_{i}", PrimitiveType.Cube,
                        new Vector3(px + s * 0.006f, py + 0.055f * taper, 0f),
                        new Vector3(segLen * 0.95f, 0.012f, 0.235f * taper),
                        matTileRed, new Vector3(0f, 0f, -mid * s));
                }

                // 分叉：从弧末端向两侧张开的两片燕尾
                float endRad = sweep * Mathf.Deg2Rad;
                float ex = s * half + s * radius * Mathf.Sin(endRad);
                float ey = y + radius * (1f - Mathf.Cos(endRad));

                for (int fork = -1; fork <= 1; fork += 2)
                {
                    // 分叉不是从竖直方向张开，而是顺着弧的切线再各偏 14°：
                    // 这样两片燕尾是"从弧上甩出去"的，不会像两根插在角上的棍子。
                    float forkDeg = sweep + fork * 14f;
                    float fr = forkDeg * Mathf.Deg2Rad;
                    float len = 0.14f;

                    float fx = ex + s * Mathf.Cos(fr) * len * 0.5f;
                    float fy = ey + Mathf.Sin(fr) * len * 0.5f;

                    Part(upper, $"Fork_{s}_{fork}", PrimitiveType.Cube,
                        new Vector3(fx, fy, 0f), new Vector3(len, 0.042f, 0.13f),
                        matBrick, new Vector3(0f, 0f, -forkDeg * s));

                    // 尾尖收头：深色琉璃
                    Part(upper, $"Tip_{s}_{fork}", PrimitiveType.Cube,
                        new Vector3(fx + s * Mathf.Cos(fr) * len * 0.60f,
                                    fy + Mathf.Sin(fr) * len * 0.60f, 0f),
                        new Vector3(0.055f, 0.032f, 0.10f),
                        matGlaze, new Vector3(0f, 0f, -forkDeg * s));
                }
            }
        }

        /// <summary>剪瓷雕用的彩色瓷片：青花蓝、釉绿、红瓦。</summary>
        static void EnsureCeramicMaterials()
        {
            if (matCeramicBlue != null)
            {
                return;
            }

            matCeramicBlue = LoadOrCreate("M_ArtCeramicBlue", Palette.Hex("#3E6D9C"));
            matCeramicGreen = LoadOrCreate("M_ArtCeramicGreen", Palette.Hex("#4E7A52"));
            matTileRed = LoadOrCreate("M_ArtTileRed", Palette.Hex("#B0553E"));
        }

        static Material matCeramicBlue, matCeramicGreen, matTileRed;
        /// <summary>人物类展品的材质：红衣、肤色，以及簪花围用的三种花色与银。</summary>
        static Material matRobe, matSkin, matSilver, matFlowerPink, matFlowerWhite, matFlowerYellow;

        static void EnsureCharacterMaterials()
        {
            if (matRobe != null)
            {
                return;
            }

            matRobe = LoadOrCreate("M_ArtRobe", Palette.Hex("#A63A2E"));
            matSkin = LoadOrCreate("M_ArtSkin", Palette.Hex("#E3C3A2"));
            matSilver = LoadOrCreate("M_ArtSilver", Palette.Hex("#C9CDD2"));
            matFlowerPink = LoadOrCreate("M_ArtFlowerPink", Palette.Hex("#D97F93"));
            matFlowerWhite = LoadOrCreate("M_ArtFlowerWhite", Palette.Hex("#F1EADB"));
            matFlowerYellow = LoadOrCreate("M_ArtFlowerYellow", Palette.Hex("#E6C05A"));
        }



        /// <summary>12 红砖：烟炙砖，砖面烧出斜纹，砌法叫「出砖入石」。</summary>
        static void BuildRedBrick(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 11, 3, "Artifact_RedBrick");

            // 三块平砌打底、两块立砌、一块斜靠：一小段"出砖入石"的样板
            for (int i = 0; i < 2; i++)
            {
                Part(root, $"BrickFlat_{i}", PrimitiveType.Cube,
                    new Vector3(-0.14f + i * 0.28f, 0.03f, 0f), new Vector3(0.24f, 0.06f, 0.12f),
                    matBrick, Vector3.zero);
            }

            Part(root, "BrickUp", PrimitiveType.Cube,
                new Vector3(0f, 0.12f, 0f), new Vector3(0.24f, 0.12f, 0.06f), matBrick, Vector3.zero);

            // 白石一块，红白相间才是"出砖入石"
            Part(root, "Stone", PrimitiveType.Cube,
                new Vector3(0.3f, 0.05f, 0f), new Vector3(0.18f, 0.1f, 0.14f), matStone, new Vector3(0f, 14f, 0f));

            Part(root, "BrickLean", PrimitiveType.Cube,
                new Vector3(-0.3f, 0.09f, 0f), new Vector3(0.24f, 0.06f, 0.12f), matBrick,
                new Vector3(0f, 0f, 24f));

            FitCollider(root);
            var info = MakeInfo("Z3_12_RedBrick", "烟炙红砖", "清末", "闽南",
                "烟炙砖，砖面烧出斜纹，砌法叫「出砖入石」，红白相间。",
                "闽南红壤黏土", "砖窑闷水成红色，砖面留斜纹");
            WireExhibit(root, info, 1.8f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.3f);
        }

        /// <summary>
        /// 13 石狮：公狮踩球、母狮护幼，守门镇宅。
        ///
        /// 原版是一只球头 + 方身的"狗"。闽南石狮的识别点全在细节上：
        /// 须弥座、蹲坐的后腿、直立的前爪、螺旋卷毛、张口露齿、颈铃、绣球。
        /// 这一版把这些逐件做出来，共 60 余个部件。
        /// </summary>
        static void BuildStoneLion(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 12, 3, "Artifact_StoneLion");
            if (root == null)
            {
                return;
            }

            // 展台在厝厅是转 220° 贴墙摆的，器物默认朝 +Z 就等于朝墙。
            // 转 180° 让狮脸对着通道，观众进门看到的是正面而不是屁股。
            root.localRotation = Quaternion.Euler(0f, 180f, 0f);

            // ---------- 须弥座：下枋 / 束腰 / 上枋 ----------
            Part(root, "Pedestal_Low", PrimitiveType.Cube,
                new Vector3(0f, 0.025f, 0f), new Vector3(0.46f, 0.050f, 0.36f), matStone, Vector3.zero);
            Part(root, "Pedestal_Waist", PrimitiveType.Cube,
                new Vector3(0f, 0.062f, 0f), new Vector3(0.40f, 0.026f, 0.31f), matStone, Vector3.zero);
            Part(root, "Pedestal_Top", PrimitiveType.Cube,
                new Vector3(0f, 0.088f, 0f), new Vector3(0.44f, 0.026f, 0.34f), matStone, Vector3.zero);

            // ---------- 蹲坐的躯干 ----------
            // 臀部靠后、胸廓靠前，两段球体叠出蹲姿的重心
            Part(root, "Haunch", PrimitiveType.Sphere,
                new Vector3(0f, 0.20f, -0.075f), new Vector3(0.255f, 0.215f, 0.235f), matStone, Vector3.zero);
            Part(root, "Chest", PrimitiveType.Sphere,
                new Vector3(0f, 0.285f, 0.030f), new Vector3(0.200f, 0.190f, 0.165f), matStone, Vector3.zero);
            Part(root, "Back", PrimitiveType.Cube,
                new Vector3(0f, 0.275f, -0.020f), new Vector3(0.185f, 0.170f, 0.190f), matStone, Vector3.zero);

            // 后腿蹲下、前腿直立，爪前伸——这是"蹲狮"与"立狮"的分界
            for (int s = -1; s <= 1; s += 2)
            {
                Part(root, s < 0 ? "HindLeg_L" : "HindLeg_R", PrimitiveType.Cylinder,
                    new Vector3(s * 0.095f, 0.145f, -0.055f), new Vector3(0.075f, 0.055f, 0.080f),
                    matStone, new Vector3(0f, 0f, s * 12f));
                Part(root, s < 0 ? "HindPaw_L" : "HindPaw_R", PrimitiveType.Cube,
                    new Vector3(s * 0.100f, 0.108f, 0.010f), new Vector3(0.085f, 0.036f, 0.120f),
                    matStone, Vector3.zero);

                Part(root, s < 0 ? "FrontLeg_L" : "FrontLeg_R", PrimitiveType.Cylinder,
                    new Vector3(s * 0.082f, 0.215f, 0.170f), new Vector3(0.058f, 0.100f, 0.058f),
                    matStone, Vector3.zero);
                Part(root, s < 0 ? "FrontPaw_L" : "FrontPaw_R", PrimitiveType.Cube,
                    new Vector3(s * 0.082f, 0.118f, 0.205f), new Vector3(0.080f, 0.040f, 0.105f),
                    matStone, Vector3.zero);

                for (int t = 0; t < 3; t++)
                {
                    Part(root, $"Toe_{s}_{t}", PrimitiveType.Cube,
                        new Vector3(s * 0.082f + (t - 1) * 0.024f, 0.112f, 0.255f),
                        new Vector3(0.016f, 0.024f, 0.030f), matStone, Vector3.zero);
                }
            }

            // ---------- 头 ----------
            Part(root, "Head", PrimitiveType.Sphere,
                new Vector3(0f, 0.462f, 0.112f), new Vector3(0.235f, 0.220f, 0.215f), matStone, Vector3.zero);
            Part(root, "Muzzle", PrimitiveType.Cube,
                new Vector3(0f, 0.432f, 0.258f), new Vector3(0.130f, 0.100f, 0.090f), matStone, Vector3.zero);

            // 张口露齿
            Part(root, "Mouth", PrimitiveType.Cube,
                new Vector3(0f, 0.410f, 0.298f), new Vector3(0.104f, 0.034f, 0.022f), matGlaze, Vector3.zero);
            // 只做两颗獠牙 + 两颗门牙：一排等距小方块看起来像栅栏，不像牙
            for (int t = 0; t < 2; t++)
            {
                float x = -0.026f + t * 0.052f;
                Part(root, $"Fang_{t}", PrimitiveType.Cube,
                    new Vector3(x, 0.424f, 0.304f), new Vector3(0.011f, 0.020f, 0.010f),
                    matSail, Vector3.zero);
                Part(root, $"Tooth_{t}", PrimitiveType.Cube,
                    new Vector3(x * 0.42f, 0.400f, 0.304f), new Vector3(0.009f, 0.012f, 0.008f),
                    matSail, Vector3.zero);
            }

            Part(root, "Nose", PrimitiveType.Sphere,
                new Vector3(0f, 0.456f, 0.290f), new Vector3(0.062f, 0.046f, 0.046f), matStone, Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Part(root, s < 0 ? "Eye_L" : "Eye_R", PrimitiveType.Sphere,
                    new Vector3(s * 0.066f, 0.492f, 0.262f), new Vector3(0.046f, 0.046f, 0.036f),
                    matGlaze, Vector3.zero);
                Part(root, s < 0 ? "Brow_L" : "Brow_R", PrimitiveType.Cube,
                    new Vector3(s * 0.070f, 0.516f, 0.252f), new Vector3(0.076f, 0.022f, 0.032f),
                    matStone, new Vector3(0f, 0f, s * -16f));
                Part(root, s < 0 ? "Ear_L" : "Ear_R", PrimitiveType.Cube,
                    new Vector3(s * 0.118f, 0.500f, 0.100f), new Vector3(0.048f, 0.062f, 0.036f),
                    matStone, new Vector3(0f, 0f, s * 20f));
            }

            // ---------- 螺旋卷毛：三圈共 24 颗 ----------
            // 石狮的鬃毛是一颗颗卷成螺状的，不是一坨；大小交替才有层次的暗示
            for (int row = 0; row < 3; row++)
            {
                const int n = 7;
                // 三圈围着头心（y=0.455）上下错开 5 cm，半径递减——
                // 原来是行高一路往上加，三圈叠在头顶，看着像戴了顶帽子。
                float y = 0.420f + row * 0.046f;
                float radius = 0.160f - row * 0.016f;

                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.PI * 2f * i / n + row * 0.4f;
                    float zc = Mathf.Sin(a) * radius;
                    // 只做后脑与两侧的卷毛：正前方要留给脸和口鼻，
                    // 之前整圈都做，结果鬃毛糊在脸上，整只狮看不出正反。
                    if (zc > 0.115f)
                    {
                        continue;
                    }

                    float size = (i % 2 == 0) ? 0.040f : 0.033f;
                    Part(root, $"Curl_{row}_{i}", PrimitiveType.Sphere,
                        new Vector3(Mathf.Cos(a) * radius, y, zc + 0.085f),
                        new Vector3(size, size, size), matStone, Vector3.zero);
                }
            }

            // ---------- 颈铃 ----------
            Part(root, "Collar", PrimitiveType.Cylinder,
                new Vector3(0f, 0.330f, 0.135f), new Vector3(0.095f, 0.014f, 0.075f),
                matGold, new Vector3(72f, 0f, 0f));
            Part(root, "Bell", PrimitiveType.Sphere,
                new Vector3(0f, 0.300f, 0.175f), new Vector3(0.055f, 0.058f, 0.050f), matGold, Vector3.zero);

            // ---------- 尾巴 ----------
            Part(root, "Tail_A", PrimitiveType.Cube,
                new Vector3(0f, 0.215f, -0.195f), new Vector3(0.050f, 0.130f, 0.045f),
                matStone, new Vector3(-28f, 0f, 0f));
            Part(root, "Tail_B", PrimitiveType.Cube,
                new Vector3(0f, 0.310f, -0.235f), new Vector3(0.055f, 0.110f, 0.050f),
                matStone, new Vector3(-58f, 0f, 0f));
            Part(root, "Tail_Tuft", PrimitiveType.Sphere,
                new Vector3(0f, 0.365f, -0.245f), new Vector3(0.075f, 0.070f, 0.070f), matStone, Vector3.zero);

            // ---------- 绣球：公狮踩球 ----------
            Part(root, "Ball", PrimitiveType.Sphere,
                new Vector3(0.115f, 0.118f, 0.215f), new Vector3(0.125f, 0.125f, 0.125f), matStone, Vector3.zero);
            Part(root, "Ribbon_A", PrimitiveType.Cube,
                new Vector3(0.115f, 0.118f, 0.215f), new Vector3(0.135f, 0.020f, 0.135f),
                matStone, new Vector3(24f, 0f, 32f));
            Part(root, "Ribbon_B", PrimitiveType.Cube,
                new Vector3(0.115f, 0.118f, 0.215f), new Vector3(0.135f, 0.020f, 0.135f),
                matStone, new Vector3(-24f, 0f, -32f));

            FitCollider(root);
            var info = MakeInfo("Z3_13_StoneLion", "石狮", "清代", "闽南",
                "守门镇宅，公狮踩球、母狮护幼。闽南石雕一刀下去不返工，先打粗坯再逐层收细。",
                "花岗岩（泉州白）",
                "整石圆雕：须弥座三段，鬃毛三圈共二十四颗卷螺，绣球带交叉绶带");
            WireExhibit(root, info, 2.0f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.5f);
        }

        /// <summary>14 木雕门神：门板彩绘，秦琼尉迟恭分立左右，年年重描。</summary>
        static void BuildDoorGod(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 13, 3, "Artifact_DoorGod");

            Part(root, "Board", PrimitiveType.Cube,
                new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 1.15f, 0.05f), matWood, Vector3.zero);
            // 袍身的红：门神画的主色，整块板子有一半是这身红
            Part(root, "Robe", PrimitiveType.Cube,
                new Vector3(0f, 0.42f, 0.032f), new Vector3(0.34f, 0.6f, 0.02f), matBrick, Vector3.zero);
            Part(root, "Belt", PrimitiveType.Cube,
                new Vector3(0f, 0.5f, 0.05f), new Vector3(0.34f, 0.06f, 0.02f), matGold, Vector3.zero);
            Part(root, "Face", PrimitiveType.Sphere,
                new Vector3(0f, 0.86f, 0.04f), new Vector3(0.16f, 0.18f, 0.08f), matSail, Vector3.zero);
            Part(root, "Crown", PrimitiveType.Cube,
                new Vector3(0f, 0.99f, 0.04f), new Vector3(0.22f, 0.1f, 0.06f), matGold, Vector3.zero);

            // 斜靠的支撑：门板竖直立在台面上不稳，加一根后撑
            Part(root, "Prop", PrimitiveType.Cube,
                new Vector3(0f, 0.18f, -0.16f), new Vector3(0.3f, 0.36f, 0.04f), matWood, new Vector3(26f, 0f, 0f));

            FitCollider(root);
            var info = MakeInfo("Z3_14_DoorGod", "木雕门神", "清末", "闽南",
                "门板彩绘，秦琼尉迟恭分立左右，年年重描。",
                "樟木", "浮雕加彩绘，贴金描线");
            WireExhibit(root, info, 2.0f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.7f);
        }

        /// <summary>15 天井石：四面坡向中央，雨水「四水归堂」。</summary>
        static void BuildCourtyardStone(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 14, 3, "Artifact_CourtyardStone");

            Part(root, "Floor", PrimitiveType.Cube,
                new Vector3(0f, 0.075f, 0f), new Vector3(1.0f, 0.15f, 0.42f), matStone, Vector3.zero);
            Part(root, "Gutter_N", PrimitiveType.Cube,
                new Vector3(0f, 0.16f, 0.2f), new Vector3(1.0f, 0.03f, 0.05f), matStone, new Vector3(-6f, 0f, 0f));
            Part(root, "Gutter_S", PrimitiveType.Cube,
                new Vector3(0f, 0.16f, -0.2f), new Vector3(1.0f, 0.03f, 0.05f), matStone, new Vector3(6f, 0f, 0f));
            // 中央的低洼：四条坡汇到这一处，是"归堂"的落水点
            Part(root, "Basin", PrimitiveType.Cylinder,
                new Vector3(0f, 0.152f, 0f), new Vector3(0.3f, 0.004f, 0.22f), matGlaze, Vector3.zero);

            FitCollider(root);
            var info = MakeInfo("Z3_15_CourtyardStone", "天井石", "清代", "闽南",
                "天井四面坡向中央，雨水「四水归堂」，肥水不外流。",
                "花岗岩", "条石铺砌，中间留排水孔");
            WireExhibit(root, info, 2.0f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.5f);
        }

        // ================= 海厅 · 闽南沿海 =================

        public static void BuildZ4(Transform museumRoot)
        {
            var plinthRoot = museumRoot.Find("Plinths");
            if (plinthRoot == null)
            {
                Debug.LogError("[HallArtifacts] 找不到 Plinths 根节点，海厅器物未生成");
                return;
            }

            EnsureFarMaterials();

            BuildHeroFuchuan(museumRoot, plinthRoot);
            BuildFishingNet(plinthRoot);
            BuildMazuStatue(plinthRoot);
            BuildXunpuHeaddress(plinthRoot);
            BuildWangchuan(plinthRoot);

            Debug.Log("[HallArtifacts] 海厅 5 件器物已就位（含福船大件）");
        }

        /// <summary>
        /// 16 福船：从展台小模型升级成 1:2 复原大船，落地摆在海厅北段、
        /// 船头朝海。大件不可抓取（三米的船抓起来既不合理也拿不动），
        /// 靠走近弹卡片讲解；脚下垫一块船台，命名沿用 Plinth_15 让
        /// 展台计数、铭牌挂接都照旧工作。
        /// </summary>
        static void BuildHeroFuchuan(Transform museumRoot, Transform plinthRoot)
        {
            // 船台：替代原来的 1×1 展台，是一块 2.8 × 1.5 的木台
            var platform = new GameObject("Plinth_15_Z4");
            platform.transform.SetParent(plinthRoot, false);
            // U 形平面：海厅整体挪到东臂 (30,53)，船台跟着走
            platform.transform.position = new Vector3(30f, 0f, 57.3f);

            var deck = Part(platform.transform, "Deck", PrimitiveType.Cube,
                new Vector3(0f, 0.25f, 0f), new Vector3(2.8f, 0.5f, 1.5f), matWood, Vector3.zero);
            // Part 会把部件碰撞体删掉统一收口，但船台不是抓取件，
            // 没有碰撞体玩家会直接走进船身，这里单独补回一个。
            deck.AddComponent<BoxCollider>();

            // 深色铭牌嵌在船台正面（朝南，观众进门先看到）。
            // M_Plate 与普通展台共用一块材质（SceneBuilder 已建过）。
            Part(platform.transform, "Plate", PrimitiveType.Cube,
                new Vector3(0f, 0.35f, -0.76f), new Vector3(0.5f, 0.22f, 0.02f),
                LoadOrCreate("M_Plate", Palette.Hex("#2E2C28")), new Vector3(-12f, 0f, 0f));

            var root = new GameObject("Hero_Fuchuan").transform;
            root.SetParent(platform.transform, false);
            root.localPosition = new Vector3(0f, 0.5f, 0.05f);

            // 船身：龙骨以上高约 1 m，总长 3 m，艏艉上翘是福船的识别特征
            Part(root, "HullMid", PrimitiveType.Cube,
                new Vector3(0f, 0.45f, 0f), new Vector3(1.5f, 0.7f, 1.8f), matWood, Vector3.zero);
            Part(root, "HullBow", PrimitiveType.Cube,
                new Vector3(0f, 0.6f, 1.3f), new Vector3(1.0f, 0.6f, 0.7f), matWood, new Vector3(-16f, 0f, 0f));
            Part(root, "HullStern", PrimitiveType.Cube,
                new Vector3(0f, 0.62f, -1.28f), new Vector3(1.2f, 0.65f, 0.55f), matWood, new Vector3(12f, 0f, 0f));

            // 舷墙：两侧各一条，红砖色舷墙把深色船体勾出轮廓
            Part(root, "Rail_L", PrimitiveType.Cube,
                new Vector3(0.78f, 0.95f, 0f), new Vector3(0.08f, 0.35f, 2.6f), matBrick, Vector3.zero);
            Part(root, "Rail_R", PrimitiveType.Cube,
                new Vector3(-0.78f, 0.95f, 0f), new Vector3(0.08f, 0.35f, 2.6f), matBrick, Vector3.zero);

            Part(root, "Mast", PrimitiveType.Cylinder,
                new Vector3(0f, 1.75f, 0.15f), new Vector3(0.09f, 1.1f, 0.09f), matMast, Vector3.zero);
            Part(root, "Sail", PrimitiveType.Cube,
                new Vector3(0f, 1.7f, -0.28f), new Vector3(1.3f, 1.5f, 0.03f), matSail, Vector3.zero);
            Part(root, "Yard", PrimitiveType.Cylinder,
                new Vector3(0f, 2.5f, -0.28f), new Vector3(0.05f, 0.75f, 0.05f), matMast, new Vector3(0f, 0f, 90f));

            // 舵：福船的平衡舵拖在船尾外，是它区别于沙船的细节
            Part(root, "Rudder", PrimitiveType.Cube,
                new Vector3(0f, 0.5f, -1.62f), new Vector3(0.06f, 0.7f, 0.4f), matWood, new Vector3(18f, 0f, 0f));

            // 艉楼：福船尾部有高于甲板的操舵楼，轮廓立刻从"一堆箱子"变成"船"
            Part(root, "Castle", PrimitiveType.Cube,
                new Vector3(0f, 1.0f, -0.95f), new Vector3(1.2f, 0.4f, 0.6f), matWood, Vector3.zero);
            Part(root, "CastleRoof", PrimitiveType.Cube,
                new Vector3(0f, 1.24f, -0.95f), new Vector3(1.32f, 0.06f, 0.72f), matMast, Vector3.zero);

            // 艏柱：船头再竖一块前倾的封板，收住上翘的船首
            Part(root, "Prow", PrimitiveType.Cube,
                new Vector3(0f, 0.98f, 1.62f), new Vector3(0.55f, 0.5f, 0.08f), matWood, new Vector3(-24f, 0f, 0f));

            // 龙骨垫 + 前后支墩：船长 3.1 m 出了船台，两端要有垫，不能悬空。
            // 垫料用浅色石料，跟深色船体拉开层次，不然整船糊成一团深棕。
            Part(root, "Keel", PrimitiveType.Cube,
                new Vector3(0f, 0.05f, 0f), new Vector3(1.2f, 0.1f, 2.4f), matStone, Vector3.zero);
            Part(root, "Cradle_F", PrimitiveType.Cube,
                new Vector3(0f, 0.09f, 1.15f), new Vector3(1.0f, 0.18f, 0.35f), matStone, Vector3.zero);
            Part(root, "Cradle_B", PrimitiveType.Cube,
                new Vector3(0f, 0.09f, -1.15f), new Vector3(1.0f, 0.18f, 0.35f), matStone, Vector3.zero);

            // 船台射灯：海厅底光冷暗，大件没有自己的灯就是一团黑影。
            // 角度放宽到 60°，把整船连桅带帆罩进去。
            var spotGo = new GameObject("Spot");
            spotGo.transform.SetParent(platform.transform, false);
            spotGo.transform.localPosition = new Vector3(0f, 5.6f, 0f);
            // 往南倾 45°：垂直朝下只能照亮甲板，朝观众的南立面照样是黑的；
            // 压平之后南壳与甲板同时吃光，船的轮廓才立得起来
            spotGo.transform.LookAt(new Vector3(platform.transform.position.x, 0.4f, platform.transform.position.z - 4.2f));

            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 70f;
            spot.range = 10f;
            spot.intensity = 4.5f;
            spot.color = new Color(1f, 0.94f, 0.85f);
            spot.shadows = LightShadows.None;

            // 补一盏船头前的点光：海厅底光冷暗，光靠顶灯南立面还是吃不饱
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(platform.transform, false);
            fillGo.transform.localPosition = new Vector3(0f, 2.3f, -2.2f);

            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 6.5f;
            fill.intensity = 2.2f;
            fill.color = new Color(1f, 0.92f, 0.82f);
            fill.shadows = LightShadows.None;

            FitCollider(root);
            var info = MakeInfo("Z4_16_Fuchuan", "福船（1:2 复原）", "明代形制", "闽南沿海",
                "尖底、水密隔舱，一舱破进水其余舱仍密闭，远洋不沉。船头朝海，出门就是它要去的方向。",
                "杉木·桐油灰", "水密隔舱，榫接钉合后捻缝");
            // 12/13 实机反馈：卡片悬在船中心上方 2.9 m 读不清 → 降到 1.15 后又
            // 嵌进艉楼体积（艉楼占 z -0.65..-1.25，顶到 1.74 m），正文被船体挡死。
            // 最终位：挪到船轮廓以外（艉楼再往南 0.5 m）、1.8 m 视线高度，
            // 玩家在船台北侧站稳即平视，卡片浮在空中不与任何船体相交。
            WireExhibit(root, info, 4.5f, 1.3f, -1.75f);
        }

        /// <summary>17 渔网：近海张网，网眼大小定鱼获。</summary>
        static void BuildFishingNet(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 16, 4, "Artifact_FishingNet");

            Part(root, "Post_L", PrimitiveType.Cylinder,
                new Vector3(-0.42f, 0.45f, 0f), new Vector3(0.045f, 0.45f, 0.045f), matWood, Vector3.zero);
            Part(root, "Post_R", PrimitiveType.Cylinder,
                new Vector3(0.42f, 0.45f, 0f), new Vector3(0.045f, 0.45f, 0.045f), matWood, Vector3.zero);
            Part(root, "Bar", PrimitiveType.Cylinder,
                new Vector3(0f, 0.88f, 0f), new Vector3(0.04f, 0.42f, 0.04f), matWood, new Vector3(0f, 0f, 90f));

            // 网面用细条拼，横五竖五。真贴一张网格图在纯色展厅里会显得脏，
            // 用几何条既能看出网眼，又跟全馆的低多边形风格对上
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                Part(root, $"NetH_{i}", PrimitiveType.Cube,
                    new Vector3(0f, 0.86f - t * 0.72f, 0f), new Vector3(0.82f, 0.008f, 0.008f), matSail, Vector3.zero);
                Part(root, $"NetV_{i}", PrimitiveType.Cube,
                    new Vector3(-0.4f + t * 0.8f, 0.5f, 0f), new Vector3(0.008f, 0.72f, 0.008f), matSail, Vector3.zero);
            }

            FitCollider(root);
            var info = MakeInfo("Z4_17_FishingNet", "渔网", "民国", "闽南沿海",
                "近海张网，网眼大小定鱼获，网眼太小连鱼苗一起捞。",
                "麻线·木浮子", "手工打结，网目按鱼种分号");
            WireExhibit(root, info, 2.2f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.75f);
        }

        /// <summary>
        /// 18 妈祖像：出海前先拜，船上供一尊小像随行。
        ///
        /// 原版是两段圆柱 + 一颗球，读不出坐姿与冠服。
        /// 这一版照湄洲妈祖坐像的形制重做：
        /// - 莲座：圆座 + 八瓣莲瓣
        /// - 红衣：裙摆五层递减，褶裥用八片薄板立起来
        /// - 上身：胸、肩、两臂前伸，双手在膝上捧笏
        /// - 凤冠：平顶冠身 + 两侧冠翅 + 十二旒（前后各三串、每串四颗珠）
        /// - 披帛：两条从肩垂到膝的软带
        /// </summary>
        static void BuildMazuStatue(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 17, 4, "Artifact_MazuStatue");
            if (root == null)
            {
                return;
            }

            EnsureCharacterMaterials();

            // 保持 1.5 倍：海厅 7.5 m 高，原尺寸像太小。
            // 必须在 FitCollider 之前缩放，碰撞体才算得准。
            root.localScale = new Vector3(1.5f, 1.5f, 1.5f);

            // 同石狮：转 180° 让妈祖正面朝通道
            root.localRotation = Quaternion.Euler(0f, 180f, 0f);

            // ---------- 莲座 ----------
            Part(root, "Lotus", PrimitiveType.Cylinder,
                new Vector3(0f, 0.015f, 0f), new Vector3(0.30f, 0.015f, 0.30f), matWood, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * 2f * i / 8f;
                Part(root, $"Petal_{i}", PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(a) * 0.135f, 0.035f, Mathf.Sin(a) * 0.135f),
                    new Vector3(0.100f, 0.022f, 0.055f), matGold,
                    new Vector3(0f, -a * Mathf.Rad2Deg, 18f));
            }
            Part(root, "Seat", PrimitiveType.Cylinder,
                new Vector3(0f, 0.062f, 0f), new Vector3(0.20f, 0.020f, 0.20f), matGold, Vector3.zero);

            // ---------- 裙摆：五层递减 + 八片褶裥 ----------
            float[] skirtY = { 0.085f, 0.120f, 0.155f, 0.190f, 0.220f };
            float[] skirtR = { 0.190f, 0.178f, 0.165f, 0.150f, 0.135f };
            for (int i = 0; i < skirtY.Length; i++)
            {
                Part(root, $"Skirt_{i}", PrimitiveType.Cylinder,
                    new Vector3(0f, skirtY[i], 0f),
                    new Vector3(skirtR[i], 0.019f, skirtR[i]), matRobe, Vector3.zero);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * 2f * i / 8f;
                Part(root, $"Pleat_{i}", PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(a) * 0.175f, 0.145f, Mathf.Sin(a) * 0.175f),
                    new Vector3(0.016f, 0.135f, 0.030f), matRobe,
                    new Vector3(0f, -a * Mathf.Rad2Deg, 0f));
            }

            // 腰带与结
            Part(root, "Belt", PrimitiveType.Cylinder,
                new Vector3(0f, 0.238f, 0f), new Vector3(0.142f, 0.010f, 0.142f), matGold, Vector3.zero);
            Part(root, "Knot", PrimitiveType.Cube,
                new Vector3(0f, 0.232f, 0.135f), new Vector3(0.055f, 0.045f, 0.020f), matGold, Vector3.zero);

            // ---------- 上身 ----------
            Part(root, "Torso", PrimitiveType.Cylinder,
                new Vector3(0f, 0.300f, 0f), new Vector3(0.118f, 0.045f, 0.112f), matRobe, Vector3.zero);
            Part(root, "Shoulder", PrimitiveType.Sphere,
                new Vector3(0f, 0.352f, 0f), new Vector3(0.215f, 0.105f, 0.150f), matRobe, Vector3.zero);
            Part(root, "Collar", PrimitiveType.Cube,
                new Vector3(0f, 0.360f, 0.085f), new Vector3(0.115f, 0.030f, 0.020f), matGold, Vector3.zero);

            // 两臂前伸，落在膝上
            for (int s = -1; s <= 1; s += 2)
            {
                Part(root, s < 0 ? "UpperArm_L" : "UpperArm_R", PrimitiveType.Cube,
                    new Vector3(s * 0.128f, 0.312f, 0.020f), new Vector3(0.058f, 0.110f, 0.058f),
                    matRobe, new Vector3(0f, 0f, s * 18f));

                Part(root, s < 0 ? "Forearm_L" : "Forearm_R", PrimitiveType.Cube,
                    new Vector3(s * 0.100f, 0.248f, 0.090f), new Vector3(0.052f, 0.095f, 0.052f),
                    matRobe, new Vector3(48f, 0f, s * 8f));

                Part(root, s < 0 ? "Hand_L" : "Hand_R", PrimitiveType.Sphere,
                    new Vector3(s * 0.055f, 0.215f, 0.135f), new Vector3(0.045f, 0.040f, 0.055f),
                    matSkin, Vector3.zero);

                // 袖口：宽袖外翻
                Part(root, s < 0 ? "Cuff_L" : "Cuff_R", PrimitiveType.Cylinder,
                    new Vector3(s * 0.088f, 0.228f, 0.118f), new Vector3(0.062f, 0.030f, 0.062f),
                    matGold, new Vector3(48f, 0f, 0f));
            }

            // 笏板
            Part(root, "Hu", PrimitiveType.Cube,
                new Vector3(0f, 0.240f, 0.150f), new Vector3(0.035f, 0.130f, 0.012f),
                matWood, new Vector3(16f, 0f, 0f));

            // ---------- 头与凤冠 ----------
            Part(root, "Neck", PrimitiveType.Cylinder,
                new Vector3(0f, 0.398f, 0f), new Vector3(0.036f, 0.018f, 0.036f), matSkin, Vector3.zero);
            Part(root, "Head", PrimitiveType.Sphere,
                new Vector3(0f, 0.448f, 0f), new Vector3(0.098f, 0.108f, 0.096f), matSkin, Vector3.zero);

            for (int s = -1; s <= 1; s += 2)
            {
                Part(root, s < 0 ? "Hair_L" : "Hair_R", PrimitiveType.Sphere,
                    new Vector3(s * 0.070f, 0.470f, -0.020f), new Vector3(0.045f, 0.070f, 0.055f),
                    matGlaze, Vector3.zero);
            }
            Part(root, "Hair_Back", PrimitiveType.Sphere,
                new Vector3(0f, 0.478f, -0.055f), new Vector3(0.090f, 0.075f, 0.060f), matGlaze, Vector3.zero);

            // 冠身：平顶 + 前檐
            Part(root, "CrownBase", PrimitiveType.Cube,
                new Vector3(0f, 0.505f, 0f), new Vector3(0.150f, 0.026f, 0.130f), matGold, Vector3.zero);
            Part(root, "CrownTop", PrimitiveType.Cube,
                new Vector3(0f, 0.530f, -0.006f), new Vector3(0.128f, 0.024f, 0.108f), matGold, Vector3.zero);
            Part(root, "CrownFront", PrimitiveType.Cube,
                new Vector3(0f, 0.500f, 0.062f), new Vector3(0.135f, 0.040f, 0.014f), matGold, Vector3.zero);

            for (int s = -1; s <= 1; s += 2)
            {
                Part(root, s < 0 ? "Wing_L" : "Wing_R", PrimitiveType.Cube,
                    new Vector3(s * 0.088f, 0.520f, -0.010f), new Vector3(0.020f, 0.055f, 0.080f),
                    matGold, new Vector3(0f, 0f, s * 14f));
            }

            // 十二旒：前后各三串、每串四颗珠
            for (int row = 0; row < 2; row++)
            {
                float z = row == 0 ? 0.058f : -0.058f;
                for (int c = 0; c < 3; c++)
                {
                    float x = -0.045f + c * 0.045f;
                    for (int b = 0; b < 4; b++)
                    {
                        Part(root, $"Bead_{row}_{c}_{b}", PrimitiveType.Sphere,
                            new Vector3(x, 0.492f - b * 0.014f, z + (row == 0 ? 0.002f : -0.002f)),
                            new Vector3(0.011f, 0.011f, 0.011f), matGold, Vector3.zero);
                    }
                }
            }

            // 披帛：从肩垂到膝的两条软带
            for (int s = -1; s <= 1; s += 2)
            {
                Part(root, s < 0 ? "Shawl_A_L" : "Shawl_A_R", PrimitiveType.Cube,
                    new Vector3(s * 0.150f, 0.300f, 0.045f), new Vector3(0.030f, 0.150f, 0.028f),
                    matGold, new Vector3(0f, 0f, s * 12f));
                Part(root, s < 0 ? "Shawl_B_L" : "Shawl_B_R", PrimitiveType.Cube,
                    new Vector3(s * 0.175f, 0.165f, 0.010f), new Vector3(0.028f, 0.150f, 0.024f),
                    matGold, new Vector3(0f, 0f, s * 22f));
            }

            FitCollider(root);
            var info = MakeInfo("Z4_18_MazuStatue", "妈祖像", "清代", "湄洲",
                "湄洲妈祖坐像：头戴凤冠十二旒，红袍披帛，双手捧笏。出海前先拜，船上供一尊小像随行。",
                "樟木·彩绘贴金",
                "整木雕成，裙摆五层叠褶，冠上十二旒分前后两排、每排三串四珠");
            WireExhibit(root, info, 1.8f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.35f);
        }

        /// <summary>
        /// 19 蟳埔女头饰：簪花围。
        ///
        /// 蟳埔女（泉州丰泽蟳埔村）成年累月头顶一圈鲜花，四季换花：
        /// 春末茉莉、夏初素馨、秋冬玉兰。发髻盘得很高，外面套三四圈花环，
        /// 斜插一支象牙簪，后脑一把银梳。
        ///
        /// 原来是一颗球 + 18 个小球，读不出"盘髻 + 花环"的结构。
        /// 这一版把三层都做出来：螺旋髻（四层递减圆盘）、四圈花环（大小与花色错开）、
        /// 六串垂花、象牙簪与银梳。
        /// </summary>
        static void BuildXunpuHeaddress(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 18, 4, "Artifact_XunpuHeaddress");
            if (root == null)
            {
                return;
            }

            EnsureCharacterMaterials();

            // 转 180°：象牙簪在左后、银梳在后，正面朝通道才对
            root.localRotation = Quaternion.Euler(0f, 180f, 0f);

            // ---------- 头模 ----------
            // 簪花围是"戴在头上"的东西，直接摆一圈花看不出是什么。
            // 加一个木制头模（颈托 + 头形），花环套在发髻外面，形体才成立。
            Part(root, "Neck", PrimitiveType.Cylinder,
                new Vector3(0f, 0.030f, 0f), new Vector3(0.048f, 0.030f, 0.048f), matWood, Vector3.zero);
            Part(root, "Stand", PrimitiveType.Cylinder,
                new Vector3(0f, 0.010f, 0f), new Vector3(0.090f, 0.010f, 0.090f), matWood, Vector3.zero);
            Part(root, "HeadForm", PrimitiveType.Sphere,
                new Vector3(0f, 0.118f, 0f), new Vector3(0.190f, 0.205f, 0.195f), matSkin, Vector3.zero);

            // ---------- 发髻：四层递减的圆盘叠成螺旋 ----------
            float[] bunY = { 0.205f, 0.245f, 0.285f, 0.320f };
            float[] bunR = { 0.145f, 0.125f, 0.105f, 0.085f };
            for (int i = 0; i < bunY.Length; i++)
            {
                Part(root, $"Bun_{i}", PrimitiveType.Cylinder,
                    new Vector3(0f, bunY[i], 0f),
                    new Vector3(bunR[i], 0.024f, bunR[i]),
                    matGlaze, new Vector3(0f, i * 18f, 0f));
            }
            Part(root, "Bun_Top", PrimitiveType.Sphere,
                new Vector3(0f, 0.338f, 0f), new Vector3(0.130f, 0.060f, 0.130f), matGlaze, Vector3.zero);

            // ---------- 四圈花环 ----------
            // 半径与高度都错开、花径递减，才有"一圈套一圈"的层次
            float[] ringR = { 0.158f, 0.148f, 0.136f, 0.124f };
            float[] ringY = { 0.215f, 0.265f, 0.310f, 0.348f };
            int[] ringN = { 14, 13, 12, 11 };
            float[] ringS = { 0.062f, 0.058f, 0.052f, 0.046f };

            Material[] palette = { matFlowerPink, matFlowerWhite, matFlowerYellow, matFlowerPink };

            for (int r = 0; r < 4; r++)
            {
                for (int i = 0; i < ringN[r]; i++)
                {
                    float a = Mathf.PI * 2f * i / ringN[r] + r * 0.22f;
                    float rr = ringR[r] + Mathf.Sin(i * 2.4f) * 0.006f;

                    Part(root, $"Ring{r}_{i}", PrimitiveType.Sphere,
                        new Vector3(Mathf.Cos(a) * rr, ringY[r] + Mathf.Cos(a * 3f) * 0.006f, Mathf.Sin(a) * rr),
                        new Vector3(ringS[r], ringS[r] * 0.85f, ringS[r]),
                        palette[(i + r) % palette.Length], Vector3.zero);

                    // 花心：每三朵点一颗金蕊。全点会变成一片亮片，反而不像花。
                    if ((i + r) % 3 == 0)
                    {
                        Part(root, $"Heart{r}_{i}", PrimitiveType.Sphere,
                            new Vector3(Mathf.Cos(a) * (rr + 0.012f), ringY[r] + 0.012f, Mathf.Sin(a) * (rr + 0.012f)),
                            new Vector3(0.014f, 0.014f, 0.014f), matGold, Vector3.zero);
                    }
                }
            }

            // ---------- 六串垂花 ----------
            for (int k = 0; k < 6; k++)
            {
                float a = Mathf.PI * 2f * k / 6f + 0.3f;
                for (int j = 0; j < 3; j++)
                {
                    float rr = 0.185f + j * 0.004f;
                    Part(root, $"Strand{k}_{j}", PrimitiveType.Sphere,
                        new Vector3(Mathf.Cos(a) * rr, 0.400f - j * 0.032f, Mathf.Sin(a) * rr),
                        new Vector3(0.040f, 0.036f, 0.040f),
                        j % 2 == 0 ? matFlowerWhite : matFlowerPink, Vector3.zero);
                }
            }

            // ---------- 象牙簪 + 银梳 ----------
            Part(root, "Pin", PrimitiveType.Cylinder,
                new Vector3(0.02f, 0.336f, 0f), new Vector3(0.013f, 0.200f, 0.013f),
                matSail, new Vector3(0f, 0f, 78f));
            Part(root, "PinHead", PrimitiveType.Sphere,
                new Vector3(0.200f, 0.362f, 0f), new Vector3(0.030f, 0.030f, 0.030f), matSail, Vector3.zero);

            Part(root, "Comb", PrimitiveType.Cube,
                new Vector3(-0.130f, 0.345f, -0.080f), new Vector3(0.100f, 0.035f, 0.018f),
                matSilver, new Vector3(0f, -32f, 12f));
            for (int i = 0; i < 5; i++)
            {
                Part(root, $"CombTooth_{i}", PrimitiveType.Cube,
                    new Vector3(-0.160f + i * 0.015f, 0.325f, -0.075f), new Vector3(0.006f, 0.045f, 0.012f),
                    matSilver, new Vector3(0f, -32f, 0f));
            }

            FitCollider(root);
            var info = MakeInfo("Z4_19_XunpuHeaddress", "蟳埔女头饰", "当代", "泉州蟳埔",
                "簪花围：发髻盘高，外面套三四圈鲜花，斜插象牙簪，后脑压一把银梳。四季换花，出海人家的女人从不重样。",
                "鲜花·象牙·银",
                "螺旋髻四层，花环由内向外四圈、花色交错，垂花六串");
            WireExhibit(root, info, 1.8f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.32f);
        }

        /// <summary>20 海螺号：出海号令，螺声一响全村知道船要走了。</summary>
        /// <summary>20 送王船模型：UNESCO 人类非遗，闽南独有。12/12 网络核对后替换原海螺号。</summary>
        static void BuildWangchuan(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 19, 4, "Artifact_Wangchuan");

            // 12/12 晚放大 1.8 倍：送王船和福船是海厅双主角，小模型压不住场子。
            // 放大后船长 0.76 m，连灯笼带桅在展台上总高约 1.6 m，仍是可抓取的尺寸。
            root.localScale = new Vector3(1.8f, 1.8f, 1.8f);

            // 船体：中段大、艏艉收拢，用三段宽度渐变的箱体近似
            Part(root, "Hull_Mid", PrimitiveType.Cube,
                new Vector3(0f, 0.10f, 0f), new Vector3(0.16f, 0.10f, 0.42f), matHull, Vector3.zero);
            Part(root, "Hull_Bow", PrimitiveType.Cube,
                new Vector3(0f, 0.10f, 0.26f), new Vector3(0.10f, 0.09f, 0.14f), matHull, new Vector3(0f, 0f, 10f));
            Part(root, "Hull_Stern", PrimitiveType.Cube,
                new Vector3(0f, 0.10f, -0.26f), new Vector3(0.12f, 0.10f, 0.12f), matHull, new Vector3(0f, 0f, -8f));

            // 桅杆 + 横杆：王船是帆船形制
            Part(root, "Mast", PrimitiveType.Cylinder,
                new Vector3(0f, 0.30f, 0.04f), new Vector3(0.018f, 0.34f, 0.018f), matMast, Vector3.zero);
            Part(root, "Yard", PrimitiveType.Cylinder,
                new Vector3(0f, 0.40f, 0.04f), new Vector3(0.012f, 0.26f, 0.012f), matMast, new Vector3(0f, 0f, 90f));

            // 一排红灯笼：送王船最标志性的视觉，船帆上挂满写有省份的红灯笼
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 0.058f;
                Part(root, $"Lantern_{i}", PrimitiveType.Sphere,
                    new Vector3(x, 0.38f, 0.045f), new Vector3(0.036f, 0.042f, 0.036f), matLantern, Vector3.zero);
            }

            // 底座：王船入海前停在滩涂的木架
            Part(root, "Cradle", PrimitiveType.Cube,
                new Vector3(0f, 0.03f, 0f), new Vector3(0.44f, 0.05f, 0.30f), matWood, Vector3.zero);

            FitCollider(root);
            var info = MakeInfo("Z4_20_Wangchuan", "送王船模型", "清代至今", "闽南沿海",
                "王爷船载着米油蔬菜送到滩涂，点火升烟，火光映海，替全村捎去平安。",
                "杉木·彩纸", "船身分舱制作，纸扎人物另装");
            WireExhibit(root, info, 1.8f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.32f);
        }

        // ================= 共用 =================

        /// <summary>按全局编号与厅号找展台，编号接在 Z1 的 00–04 之后。</summary>
        static Transform MakeAt(Transform plinthRoot, int number, int zone, string name)
        {
            var plinth = plinthRoot.Find($"Plinth_{number:00}_Z{zone}");
            if (plinth == null)
            {
                Debug.LogError($"[HallArtifacts] 找不到 Plinth_{number:00}_Z{zone}");
                return null;
            }

            var go = new GameObject(name);
            go.transform.SetParent(plinth, false);
            go.transform.localPosition = new Vector3(0f, PlinthTop + 0.002f, 0f);
            return go.transform;
        }

        /// <summary>摇转件：手转、物原地转，抓取时不跟随手柄位移。</summary>
        static void MakeCrank(Transform root, Vector3 axis, float maxAngle, bool springBack)
        {
            var rb = root.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var grab = root.gameObject.AddComponent<XRGrabInteractable>();
            grab.trackPosition = false;
            grab.trackRotation = false;
            grab.throwOnDetach = false;

            var crank = root.gameObject.AddComponent<HandCrank>();
            var so = new SerializedObject(crank);
            so.FindProperty("axis").vector3Value = axis;
            so.FindProperty("maxAngle").floatValue = maxAngle;
            so.FindProperty("springBack").boolValue = springBack;
            so.ApplyModifiedPropertiesWithoutUndo();

            // 悬停提示照挂：能转的器物更需要"这里有东西可动"的信号
            var hover = root.gameObject.AddComponent<HoverHighlight>();
            var renderers = root.GetComponentsInChildren<Renderer>();
            var soHover = new SerializedObject(hover);
            var arr = soHover.FindProperty("targets");
            arr.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++)
            {
                arr.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            }
            soHover.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
