using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 海厅其余三面墙的实物装饰（东墙蚵壳由 HallSeaWall 负责）。
    ///
    /// 四块墙各一个主题，全部挂实物、不再上图版：
    ///   西南斜墙（朝厅心）—— 渔具墙：交叉木桨、竹篙、浮子串、旧渔网、麻绳盘、木挂板「讨海家伙」
    ///   西北斜墙          —— 船材与船灯：旧舵、木桶、桅灯、船钉盒
    ///   南墙（通尾厅）    —— 门两侧各一盏桅灯，再加斗笠、蓑衣
    ///   西墙（通走廊）    —— 海图卷与罗盘
    ///
    /// 每面墙先建一个"墙框"：原点落在地面墙脚，+Z 朝厅心，局部 x 沿墙、y 向上，
    /// 之后所有挂件都用局部坐标摆，换墙只要换框的朝向。
    /// </summary>
    public static class HallSeaDecor
    {
        const string MatDir = "Assets/_Project/Materials";
        const string TexDir = "Assets/_Project/Art/Textures/Generated/";

        static Material mWood, mBamboo, mRope, mStone, mGold, mDark, mIron, mStraw, mLampGlass, mNet;
        static Material mWoodGrainV, mWoodGrainH, mLuopan, mScrollEnd, mLampAmber, mPaper, mPaperDark, mRedSilk, mBrass, mWater, mNeedleRed;
        static readonly Dictionary<string, Mesh> MeshCache = new Dictionary<string, Mesh>();

        public static void Build(Transform museumRoot)
        {
            MeshCache.Clear();
            EnsureMats();

            var root = new GameObject("SeaDecor").transform;
            root.SetParent(museumRoot, false);

            // 西南斜墙：mid=(22.1,47.1)，法线朝 (1,1)
            var sw = Frame(root, "SW_NetWall", new Vector3(22.206f, 0f, 47.206f), new Vector3(1f, 0f, 1f));
            BuildFishingWall(sw);

            // 西北斜墙：mid=(22.1,58.9)，法线朝 (1,-1)
            var nw = Frame(root, "NW_BoatGear", new Vector3(22.206f, 0f, 58.794f), new Vector3(1f, 0f, -1f));
            BuildBoatGearWall(nw);

            // 南墙内皮 z=45.15，朝 +z
            var south = Frame(root, "South_DoorWall", new Vector3(30f, 0f, 45.15f), new Vector3(0f, 0f, 1f));
            BuildSouthDoorWall(south);

            // 西墙内皮 x=20.15，朝 +x（局部 x 对应世界 -z）
            var west = Frame(root, "West_ChartWall", new Vector3(20.15f, 0f, 53f), new Vector3(1f, 0f, 0f));
            BuildWestChartWall(west);

            Debug.Log("[HallSeaDecor] 海厅三面白墙：西南渔具墙 / 西北船材船灯 / 南墙桅灯斗笠蓑衣 / 西墙海图罗盘");
        }

        // ---------- 西南：渔具墙 ----------
        static void BuildFishingWall(Transform f)
        {
            // 木挂板 + 刻字
            var plank = Box(f, "NetPlank", new Vector3(0f, 3.45f, 0.05f), new Vector3(3.0f, 0.44f, 0.06f), mWood);
            var netText = Text(f, "NetPlankText", "潮声入网", new Vector3(0f, 3.45f, 0.11f), 2.7f, 0.40f, 190, new Color(0.94f, 0.86f, 0.60f));
            LocalizedText.Attach(netText, "潮声入网", "The tide's song gathered in the net", englishFontSize: 96, englishLineSpacing: 1f, bothLayout: BothLayout.Stack, bothScale: 0.62f, bothLineSpacing: 1.2f);

            // 交叉木桨
            Paddle(f, "PaddleA", new Vector3(-0.45f, 1.45f, 0.09f), 26f);
            Paddle(f, "PaddleB", new Vector3(-0.45f, 1.45f, 0.13f), -26f);

            // 竹篙斜靠
            Cyl(f, "BambooPole", new Vector3(2.05f, 1.55f, 0.12f), new Vector3(0.07f, 1.55f, 0.07f), mBamboo,
                Quaternion.Euler(0f, 0f, -4f));

            // 浮子串
            var floats = new GameObject("Floats").transform;
            floats.SetParent(f, false);
            floats.localPosition = new Vector3(1.25f, 3.05f, 0.10f);
            Cyl(floats, "FloatCord", new Vector3(0f, -0.62f, 0f), new Vector3(0.022f, 0.62f, 0.022f), mRope, Quaternion.identity);
            for (int i = 0; i < 7; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = $"Float_{i}";
                s.transform.SetParent(floats, false);
                s.transform.localPosition = new Vector3(Mathf.Sin(i * 0.9f) * 0.025f, -i * 0.18f, 0f);
                s.transform.localScale = Vector3.one * 0.115f;
                s.GetComponent<Renderer>().sharedMaterial = mGold;
                Object.DestroyImmediate(s.GetComponent<Collider>());
            }

            // 旧渔网：菱形网眼，挂在左上
            NetPatch(f, new Vector3(-1.85f, 2.15f, 0.07f), 1.5f, 1.3f);

            // 麻绳盘：三圈叠在墙脚
            for (int i = 0; i < 3; i++)
            {
                Cyl(f, $"Coil_{i}", new Vector3(1.5f, 0.035f + i * 0.05f, 0.42f),
                    new Vector3(0.72f, 0.022f, 0.72f), mRope, Quaternion.identity);
            }
        }

        static void Paddle(Transform f, string name, Vector3 pos, float angleZ)
        {
            var g = new GameObject(name).transform;
            g.SetParent(f, false);
            g.localPosition = pos;
            g.localRotation = Quaternion.Euler(0f, 0f, angleZ);

            Cyl(g, "Shaft", new Vector3(0f, 0.35f, 0f), new Vector3(0.055f, 0.85f, 0.055f), mBamboo, Quaternion.identity);
            Box(g, "Blade", new Vector3(0f, 1.55f, 0f), new Vector3(0.25f, 0.62f, 0.035f), mWood);
            Box(g, "Grip", new Vector3(0f, -0.56f, 0f), new Vector3(0.24f, 0.055f, 0.05f), mWood);
        }

        /// <summary>菱形网眼：两条 ±45° 的细线阵，按矩形边界裁短。</summary>
        internal static void NetPatch(Transform f, Vector3 center, float w, float h)
        {
            var g = new GameObject("OldNet").transform;
            g.SetParent(f, false);
            g.localPosition = center;

            float hw = w * 0.5f, hh = h * 0.5f;
            const float step = 0.3f;
            int lines = 0;

            for (int s = -1; s <= 1; s += 2)
            {
                // 斜率 s：y = s*x + b
                for (float b = -hw - hh; b <= hw + hh + 0.001f; b += step)
                {
                    float xa = (-hh - b) / s;
                    float xb = (hh - b) / s;
                    float x1 = Mathf.Max(-hw, Mathf.Min(xa, xb));
                    float x2 = Mathf.Min(hw, Mathf.Max(xa, xb));
                    if (x2 - x1 < 0.18f)
                    {
                        continue;
                    }

                    Vector3 a = new Vector3(x1, s * x1 + b, 0f);
                    Vector3 e = new Vector3(x2, s * x2 + b, 0f);
                    Vector3 dir = e - a;
                    var line = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    line.name = $"NetLine_{lines++}";
                    line.transform.SetParent(g, false);
                    line.transform.localPosition = (a + e) * 0.5f;
                    line.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
                    line.transform.localScale = new Vector3(0.02f, dir.magnitude * 0.5f, 0.02f);
                    line.GetComponent<Renderer>().sharedMaterial = mNet;
                    Object.DestroyImmediate(line.GetComponent<Collider>());
                }
            }

            // 网口：四个角钉
            for (int i = 0; i < 4; i++)
            {
                float px = (i % 2 == 0 ? -1f : 1f) * hw;
                float py = (i < 2 ? 1f : -1f) * hh;
                Cyl(g, $"NetPeg_{i}", new Vector3(px, py, 0.02f), new Vector3(0.07f, 0.02f, 0.07f), mDark,
                    Quaternion.Euler(90f, 0f, 0f));
            }
        }

        // ---------- 西北：船材与船灯 ----------
        static void BuildBoatGearWall(Transform f)
        {
            // 木牌
            Box(f, "GearPlank", new Vector3(-0.15f, 4.35f, 0.05f), new Vector3(1.9f, 0.40f, 0.06f), mWood);
            var gearText = Text(f, "GearPlankText", "舵识旧潮", new Vector3(-0.15f, 4.35f, 0.09f), 1.5f, 0.34f, 135, new Color(0.94f, 0.86f, 0.60f));
            LocalizedText.Attach(gearText, "舵识旧潮", "An old rudder still knows the tide", englishFontSize: 64, englishLineSpacing: 1f, bothLayout: BothLayout.Stack, bothScale: 0.62f, bothLineSpacing: 1.15f);

            // ---------- 旧舵：舵杆 + 上窄下宽拼板舵板 + 铁箍铜钉 + 斜出舵柄 ----------
            var helm = new GameObject("OldRudder").transform;
            helm.SetParent(f, false);
            helm.localPosition = new Vector3(0.55f, 2.45f, 0.15f);

            Box(helm, "Stock", new Vector3(0.02f, 0.08f, -0.04f), new Vector3(0.105f, 2.34f, 0.095f), mWoodGrainV);
            MeshObj(helm, "Blade", BladeMesh(), new Vector3(0.02f, -0.06f, 0.065f), Quaternion.identity, Vector3.one, mWoodGrainV);
            float[] seams = { -0.14f, 0.03f, 0.19f };
            for (int i = 0; i < seams.Length; i++)
            {
                Box(helm, $"BladeSeam_{i}", new Vector3(0.02f + seams[i], -0.06f, 0.101f), new Vector3(0.012f, 1.72f, 0.008f), mDark);
            }

            float[] strapY = { -0.64f, -0.04f, 0.50f };
            float[] strapW = { 0.74f, 0.62f, 0.52f };
            float[] strapCx = { -0.02f, 0.005f, 0.032f };
            for (int i = 0; i < 3; i++)
            {
                Box(helm, $"Strap_{i}", new Vector3(0.02f + strapCx[i], strapY[i], 0.065f), new Vector3(strapW[i] + 0.02f, 0.062f, 0.10f), mIron);
                for (int k = -1; k <= 1; k++)
                {
                    var rv = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    rv.name = $"Rivet_{i}_{k}";
                    rv.transform.SetParent(helm, false);
                    rv.transform.localPosition = new Vector3(0.02f + strapCx[i] + k * (strapW[i] * 0.5f - 0.06f), strapY[i], 0.116f);
                    rv.transform.localScale = Vector3.one * 0.036f;
                    rv.GetComponent<Renderer>().sharedMaterial = mBrass;
                    Object.DestroyImmediate(rv.GetComponent<Collider>());
                }
            }

            // 舵柄：从舵杆上端斜向右上伸出的长木柄
            Cyl(helm, "Tiller", new Vector3(0.44f, 1.09f, 0.01f), new Vector3(0.075f, 0.47f, 0.075f), mWoodGrainH, Quaternion.Euler(0f, 0f, 82f));
            var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            knob.name = "TillerKnob";
            knob.transform.SetParent(helm, false);
            knob.transform.localPosition = new Vector3(0.905f, 1.025f, 0.01f);
            knob.transform.localScale = new Vector3(0.115f, 0.115f, 0.095f);
            knob.GetComponent<Renderer>().sharedMaterial = mWood;
            Object.DestroyImmediate(knob.GetComponent<Collider>());

            // 顶部铁环 + 麻绳挂到墙钉
            Torus(helm, "HangRing", new Vector3(0f, 1.24f, -0.01f), 0.058f, 0.014f, mIron);
            Cyl(helm, "HangRope", new Vector3(0f, 1.42f, 0.02f), new Vector3(0.028f, 0.16f, 0.028f), mRope, Quaternion.identity);
            Cyl(f, "RudderPeg", new Vector3(0.55f, 4.03f, 0.08f), new Vector3(0.10f, 0.09f, 0.10f), mDark, Quaternion.Euler(90f, 0f, 0f));

            InfoPlate(f, "RudderTag", new Vector3(0.55f, 1.20f, 0.06f), 0.94f, 0.24f, "旧舵", "OLD RUDDER", 92, 46);

            // ---------- 木桶 ----------
            var barrel = new GameObject("Bucket").transform;
            barrel.SetParent(f, false);
            barrel.localPosition = new Vector3(-1.55f, 0f, 0.46f);
            Lathe(barrel, "Staves", Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.02f, 0.0f), new Vector2(0.40f, 0.0f), new Vector2(0.425f, 0.05f), new Vector2(0.465f, 0.30f),
                new Vector2(0.50f, 0.64f), new Vector2(0.525f, 0.77f), new Vector2(0.49f, 0.79f), new Vector2(0.465f, 0.74f),
            }, 24, 1f, "SeaDecor_Bucket", mWoodGrainV, false);
            Cyl(barrel, "HoopLow", new Vector3(0f, 0.18f, 0f), new Vector3(0.925f, 0.022f, 0.925f), mIron, Quaternion.identity);
            Cyl(barrel, "HoopHigh", new Vector3(0f, 0.60f, 0f), new Vector3(1.005f, 0.024f, 1.005f), mIron, Quaternion.identity);
            MeshObj(barrel, "Water", DiscMesh(), new Vector3(0f, 0.735f, 0f), Quaternion.Euler(-90f, 0f, 0f), new Vector3(0.93f, 0.93f, 1f), mWater);

            // ---------- 墙上搁板 + 船钉盒 ----------
            Box(f, "Shelf", new Vector3(1.72f, 2.40f, 0.18f), new Vector3(0.90f, 0.055f, 0.32f), mWoodGrainH);
            Box(f, "ShelfBracketL", new Vector3(1.36f, 2.29f, 0.10f), new Vector3(0.05f, 0.24f, 0.20f), mWood);
            Box(f, "ShelfBracketR", new Vector3(2.08f, 2.29f, 0.10f), new Vector3(0.05f, 0.24f, 0.20f), mWood);

            float bx = 1.68f, bz = 0.19f, by = 2.435f, bw = 0.52f, bd = 0.30f, bh = 0.22f;
            Box(f, "NailBoxBottom", new Vector3(bx, by + 0.02f, bz), new Vector3(bw, 0.04f, bd), mWoodGrainH);
            Box(f, "NailBoxFront", new Vector3(bx, by + bh * 0.5f, bz + bd * 0.5f - 0.015f), new Vector3(bw, bh, 0.03f), mWoodGrainH);
            Box(f, "NailBoxBack", new Vector3(bx, by + bh * 0.5f, bz - bd * 0.5f + 0.015f), new Vector3(bw, bh, 0.03f), mWoodGrainH);
            Box(f, "NailBoxLeft", new Vector3(bx - bw * 0.5f + 0.015f, by + bh * 0.5f, bz), new Vector3(0.03f, bh, bd - 0.03f), mWoodGrainH);
            Box(f, "NailBoxRight", new Vector3(bx + bw * 0.5f - 0.015f, by + bh * 0.5f, bz), new Vector3(0.03f, bh, bd - 0.03f), mWoodGrainH);
            var lid = Box(f, "NailBoxLid", new Vector3(bx + 0.02f, by + 0.36f, 0.065f), new Vector3(0.54f, 0.34f, 0.032f), mWoodGrainH);
            lid.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            for (int i = 0; i < 8; i++)
            {
                float nx = bx - 0.17f + (i % 4) * 0.115f + (i / 4) * 0.03f;
                float nz = bz - 0.05f + (i % 3) * 0.05f;
                Cyl(f, $"Nail_{i}", new Vector3(nx, by + bh - 0.005f, nz), new Vector3(0.03f, 0.07f + (i % 3) * 0.02f, 0.03f),
                    i % 2 == 0 ? mIron : mBrass, Quaternion.Euler(6f * (i % 3 - 1), 0f, 8f * (i % 2 == 0 ? 1f : -1f)));
            }
            Box(f, "NailBoxTag", new Vector3(bx, by + 0.115f, bz + bd * 0.5f + 0.006f), new Vector3(0.26f, 0.085f, 0.012f), mBrass);
            var nailTag = Text(f, "NailBoxTagText", "船钉", new Vector3(bx, by + 0.115f, bz + bd * 0.5f + 0.016f), 0.26f, 0.085f, 70, new Color(0.16f, 0.10f, 0.06f));
            LocalizedText.Attach(nailTag, "船钉", "NAILS", englishFontSize: 42, englishLineSpacing: 1f, bothLayout: BothLayout.ChineseOnly);

            // ---------- 桅灯（原 lz=-0.24 整盏埋在墙里，只露出光晕；现挪到墙前 0.26） ----------
            MastLamp(f, "GearLamp", -0.55f, 3.05f, 0.26f, true);
        }

        // ---------- 南墙：门两侧 ----------
        static void BuildSouthDoorWall(Transform f)
        {
            // 门洞 x 28.5..31.5 → 局部 x -1.5..1.5
            MastLamp(f, "DoorLampL", -2.75f, 2.85f, 0.26f, true);
            MastLamp(f, "DoorLampR", 2.75f, 2.85f, 0.26f, true);

            // 斗笠：竹编锥形，帽尖朝外
            var hat = new GameObject("StrawHat").transform;
            hat.SetParent(f, false);
            hat.localPosition = new Vector3(-4.35f, 2.55f, 0.08f);
            Lathe(hat, "HatCone", Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new[]
            {
                new Vector2(0.62f, 0f), new Vector2(0.64f, 0.03f), new Vector2(0.60f, 0.07f),
                new Vector2(0.34f, 0.22f), new Vector2(0.10f, 0.32f), new Vector2(0.04f, 0.35f),
            }, 28, 1f, "SeaDecor_Hat", mStraw, true);

            // 蓑衣：草编披肩轮廓（上窄下宽带肩），贴墙压扁
            var coat = new GameObject("StrawCoat").transform;
            coat.SetParent(f, false);
            coat.localPosition = new Vector3(4.35f, 2.25f, 0.10f);
            Lathe(coat, "CapeBody", Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.02f, -0.70f), new Vector2(0.66f, -0.62f), new Vector2(0.56f, -0.30f),
                new Vector2(0.50f, 0f), new Vector2(0.56f, 0.24f), new Vector2(0.44f, 0.46f),
                new Vector2(0.20f, 0.60f), new Vector2(0.02f, 0.66f),
            }, 24, 0.36f, "SeaDecor_Coat", mStraw, false);
            Cyl(coat, "Collar", new Vector3(0f, 0.62f, 0f), new Vector3(0.52f, 0.05f, 0.36f), mRope, Quaternion.identity);
        }

        // ---------- 西墙：海图与罗盘 ----------
        static void BuildWestChartWall(Transform f)
        {
            // 局部 x = -(worldZ - 53)。门洞 worldZ 51.5..54.5 → 局部 x -1.5..1.5
            ChartRolls(f, "RollN", -2.62f, 2.00f);
            Compass(f, "CompassN", -2.62f, 3.06f);

            ChartRolls(f, "RollS", 2.62f, 2.00f);
            Compass(f, "CompassS", 2.62f, 3.06f);
        }

        /// <summary>木架上叠放的三卷海图：纸卷 + 木轴圆头 + 螺旋卷口 + 朱红丝带，下挂「海图」铭牌。</summary>
        static void ChartRolls(Transform f, string name, float lx, float ly)
        {
            var g = new GameObject(name).transform;
            g.SetParent(f, false);
            g.localPosition = new Vector3(lx, ly, 0f);

            // 木架：上下横档 + 两端立柱
            Box(g, "RackTop", new Vector3(0f, 0.27f, 0.055f), new Vector3(1.02f, 0.05f, 0.055f), mWoodGrainH);
            Box(g, "RackBottom", new Vector3(0f, -0.27f, 0.055f), new Vector3(1.02f, 0.05f, 0.055f), mWoodGrainH);
            Box(g, "RackPostL", new Vector3(-0.485f, 0f, 0.045f), new Vector3(0.05f, 0.62f, 0.05f), mWoodGrainV);
            Box(g, "RackPostR", new Vector3(0.485f, 0f, 0.045f), new Vector3(0.05f, 0.62f, 0.05f), mWoodGrainV);
            for (int i = -1; i <= 1; i++)
            {
                Cyl(g, $"RackPeg_{i}", new Vector3(i * 0.31f, -0.245f, 0.115f), new Vector3(0.06f, 0.07f, 0.06f), mWood, Quaternion.Euler(90f, 0f, 0f));
            }

            // 三卷海图，下中上叠放、微微错开
            Scroll(g, "Chart_0", new Vector3(-0.05f, -0.165f, 0.115f), 0.92f, 0.078f, -0.30f);
            Scroll(g, "Chart_1", new Vector3(0.04f, 0.005f, 0.115f), 0.84f, 0.078f, 0.30f);
            Scroll(g, "Chart_2", new Vector3(-0.02f, 0.170f, 0.115f), 0.78f, 0.078f, -0.18f);

            InfoPlate(f, name + "_tag", new Vector3(lx, ly - 0.47f, 0.07f), 0.82f, 0.21f, "海图", "SEA CHARTS", 88, 44);
        }

        static void Scroll(Transform parent, string name, Vector3 pos, float length, float radius, float ribbonOffset)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = pos;

            // 纸卷（沿 X 轴横放）
            Cyl(g, "Paper", Vector3.zero, new Vector3(radius * 2f, length * 0.5f, radius * 2f), mPaper, Quaternion.Euler(0f, 0f, 90f));
            // 两端卷口（螺旋纸层）
            MeshObj(g, "EndR", DiscMesh(), new Vector3(length * 0.5f + 0.001f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * (radius * 2f * 0.92f), mScrollEnd);
            MeshObj(g, "EndL", DiscMesh(), new Vector3(-length * 0.5f - 0.001f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * (radius * 2f * 0.92f), mScrollEnd);
            // 木轴：从两端伸出，带圆头轴钮
            Cyl(g, "Rod", Vector3.zero, new Vector3(0.05f, length * 0.5f + 0.115f, 0.05f), mWood, Quaternion.Euler(0f, 0f, 90f));
            for (int s = -1; s <= 1; s += 2)
            {
                var k = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                k.name = s < 0 ? "KnobL" : "KnobR";
                k.transform.SetParent(g, false);
                k.transform.localPosition = new Vector3(s * (length * 0.5f + 0.115f), 0f, 0f);
                k.transform.localScale = new Vector3(0.095f, 0.095f, 0.075f);
                k.GetComponent<Renderer>().sharedMaterial = mWood;
                Object.DestroyImmediate(k.GetComponent<Collider>());
            }
            // 纸卷边上的两道压痕环
            for (int s = -1; s <= 1; s += 2)
            {
                Cyl(g, s < 0 ? "EdgeL" : "EdgeR", new Vector3(s * (length * 0.5f - 0.055f), 0f, 0f),
                    new Vector3(radius * 2f + 0.006f, 0.012f, radius * 2f + 0.006f), mPaperDark, Quaternion.Euler(0f, 0f, 90f));
            }
            // 朱红丝带 + 垂尾 + 小铜印
            float bx = Mathf.Clamp(ribbonOffset, -length * 0.5f + 0.14f, length * 0.5f - 0.14f);
            Cyl(g, "Ribbon", new Vector3(bx, 0f, 0f), new Vector3(radius * 2f + 0.014f, 0.032f, radius * 2f + 0.014f), mRedSilk, Quaternion.Euler(0f, 0f, 90f));
            Box(g, "RibbonTail", new Vector3(bx, -radius - 0.055f, radius * 0.92f), new Vector3(0.062f, 0.16f, 0.008f), mRedSilk);
            Box(g, "TailSeal", new Vector3(bx, -radius - 0.112f, radius * 0.925f + 0.005f), new Vector3(0.05f, 0.05f, 0.010f), mBrass);
        }

        /// <summary>罗盘：木背板 + 程序化罗盘盘面 + 铜圈 + 立体指针 + 吊环挂钉，下挂「罗盘」铭牌。</summary>
        static void Compass(Transform f, string name, float lx, float ly)
        {
            var g = new GameObject(name).transform;
            g.SetParent(f, false);
            g.localPosition = new Vector3(lx, ly, 0f);

            // 木背板（48 段圆盘，避免内置圆柱 20 边形棱角）
            Lathe(g, "BackBoard", new Vector3(0f, 0f, 0.045f), Quaternion.Euler(90f, 0f, 0f), new[]
            {
                new Vector2(0.02f, 0.0f), new Vector2(0.49f, 0.0f), new Vector2(0.49f, 0.06f), new Vector2(0.02f, 0.06f),
            }, 48, 1f, $"SeaDecor_{name}_Back", mWood, false);
            // 罗盘盘面（平面圆盘 + 盘面贴图）
            MeshObj(g, "Face", DiscMesh(), new Vector3(0f, 0f, 0.111f), Quaternion.identity, new Vector3(0.84f, 0.84f, 1f), mLuopan);
            // 黄铜外圈 + 内圈
            Torus(g, "RimOuter", new Vector3(0f, 0f, 0.116f), 0.42f, 0.036f, mBrass);
            Torus(g, "RimInner", new Vector3(0f, 0f, 0.124f), 0.255f, 0.010f, mBrass);

            // 立体指针：朱红长菱形 + 铜轴帽
            var needle = new GameObject("Needle").transform;
            needle.SetParent(g, false);
            needle.localPosition = new Vector3(0f, 0f, 0.132f);
            needle.localRotation = Quaternion.Euler(0f, 0f, -24f);
            MeshObj(needle, "NeedleBlade", DiamondMesh(), Vector3.zero, Quaternion.identity, Vector3.one, mNeedleRed);
            var boss = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boss.name = "Pivot";
            boss.transform.SetParent(g, false);
            boss.transform.localPosition = new Vector3(0f, 0f, 0.145f);
            boss.transform.localScale = Vector3.one * 0.075f;
            boss.GetComponent<Renderer>().sharedMaterial = mBrass;
            Object.DestroyImmediate(boss.GetComponent<Collider>());

            // 吊环 + 麻绳 + 木钉
            Torus(g, "HangRing", new Vector3(0f, 0.50f, 0.09f), 0.05f, 0.013f, mBrass);
            Cyl(g, "HangCord", new Vector3(0f, 0.635f, 0.08f), new Vector3(0.026f, 0.095f, 0.026f), mRope, Quaternion.identity);
            Cyl(g, "HangPeg", new Vector3(0f, 0.72f, 0.08f), new Vector3(0.09f, 0.085f, 0.09f), mDark, Quaternion.Euler(90f, 0f, 0f));

            InfoPlate(f, name + "_tag", new Vector3(lx, ly - 0.58f, 0.07f), 0.82f, 0.21f, "罗盘", "COMPASS", 88, 44);
        }

        // ---------- 通用件 ----------
        static void MastLamp(Transform f, string name, float lx, float ly, float lz, bool withLight)
        {
            var g = new GameObject(name).transform;
            g.SetParent(f, false);
            g.localPosition = new Vector3(lx, ly, lz);

            // 墙上木托板 + 铁支臂（墙皮在本组局部 z = -lz）
            float wz = -lz;
            Box(g, "WallPlate", new Vector3(0f, 0.50f, wz + 0.018f), new Vector3(0.11f, 0.26f, 0.035f), mWood);
            Cyl(g, "Arm", new Vector3(0f, 0.50f, wz * 0.5f), new Vector3(0.045f, Mathf.Abs(wz) * 0.5f + 0.015f, 0.045f), mIron, Quaternion.Euler(90f, 0f, 0f));
            Torus(g, "HangLink", new Vector3(0f, 0.43f, 0f), 0.045f, 0.010f, mIron);

            // 灯体：铜底座 + 发光灯罩 + 四根铁笼条 + 锥形铁帽 + 提环
            Lathe(g, "Base", Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.02f, -0.235f), new Vector2(0.17f, -0.235f), new Vector2(0.205f, -0.20f),
                new Vector2(0.195f, -0.155f), new Vector2(0.16f, -0.13f), new Vector2(0.13f, -0.12f),
            }, 18, 1f, $"SeaDecor_{name}_Base", mBrass, false);
            Cyl(g, "Finial", new Vector3(0f, -0.255f, 0f), new Vector3(0.075f, 0.022f, 0.075f), mIron, Quaternion.identity);
            Cyl(g, "Glass", new Vector3(0f, 0.02f, 0f), new Vector3(0.26f, 0.15f, 0.26f), mLampAmber, Quaternion.identity);
            Lathe(g, "Cap", Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.205f, 0.14f), new Vector2(0.19f, 0.17f), new Vector2(0.12f, 0.27f),
                new Vector2(0.055f, 0.33f), new Vector2(0.025f, 0.35f),
            }, 18, 1f, $"SeaDecor_{name}_Cap", mIron, false);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                Cyl(g, $"Bar_{i}", new Vector3(Mathf.Cos(a) * 0.155f, 0.02f, Mathf.Sin(a) * 0.155f),
                    new Vector3(0.024f, 0.155f, 0.024f), mIron, Quaternion.identity);
            }
            Torus(g, "CageTop", new Vector3(0f, 0.145f, 0f), 0.155f, 0.014f, mIron);
            Torus(g, "CageBottom", new Vector3(0f, -0.095f, 0f), 0.155f, 0.014f, mIron);
            Torus(g, "Handle", new Vector3(0f, 0.36f, 0f), 0.05f, 0.013f, mIron);

            if (withLight)
            {
                var go = new GameObject("LampGlow");
                go.transform.SetParent(g, false);
                go.transform.localPosition = new Vector3(0f, 0.04f, 0.28f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 3.6f;
                l.intensity = 0.85f;
                l.color = new Color(1f, 0.80f, 0.52f);
                l.shadows = LightShadows.None;
            }
        }

        internal static Transform Frame(Transform parent, string name, Vector3 pos, Vector3 normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(normal.normalized);
            return go.transform;
        }

        // ---------- 东墙（蚵壳墙）挂件：梁上大渔网、竹鱼篓、挂缆、窗下簸箕 ----------
        public static void BuildEastHangings(Transform museumRoot)
        {
            EnsureMats();
            var root = new GameObject("SeaDecorEast").transform;
            root.SetParent(museumRoot, false);
            // 东墙内皮 x≈39.79，法线朝厅内 (-1,0,0)；局部 x = worldZ − 53
            var f = Frame(root, "East_OysterWall", new Vector3(39.785f, 0f, 53f), new Vector3(-1f, 0f, 0f));

            // 梁上（y > 4.35）：一张晾挂的大渔网
            NetPatch(f, new Vector3(0f, 5.62f, 0.09f), 3.4f, 2.05f);

            // 网顶竹竿，横搁在两枚木钉上
            Cyl(f, "NetRod", new Vector3(0f, 6.68f, 0.13f), new Vector3(0.055f, 1.78f, 0.055f), mBamboo, Quaternion.Euler(0f, 0f, 90f));
            Cyl(f, "NetPegL", new Vector3(-1.72f, 6.68f, 0.07f), new Vector3(0.07f, 0.07f, 0.07f), mDark, Quaternion.Euler(90f, 0f, 0f));
            Cyl(f, "NetPegR", new Vector3(1.72f, 6.68f, 0.07f), new Vector3(0.07f, 0.07f, 0.07f), mDark, Quaternion.Euler(90f, 0f, 0f));

            // 网底一排浮子
            for (int i = 0; i < 9; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = $"NetFloat_{i}";
                s.transform.SetParent(f, false);
                s.transform.localPosition = new Vector3(-1.52f + i * 0.38f, 4.56f, 0.12f);
                s.transform.localScale = Vector3.one * 0.15f;
                s.GetComponent<Renderer>().sharedMaterial = mGold;
                Object.DestroyImmediate(s.GetComponent<Collider>());
            }

            // 左上：竹编鱼篓，吊在木钉上
            var basket = new GameObject("FishBasket").transform;
            basket.SetParent(f, false);
            basket.localPosition = new Vector3(-2.82f, 5.55f, 0.24f);
            Lathe(basket, "BasketBody", Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.002f, -0.47f), new Vector2(0.18f, -0.46f), new Vector2(0.30f, -0.38f), new Vector2(0.37f, -0.12f),
                new Vector2(0.34f, 0.10f), new Vector2(0.27f, 0.30f), new Vector2(0.25f, 0.36f),
            }, 22, 1f, "SeaDecor_Basket", mBamboo, true);
            // 编条：三道横向箍线，竹篓才不是一只光筒
            for (int k = 0; k < 3; k++)
            {
                float yy = -0.30f + k * 0.24f;
                float rr = k == 0 ? 0.34f : (k == 1 ? 0.37f : 0.31f);
                Lathe(basket, $"BasketBand_{k}", new Vector3(0f, yy, 0f), Quaternion.identity, new[]
                {
                    new Vector2(rr - 0.01f, -0.02f), new Vector2(rr + 0.025f, 0f), new Vector2(rr - 0.01f, 0.02f),
                }, 22, 1f, $"SeaDecor_BasketBand{k}", k == 0 ? mRope : mWood, false);
            }
            Cyl(basket, "BasketRim", new Vector3(0f, 0.37f, 0f), new Vector3(0.56f, 0.035f, 0.56f), mRope, Quaternion.identity);
            Cyl(basket, "BasketHandle", new Vector3(0f, 0.62f, 0f), new Vector3(0.035f, 0.22f, 0.035f), mRope, Quaternion.identity);
            Cyl(f, "BasketPeg", new Vector3(-2.82f, 6.30f, 0.08f), new Vector3(0.08f, 0.08f, 0.08f), mDark, Quaternion.Euler(90f, 0f, 0f));

            // 右上：一捆挂着的旧缆，三圈叠挂
            float ccx = 2.82f, ccy = 5.45f;
            float[] cd = { 0.88f, 0.74f, 0.62f, 0.48f, 0.36f, 0.22f };
            bool[] crope = { true, false, true, false, true, false };
            for (int i = 0; i < cd.Length; i++)
            {
                Cyl(f, $"HangCoil_{i}", new Vector3(ccx, ccy, 0.11f + i * 0.02f), new Vector3(cd[i], 0.03f, cd[i]),
                    crope[i] ? mRope : mDark, Quaternion.Euler(90f, 0f, 0f));
            }
            Cyl(f, "CoilPeg", new Vector3(2.82f, 5.95f, 0.10f), new Vector3(0.08f, 0.08f, 0.08f), mDark, Quaternion.Euler(90f, 0f, 0f));

            // 窗下：两只竹簸箕，对应两扇格心窗（z=50.40 / 55.60 → 局部 x −2.6 / +2.6）
            for (int i = 0; i < 2; i++)
            {
                float lx = i == 0 ? -2.6f : 2.6f;
                var rot = Quaternion.Euler(90f, 0f, 0f);
                Cyl(f, $"WinnowRim_{i}", new Vector3(lx, 0.78f, 0.05f), new Vector3(0.62f, 0.020f, 0.62f), mRope, rot);
                Cyl(f, $"Winnow_{i}", new Vector3(lx, 0.78f, 0.065f), new Vector3(0.56f, 0.018f, 0.56f), mBamboo, rot);
                Cyl(f, $"WinnowCore_{i}", new Vector3(lx, 0.78f, 0.078f), new Vector3(0.44f, 0.016f, 0.44f), mStraw, rot);
                Cyl(f, $"WinnowRing_{i}", new Vector3(lx, 0.78f, 0.088f), new Vector3(0.26f, 0.014f, 0.26f), mBamboo, rot);
                Cyl(f, $"WinnowEye_{i}", new Vector3(lx, 0.78f, 0.096f), new Vector3(0.12f, 0.012f, 0.12f), mRope, rot);
            }

            Debug.Log("[HallSeaDecor] 东墙蚵壳墙挂件：梁上大渔网+浮子 / 竹鱼篓 / 挂缆 / 窗下竹簸箕");
        }

        // ---------- 挂件用的小几何工具与铭牌 ----------

        static void InfoPlate(Transform parent, string name, Vector3 localPos, float width, float height, string zh, string en, int zhFont, int enFont)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = localPos;
            Box(g, "Board", Vector3.zero, new Vector3(width, height, 0.032f), mDark);
            Box(g, "EdgeT", new Vector3(0f, height * 0.5f - 0.012f, 0.002f), new Vector3(width, 0.014f, 0.036f), mBrass);
            Box(g, "EdgeB", new Vector3(0f, -height * 0.5f + 0.012f, 0.002f), new Vector3(width, 0.014f, 0.036f), mBrass);
            var t = Text(g, "Text", zh, new Vector3(0f, 0f, 0.024f), width - 0.10f, height - 0.02f, zhFont, new Color(0.94f, 0.86f, 0.60f));
            LocalizedText.Attach(t, zh, en,
                englishFontSize: enFont, englishLineSpacing: 1f,
                bothLayout: BothLayout.Stack, bothScale: 0.62f, bothLineSpacing: 1.10f);
        }

        static GameObject MeshObj(Transform parent, string name, Mesh mesh, Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static Mesh CachedMesh(string key, System.Func<Mesh> build)
        {
            if (MeshCache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }
            var m = build();
            m.name = key;
            string path = $"Assets/_Project/Art/Meshes/{key}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            MeshCache[key] = m;
            return m;
        }

        /// <summary>单位圆盘（直径 1，XY 平面，法线 +z，UV 平面投影），缩放即可当圆盘/卷口用。</summary>
        static Mesh DiscMesh()
        {
            return CachedMesh("SeaDecor_Disc", () =>
            {
                const int seg = 64;
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var tri = new List<int>();
                v.Add(Vector3.zero);
                uv.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i < seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    float cx = Mathf.Cos(a) * 0.5f, sy = Mathf.Sin(a) * 0.5f;
                    v.Add(new Vector3(cx, sy, 0f));
                    uv.Add(new Vector2(0.5f + cx, 0.5f + sy));
                }
                for (int i = 0; i < seg; i++)
                {
                    int a = 1 + i, b = 1 + (i + 1) % seg;
                    tri.Add(0); tri.Add(a); tri.Add(b);
                }
                var mesh = new Mesh();
                mesh.SetVertices(v);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            });
        }

        /// <summary>罗盘指针：长菱形薄片（上长下短），XY 平面，法线 +z。</summary>
        static Mesh DiamondMesh()
        {
            return CachedMesh("SeaDecor_CompassNeedle", () =>
            {
                var v = new List<Vector3>
                {
                    new Vector3(-0.055f, 0f, 0f), new Vector3(0f, -0.21f, 0f),
                    new Vector3(0.055f, 0f, 0f), new Vector3(0f, 0.27f, 0f),
                };
                var tri = new List<int> { 0, 1, 2, 0, 2, 3 };
                var mesh = new Mesh();
                mesh.SetVertices(v);
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            });
        }

        /// <summary>旧舵舵板：上窄下宽的梯形厚板（x 宽 y 高，z 厚 ±0.035），前面带木纹 UV。</summary>
        static Mesh BladeMesh()
        {
            return CachedMesh("SeaDecor_RudderBlade", () =>
            {
                Vector2[] p =
                {
                    new Vector2(-0.44f, -0.98f), new Vector2(0.36f, -0.98f),
                    new Vector2(0.27f, 0.86f), new Vector2(-0.17f, 0.86f),
                };
                const float z0 = -0.035f, z1 = 0.035f;
                int n = p.Length;
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var tri = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    v.Add(new Vector3(p[i].x, p[i].y, z1));
                    uv.Add(new Vector2((p[i].x + 0.44f) / 0.80f, (p[i].y + 0.98f) / 1.84f));
                }
                tri.Add(0); tri.Add(1); tri.Add(2);
                tri.Add(0); tri.Add(2); tri.Add(3);
                int b0 = v.Count;
                for (int i = 0; i < n; i++)
                {
                    v.Add(new Vector3(p[i].x, p[i].y, z0));
                    uv.Add(new Vector2((p[i].x + 0.44f) / 0.80f, (p[i].y + 0.98f) / 1.84f));
                }
                tri.Add(b0); tri.Add(b0 + 2); tri.Add(b0 + 1);
                tri.Add(b0); tri.Add(b0 + 3); tri.Add(b0 + 2);
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    int fi = i, fj = j, bi = b0 + i, bj = b0 + j;
                    tri.Add(fi); tri.Add(bi); tri.Add(bj);
                    tri.Add(fi); tri.Add(bj); tri.Add(fj);
                }
                var mesh = new Mesh();
                mesh.SetVertices(v);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            });
        }

        /// <summary>圆环（轴沿 local Y，调用后旋转 X 90° 让环面朝 +z）。</summary>
        static void Torus(Transform parent, string name, Vector3 localPos, float R, float r, Material mat)
        {
            string key = $"SeaDecor_Torus_{Mathf.RoundToInt(R * 1000f)}_{Mathf.RoundToInt(r * 1000f)}";
            var mesh = CachedMesh(key, () => BuildTorus(R, r, 40, 10));
            MeshObj(parent, name, mesh, localPos, Quaternion.Euler(90f, 0f, 0f), Vector3.one, mat);
        }

        static Mesh BuildTorus(float R, float r, int seg, int sides)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            for (int i = 0; i < seg; i++)
            {
                float th = i * Mathf.PI * 2f / seg;
                for (int j = 0; j < sides; j++)
                {
                    float ph = j * Mathf.PI * 2f / sides;
                    float rad = R + r * Mathf.Cos(ph);
                    v.Add(new Vector3(Mathf.Cos(th) * rad, r * Mathf.Sin(ph), Mathf.Sin(th) * rad));
                    uv.Add(new Vector2((float)i / seg, (float)j / sides));
                }
            }
            for (int i = 0; i < seg; i++)
            {
                for (int j = 0; j < sides; j++)
                {
                    int a = i * sides + j;
                    int b = ((i + 1) % seg) * sides + j;
                    int c = i * sides + (j + 1) % sides;
                    int d = ((i + 1) % seg) * sides + (j + 1) % sides;
                    tri.Add(a); tri.Add(c); tri.Add(b);
                    tri.Add(b); tri.Add(c); tri.Add(d);
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>旋转体网格（profile: 半径, y 自下而上）。轴为 local Y；zSquash 把截面压扁成椭圆。带环绕 UV，可贴木纹/纸纹。</summary>
        internal static GameObject Lathe(Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector2[] profile,
            int seg, float zSquash, string meshName, Material mat, bool doubleSided)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i < profile.Length; i++)
            {
                for (int s = 0; s < seg; s++)
                {
                    float a = s * Mathf.PI * 2f / seg;
                    verts.Add(new Vector3(Mathf.Cos(a) * profile[i].x, profile[i].y, Mathf.Sin(a) * profile[i].x * zSquash));
                    uvs.Add(new Vector2((float)s / seg, (float)i / (profile.Length - 1)));
                }
            }

            for (int i = 0; i < profile.Length - 1; i++)
            {
                for (int s = 0; s < seg; s++)
                {
                    int a = i * seg + s, b = i * seg + (s + 1) % seg, c = a + seg, d = b + seg;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                    if (doubleSided)
                    {
                        int off = verts.Count;
                        verts.Add(verts[a]); verts.Add(verts[c]); verts.Add(verts[b]);
                        verts.Add(verts[b]); verts.Add(verts[c]); verts.Add(verts[d]);
                        uvs.Add(uvs[a]); uvs.Add(uvs[c]); uvs.Add(uvs[b]);
                        uvs.Add(uvs[b]); uvs.Add(uvs[c]); uvs.Add(uvs[d]);
                        tris.Add(off); tris.Add(off + 2); tris.Add(off + 1);
                        tris.Add(off + 3); tris.Add(off + 5); tris.Add(off + 4);
                    }
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            string dir = "Assets/_Project/Art/Meshes";
            if (!AssetDatabase.IsValidFolder(dir))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Meshes");
            }
            string mp = $"{dir}/{meshName}.asset";
            AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(mesh, mp);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        internal static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        internal static GameObject Cyl(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, Quaternion localRot)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        internal static Text Text(Transform parent, string name, string content, Vector3 localPos,
            float widthMeters, float heightMeters, int fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * 0.001f;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 6;

            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(widthMeters / 0.001f, heightMeters / 0.001f);

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            var tr = textGo.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            tr.localScale = new Vector3(-1f, 1f, 1f);

            var t = textGo.AddComponent<Text>();
            t.font = UiFont.Resolve(fontSize);
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.text = content;
            return t;
        }

        static void EnsureMats()
        {
            if (mWood != null)
            {
                return;
            }

            mWood = LoadOrCreate("M_SeaWood", new Color(0.36f, 0.25f, 0.17f), 0.10f);
            mBamboo = LoadOrCreate("M_SeaBamboo", new Color(0.64f, 0.53f, 0.33f), 0.08f);
            mRope = LoadOrCreate("M_SeaRope", new Color(0.34f, 0.30f, 0.24f), 0.04f);
            mStone = LoadOrCreate("M_SeaStone", new Color(0.62f, 0.60f, 0.55f), 0.12f);
            mGold = LoadOrCreate("M_SeaGold", new Color(0.66f, 0.49f, 0.22f), 0.60f, 0.35f);
            mDark = LoadOrCreate("M_SeaDark", new Color(0.14f, 0.11f, 0.09f), 0.15f);
            mIron = LoadOrCreate("M_SeaIron", new Color(0.16f, 0.16f, 0.17f), 0.35f, 0.4f);
            mStraw = LoadOrCreate("M_SeaStraw", new Color(0.72f, 0.62f, 0.40f), 0.04f);
            mLampGlass = LoadOrCreate("M_SeaLampGlass", new Color(1f, 0.86f, 0.58f), 0.5f);
            mNet = LoadOrCreate("M_SeaNet", new Color(0.20f, 0.19f, 0.17f), 0.03f);

            mWoodGrainV = LoadOrCreateTex("M_SeaWoodGrainV", TexDir + "SeaDecor_WoodGrainV.png", 0.14f);
            mWoodGrainH = LoadOrCreateTex("M_SeaWoodGrainH", TexDir + "SeaDecor_WoodGrainH.png", 0.14f);
            mLuopan = LoadOrCreateTex("M_SeaLuopanFace", TexDir + "LuopanFace.png", 0.22f);
            mScrollEnd = LoadOrCreateTex("M_SeaScrollEnd", TexDir + "ScrollEnd.png", 0.08f);
            mPaper = LoadOrCreate("M_SeaPaper", new Color(0.84f, 0.78f, 0.64f), 0.06f);
            mPaperDark = LoadOrCreate("M_SeaPaperDark", new Color(0.62f, 0.55f, 0.41f), 0.06f);
            mRedSilk = LoadOrCreate("M_SeaRedSilk", new Color(0.50f, 0.08f, 0.06f), 0.28f);
            mBrass = LoadOrCreate("M_SeaBrass", new Color(0.74f, 0.56f, 0.25f), 0.62f, 0.72f);
            mWater = LoadOrCreate("M_SeaWater", new Color(0.07f, 0.13f, 0.14f), 0.88f, 0.1f);
            mNeedleRed = LoadOrCreate("M_SeaNeedleRed", new Color(0.62f, 0.10f, 0.08f), 0.38f);
            mLampAmber = LoadOrCreateEmission("M_SeaLampAmber", new Color(1f, 0.78f, 0.42f), 0.40f, new Color(1.0f, 0.60f, 0.26f) * 1.55f);
        }

        static Material LoadOrCreate(string name, Color color, float gloss, float metallic = 0f)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard")) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = color;
            mat.SetFloat("_Glossiness", gloss);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material LoadOrCreateTex(string name, string texPath, float gloss)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard")) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                Debug.LogWarning($"[HallSeaDecor] 找不到贴图 {texPath}（{name}）");
            }
            mat.mainTexture = tex;
            mat.color = Color.white;
            mat.SetFloat("_Glossiness", gloss);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material LoadOrCreateEmission(string name, Color color, float gloss, Color emission)
        {
            var mat = LoadOrCreate(name, color, gloss);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}