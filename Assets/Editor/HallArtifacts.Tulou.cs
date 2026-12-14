using System.IO;
using UnityEditor;
using UnityEngine;
using ShanhaiBamin.Core;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 山厅中央的土楼剖面模型，整厅的主角大件。
    ///
    /// 12/14 三轮反馈：第一版方砖围桶、第二版回转面瘦高筒、第三版做成 glb 被否。
    /// 这一轮先去看了实物（承启楼、振成楼、怀远楼的照片与营造资料），再回来改。
    ///
    /// 前几版真正的病不在贴图也不在细节，在**比例**：
    /// 承启楼直径 73 m、通高 16.4 m，高只有直径的 0.22 倍——是趴在地上的一顶大斗笠；
    /// 我们上一版直径 2.84 m、高 2.10 m，高径比 0.74，成了水塔。
    /// 这一版把高径比压到 0.47：外径 3.10 m，通高 1.46 m。
    /// 不做成真实的 0.22，是因为 1:24 下那样只有 68 cm 高，站着看全在俯视，
    /// 三层回廊和祖堂就白做了。0.47 是"看得出趴、又看得进缺口"的折中。
    ///
    /// 依实物补的五件事：
    /// 1. 楼门：承启楼那道高出墙面的白灰粉刷门楼 + 石框 + 匾额 + 楹联，
    ///    是全楼最认得出的符号，上一版只有一个黑洞。
    /// 2. 窗：三、四层才开窗，窗洞小而深，外面一圈白灰窗套——照片里最显眼的白色小方块。
    /// 3. 瓦：青灰近黑，不是浅灰白；瓦垄走同心圆。
    /// 4. 石脚：干砌卵石露出地面，比墙皮略宽，是一道退台，不是光滑圆盘。
    /// 5. 收分：墙底 9.5 cm、墙顶 5.5 cm（1:24 折合底 2.28 m、顶 1.32 m），
    ///    剖切面上能直接读出"下厚上薄"。
    /// </summary>
    public static partial class HallArtifacts
    {
        // ---------- 尺度（米，模型自身坐标） ----------
        // 高径比 1.46 / 3.10 = 0.47（承启楼实物 0.22，此处为观展折中）
        const float YBase = 0.085f;       // 石脚顶面（夯土起砌标高）
        const float YWallTop = 1.17f;     // 夯土墙顶 = 檐口标高
        const float ROutBot = 1.550f;     // 墙外皮（底），外径 3.10
        const float ROutTop = 1.530f;     // 墙外皮（顶），收分 2 cm
        const float WallThickBot = 0.095f;// 墙厚（底），折合 2.28 m
        const float WallThickTop = 0.055f;// 墙厚（顶），折合 1.32 m
        const float RCourt = 1.215f;      // 院落半径 = 屋面内圈
        const float RCourtEdge = 1.225f;  // 回廊栏杆半径
        const float RFront = 1.295f;      // 房间前壁（隔扇）半径
        const float YRidge = 1.42f;       // 屋面内圈标高
        const float REave = 1.740f;       // 檐口半径，出檐 19 cm（折合 4.6 m）
        const float YEave = 1.17f;        // 檐口标高
        const float RoomH = 0.32f;        // 房间净高
        const float YCeil3 = 1.14f;       // 三层顶（屋面下的木顶棚）

        // 剖切缺口朝正东（0°），墙从 45° 砌到 315°
        const float A0 = 45f;
        const float A1 = 315f;
        const int WallSeg = 96;           // 环墙分段：270° 上 96 段，弦长 4.7 cm

        static readonly float[] FloorY = { 0.095f, 0.452f, 0.809f };

        const string MeshDir = "Assets/_Project/Meshes";

        static Material matTulouEarth, matTulouTile, matTulouTileSmall, matTulouWood, matTulouWoodDark,
            matTulouStone, matTulouCobble, matTulouPlaster, matTulouWhite, matTulouAttic, matTulouCouplet;

        // TulouSkin.shader 的 _Pattern 取值
        const float TulouSkinEarth = 0f;
        const float TulouSkinTile = 1f;

        static void BuildHeroTulou(Transform museumRoot)
        {
            var root = new GameObject("Hero_Tulou").transform;
            root.SetParent(museumRoot, false);
            root.localPosition = new Vector3(0f, 0f, 15f);   // 圆厅圆心

            BuildTulouGeometry(root);

            var info = MakeInfo("Z1_06_Tulou", "土楼剖面模型", "清代形制", "闽西客家",
                "圆楼三四层，一圈夯土墙里几十间房，中央祖堂祭祖议事——你脚下的这座圆厅，就是照它做的。",
                "生土·杉木·青瓦", "夯土版筑，三四层环楼");
            // 环绕陈列：土楼能绕着走一圈，走到哪一面哪一面的卡片亮。
            // 半径 2.30 避开正东剖面缺口与 1.74 的檐口，1.45 m 是站着看模型的眼睛高度。
            WireExhibit(root, info, 3.4f, 1.45f, -1.55f, 4, 2.30f);
        }

        /// <summary>只建形体，不接展点。TulouLab 试作台直接调这个。</summary>
        internal static Transform BuildTulouGeometry(Transform root)
        {
            EnsureTexturedMaterials();
            EnsureTulouMaterials();

            BuildPlinth(root);
            BuildCourtyard(root);
            BuildEarthWall(root);
            BuildFloors(root);
            BuildRoof(root);
            BuildGate(root);
            BuildAncestralHall(root);
            BuildStairs(root);

            FitCollider(root);
            return root;
        }

        /// <summary>墙外皮在标高 y 处的半径（外皮收分）。</summary>
        static float ROuter(float y)
        {
            return Mathf.Lerp(ROutBot, ROutTop, Mathf.InverseLerp(YBase, YWallTop, y));
        }

        /// <summary>墙内皮在标高 y 处的半径。逐层退台：墙越往上越薄，房间越往上越浅。</summary>
        static float RInner(float y)
        {
            return Mathf.Lerp(ROutBot - WallThickBot, ROutTop - WallThickTop,
                Mathf.InverseLerp(YBase, YWallTop, y));
        }

        // ---------- 石脚 ----------

        static void BuildPlinth(Transform root)
        {
            // 实物是干砌卵石"石脚"，露出地面 50～100 cm，比墙皮略宽，是一道退台。
            // 上一版做成两级光滑灰圆盘，像蛋糕托盘——问题不在级数，在没有退进、
            // 没有粗糙感。这里让石脚顶面比墙皮宽 5 cm，墙面从台面上"站"起来。
            // 外圈半径从 1.69 收到 1.66：1.69 时比楼身宽出 14 cm，在厅里看是一张大盘子，
            // 把整座楼托得离地。实物石脚只比墙脚放宽一点点。
            var low = new[]
            {
                new Vector2(0.02f, 0f),
                new Vector2(1.620f, 0f),
                new Vector2(1.620f, 0.038f),
                new Vector2(0.02f, 0.038f),
            };
            Arc(root, "Footing_Low", low, 0f, 360f, WallSeg, matTulouCobble);

            var high = new[]
            {
                new Vector2(0.02f, 0.038f),
                new Vector2(1.585f, 0.038f),
                new Vector2(1.585f, YBase),
                new Vector2(0.02f, YBase),
            };
            Arc(root, "Footing_High", high, 0f, 360f, WallSeg, matTulouCobble);
        }

        static void BuildCourtyard(Transform root)
        {
            // 院落铺石：土楼中央是露天的天井，比室内地面低半级
            Part(root, "Courtyard", PrimitiveType.Cylinder,
                new Vector3(0f, 0.090f, 0f), new Vector3(2.42f, 0.003f, 2.42f), matTulouCobble, Vector3.zero);

            // 天井边一圈台明：回廊外侧比院子高一级，是土楼里"上廊下院"的那道石边。
            // 没有这道边，院子就是一块摊在地上的灰圆饼，跟楼身接不上。
            var curb = new[]
            {
                new Vector2(RCourtEdge - 0.030f, 0.090f),
                new Vector2(RCourtEdge + 0.010f, 0.090f),
                new Vector2(RCourtEdge + 0.010f, 0.104f),
                new Vector2(RCourtEdge - 0.030f, 0.104f),
            };
            Arc(root, "CourtCurb", curb, A0, A1, 64, matTulouStone);

            // 院里的井：一口石圈井，井口压两块条石
            Part(root, "Well", PrimitiveType.Cylinder,
                new Vector3(0.62f, 0.125f, -0.55f), new Vector3(0.22f, 0.035f, 0.22f), matTulouStone, Vector3.zero);
            Part(root, "WellDark", PrimitiveType.Cylinder,
                new Vector3(0.62f, 0.140f, -0.55f), new Vector3(0.155f, 0.028f, 0.155f), matTulouWoodDark, Vector3.zero);
        }

        // ---------- 夯土环墙 ----------

        static void BuildEarthWall(Transform root)
        {
            // 一条闭合截面绕 Y 轴回转 270°：一整面连续夯土墙，不是砖块拼的。
            // 截面逆时针（下沿向外 → 外皮向上 → 顶面向内 → 内皮向下），
            // 回转出来的法线才朝外。
            float rInBot = ROutBot - WallThickBot;
            float rInTop = ROutTop - WallThickTop;
            var profile = new[]
            {
                new Vector2(rInBot, YBase),
                new Vector2(ROutBot, YBase),
                new Vector2(ROutTop, YWallTop),
                new Vector2(rInTop, YWallTop),
            };
            Arc(root, "EarthWall", profile, A0, A1, WallSeg, matTulouEarth);

            // 外皮上的窗：一二层不开窗，三、四层才开——这是土楼的防御做法，
            // 底层作厨房、二层作粮仓，光靠内院。窗洞小而深，外面一圈白灰窗套，
            // 照片里那一片白色小方块就是它，比窗洞本身更抓眼。
            // 每 15° 一樘，楼门那一樘让开。
            for (int f = 0; f < 3; f++)
            {
                float y = FloorY[f] + RoomH * 0.55f;
                float r = ROuter(y);

                for (int k = 0; k <= 16; k++)
                {
                    float deg = 60f + 15f * k;
                    if (Mathf.Abs(Mathf.DeltaAngle(deg, 270f)) < 10f)
                    {
                        continue;   // 楼门上方不开窗
                    }

                    // 实物的窗不是同一批凿的：墙夯完干透才逐个开洞，所以大小位置都带差。
                    // 完全等距等大的一排窗，一眼就看出是程序摆的。用角度和层号当种子
                    // 抖一点，重建还是同一套数，不会每跑一次变一次。
                    int seed = (f + 1) * 97 + k * 31;
                    float jitterY = ((seed % 7) - 3) * 0.004f;
                    float jitterA = (((seed >> 3) % 5) - 2) * 0.7f;
                    float scale = 0.88f + ((seed >> 5) % 5) * 0.06f;

                    // 白灰窗套：不是贴在墙上的白牌子，是墙面抹的一圈白灰。
                    // 厚度压到 1.2 mm、前脸只出墙 1.2 mm——上一版 2.8 mm 就会在近景
                    // 投出一道边影，一眼看出是"贴上去的卡片"。
                    Part(root, $"WinFrame_{f}_{k}", PrimitiveType.Cube,
                        OnCircle(deg + jitterA, r + 0.0006f, y + jitterY),
                        new Vector3(0.045f, 0.058f, 0.0012f) * scale,
                        matTulouWhite, new Vector3(0f, YawOf(deg + jitterA), 0f));

                    // 窗洞：深色，竖长，不是方孔。
                    // 必须压在窗套**前面**一点点：窗套是实心方块不是环，窗洞放在它里面
                    // 会被整个盖住——上一版一墙窗全成了白方块，原因就在这。
                    Part(root, $"WinHole_{f}_{k}", PrimitiveType.Cube,
                        OnCircle(deg + jitterA, r + 0.0018f, y + jitterY - 0.003f),
                        new Vector3(0.031f, 0.045f, 0.0012f) * scale,
                        matTulouWoodDark, new Vector3(0f, YawOf(deg + jitterA), 0f));
                }
            }
        }

        // ---------- 三层楼板、房间、回廊 ----------

        static void BuildFloors(Transform root)
        {
            for (int f = 0; f < 3; f++)
            {
                float y = FloorY[f];
                float rOut = RInner(y);

                // 楼板：环形板（中间是空的，天井通天）。
                // 厚度 15 mm 折合实物 36 cm（楼板 + 龙骨），上一版做 35 mm = 84 cm，
                // 每层楼板成了一道厚檐口，三层叠起来像一组书架搁板。
                var slab = new[]
                {
                    new Vector2(RCourtEdge, y - 0.015f),
                    new Vector2(rOut, y - 0.015f),
                    new Vector2(rOut, y),
                    new Vector2(RCourtEdge, y),
                };
                Arc(root, $"Floor_{f}", slab, A0, A1, 64, matTulouWood);

                // 房间前壁：一圈木隔扇，把回廊和房间隔开
                float y0 = y + 0.01f;
                float y1 = y + RoomH;
                var front = new[]
                {
                    new Vector2(RFront, y0),
                    new Vector2(RFront + 0.014f, y0),
                    new Vector2(RFront + 0.014f, y1),
                    new Vector2(RFront, y1),
                };
                Arc(root, $"RoomFront_{f}", front, A0, A1, 64, matTulouWood);

                // 每层十七道径向隔墙 + 十七樘门。
                // 首尾两道不建：45°、315° 正好是剖切面，那里已经是楼板与隔扇的断面，
                // 再立一道隔墙会在缺口两侧戳出两块厚板，看着像悬空的柱子。
                // 隔墙用深一档的木色：跟楼板、前壁同色的话，三层楼板连成一整片书架。
                for (int k = 1; k < 18; k++)
                {
                    float deg = 45f + 15f * k;
                    Part(root, $"Partition_{f}_{k}", PrimitiveType.Cube,
                        OnCircle(deg, (RFront + rOut) * 0.5f, y + RoomH * 0.5f),
                        new Vector3(0.016f, RoomH - 0.02f, rOut - RFront - 0.01f),
                        matTulouWoodDark, new Vector3(0f, YawOf(deg), 0f));
                }
                for (int k = 0; k < 18; k++)
                {
                    float deg = 52.5f + 15f * k;
                    // 门板要贴在隔扇**朝院子那一面**：半径比 RFront 小才是外面。
                    // 上一版写成 RFront + 15 mm，等于塞进墙里、朝房间一侧，
                    // 从院里看三层楼板全是一道光的木墙，一樘门都没有。
                    Part(root, $"Door_{f}_{k}", PrimitiveType.Cube,
                        OnCircle(deg, RFront - 0.006f, y + 0.12f),
                        new Vector3(0.070f, 0.22f, 0.009f),
                        matTulouWoodDark, new Vector3(0f, YawOf(deg), 0f));
                }

                // 回廊：齐腰的栏杆（压顶扶手 + 实心靠板）+ 立柱每 15° 一根。
                //
                // 高度是关键：上一版做到 0.27 m，而这一版层高才 0.32 m，
                // 栏杆几乎顶到上一层楼板，三层连起来就是一排柜子；
                // 实物栏杆约 1 m、层高 3.6 m，占比 0.28——折算过来只要 0.09 m。
                // 栏杆一降下去，回廊的进深和楼板的分层立刻显出来。
                var rail = new[]
                {
                    new Vector2(RCourtEdge - 0.012f, y + 0.082f),
                    new Vector2(RCourtEdge + 0.012f, y + 0.082f),
                    new Vector2(RCourtEdge + 0.012f, y + 0.100f),
                    new Vector2(RCourtEdge - 0.012f, y + 0.100f),
                };
                Arc(root, $"RailTop_{f}", rail, A0, A1, 64, matTulouWoodDark);

                var railPanel = new[]
                {
                    new Vector2(RCourtEdge - 0.008f, y + 0.014f),
                    new Vector2(RCourtEdge + 0.008f, y + 0.014f),
                    new Vector2(RCourtEdge + 0.008f, y + 0.082f),
                    new Vector2(RCourtEdge - 0.008f, y + 0.082f),
                };
                Arc(root, $"RailPanel_{f}", railPanel, A0, A1, 64, matTulouWood);

                for (int k = 0; k < 18; k++)
                {
                    float deg = 45f + 15f * k;
                    Part(root, $"Post_{f}_{k}", PrimitiveType.Cylinder,
                        OnCircle(deg, RCourtEdge, y + 0.05f), new Vector3(0.026f, 0.05f, 0.026f),
                        matTulouWoodDark, Vector3.zero);
                }
            }

            // 三层顶上的木顶棚：压在屋面下方，把"顶层的楼板"交代清楚
            var ceiling = new[]
            {
                new Vector2(RCourtEdge, YCeil3 - 0.028f),
                new Vector2(RInner(YCeil3), YCeil3 - 0.028f),
                new Vector2(RInner(YCeil3), YCeil3),
                new Vector2(RCourtEdge, YCeil3),
            };
            Arc(root, "Ceiling_3", ceiling, A0, A1, 64, matTulouWood);

            // 顶棚到屋面之间的内圈鼓壁：白灰墙，屋面就是架在这道墙上。
            // 上一版刷的是雪白，从缺口看进去横着一大条亮带，比瓦面还抢眼。
            // 实物这里是檐下暗棚，常年不见光，用一档压暗的灰黄抹灰。
            var attic = new[]
            {
                new Vector2(RCourtEdge, YCeil3 - 0.01f),
                new Vector2(RCourtEdge + 0.05f, YCeil3 - 0.01f),
                new Vector2(RCourtEdge + 0.05f, YRidge - 0.075f),
                new Vector2(RCourtEdge, YRidge - 0.075f),
            };
            Arc(root, "AtticWall", attic, A0, A1, 64, matTulouAttic);

            // 檐枋：压在那面大墙脚下的一道深色木圈。
            // 没有它，从缺口看进去是"三层木廊 → 一整片灰黄大墙 → 瓦顶"，
            // 中间那块墙没有任何接头，是室内最平的一块。
            var tieBeam = new[]
            {
                new Vector2(RCourtEdge - 0.010f, YCeil3 - 0.012f),
                new Vector2(RCourtEdge + 0.062f, YCeil3 - 0.012f),
                new Vector2(RCourtEdge + 0.062f, YCeil3 + 0.016f),
                new Vector2(RCourtEdge - 0.010f, YCeil3 + 0.016f),
            };
            Arc(root, "TieBeam", tieBeam, A0, A1, 64, matTulouWoodDark);
        }

        // ---------- 坡瓦顶 ----------

        static void BuildRoof(Transform root)
        {
            // 环形锥面：内圈 1.215 处高 1.46，外檐 1.740 处低到 1.17，坡度 29°。
            // 实物"放四分半水"到"五分水"，折合 24°～27°，这里略陡一点，
            // 是为了在矮胖的体量上把"大屋顶"读出来。
            const float t = 0.022f;   // 瓦面厚度
            var roof = new[]
            {
                new Vector2(RCourt, YRidge - t),
                new Vector2(REave, YEave - t),
                new Vector2(REave, YEave),
                new Vector2(RCourt, YRidge),
            };
            // 屋面不接收阴影：坡面很浅，平行光/点光的阴影偏移一不够，
            // 整片瓦面就被自己的阴影盖住，压成一块黑瓦——看着像塑料。
            // 瓦垄的波纹做进网格（见下），明暗由法线自己给，不靠固有色差。

            // 瓦口压砖：实物近瓦口处并排压两到三列青砖防风掀瓦。
            // 这里不再单独做一圈唇口——屋面的波纹已经把檐口切成一排细瓦口，
            // 再叠一圈光滑的环，一个波面一个光面，反差之下整套屋顶就成了压型钢板。

            // 檐口下的一道薄封檐板：收住瓦口，也给坡面一个硬边。
            var fascia = new[]
            {
                new Vector2(REave - 0.020f, YEave - 0.024f),
                new Vector2(REave - 0.008f, YEave - 0.024f),
                new Vector2(REave - 0.008f, YEave - 0.006f),
                new Vector2(REave - 0.020f, YEave - 0.006f),
            };
            NoReceive(Arc(root, "EaveBoard", fascia, A0, A1, WallSeg, matTulouWood));

            // 瓦垄：**径向**，从内圈一路铺到檐口。
            //
            // 这里前后错了三次，记下来免得再绕：
            // 第一次做径向窄条，条子伸出檐口，从下往上看是一排探出来的梳齿；
            // 第二次误以为是方向错了，改成同心圆环——那是错的，小青瓦是
            // "张槽仰瓦 + 覆槽俯瓦"顺着坡一列列铺，水顺垄往下走，垄线必是径向；
            // 第三次把波纹做进网格（ArcWave），耸一圈正弦起伏——治标不治本：
            // 真瓦垄一圈上千条，1:24 下只有 7 mm，几何再密也不是"瓦"，是砂纸。
            //
            // 现在瓦垄交给材质（TulouSkin 图案 1，按 UV 的 u 分列），
            // 网格保持光滑：一个 mesh、零额外 draw call，远看自动淡成青灰，
            // 近看是一排细瓦沟，中间不会出现摩尔纹。
            Arc(root, "Roof", roof, A0, A1, 256, matTulouTile);
        }

        /// <summary>关掉接收阴影：浅坡面自阴影会把整片瓦压黑。</summary>
        static void NoReceive(GameObject go)
        {
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.receiveShadows = false;
            }
        }

        /// <summary>屋面在半径 r 处的标高（线性坡）。</summary>
        static float SurfaceY(float r)
        {
            float t = Mathf.InverseLerp(REave, RCourt, r);
            return Mathf.Lerp(YEave, YRidge, t);
        }

        // ---------- 楼门 ----------

        static void BuildGate(Transform root)
        {
            // 承启楼的楼门是整座楼最抓眼的符号：一道高出墙面的白灰粉刷门楼，
            // 中间石框黑漆门扇，门上是楼名横匾，两侧贴红楹联，顶上压一排小瓦。
            // 上一版只在墙上凿了个黑洞，土楼立刻退化成"仓库"。
            //
            // 门楼正面是一段回转面（不是平板）：弦长 44 cm 对应 16°，
            // 平板贴上去中间会陷进墙里 5 mm，接缝处露一条黑影。
            // 宽高比照实物：承启楼门楼宽高接近 1:1.3，做成 0.44 × 0.58。
            const float g0 = 262f, g1 = 278f;   // 门楼正面 16°
            const float d0 = 267.2f, d1 = 272.8f; // 门洞 5.6°
            const float yTop = 0.58f;

            float r = ROuter(YBase) + 0.003f;

            // 左右两片粉刷面（让开门洞）
            foreach (var (a, b) in new[] { (g0, d0), (d1, g1) })
            {
                var side = new[]
                {
                    new Vector2(r, YBase),
                    new Vector2(r + 0.013f, YBase),
                    new Vector2(r + 0.013f, yTop),
                    new Vector2(r, yTop),
                };
                Arc(root, $"GateFace_{(a < d0 ? "L" : "R")}", side, a, b, 10, matTulouWhite);
            }

            // 门洞上方那一条横带（匾额就嵌在这里）
            var lintelBand = new[]
            {
                new Vector2(r, 0.415f),
                new Vector2(r + 0.013f, 0.415f),
                new Vector2(r + 0.013f, yTop),
                new Vector2(r, yTop),
            };
            Arc(root, "GateFace_Top", lintelBand, g0, g1, 16, matTulouWhite);

            // 门楼顶上的小瓦檐：比门楼略宽，压住头。实物这里是一排小青瓦的短披檐。
            // 上一版挑出 26 mm，在 0.44 m 宽的门楼上像一道铁皮雨棚；收到 16 mm。
            var hood = new[]
            {
                new Vector2(r - 0.010f, yTop + 0.026f),
                new Vector2(r + 0.016f, yTop - 0.002f),
                new Vector2(r + 0.016f, yTop + 0.006f),
                new Vector2(r - 0.010f, yTop + 0.034f),
            };
            NoReceive(Arc(root, "GateHood", hood, g0 - 0.6f, g1 + 0.6f, 16, matTulouTileSmall));

            float mid = (d0 + d1) * 0.5f;

            // 石门框：两根门柱 + 一条门楣
            foreach (float side in new[] { -1f, 1f })
            {
                float yaw = YawOf(mid);
                var local = new Vector3(side * 0.092f, 0f, 0f);
                Part(root, side < 0 ? "GateJamb_L" : "GateJamb_R", PrimitiveType.Cube,
                    OnCircle(mid, r + 0.012f, 0.245f) + Quaternion.Euler(0f, yaw, 0f) * local,
                    new Vector3(0.026f, 0.33f, 0.028f), matTulouStone, new Vector3(0f, yaw, 0f));
            }
            Part(root, "GateLintel", PrimitiveType.Cube,
                OnCircle(mid, r + 0.012f, 0.418f), new Vector3(0.212f, 0.028f, 0.028f),
                matTulouStone, new Vector3(0f, YawOf(mid), 0f));

            // 门扇：深色，略微凹进石框
            Part(root, "GateDoor", PrimitiveType.Cube,
                OnCircle(mid, r + 0.007f, 0.247f), new Vector3(0.156f, 0.325f, 0.012f),
                matTulouWoodDark, new Vector3(0f, YawOf(mid), 0f));

            // 门额（楼名横匾）：深底，压在门楣上
            Part(root, "GatePlaque", PrimitiveType.Cube,
                OnCircle(mid, r + 0.016f, 0.482f), new Vector3(0.192f, 0.048f, 0.008f),
                matTulouWoodDark, new Vector3(0f, YawOf(mid), 0f));

            // 楹联：两条红纸贴在门洞两侧
            foreach (float side in new[] { -1f, 1f })
            {
                float yaw = YawOf(mid);
                var local = new Vector3(side * 0.140f, 0f, 0f);
                Part(root, side < 0 ? "Couplet_L" : "Couplet_R", PrimitiveType.Cube,
                    OnCircle(mid, r + 0.015f, 0.268f) + Quaternion.Euler(0f, yaw, 0f) * local,
                    new Vector3(0.023f, 0.285f, 0.006f), matTulouCouplet, new Vector3(0f, yaw, 0f));
            }
        }

        // ---------- 祖堂 ----------

        static void BuildAncestralHall(Transform root)
        {
            // 院落中心的祖堂：土楼的心脏，祭祖议事都在这里。
            // 承启楼祖堂 33.8 ㎡，1:24 下约 24 cm 见方；上一版做到 30 cm 已经偏大，
            // 但在 2.4 m 的院子里还是一只小白盒子，读不出"这是全楼的正房"。
            // 这一版放到 38 cm 见方、加出前廊两根柱子和一道两坡顶，屋顶压到 0.50 m。
            Part(root, "AncestralBase", PrimitiveType.Cube,
                new Vector3(0f, 0.105f, 0f), new Vector3(0.50f, 0.035f, 0.44f), matTulouStone, Vector3.zero);
            Part(root, "AncestralBody", PrimitiveType.Cube,
                new Vector3(0f, 0.240f, 0.035f), new Vector3(0.38f, 0.245f, 0.28f), matTulouPlaster, Vector3.zero);

            // 前廊两根木柱 + 石柱础。
            // 柱径 0.030 是 1:24 下的 72 cm 大树，撑在 38 cm 的小房子前面像两根木桩；
            // 收到 0.012（折合 29 cm），才是一根廊柱。
            foreach (float side in new[] { -1f, 1f })
            {
                Part(root, $"AncestralPost_{(side < 0 ? "L" : "R")}", PrimitiveType.Cylinder,
                    new Vector3(side * 0.168f, 0.2325f, -0.128f),
                    new Vector3(0.012f, 0.115f, 0.012f), matTulouWoodDark, Vector3.zero);
            }

            // 四坡顶：一个 mesh 的方锥，平板着色。
            // 试过用两片斜板拼两坡顶，试了三次都不行：板太薄，从院里往上看是两块
            // 悬空的深色板，中间露一道 V 缝，像一只蝴蝶结。祖堂在模型里只有 40 cm，
            // 撑不起"两块板 + 脊瓦"这种细构造，四坡一坨反而读得出"这是一座房子"。
            PyramidRoof(root, "AncestralRoof",
                new Vector3(0f, 0.3625f, 0.035f), 0.212f, 0.180f, 0.090f, matTulouTileSmall);

            // 门：贴在正立面（body 前壁在 z = 0.035 - 0.14 = -0.105）上，只出墙 2 mm。
            // 上一版 0.130 × 0.200 摆在 -0.142：既悬在廊子里，又折合 3.1 × 4.8 m 的洞，
            // 远看就是一间白棚子上挂着一扇谷仓门。
            Part(root, "AncestralDoor", PrimitiveType.Cube,
                new Vector3(0f, 0.176f, -0.107f), new Vector3(0.062f, 0.107f, 0.010f),
                matTulouWoodDark, Vector3.zero);
            // 门两侧两樘小窗：正立面一片白、中间一个洞，看着是个棚；
            // 有窗才有"一明两暗"的读法。
            foreach (float side in new[] { -1f, 1f })
            {
                Part(root, $"AncestralWin_{(side < 0 ? "L" : "R")}", PrimitiveType.Cube,
                    new Vector3(side * 0.108f, 0.208f, -0.107f), new Vector3(0.030f, 0.042f, 0.008f),
                    matTulouWoodDark, Vector3.zero);
            }
            // 香案：摆在门前的台基上（台基 z 到 -0.22 为止）
            Part(root, "Altar", PrimitiveType.Cube,
                new Vector3(0f, 0.140f, -0.176f), new Vector3(0.150f, 0.032f, 0.060f), matTulouWoodDark, Vector3.zero);
        }

        /// <summary>
        /// 方锥屋顶：底面 halfW × halfD，顶点在中心上方 h。四面各自独立顶点，
        /// 所以是平板着色，四个坡面分得清——用回转面凑四段会算成软塌塌的圆顶。
        /// </summary>
        static void PyramidRoof(Transform parent, string name, Vector3 baseCentre,
            float halfW, float halfD, float h, Material mat)
        {
            var corners = new[]
            {
                new Vector3(-halfW, 0f, -halfD),
                new Vector3(halfW, 0f, -halfD),
                new Vector3(halfW, 0f, halfD),
                new Vector3(-halfW, 0f, halfD),
            };
            var apex = new Vector3(0f, h, 0f);

            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            for (int i = 0; i < 4; i++)
            {
                int b = verts.Count;
                verts.Add(corners[i]);
                verts.Add(corners[(i + 1) % 4]);
                verts.Add(apex);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0.5f, 1f));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
            }

            // 底面封口：不封的话从下方能看穿屋顶，露出院子里那道亮缝
            int back = verts.Count;
            for (int i = 0; i < 4; i++)
            {
                verts.Add(corners[i]);
                uvs.Add(new Vector2(0f, 0f));
            }
            tris.Add(back + 0); tris.Add(back + 2); tris.Add(back + 1);
            tris.Add(back + 0); tris.Add(back + 3); tris.Add(back + 2);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = baseCentre;
            go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh, name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
        }

        // ---------- 楼梯 ----------

        static void BuildStairs(Transform root)
        {
            // 两部楼梯贴着剖切边往上：一、二层各一部，顺着墙身往上折
            for (int f = 0; f < 2; f++)
            {
                float baseY = FloorY[f];
                for (int s = 0; s < 7; s++)
                {
                    // 从 291° 起往上折，离 315° 的剖切面留出两级的余量，
                    // 否则楼梯正好骑在切边上，一半悬空一半被切掉。
                    float deg = 291f + s * 2.4f;
                    Part(root, $"Stair_{f}_{s}", PrimitiveType.Cube,
                        OnCircle(deg, 1.352f, baseY + 0.045f + s * 0.0485f),
                        new Vector3(0.095f, 0.026f, 0.140f),
                        matTulouWood, new Vector3(0f, YawOf(deg), 0f));
                }
            }
        }

        // ---------- 材质 ----------

        static void EnsureTulouMaterials()
        {
            if (matTulouEarth != null)
            {
                return;
            }

            // 夯土环墙：换成吃 UV 的程序化材质（ShanhaiBamin/TulouSkin）。
            //
            // 前面几轮一直在这面墙上打转：调固有色、换 brown_mud、加压暗、
            // 删重建 .mat，墙面始终是"黄油色的毛毡"。根因不在色也不在贴图，
            // 在投影方式——Textured.shader 走世界空间三平面，竖直圆墙绕一圈要
            // 换四次投影轴，斜侧光下设色被拉成一片平涂，颗粒全糊掉。
            // 回转面本来就有柱面 UV（u 绕角、v 沿墙高），改成吃 UV 之后
            // 夯层、模板缝、草筋、墙脚返潮才能按真实尺度落在墙上。
            matTulouEarth = LoadOrCreateSkin("M_TulouEarth", TulouSkinEarth,
                Palette.Hex("#B0834B"), Palette.Hex("#5F4726"), 0.03f,
                layer: 57f, channel: 0f, course: 0f,
                arcMeters: 7.54f, heightMeters: YWallTop - YBase);
            // 青瓦：实物近黑，不是浅灰；瓦垄径向、瓦排成圈，都由 UV 算。
            // 上一版用三平面投影，瓦垄被摊成一排平行于世界 X 的直线，绕一圈
            // 就是"压型钢板"——这个错换过三轮固有色都没治住。
            matTulouTile = LoadOrCreateSkin("M_TulouTile", TulouSkinTile,
                Palette.Hex("#3E4550"), Palette.Hex("#191D23"), 0.04f,
                layer: 0f, channel: 1005f, course: 63f,
                arcMeters: 7.54f, heightMeters: 0.581f);
            // 祖堂四坡顶与门楼小披檐：同一套瓦，但那是 0.4 m 见方的小屋面，
            // 一圈 1005 垄铺上去是亚像素的雾，得按它的实际宽度重新给垄数。
            matTulouTileSmall = LoadOrCreateSkin("M_TulouTileSmall", TulouSkinTile,
                Palette.Hex("#3E4550"), Palette.Hex("#191D23"), 0.04f,
                layer: 0f, channel: 40f, course: 16f,
                arcMeters: 0.424f, heightMeters: 0.230f);
            matTulouWood = LoadOrCreateTextured("M_TulouWood", TexDir + "wood_planks_diff_1k.jpg",
                Palette.Hex("#6A5942"), 0.06f, 2.6f, TexDir + "wood_planks_nor_gl_1k.jpg", 0.7f);
            matTulouWoodDark = LoadOrCreateTextured("M_TulouWoodDark", TexDir + "wood_planks_diff_1k.jpg",
                Palette.Hex("#4E3520"), 0.05f, 1.4f, TexDir + "wood_planks_nor_gl_1k.jpg", 0.7f);
            // 石脚：实物是干砌卵石，颗粒粗、有缝。上一版 tiling 1.1，看上去是磨光花岗岩。
            matTulouStone = LoadOrCreateTextured("M_TulouStone", TexDir + "granite_tile_04_diff_1k.jpg",
                Palette.Hex("#9C978C"), 0.16f, 2.8f, TexDir + "granite_tile_04_nor_gl_1k.jpg", 0.9f);
            // 卵石铺地：石脚和天井都是干砌卵石，比室内石材暗、也更粗。
            // 之前两者共用一套浅灰，整座楼坐在一只磨光的白盘子上。
            matTulouCobble = LoadOrCreateTextured("M_TulouCobble", TexDir + "granite_tile_04_diff_1k.jpg",
                Palette.Hex("#8E8878"), 0.16f, 9.0f, TexDir + "granite_tile_04_nor_gl_1k.jpg", 1.6f);
            // 内圈白灰墙：土楼院里那圈墙都是石灰刷白的，是圆楼内部唯一的大面积浅色
            matTulouPlaster = LoadOrCreate("M_TulouPlaster", Palette.Hex("#D8D0BC"));
            // 门楼与窗套的白灰粉刷：实物是石灰浆刷的，哑光、带雨痕，不是雪白瓷砖。
            // 试过挂花岗岩细粒贴图想加颗粒，结果整块泛灰绿（granite 本身带绿调），
            // 比纯色更像水泥。回到纯色，只把亮度压到不刺眼。
            matTulouWhite = LoadOrCreate("M_TulouWhite", Palette.Hex("#CEC1A2"));
            // 檐下暗棚的抹灰：常年不见光，压到比内墙暗两档
            matTulouAttic = LoadOrCreate("M_TulouAttic", Palette.Hex("#463F33"));
            // 楹联的红纸：微缩件上的字看不清，靠一条红把"这是门、这是匾"点出来
            matTulouCouplet = LoadOrCreate("M_TulouCouplet", Palette.Hex("#8E2B22"));

            // 山厅的灯都是打在墙上的射灯，厅心这座模型只有侧面吃得到光，
            // 瓦面朝上，落进阴影里就是一块黑。给瓦面补一点自发光（_EmissionStrength），
            // 让它读出"青灰"而不是"黑"——这是展陈打光的问题，不是瓦本色的问题。
            foreach (var m in new[] { matTulouTile, matTulouTileSmall })
            {
                if (m.HasProperty("_EmissionStrength"))
                {
                    m.SetFloat("_EmissionStrength", 0.03f);
                    EditorUtility.SetDirty(m);
                }
            }
        }

        /// <summary>
        /// 建土楼的程序化表面材质（ShanhaiBamin/TulouSkin，吃网格 UV 的柱面图案）。
        /// 复用已有 .mat 时**必须显式改 shader**：LoadOrCreate 那套只改 _Color，
        /// 资产里还是旧着色器，改了参数也不生效（12/14 檐下墙就是这么白改的）。
        /// </summary>
        static Material LoadOrCreateSkin(string name, float pattern, Color col, Color tint2,
            float gloss, float layer, float channel, float course, float arcMeters, float heightMeters)
        {
            string matPath = $"Assets/_Project/Materials/{name}.mat";
            var shader = Shader.Find("ShanhaiBamin/TulouSkin");
            if (shader == null)
            {
                Debug.LogError($"[HallArtifacts] 找不到 ShanhaiBamin/TulouSkin，{name} 退回纯色");
                return LoadOrCreate(name, col);
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetColor("_Color", col);
            mat.SetColor("_Tint2", tint2);
            mat.SetFloat("_Glossiness", gloss);
            mat.SetFloat("_Pattern", pattern);
            mat.SetFloat("_Layer", layer);
            mat.SetFloat("_Channel", channel);
            mat.SetFloat("_Course", course);
            mat.SetFloat("_ArcMeters", arcMeters);
            mat.SetFloat("_HeightMeters", heightMeters);
            mat.SetFloat("_Detail", 1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- 回转面 ----------

        /// <summary>角度（度）→ 世界方向的单位向量在 XZ 平面上。</summary>
        static Vector3 OnCircle(float deg, float r, float y)
        {
            float a = deg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }

        /// <summary>让物体的 +Z 指向半径向外所需的 yaw。</summary>
        static float YawOf(float deg)
        {
            return 90f - deg;
        }

        /// <summary>
        /// 把一条闭合截面（x = 半径，y = 高度）绕 Y 轴回转成扇环实体，并摆进场景。
        ///
        /// 截面必须逆时针：下沿向外 → 外皮向上 → 顶面向内 → 内皮向下。
        /// 逆时针回转出来的法线朝外，正面剔除才不会把墙剔成透明。
        ///
        /// 用回转面而不是一圈方砖，是为了三件事：外皮是连续曲面（没有一道一道的斜缝）、
        /// 剖切面能看见真实墙厚、分段数可以随手调到看不出棱。
        /// </summary>
        static GameObject Arc(Transform parent, string name, Vector2[] profile, float a0, float a1, int seg, Material mat)
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            for (int k = 0; k < profile.Length; k++)
            {
                Vector2 p = profile[k];
                Vector2 q = profile[(k + 1) % profile.Length];
                int start = verts.Count;

                for (int i = 0; i <= seg; i++)
                {
                    float t = (float)i / seg;
                    float a = Mathf.Lerp(a0, a1, t) * Mathf.Deg2Rad;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    verts.Add(new Vector3(p.x * c, p.y, p.x * s));
                    verts.Add(new Vector3(q.x * c, q.y, q.x * s));
                    uvs.Add(new Vector2(t, 0f));
                    uvs.Add(new Vector2(t, 1f));
                }

                for (int i = 0; i < seg; i++)
                {
                    int b = start + i * 2;
                    tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                    tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
                }
            }

            // 整圆不留端面：两个封盖会落在同一平面上，回环处多出一片竖着插进缺口的分隔墙
            if (Mathf.Abs(a1 - a0) < 359.5f)
            {
                AddCap(verts, uvs, tris, profile, a0, true, 0f);
                AddCap(verts, uvs, tris, profile, a1, false, 1f);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            // 切线必须算：Textured 着色器用贴图法线，没有切线的时候
            // UnpackNormal 会解出一个方向乱掉的法线，浅坡面整片被解成背光，
            // 灰瓦压成黑瓦——瓦色调了三次都没反应，原因在这里。
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh, name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            return go;
        }

        /// <summary>
        /// 带波纹的回转面：在回转的基础上，把整条截面沿 n 方向按绕圆的正弦起伏推出去。
        ///
        /// 屋面用它来做瓦垄。为什么不是一圈小方块：小青瓦 18 cm，1:24 下垄距只有 7 mm，
        /// 摆多少个方块都还是"压型钢板"。把起伏做进网格，一个 mesh、一次 draw call，
        /// 法线自己算出明暗，远处融成一片青灰，近看檐口一排细瓦口。
        ///
        /// n 是截面所在平面上、垂直于坡面的单位法线（向上向外）。
        /// </summary>
        static GameObject ArcWave(Transform parent, string name, Vector2[] profile, float a0, float a1,
            int segA, Vector2 n, float amp, int lobes, Material mat)
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            for (int k = 0; k < profile.Length; k++)
            {
                Vector2 p = profile[k];
                Vector2 q = profile[(k + 1) % profile.Length];
                int start = verts.Count;

                for (int i = 0; i <= segA; i++)
                {
                    float t = (float)i / segA;
                    float a = Mathf.Lerp(a0, a1, t) * Mathf.Deg2Rad;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);

                    // 起伏按绝对角度算，剖切位置才不会切在半个波上。
                    // 再乘一个低频调制：纯正弦的垄深处处一样，一眼就是压型钢板；
                    // 让垄深沿着圆周缓慢时深时浅，才像是人工一垄一垄铺出来的。
                    float mod = 0.62f + 0.38f * Mathf.Cos(7f * a + 1.1f);
                    float w = (0.5f + 0.5f * Mathf.Cos(lobes * a)) * mod;
                    float d = amp * w;

                    verts.Add(new Vector3((p.x + n.x * d) * c, p.y + n.y * d, (p.x + n.x * d) * s));
                    verts.Add(new Vector3((q.x + n.x * d) * c, q.y + n.y * d, (q.x + n.x * d) * s));
                    uvs.Add(new Vector2(t, 0f));
                    uvs.Add(new Vector2(t, 1f));
                }

                for (int i = 0; i < segA; i++)
                {
                    int b = start + i * 2;
                    tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                    tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
                }
            }

            if (Mathf.Abs(a1 - a0) < 359.5f)
            {
                AddCap(verts, uvs, tris, profile, a0, true, 0f);
                AddCap(verts, uvs, tris, profile, a1, false, 1f);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh, name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = false;   // 浅坡面自阴影会把整片瓦压黑
            return go;
        }

        /// <summary>
        /// 剖切端面：整条截面围成的多边形，从重心扇形三角化。
        ///
        /// 端面的 UV 不能一律写 (0,0)：土墙的剖切面是这座模型最要紧的一口气——
        /// 观众就是从这个端面读出"墙下厚上薄"和"一版一版夯上来的"。
        /// 端面 UV 给成 (绕角 + 一点径向偏移, 截面内的相对高度)，
        /// TulouSkin 的夯层图案才能横着穿过墙体厚度，剖面上也有一道一道夯层。
        /// </summary>
        static void AddCap(System.Collections.Generic.List<Vector3> verts, System.Collections.Generic.List<Vector2> uvs,
            System.Collections.Generic.List<int> tris, Vector2[] profile, float deg, bool flip, float uConst)
        {
            float a = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);

            Vector2 centre = Vector2.zero;
            float xMin = float.MaxValue, xMax = float.MinValue;
            float yMin = float.MaxValue, yMax = float.MinValue;
            for (int i = 0; i < profile.Length; i++)
            {
                centre += profile[i];
                xMin = Mathf.Min(xMin, profile[i].x);
                xMax = Mathf.Max(xMax, profile[i].x);
                yMin = Mathf.Min(yMin, profile[i].y);
                yMax = Mathf.Max(yMax, profile[i].y);
            }
            centre /= profile.Length;
            float ySpan = Mathf.Max(0.001f, yMax - yMin);

            int cIndex = verts.Count;
            verts.Add(new Vector3(centre.x * c, centre.y, centre.x * s));
            uvs.Add(new Vector2(uConst + (centre.x - xMin) * 0.06f,
                (centre.y - yMin) / ySpan));

            int first = verts.Count;
            for (int i = 0; i < profile.Length; i++)
            {
                verts.Add(new Vector3(profile[i].x * c, profile[i].y, profile[i].x * s));
                uvs.Add(new Vector2(uConst + (profile[i].x - xMin) * 0.06f,
                    (profile[i].y - yMin) / ySpan));
            }

            for (int i = 0; i < profile.Length; i++)
            {
                int p = first + i;
                int q = first + (i + 1) % profile.Length;
                // 起端朝 -切线、末端朝 +切线：flip 决定绕序
                if (flip)
                {
                    tris.Add(cIndex); tris.Add(q); tris.Add(p);
                }
                else
                {
                    tris.Add(cIndex); tris.Add(p); tris.Add(q);
                }
            }
        }

        /// <summary>
        /// 网格存成资产：程序化 Mesh 只挂在场景里的 MeshFilter 上时，
        /// 打包后可能是空的（场景只存引用）。落成 .asset 才能跟着包走。
        /// </summary>
        static Mesh SaveMesh(Mesh mesh, string name)
        {
            Directory.CreateDirectory(MeshDir);
            string path = $"{MeshDir}/{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(mesh, path);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }
    }
}
