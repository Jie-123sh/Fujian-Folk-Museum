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

        static Material mWood, mBamboo, mRope, mStone, mGold, mDark, mIron, mStraw, mLampGlass, mNet;

        public static void Build(Transform museumRoot)
        {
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
            // 旧舵：舵板 + 横向舵柄 + 三道铜箍
            var helm = new GameObject("OldRudder").transform;
            helm.SetParent(f, false);
            helm.localPosition = new Vector3(0.55f, 2.1f, 0.12f);
            Box(helm, "Board", Vector3.zero, new Vector3(0.52f, 1.9f, 0.07f), mWood);
            Box(helm, "BoardFoot", new Vector3(0f, -1.02f, 0f), new Vector3(0.72f, 0.18f, 0.07f), mWood);
            Cyl(helm, "Tiller", new Vector3(0.28f, 0.98f, 0f), new Vector3(0.05f, 0.42f, 0.05f), mWood,
                Quaternion.Euler(0f, 0f, 90f));
            for (int i = -1; i <= 1; i++)
            {
                Box(helm, $"Band_{i}", new Vector3(0f, i * 0.66f, 0f), new Vector3(0.56f, 0.07f, 0.10f), mGold);
            }

            // 木桶
            var barrel = new GameObject("Bucket").transform;
            barrel.SetParent(f, false);
            barrel.localPosition = new Vector3(-1.5f, 0.38f, 0.42f);
            Cyl(barrel, "Staves", Vector3.zero, new Vector3(0.56f, 0.38f, 0.56f), mWood, Quaternion.identity);
            Cyl(barrel, "HoopT", new Vector3(0f, 0.26f, 0f), new Vector3(0.585f, 0.025f, 0.585f), mIron, Quaternion.identity);
            Cyl(barrel, "HoopB", new Vector3(0f, -0.26f, 0f), new Vector3(0.585f, 0.025f, 0.585f), mIron, Quaternion.identity);

            // 桅灯
            MastLamp(f, "GearLamp", -0.55f, 3.05f, -0.24f, true);

            // 船钉盒 + 搁板
            Box(f, "Shelf", new Vector3(1.75f, 2.42f, 0.14f), new Vector3(0.62f, 0.06f, 0.26f), mWood);
            Box(f, "NailBox", new Vector3(1.62f, 2.58f, 0.14f), new Vector3(0.36f, 0.16f, 0.20f), mWood);
            Box(f, "NailLid", new Vector3(1.62f, 2.68f, 0.14f), new Vector3(0.40f, 0.03f, 0.23f), mGold);

            // 木牌
            Box(f, "GearPlank", new Vector3(-0.15f, 4.35f, 0.05f), new Vector3(1.9f, 0.40f, 0.06f), mWood);
            var gearText = Text(f, "GearPlankText", "舵识旧潮", new Vector3(-0.15f, 4.35f, 0.09f), 1.5f, 0.34f, 135, new Color(0.94f, 0.86f, 0.60f));
            LocalizedText.Attach(gearText, "舵识旧潮", "An old rudder still knows the tide", englishFontSize: 64, englishLineSpacing: 1f, bothLayout: BothLayout.Stack, bothScale: 0.62f, bothLineSpacing: 1.15f);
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
            // 北段（局部 x -2.3..-1.6 一带）：罗盘 + 两卷海图
            ChartRolls(f, "RollN", -2.62f, 2.10f);
            Compass(f, "CompassN", -2.62f, 2.95f);

            // 南段：罗盘 + 两卷海图，镜像
            ChartRolls(f, "RollS", 2.62f, 2.10f);
            Compass(f, "CompassS", 2.62f, 2.95f);
        }

        static void ChartRolls(Transform f, string name, float lx, float ly)
        {
            var g = new GameObject(name).transform;
            g.SetParent(f, false);
            g.localPosition = new Vector3(lx, ly, 0.12f);
            for (int i = -1; i <= 1; i++)
            {
                Cyl(g, $"Roll_{i}", new Vector3(i * 0.26f, Mathf.Abs(i) * 0.03f, 0f),
                    new Vector3(0.16f, 0.32f, 0.16f), mStraw, Quaternion.Euler(0f, 0f, 90f));
                Cyl(g, $"RollEnd_{i}", new Vector3(i * 0.26f - 0.34f, Mathf.Abs(i) * 0.03f, 0f),
                    new Vector3(0.18f, 0.015f, 0.18f), mWood, Quaternion.Euler(0f, 0f, 90f));
            }
        }

        static void Compass(Transform f, string name, float lx, float ly)
        {
            var g = new GameObject(name).transform;
            g.SetParent(f, false);
            g.localPosition = new Vector3(lx, ly, 0.09f);
            Cyl(g, "Rim", Vector3.zero, new Vector3(0.96f, 0.03f, 0.96f), mGold, Quaternion.Euler(90f, 0f, 0f));
            Cyl(g, "Face", new Vector3(0f, 0f, 0.03f), new Vector3(0.84f, 0.02f, 0.84f), mDark, Quaternion.Euler(90f, 0f, 0f));
            var needle = Box(g, "Needle", new Vector3(0f, 0f, 0.055f), new Vector3(0.05f, 0.62f, 0.02f), mGold);
            needle.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
        }

        // ---------- 通用件 ----------
        static void MastLamp(Transform f, string name, float lx, float ly, float lz, bool withLight)
        {
            var g = new GameObject(name).transform;
            g.SetParent(f, false);
            g.localPosition = new Vector3(lx, ly, lz);

            // 墙上支架
            Box(g, "Bracket", new Vector3(0f, 0.34f, 0.10f), new Vector3(0.06f, 0.06f, 0.30f), mIron);
            Box(g, "Hook", new Vector3(0f, 0.24f, 0.02f), new Vector3(0.03f, 0.18f, 0.03f), mIron);

            Cyl(g, "Base", new Vector3(0f, -0.14f, 0f), new Vector3(0.28f, 0.035f, 0.28f), mIron, Quaternion.identity);
            Cyl(g, "Glass", new Vector3(0f, 0.05f, 0f), new Vector3(0.20f, 0.16f, 0.20f), mLampGlass, Quaternion.identity);
            Cyl(g, "Cap", new Vector3(0f, 0.24f, 0f), new Vector3(0.26f, 0.035f, 0.26f), mIron, Quaternion.identity);
            Cyl(g, "Chimney", new Vector3(0f, 0.31f, 0f), new Vector3(0.12f, 0.045f, 0.12f), mIron, Quaternion.identity);

            if (withLight)
            {
                var go = new GameObject("LampGlow");
                go.transform.SetParent(g, false);
                go.transform.localPosition = new Vector3(0f, 0.05f, 0.30f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 4.2f;
                l.intensity = 1.0f;
                l.color = new Color(1f, 0.82f, 0.55f);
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

        /// <summary>旋转体网格（profile: 半径, y 自下而上）。轴为 local Y；zSquash 把截面压扁成椭圆。</summary>
        internal static GameObject Lathe(Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector2[] profile,
            int seg, float zSquash, string meshName, Material mat, bool doubleSided)
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            for (int i = 0; i < profile.Length; i++)
            {
                for (int s = 0; s < seg; s++)
                {
                    float a = s * Mathf.PI * 2f / seg;
                    verts.Add(new Vector3(Mathf.Cos(a) * profile[i].x, profile[i].y, Mathf.Sin(a) * profile[i].x * zSquash));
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
                        tris.Add(off); tris.Add(off + 2); tris.Add(off + 1);
                        tris.Add(off + 3); tris.Add(off + 5); tris.Add(off + 4);
                    }
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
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
            mGold = LoadOrCreate("M_SeaGold", new Color(0.66f, 0.49f, 0.22f), 0.60f);
            mDark = LoadOrCreate("M_SeaDark", new Color(0.14f, 0.11f, 0.09f), 0.15f);
            mIron = LoadOrCreate("M_SeaIron", new Color(0.16f, 0.16f, 0.17f), 0.35f);
            mStraw = LoadOrCreate("M_SeaStraw", new Color(0.72f, 0.62f, 0.40f), 0.04f);
            mLampGlass = LoadOrCreate("M_SeaLampGlass", new Color(1f, 0.86f, 0.58f), 0.5f);
            mNet = LoadOrCreate("M_SeaNet", new Color(0.20f, 0.19f, 0.17f), 0.03f);
        }

        static Material LoadOrCreate(string name, Color color, float gloss)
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
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}