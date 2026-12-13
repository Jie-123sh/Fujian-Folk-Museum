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

            // ⑤ Sculta 通道：有 obj 用 obj，没有就回退到下面的 Primitive 拼法
            if (TryBuildScultaModel(root, "Z2_06_TeaRoaster"))
            {
                FinishTeaRoaster(root);
                return;
            }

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

            FinishTeaRoaster(root);
        }

        /// <summary>7 茶筛：平放的大筛，抓住绕竖轴摇，筛面微微倾斜。</summary>
        static void BuildTeaSieve(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 6, 2, "Artifact_TeaSieve");

            // ⑤ Sculta 通道：有 obj 用 obj，没有就回退到下面的 Primitive 拼法
            if (TryBuildScultaModel(root, "Z2_07_TeaSieve"))
            {
                FinishTeaSieve(root);
                return;
            }

            Part(root, "Mesh", PrimitiveType.Cylinder,
                new Vector3(0f, 0.12f, 0f), new Vector3(0.5f, 0.012f, 0.5f), matBamboo, new Vector3(4f, 0f, 0f));
            Part(root, "Hoop", PrimitiveType.Cylinder,
                new Vector3(0f, 0.13f, 0f), new Vector3(0.53f, 0.03f, 0.53f), matWood, new Vector3(4f, 0f, 0f));

            // 筛下的接末盘，没有它筛子看着是悬空的
            Part(root, "Tray", PrimitiveType.Cylinder,
                new Vector3(0f, 0.03f, 0f), new Vector3(0.44f, 0.02f, 0.44f), matClay, Vector3.zero);
            Part(root, "Foot", PrimitiveType.Cylinder,
                new Vector3(0f, 0.008f, 0f), new Vector3(0.3f, 0.008f, 0.3f), matWood, Vector3.zero);

            FinishTeaSieve(root);
        }

        /// <summary>8 建盏：口径 12 cm 的束口盏，黑釉，只能拿起来看。</summary>
        static void BuildJianBowl(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 7, 2, "Artifact_JianBowl");

            // ⑤ Sculta 通道：有 obj 用 obj，没有就回退到下面的 Primitive 拼法
            if (TryBuildScultaModel(root, "Z2_08_JianBowl"))
            {
                FinishJianBowl(root);
                return;
            }

            Part(root, "Body", PrimitiveType.Cylinder,
                new Vector3(0f, 0.045f, 0f), new Vector3(0.11f, 0.035f, 0.11f), matGlaze, Vector3.zero);
            Part(root, "Lip", PrimitiveType.Cylinder,
                new Vector3(0f, 0.082f, 0f), new Vector3(0.122f, 0.007f, 0.122f), matGlaze, Vector3.zero);
            Part(root, "Foot", PrimitiveType.Cylinder,
                new Vector3(0f, 0.006f, 0f), new Vector3(0.05f, 0.006f, 0.05f), matGlaze, Vector3.zero);

            // 盏内一道浅色的釉线，是建盏最好认的特征
            Part(root, "GlazeLine", PrimitiveType.Cylinder,
                new Vector3(0f, 0.078f, 0f), new Vector3(0.094f, 0.002f, 0.094f), matBrick, Vector3.zero);

            FinishJianBowl(root);
        }

        /// <summary>9 茶则：量茶的竹片，一则为一次冲泡的量。</summary>
        /// <summary>9 炒茶锅：岩茶「双炒双揉」的第一道火候。12/12 网络核对后替换原茶则（瑞泉岩茶博物馆古法工具清单有实物）。</summary>
        static void BuildTeaPan(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 8, 2, "Artifact_TeaFryingPan");

            // ⑤ Sculta 通道：有 obj 用 obj，没有就回退到下面的 Primitive 拼法
            if (TryBuildScultaModel(root, "Z2_09_TeaFryingPan"))
            {
                FinishTeaPan(root);
                return;
            }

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

            FinishTeaPan(root);
        }

        /// <summary>10 竹焙篓：装茶运输的长竹篓，透气防潮。</summary>
        static void BuildTeaBasket(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 9, 2, "Artifact_TeaBasket");

            // ⑤ Sculta 通道：有 obj 用 obj，没有就回退到下面的 Primitive 拼法
            if (TryBuildScultaModel(root, "Z2_10_TeaBasket"))
            {
                FinishTeaBasket(root);
                return;
            }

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

            FinishTeaBasket(root);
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

        /// <summary>13 石狮：公狮踩球、母狮护幼，守门镇宅。</summary>
        static void BuildStoneLion(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 12, 3, "Artifact_StoneLion");

            Part(root, "Base", PrimitiveType.Cube,
                new Vector3(0f, 0.045f, 0f), new Vector3(0.42f, 0.09f, 0.32f), matStone, Vector3.zero);
            Part(root, "Body", PrimitiveType.Cube,
                new Vector3(0f, 0.26f, 0f), new Vector3(0.26f, 0.32f, 0.22f), matStone, Vector3.zero);
            Part(root, "Head", PrimitiveType.Sphere,
                new Vector3(0f, 0.5f, 0.04f), new Vector3(0.22f, 0.2f, 0.2f), matStone, Vector3.zero);

            // 鬃毛：比头大一圈的扁球，狮子没有它就只是只狗
            Part(root, "Mane", PrimitiveType.Sphere,
                new Vector3(0f, 0.48f, -0.02f), new Vector3(0.26f, 0.22f, 0.2f), matStone, Vector3.zero);

            Part(root, "Leg_L", PrimitiveType.Cube,
                new Vector3(-0.08f, 0.16f, 0.1f), new Vector3(0.07f, 0.2f, 0.07f), matStone, Vector3.zero);
            Part(root, "Leg_R", PrimitiveType.Cube,
                new Vector3(0.08f, 0.16f, 0.1f), new Vector3(0.07f, 0.2f, 0.07f), matStone, Vector3.zero);
            // 脚下的绣球，说明是公狮
            Part(root, "Ball", PrimitiveType.Sphere,
                new Vector3(0.09f, 0.07f, 0.13f), new Vector3(0.12f, 0.12f, 0.12f), matStone, Vector3.zero);

            FitCollider(root);
            var info = MakeInfo("Z3_13_StoneLion", "石狮", "清代", "闽南",
                "守门镇宅，公狮踩球、母狮护幼，闽南石雕一刀下去不返工。",
                "花岗岩", "整石圆雕，鬃毛与绣球分层打凿");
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

            // 12/13 深夜：船三米长、几乎顶满北段，观众绕着看得到"是条船"，
            // 读不到它凭什么能下南洋。船台西侧立一块说明牌，朝西门——进厅
            // 的人先读到牌，再抬头看船。第一版落在船头正前方 (27.05, 54.85)，
            // 一进门牌把船头挡了个正着，挪到门内北侧。
            HallChapter.BuildStandingBoard(museumRoot, "Z4F", "肆", "福船", "明代形制 · 闽南沿海 · 1:2 复原",
                "尖底、方头、水密隔舱。舱板一道一道隔开，破一舱进一舱的水，其余舱还是干的——" +
                "这是它能从月港开到马六甲的本钱。船头朝海，摆的就是它要去的方向。",
                "杉木船壳 · 桐油灰捻缝 · 十二道隔舱",
                new Vector3(23.20f, 0f, 56.60f), 0f, new Vector3(-0.66f, 0f, -0.75f));
        }

        /// <summary>17 抄网：近岸捞鱼虾的手网，圆口网兜，柄长一丈。</summary>
        /// 几何体不再是 Primitive 拼的。原先两根立柱 + 5×5 细条拼一面平网，
        /// 远看像铁栅栏：每条线一样粗、网面完全平、没有垂坠。改由 Sculta 生成
        /// （24 根经线收口成兜 + 4 圈纬线 + 钢圈 + 杉木柄，约 5.9k 面）。
        /// obj 分三份导出是因为 Unity 的 obj 导入不保留节点分组，十件合成一个
        /// 网格、没有 usemtl，材质只能整件一个——木柄和钢圈会一起变白。
        static void BuildFishingNet(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 16, 4, "Artifact_FishingNet");
            // 台体（Body）缩放 1.1、中心 0.55，顶面实在 1.1 m；MakeAt 用的 PlinthTop=0.95
            // 比台面低 15 cm。0.3 m 以上的高件看不出来，抄网整件只有 0.14 m，
            // 按 0.95 摆会连玻璃罩内都进不去——直接抬到罩内底面。
            root.localPosition = new Vector3(0f, 1.102f, 0f);

            var body = new GameObject("ScoopNet_Body");
            body.transform.SetParent(root, false);

            // 姿态用世界方向反推，不看展台自己的朝向。
            // 展台整体朝厅心转 90°，在它的局部系里推俯角、偏航极易差一次旋转
            // （试过两版：一版柄朝天翘，一版柄朝里缩成木棍影子）。
            // 这里只声明世界系里要什么：柄放平、只朝观众侧低 18°，
            // 网口就势朝上偏观众——网兜摊在台面上，不是立着也不是全靠。
            // 柄的朝向在水平面里整体转了 −90°：原来正对镜头（−X），柄被透视缩成
            // 一根短棍、网兜前后叠在一起看不出菱形目；转成沿台面横躺（−Z），
            // 侧向看得到柄的真实长度，网口也摊开成侧面可见的椭圆。
            // 只转正交 90°、不转 45°：斜放时世界 AABB 会被方形化放大 √2 倍，
            // FitGlassCases 按它建罩，这一台的罩就比旁边大一整圈。
            var wantDir = (Quaternion.AngleAxis(-90f, Vector3.up) *
                           new Vector3(-0.93f, -0.31f, 0.20f)).normalized;
            var invParent = Quaternion.Inverse(root.rotation);
            body.transform.localRotation = Quaternion.LookRotation(invParent * wantDir, invParent * Vector3.forward);

            var flipHandleToZ = Quaternion.Euler(0f, -90f, 0f);

            // 先把三片挂到原点，再量顶点定位置——尺寸和居中量都靠实测，不手填偏移。
            // 前两次都因为「柄朝哪个方向」的符号猜反，一端顶到 0.51 m 罩壁外。
            body.transform.localPosition = Vector3.zero;
            AttachScultaMesh(body.transform, "Z4_17_ScoopNet_rope", matSail, flipHandleToZ);
            AttachScultaMesh(body.transform, "Z4_17_ScoopNet_metal", matIron, flipHandleToZ);
            AttachScultaMesh(body.transform, "Z4_17_ScoopNet_wood", matWood, flipHandleToZ);

            // 量一遍顶点（展台局部）：水平取中心、竖直把最低点压到台面（1.102）。
            // 不用 Renderer.bounds——批处理里刚 Instantiate 的 obj 还没走渲染，
            // bounds 是过期值（量出来长轴 1.15，实际只有 0.61），据此摆位会摆错。
            var plinthT = root.parent;
            float xmin = float.MaxValue, xmax = float.MinValue;
            float zmin = float.MaxValue, zmax = float.MinValue;
            float ymin = float.MaxValue, ymax = float.MinValue;
            int vcount = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                var mtx = mf.transform.localToWorldMatrix;
                foreach (var v in mesh.vertices)
                {
                    var lp = plinthT.InverseTransformPoint(mtx.MultiplyPoint3x4(v));
                    xmin = Mathf.Min(xmin, lp.x); xmax = Mathf.Max(xmax, lp.x);
                    zmin = Mathf.Min(zmin, lp.z); zmax = Mathf.Max(zmax, lp.z);
                    ymin = Mathf.Min(ymin, lp.y); ymax = Mathf.Max(ymax, lp.y);
                    vcount++;
                }
            }

            const float tableTop = 1.102f;          // 台面顶（Body 1.1 + 2 mm 余量）
            float dy = tableTop - ymin;             // 抬到最低点贴台面
            body.transform.localPosition = new Vector3(-(xmin + xmax) * 0.5f, dy, -(zmin + zmax) * 0.5f);

            // 判据：默认罩 0.92×0.92×0.64 扣 2 cm 玻璃厚 → 半宽 0.44、罩高 0.56。
            // 只有两条都过，FitGlassCases 才不会为了包住它把罩子放大成 1.27×0.92。
            float bhx = (xmax - xmin) * 0.5f;
            float bhz = (zmax - zmin) * 0.5f;
            // 最低点已贴台面，所以罩内净高就等于顶点总高
            float bTop = ymax - ymin;
            FitCollider(root);
            var verdict = (bhx <= 0.44f && bhz <= 0.44f && bTop <= 0.56f) ? "罩内" : "越界，需再收";
            Debug.Log($"[ScoopNet] 顶点包络 x±{bhx:F3} z±{bhz:F3} 高出台面 {bTop:F3}（{vcount} 顶点）→ {verdict}（上限 0.44 / 0.44 / 0.56）");

            var info = MakeInfo("Z4_17_FishingNet", "手抄网", "民国", "闽南沿海",
                "圆口网兜配长柄，站岸边一捞一提。网眼大小按鱼种换，太小连鱼苗一起兜上来。",
                "麻线·杉木柄", "手工打结，钢圈绷口，兜底收成一撮");
            WireExhibit(root, info, 2.2f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.75f);
        }

        /// <summary>
        /// 把 Sculta 导出的 obj 挂到父节点下，统一套一个调色板材质。
        /// 三分件共用同一原点，所以只需整体摆位一次，三片自然叠成一把抄网。
        /// </summary>
        static void AttachScultaMesh(Transform parent, string fileName, Material mat, Quaternion localRot)
        {
            var path = $"Assets/_Project/Art/Models/Sculta/{fileName}.obj";
            AssetDatabase.ImportAsset(path);

            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null)
            {
                Debug.LogError($"[HallArtifacts] 读不到 Sculta 导出件：{path}");
                return;
            }

            var go = (GameObject)Object.Instantiate(src, parent);
            go.name = fileName;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = localRot;
            go.transform.localScale = Vector3.one;

            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
            {
                mr.sharedMaterial = mat;
            }
        }

        /// <summary>18 妈祖像：出海前先拜，船上供一尊小像随行。</summary>
        static void BuildMazuStatue(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 17, 4, "Artifact_MazuStatue");

            // 12/12 晚放大：妈祖是海厅的精神主角，0.66 m 的坐像在 7.5 m 高的
            // 厅里像个摆件。整体放大 1.5 倍后像高约 1 m，加上展台 1.95 m，
            // 进门视线正好落在冠上。要在 FitCollider 之前缩放，碰撞体才算得准。
            root.localScale = new Vector3(1.5f, 1.5f, 1.5f);

            Part(root, "Base", PrimitiveType.Cylinder,
                new Vector3(0f, 0.035f, 0f), new Vector3(0.26f, 0.035f, 0.26f), matWood, Vector3.zero);
            Part(root, "Pedestal", PrimitiveType.Cylinder,
                new Vector3(0f, 0.09f, 0f), new Vector3(0.2f, 0.05f, 0.2f), matGold, Vector3.zero);

            // 身：下摆宽、上身窄，两段圆柱叠出来就是坐像的轮廓
            Part(root, "Skirt", PrimitiveType.Cylinder,
                new Vector3(0f, 0.2f, 0f), new Vector3(0.17f, 0.09f, 0.17f), matBrick, Vector3.zero);
            Part(root, "Torso", PrimitiveType.Cylinder,
                new Vector3(0f, 0.33f, 0f), new Vector3(0.13f, 0.07f, 0.13f), matBrick, Vector3.zero);
            Part(root, "Head", PrimitiveType.Sphere,
                new Vector3(0f, 0.46f, 0f), new Vector3(0.1f, 0.11f, 0.1f), matGold, Vector3.zero);
            // 冕旒：妈祖的冠是平顶带垂珠，区别于一般佛像的螺髻
            Part(root, "Crown", PrimitiveType.Cube,
                new Vector3(0f, 0.53f, 0f), new Vector3(0.14f, 0.035f, 0.12f), matGold, Vector3.zero);
            Part(root, "Board", PrimitiveType.Cube,
                new Vector3(0f, 0.28f, 0.08f), new Vector3(0.09f, 0.16f, 0.015f), matWood, new Vector3(8f, 0f, 0f));

            FitCollider(root);
            var info = MakeInfo("Z4_18_MazuStatue", "妈祖像", "清代", "湄洲",
                "湄洲妈祖，出海前先拜，船上供一尊小像随行。",
                "樟木", "整木雕成，彩绘贴金");
            WireExhibit(root, info, 1.8f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.35f);
        }

        /// <summary>19 蟳埔女头饰：簪花围，鲜花串成环，一年四季换着戴。</summary>
        static void BuildXunpuHeaddress(Transform plinthRoot)
        {
            var root = MakeAt(plinthRoot, 18, 4, "Artifact_XunpuHeaddress");

            // 发髻：蟳埔女的髻盘得很高，是整套头饰的基座
            Part(root, "Bun", PrimitiveType.Sphere,
                new Vector3(0f, 0.24f, 0f), new Vector3(0.2f, 0.24f, 0.2f), matGlaze, Vector3.zero);

            // 两圈花：外圈大花、内圈小花，共 18 朵
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f;
                Part(root, $"FlowerA_{i}", PrimitiveType.Sphere,
                    new Vector3(Mathf.Cos(a) * 0.16f, 0.2f, Mathf.Sin(a) * 0.16f),
                    new Vector3(0.07f, 0.07f, 0.07f), i % 2 == 0 ? matBrick : matSail, Vector3.zero);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f + 0.2f;
                Part(root, $"FlowerB_{i}", PrimitiveType.Sphere,
                    new Vector3(Mathf.Cos(a) * 0.19f, 0.32f, Mathf.Sin(a) * 0.19f),
                    new Vector3(0.055f, 0.055f, 0.055f), i % 2 == 0 ? matGold : matBrick, Vector3.zero);
            }

            // 金簪横插一支，簪头一颗珠
            Part(root, "Pin", PrimitiveType.Cylinder,
                new Vector3(0f, 0.33f, 0f), new Vector3(0.012f, 0.12f, 0.012f), matGold, new Vector3(0f, 0f, 90f));
            Part(root, "PinHead", PrimitiveType.Sphere,
                new Vector3(0.13f, 0.33f, 0f), new Vector3(0.05f, 0.05f, 0.05f), matGold, Vector3.zero);

            FitCollider(root);
            var info = MakeInfo("Z4_19_XunpuHeaddress", "蟳埔女头饰", "当代", "泉州蟳埔",
                "簪花围，鲜花串成环，一年四季换着戴，出海人家的女人。",
                "鲜花·银簪", "鲜花串簪，顺时针盘髻");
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
