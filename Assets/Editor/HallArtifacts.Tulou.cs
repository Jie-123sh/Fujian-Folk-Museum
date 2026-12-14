using System.IO;
using UnityEditor;
using UnityEngine;
using ShanhaiBamin.Core;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 山厅中央的土楼剖面模型，整厅的主角大件。
    ///
    /// 12/14 二次反馈「土楼太丑了」：上一版是 48 块方砖围一圈墙 + 一块平盖当屋顶，
    /// 看上去是一只棕色圆桶扣着一个铁盖子——没有收分、没有坡顶、没有瓦、没有门窗，
    /// 缺口里只有三个空圆盘。问题不在贴图，在形体：圆楼的形是三样东西撑起来的，
    /// 夯土墙的收分、大坡度的出檐瓦顶、一圈一圈挑出来的木回廊。
    ///
    /// 这一版把形体重做：
    /// 1. 墙用回转面（不是方砖阵列）——外皮从 1.42 收到 1.36，是一整张连续曲面，
    ///    剖切面上能看见 10 cm 的墙厚，这才是"剖面模型"要交代的东西。
    /// 2. 屋顶是环形锥面：内圈（院落边）高 1.98、外檐低到 1.63，坡度 33°，
    ///    出檐挑出墙外 19 cm，檐口压一道深色封檐板。
    /// 3. 三层环形楼板 + 房间前壁 + 每层一圈廊柱与栏杆；径向隔墙把每层分成十间，
    ///    前壁上开着门。院落中心是祖堂，院角一口井，剖切边上一部楼梯。
    ///
    /// 尺度还是照大纲的"圆心 (0,0,15)、切开 90° 露三层楼板与祖堂"，
    /// 直径 3.1 m（1:24），标高 2.03 m，站在 2 m 外仰角刚好能看进缺口。
    /// </summary>
    public static partial class HallArtifacts
    {
        // ---------- 尺度（米，模型自身坐标） ----------
        const float YBase = 0.10f;        // 台基顶面
        const float YWallTop = 1.74f;     // 夯土墙顶
        const float ROutBot = 1.42f;      // 墙外皮（底）
        const float ROutTop = 1.36f;      // 墙外皮（顶，收分 6 cm）
        const float WallThick = 0.10f;    // 墙厚
        const float RFloorOut = 1.30f;    // 楼板外缘（贴墙内皮）
        const float RCourt = 1.02f;       // 院落半径 = 屋面内圈
        const float RCourtEdge = 1.00f;   // 回廊栏杆半径
        const float YRidge = 2.10f;       // 屋面内圈标高
        const float REave = 1.62f;        // 檐口半径
        const float YEave = 1.56f;        // 檐口标高
        const float RoomH = 0.40f;        // 房间净高
        const float YCeil3 = 1.60f;       // 三层顶（屋面下的木顶棚）

        // 剖切缺口朝正东（0°），墙从 45° 砌到 315°
        const float A0 = 45f;
        const float A1 = 315f;
        const int WallSeg = 72;           // 环墙分段：270° 上 72 段，弦长 9 cm

        static readonly float[] FloorY = { 0.12f, 0.66f, 1.20f };

        const string MeshDir = "Assets/_Project/Meshes";

        static Material matTulouEarth, matTulouTile, matTulouTileEdge, matTulouWood, matTulouWoodDark, matTulouStone, matTulouPlaster;

        static void BuildHeroTulou(Transform museumRoot)
        {
            EnsureTexturedMaterials();
            EnsureTulouMaterials();

            var root = new GameObject("Hero_Tulou").transform;
            root.SetParent(museumRoot, false);
            root.localPosition = new Vector3(0f, 0f, 15f);   // 圆厅圆心

            BuildPlinth(root);
            BuildCourtyard(root);
            BuildEarthWall(root);
            BuildFloors(root);
            BuildRoof(root);
            BuildGate(root);
            BuildAncestralHall(root);
            BuildStairs(root);

            FitCollider(root);

            var info = MakeInfo("Z1_06_Tulou", "土楼剖面模型", "清代形制", "闽西客家",
                "圆楼三四层，一圈夯土墙里几十间房，中央祖堂祭祖议事——你脚下的这座圆厅，就是照它做的。",
                "生土·杉木·青瓦", "夯土版筑，三四层环楼");
            // 环绕陈列：土楼能绕着走一圈，走到哪一面哪一面的卡片亮。
            // 半径 2.05 避开正东剖面缺口，1.45 m 是站着看模型的眼睛高度。
            WireExhibit(root, info, 3.4f, 1.45f, -1.55f, 4, 2.05f);
        }

        // ---------- 台基与院落 ----------

        static void BuildPlinth(Transform root)
        {
            // 两级石台基：外圈低一等，砌法跟土楼"石脚"一样——先铺大石，再收一级。
            // 用回转面而不是 Cylinder：Primitive 圆柱只有 20 个侧面，
            // 半径 1.6 时弦长 0.5 m，近看是一个多边形台子，一眼假。
            var low = new[]
            {
                new Vector2(0.02f, 0f),
                new Vector2(1.60f, 0f),
                new Vector2(1.60f, 0.05f),
                new Vector2(0.02f, 0.05f),
            };
            Arc(root, "Footing_Low", low, 0f, 360f, 72, matTulouStone);

            var high = new[]
            {
                new Vector2(0.02f, 0.05f),
                new Vector2(1.53f, 0.05f),
                new Vector2(1.53f, YBase),
                new Vector2(0.02f, YBase),
            };
            Arc(root, "Footing_High", high, 0f, 360f, 72, matTulouStone);
        }

        static void BuildCourtyard(Transform root)
        {
            // 院落铺石：圆楼中央是露天的天井，比室内地面低半级
            Part(root, "Courtyard", PrimitiveType.Cylinder,
                new Vector3(0f, 0.11f, 0f), new Vector3(2.04f, 0.005f, 2.04f), matTulouStone, Vector3.zero);

            // 院里的井：一口石圈井，井口压两块条石
            Part(root, "Well", PrimitiveType.Cylinder,
                new Vector3(0.52f, 0.16f, -0.46f), new Vector3(0.24f, 0.05f, 0.24f), matTulouStone, Vector3.zero);
            Part(root, "WellDark", PrimitiveType.Cylinder,
                new Vector3(0.52f, 0.175f, -0.46f), new Vector3(0.17f, 0.045f, 0.17f), matTulouWoodDark, Vector3.zero);
        }

        // ---------- 夯土环墙 ----------

        static void BuildEarthWall(Transform root)
        {
            // 一条闭合截面绕 Y 轴回转 270°：这是一整面连续夯土墙，不是砖块拼的。
            // 截面逆时针（下沿向外 → 外皮向上 → 顶面向内 → 内皮向下），
            // 回转出来的法线才朝外。
            float rInBot = ROutBot - WallThick;
            float rInTop = ROutTop - WallThick;
            var profile = new[]
            {
                new Vector2(rInBot, YBase),
                new Vector2(ROutBot, YBase),
                new Vector2(ROutTop, YWallTop),
                new Vector2(rInTop, YWallTop),
            };
            Arc(root, "EarthWall", profile, A0, A1, WallSeg, matTulouEarth);

            // 墙头压顶：一圈薄石压在夯土上，防雨水泡墙脚——土楼顶上确实有一道
            var capProfile = new[]
            {
                new Vector2(rInTop - 0.01f, YWallTop),
                new Vector2(ROutTop + 0.02f, YWallTop),
                new Vector2(ROutTop + 0.02f, YWallTop + 0.035f),
                new Vector2(rInTop - 0.01f, YWallTop + 0.035f),
            };
            Arc(root, "WallCap", capProfile, A0, A1, WallSeg, matTulouStone);

            // 外皮上的窗：土楼外墙的窗是开在夯土上的小方洞，一屋一樘。
            // 上一版做成 9×3 的纯黑小方块，远看像墙上的麻点；这里缩到 5×6 cm、
            // 换成木框色，靠近剖面缺口的两侧各少开一列，正对观众的那一面留给楼门。
            for (int f = 0; f < 3; f++)
            {
                float y = FloorY[f] + RoomH * 0.55f;
                for (int k = 0; k < 9; k++)
                {
                    float deg = 60f + 30f * k;
                    if (Mathf.Abs(Mathf.DeltaAngle(deg, 270f)) < 20f)
                    {
                        continue;   // 楼门上方不开窗
                    }
                    float r = Mathf.Lerp(ROutBot, ROutTop, Mathf.InverseLerp(YBase, YWallTop, y));
                    Part(root, $"Win_{f}_{k}", PrimitiveType.Cube,
                        OnCircle(deg, r - 0.004f, y), new Vector3(0.05f, 0.06f, 0.024f),
                        matTulouWood, new Vector3(0f, YawOf(deg), 0f));
                }
            }
        }

        // ---------- 三层楼板、房间、回廊 ----------

        static void BuildFloors(Transform root)
        {
            for (int f = 0; f < 3; f++)
            {
                float y = FloorY[f];

                // 楼板：环形板（中间是空的，天井通天），厚 35 mm
                var slab = new[]
                {
                    new Vector2(RCourtEdge, y - 0.035f),
                    new Vector2(RFloorOut, y - 0.035f),
                    new Vector2(RFloorOut, y),
                    new Vector2(RCourtEdge, y),
                };
                Arc(root, $"Floor_{f}", slab, A0, A1, 48, matTulouWood);

                // 房间前壁：一圈木隔扇，把回廊和房间隔开
                float y0 = y + 0.01f;
                float y1 = y + RoomH;
                var front = new[]
                {
                    new Vector2(1.13f, y0),
                    new Vector2(1.145f, y0),
                    new Vector2(1.145f, y1),
                    new Vector2(1.13f, y1),
                };
                Arc(root, $"RoomFront_{f}", front, A0, A1, 48, matTulouWood);

                // 每层十道径向隔墙 + 九樘门
                for (int k = 0; k <= 9; k++)
                {
                    float deg = 45f + 30f * k;
                    Part(root, $"Partition_{f}_{k}", PrimitiveType.Cube,
                        OnCircle(deg, 1.222f, y + RoomH * 0.5f),
                        new Vector3(0.022f, RoomH - 0.02f, 0.16f),
                        matTulouWood, new Vector3(0f, YawOf(deg), 0f));
                }
                for (int k = 0; k < 9; k++)
                {
                    float deg = 60f + 30f * k;
                    Part(root, $"Door_{f}_{k}", PrimitiveType.Cube,
                        OnCircle(deg, 1.128f, y + 0.145f),
                        new Vector3(0.085f, 0.27f, 0.012f),
                        matTulouWoodDark, new Vector3(0f, YawOf(deg), 0f));
                }

                // 回廊：栏杆压顶 + 一道中槛，柱子每 30° 一根
                var rail = new[]
                {
                    new Vector2(RCourtEdge - 0.01f, y + 0.27f),
                    new Vector2(RCourtEdge + 0.012f, y + 0.27f),
                    new Vector2(RCourtEdge + 0.012f, y + 0.30f),
                    new Vector2(RCourtEdge - 0.01f, y + 0.30f),
                };
                Arc(root, $"RailTop_{f}", rail, A0, A1, 48, matTulouWoodDark);

                var railMid = new[]
                {
                    new Vector2(RCourtEdge - 0.01f, y + 0.13f),
                    new Vector2(RCourtEdge + 0.010f, y + 0.13f),
                    new Vector2(RCourtEdge + 0.010f, y + 0.155f),
                    new Vector2(RCourtEdge - 0.01f, y + 0.155f),
                };
                Arc(root, $"RailMid_{f}", railMid, A0, A1, 48, matTulouWoodDark);

                for (int k = 0; k < 9; k++)
                {
                    float deg = 45f + 30f * k;
                    Part(root, $"Post_{f}_{k}", PrimitiveType.Cylinder,
                        OnCircle(deg, RCourtEdge, y + 0.15f), new Vector3(0.038f, 0.15f, 0.038f),
                        matTulouWoodDark, Vector3.zero);
                }
            }

            // 三层顶上的木顶棚：压在屋面下方，把"顶层的楼板"交代清楚
            var ceiling = new[]
            {
                new Vector2(RCourtEdge, YCeil3 - 0.03f),
                new Vector2(RFloorOut, YCeil3 - 0.03f),
                new Vector2(RFloorOut, YCeil3),
                new Vector2(RCourtEdge, YCeil3),
            };
            Arc(root, "Ceiling_3", ceiling, A0, A1, 48, matTulouWood);

            // 顶棚到屋面之间的内圈鼓壁：白灰墙，屋面就是架在这道墙上
            var attic = new[]
            {
                new Vector2(RCourtEdge, YCeil3 - 0.01f),
                new Vector2(RCourtEdge + 0.06f, YCeil3 - 0.01f),
                new Vector2(RCourtEdge + 0.06f, YRidge - 0.055f),
                new Vector2(RCourtEdge, YRidge - 0.055f),
            };
            Arc(root, "AtticWall", attic, A0, A1, 48, matTulouPlaster);
        }

        // ---------- 坡瓦顶 ----------

        static void BuildRoof(Transform root)
        {
            // 环形锥面：内圈 1.02 处高 1.98，外檐 1.55 处低到 1.63，坡度 33°。
            // 出檐挑出墙外 19 cm，这是土楼最认得出的轮廓——上一版是块平盖，
            // 圆楼立刻变成粮仓。
            const float t = 0.035f;   // 瓦面厚度
            var roof = new[]
            {
                new Vector2(RCourt, YRidge - t),
                new Vector2(REave, YEave - t),
                new Vector2(REave, YEave),
                new Vector2(RCourt, YRidge),
            };
            // 屋面不接收阴影：坡面很浅，平行光/点光的阴影偏移一不够，
            // 整片瓦面就被自己的阴影盖住，压成一块黑瓦——看着像塑料。
            NoReceive(Arc(root, "Roof", roof, A0, A1, WallSeg, matTulouTile));

            // 封檐板：檐口一圈深色木，把瓦口收住，也让坡面有个硬边
            var fascia = new[]
            {
                new Vector2(REave - 0.028f, YEave - 0.048f),
                new Vector2(REave + 0.010f, YEave - 0.048f),
                new Vector2(REave + 0.010f, YEave + 0.002f),
                new Vector2(REave - 0.028f, YEave + 0.002f),
            };
            NoReceive(Arc(root, "EaveBoard", fascia, A0, A1, WallSeg, matTulouWoodDark));

            // 瓦圈：锥形瓦顶上的瓦是一圈一圈叠上去的，走的是同心圆而不是径向。
            // 上一版做径向窄条，从下往上看从檐口探出来像一排梳齿——方向本来就错了。
            // 同心瓦圈既对，也能把一张灰面压出层次。
            for (int i = 0; i < 8; i++)
            {
                float r = Mathf.Lerp(RCourt + 0.07f, REave - 0.035f, i / 7f);
                var course = new[]
                {
                    new Vector2(r - 0.022f, SurfaceY(r - 0.022f) + 0.002f),
                    new Vector2(r + 0.022f, SurfaceY(r + 0.022f) + 0.002f),
                    new Vector2(r + 0.022f, SurfaceY(r + 0.022f) + 0.009f),
                    new Vector2(r - 0.022f, SurfaceY(r - 0.022f) + 0.009f),
                };
                NoReceive(Arc(root, "TileCourse_" + i, course, A0, A1, WallSeg, matTulouTileEdge));
            }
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
            // 楼门朝正南（270°），正对从南门进来的观众：石框 + 两扇木门 + 门额
            const float deg = 270f;
            float r = ROutBot;

            // 石门框（左右各一根，上一条门楣）
            foreach (float side in new[] { -1f, 1f })
            {
                float yaw = YawOf(deg);
                var local = new Vector3(side * 0.19f, 0f, 0f);
                Part(root, side < 0 ? "Gate_L" : "Gate_R", PrimitiveType.Cube,
                    OnCircle(deg, r - 0.01f, 0.36f) + Quaternion.Euler(0f, yaw, 0f) * local,
                    new Vector3(0.05f, 0.56f, 0.07f), matTulouStone, new Vector3(0f, yaw, 0f));
            }
            Part(root, "Gate_Lintel", PrimitiveType.Cube,
                OnCircle(deg, r - 0.01f, 0.63f), new Vector3(0.44f, 0.07f, 0.07f),
                matTulouStone, new Vector3(0f, YawOf(deg), 0f));

            // 门扇
            Part(root, "GateDoor", PrimitiveType.Cube,
                OnCircle(deg, r - 0.03f, 0.35f), new Vector3(0.33f, 0.48f, 0.025f),
                matTulouWoodDark, new Vector3(0f, YawOf(deg), 0f));

            // 门额：一块横匾压在门楣上
            Part(root, "GatePlaque", PrimitiveType.Cube,
                OnCircle(deg, r - 0.005f, 0.70f), new Vector3(0.30f, 0.075f, 0.02f),
                matTulouWoodDark, new Vector3(0f, YawOf(deg), 0f));
        }

        // ---------- 祖堂 ----------

        static void BuildAncestralHall(Transform root)
        {
            // 院落中心的祖堂：土楼的心脏，祭祖议事都在这里。
            // 一间小厅，四根柱、两坡瓦顶、前一条香案。
            Part(root, "AncestralBase", PrimitiveType.Cube,
                new Vector3(0f, 0.145f, 0f), new Vector3(0.74f, 0.07f, 0.62f), matTulouStone, Vector3.zero);
            Part(root, "AncestralBody", PrimitiveType.Cube,
                new Vector3(0f, 0.36f, 0.02f), new Vector3(0.60f, 0.36f, 0.48f), matTulouPlaster, Vector3.zero);

            // 四根木柱
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1f : 1f;
                float sz = (i & 2) == 0 ? -1f : 1f;
                Part(root, $"AncestralPost_{i}", PrimitiveType.Cylinder,
                    new Vector3(sx * 0.27f, 0.35f, 0.02f + sz * 0.22f),
                    new Vector3(0.05f, 0.22f, 0.05f), matTulouWoodDark, Vector3.zero);
            }

            // 两坡瓦顶：脊沿 x，两片斜板搭出坡面
            Part(root, "AncestralRoof_F", PrimitiveType.Cube,
                new Vector3(0f, 0.585f, -0.175f), new Vector3(0.80f, 0.03f, 0.42f),
                matTulouTile, new Vector3(22f, 0f, 0f));
            Part(root, "AncestralRoof_B", PrimitiveType.Cube,
                new Vector3(0f, 0.585f, 0.175f), new Vector3(0.80f, 0.03f, 0.42f),
                matTulouTile, new Vector3(-22f, 0f, 0f));
            Part(root, "AncestralRidge", PrimitiveType.Cube,
                new Vector3(0f, 0.655f, 0f), new Vector3(0.84f, 0.035f, 0.05f), matTulouTile, Vector3.zero);

            // 门洞与香案（朝南，对着楼门）
            Part(root, "AncestralDoor", PrimitiveType.Cube,
                new Vector3(0f, 0.34f, -0.245f), new Vector3(0.22f, 0.28f, 0.02f),
                matTulouWoodDark, Vector3.zero);
            Part(root, "Altar", PrimitiveType.Cube,
                new Vector3(0f, 0.22f, -0.40f), new Vector3(0.46f, 0.06f, 0.16f), matTulouWoodDark, Vector3.zero);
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
                    float deg = 300f + s * 3.6f;
                    float r = 1.16f;
                    Part(root, $"Stair_{f}_{s}", PrimitiveType.Cube,
                        OnCircle(deg, r, baseY + 0.055f + s * 0.077f),
                        new Vector3(0.14f, 0.035f, 0.20f),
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

            // 夯土：生的黄土夯出来偏暖。贴图本身很暗（brown_mud 均值不到 0.35），
            // 固有色要提得比目标色高两档，压出来才是土黄——第一版给 #C49A6B，
            // 出来是一片巧克力色，整座楼像个大木桶。
            matTulouEarth = LoadOrCreateTextured("M_TulouEarth", TexDir + "brown_mud_02_diff_1k.jpg",
                Palette.Hex("#F2DDB8"), 0.03f, 2.4f, TexDir + "brown_mud_02_nor_gl_1k.jpg", 0.5f);
            // 青瓦：土楼盖灰瓦，不是闽南的红筒瓦。clay_roof_tiles 贴图底色是砖红，
            // 乘任何固有色都还是红褐，所以改用花岗岩细粒做底，压成青灰。
            matTulouTile = LoadOrCreateTextured("M_TulouTile", TexDir + "granite_tile_04_diff_1k.jpg",
                Palette.Hex("#FFFFFF"), 0.20f, 2.6f, TexDir + "granite_tile_04_nor_gl_1k.jpg", 1.1f);
            matTulouTileEdge = LoadOrCreateTextured("M_TulouTileEdge", TexDir + "granite_tile_04_diff_1k.jpg",
                Palette.Hex("#DDE2E8"), 0.20f, 3.0f, TexDir + "granite_tile_04_nor_gl_1k.jpg", 1.2f);
            matTulouWood = LoadOrCreateTextured("M_TulouWood", TexDir + "wood_planks_diff_1k.jpg",
                Palette.Hex("#9A7048"), 0.06f, 1.4f, TexDir + "wood_planks_nor_gl_1k.jpg", 0.7f);
            matTulouWoodDark = LoadOrCreateTextured("M_TulouWoodDark", TexDir + "wood_planks_diff_1k.jpg",
                Palette.Hex("#5A3E26"), 0.05f, 1.4f, TexDir + "wood_planks_nor_gl_1k.jpg", 0.7f);
            matTulouStone = LoadOrCreateTextured("M_TulouStone", TexDir + "granite_tile_04_diff_1k.jpg",
                Palette.Hex("#C6C2B8"), 0.14f, 1.1f, TexDir + "granite_tile_04_nor_gl_1k.jpg", 0.5f);
            // 内圈白灰墙：土楼院里那圈墙都是石灰刷白的，是圆楼内部唯一的大面积浅色
            matTulouPlaster = LoadOrCreate("M_TulouPlaster", Palette.Hex("#C6BCA4"));

            // 山厅的灯都是打在墙上的射灯，厅心这座模型只有侧面吃得到光，
            // 瓦面朝上，落进阴影里就是一块黑。给瓦面补一点自发光（_EmissionStrength），
            // 让它读出"青灰"而不是"黑"——这是展陈打光的问题，不是瓦本色的问题。
            if (matTulouTile.HasProperty("_EmissionStrength"))
            {
                matTulouTile.SetFloat("_EmissionStrength", 0.13f);
                EditorUtility.SetDirty(matTulouTile);
            }
            if (matTulouTileEdge.HasProperty("_EmissionStrength"))
            {
                matTulouTileEdge.SetFloat("_EmissionStrength", 0.10f);
                EditorUtility.SetDirty(matTulouTileEdge);
            }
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
                AddCap(verts, uvs, tris, profile, a0, true);
                AddCap(verts, uvs, tris, profile, a1, false);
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

        /// <summary>剖切端面：整条截面围成的多边形，从重心扇形三角化。</summary>
        static void AddCap(System.Collections.Generic.List<Vector3> verts, System.Collections.Generic.List<Vector2> uvs,
            System.Collections.Generic.List<int> tris, Vector2[] profile, float deg, bool flip)
        {
            float a = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);

            Vector2 centre = Vector2.zero;
            for (int i = 0; i < profile.Length; i++)
            {
                centre += profile[i];
            }
            centre /= profile.Length;

            int cIndex = verts.Count;
            verts.Add(new Vector3(centre.x * c, centre.y, centre.x * s));
            uvs.Add(new Vector2(0.5f, 0.5f));

            int first = verts.Count;
            for (int i = 0; i < profile.Length; i++)
            {
                verts.Add(new Vector3(profile[i].x * c, profile[i].y, profile[i].x * s));
                uvs.Add(new Vector2(0f, 0f));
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
