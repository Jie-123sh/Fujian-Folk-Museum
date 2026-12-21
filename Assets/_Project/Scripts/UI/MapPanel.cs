using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 俯视地图：按 M 在视野正前方展开一张平面图，六厅按真实相对位置画出来，
    /// 玩家所在位置用一个闪烁的红点标出来。
    ///
    /// 12/14 实机反馈「这个不正确」：旧版把五个厅按 z 排成一列、海厅写成 z=71，
    /// 画出来是五块方砖竖着摞在中间，看不出全馆是个 U 形，也看不出东西两翼。
    /// 现在这张表的每一行都对着 SceneBuilder.Rooms / Corridors 抄：
    /// 西翼（x=0）门厅—山厅—茶厅—厝厅，厝厅东门一条横廊接到海厅，
    /// 海厅往南是尾厅、出馆门斗，海面贴在海厅北面。
    /// 改厅的尺寸或位置，地图跟着变，不会再出现"图上是长廊、实际是方厅"。
    ///
    /// 朝向：图横过来放，北在右（板上"北 →"）。竖着放要 0.43 m 高，
    /// 在 0.5 m 处占掉 47° 视野，挡住半个展厅。
    /// </summary>
    public class MapPanel : MonoBehaviour
    {
        [Header("位置")]
        [SerializeField] Vector3 localPosition = new Vector3(0f, -0.02f, 0.52f);
        [SerializeField] Vector3 localEuler = new Vector3(0f, 0f, 0f);

        [Header("尺寸（米）")]
        [SerializeField] float mapWidth = 0.42f;
        [SerializeField] float mapHeight = 0.256f;

        [Header("红点")]
        [SerializeField] float blinkHz = 1.6f;
        [SerializeField] Color dotColor = new Color(0.95f, 0.15f, 0.12f, 1f);

        [Header("VR 输入")]
        [Tooltip("头显里没有键盘：右手 A 开合地图。")]
        [SerializeField] bool useControllerButtons = true;

        // 1 单位 = 0.1 毫米，和手机面板一致（毫米单位下字号只能取个位，会糊）
        const float UnitToMeter = 0.0001f;

        // 世界范围：西翼 x -10..8、东翼到 x 40；南北 z -6（门厅南墙）到 76（海面外缘）
        const float WorldMinX = -10f;
        const float WorldMaxX = 40f;
        const float WorldMinZ = -6f;
        const float WorldMaxZ = 76f;

        /// <summary>一块平面块：世界中心 + 尺寸，圆厅单列。</summary>
        struct Block
        {
            public string zh, en;
            public float x, z, w, d;
            public bool round;
            public Color color;
        }

        // 底板浅米、厅块深一档、走廊比底板再深一点：三层亮度拉开，
        // 一眼分得出"厅 / 廊 / 空处"（第一版三者几乎同色，图上只剩几块砖）。
        static readonly Color HallColor = new Color(0.74f, 0.66f, 0.50f, 1f);
        static readonly Color CorrColor = new Color(0.82f, 0.76f, 0.64f, 1f);
        static readonly Color SeaColor = new Color(0.42f, 0.56f, 0.62f, 1f);
        static readonly Color ExitColor = new Color(0.70f, 0.30f, 0.24f, 1f);

        // 六厅 + 出馆门斗，顺序对着 SceneBuilder.Rooms
        static readonly Block[] Blocks =
        {
            new Block { zh = "门厅", en = "Entry", x = 0f, z = 0f, w = 12f, d = 10f },
            new Block { zh = "山厅", en = "Hills", x = 0f, z = 15f, w = 12f, d = 12f, round = true },
            new Block { zh = "茶厅", en = "Tea", x = 0f, z = 34f, w = 9f, d = 18f },
            new Block { zh = "厝厅", en = "House", x = 0f, z = 53f, w = 16f, d = 12f },
            new Block { zh = "海厅", en = "Sea", x = 30f, z = 53f, w = 20f, d = 16f },
            new Block { zh = "尾厅", en = "End", x = 30f, z = 35f, w = 14f, d = 12f },
            // 出馆二字不写在 4×4 的小红块里（图上只有 15 毫米见方，字要溢出去），
            // 另起一条闽红底牌压在它南侧——与门厅那面导览图墙同一个做法。
            new Block { zh = "", en = "Exit", x = 30f, z = 22f, w = 4f, d = 4f, color = ExitColor },
        };

        /// <summary>一条走廊：两端点（世界 xz），宽固定 3 m（SceneBuilder.CorridorWidth）。</summary>
        struct Corridor
        {
            public float x1, z1, x2, z2;
        }

        // 六条走廊，端点直接抄 SceneBuilder.Corridors。
        // 第三条（厝厅东门 → 海厅西门）是 U 形的横梁，**沿 x 走**：
        // 图把 +x 画成向上，所以它在地图上是一条竖条。旧版把所有走廊一律按
        // "横向长、纵向窄"画，这条梁就成了悬在两张图中间的横砖，两翼根本连不上——
        // 这就是"看不出 U 形"的真正原因。
        static readonly Corridor[] Corridors =
        {
            new Corridor { x1 = 0f, z1 = 5f, x2 = 0f, z2 = 9f },
            new Corridor { x1 = 0f, z1 = 21f, x2 = 0f, z2 = 25f },
            new Corridor { x1 = 0f, z1 = 43f, x2 = 0f, z2 = 47f },
            new Corridor { x1 = 8f, z1 = 53f, x2 = 20f, z2 = 53f },
            new Corridor { x1 = 30f, z1 = 45f, x2 = 30f, z2 = 41f },
            new Corridor { x1 = 30f, z1 = 29f, x2 = 30f, z2 = 26f },
        };

        const float CorridorWidth = 3f;

        // 海面贴在海厅北面（开北面朝海）
        const float SeaX = 30f;
        const float SeaZ = 68f;
        const float SeaW = 20f;
        const float SeaD = 14f;

        Canvas canvas;
        CanvasGroup group;
        RectTransform dot;
        Image dotImage;
        Image[] hallImages;
        Sprite circleSprite;
        bool open;
        float alpha;
        bool mapToggleWasDown;

        void Awake()
        {
            Build();
            group.alpha = 0f;
            canvas.gameObject.SetActive(false);
        }

        void Build()
        {
            var root = new GameObject("MapCanvas", typeof(RectTransform));
            // 挂在相机上而不是挂在本组件所在的物体上：本组件可能被挂在 XR 的 head 节点，
            // 那个节点和眼睛之间还有一段偏移，按自身坐标系摆 0.52 m 实际落到 0.9 m 外，
            // 字就小了一半（第一版预览里五块厅名全糊成一团灰）。
            var cam = Camera.main;
            root.transform.SetParent(cam != null ? cam.transform : transform, false);
            root.transform.localPosition = localPosition;
            root.transform.localRotation = Quaternion.Euler(localEuler);

            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 45;

            group = root.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(mapWidth / UnitToMeter, mapHeight / UnitToMeter);
            rect.localScale = Vector3.one * UnitToMeter;

            // 底板
            var bg = root.AddComponent<Image>();
            bg.color = new Color(0.94f, 0.90f, 0.81f, 0.97f);
            bg.raycastTarget = false;

            circleSprite = MakeCircleSprite();

            // 走廊先画：压在厅块下面，视觉上"连着但不是一个厅"
            for (int i = 0; i < Corridors.Length; i++)
            {
                var c = Corridors[i];
                float lenX = Mathf.Abs(c.x2 - c.x1);
                float lenZ = Mathf.Abs(c.z2 - c.z1);
                bool alongX = lenX > lenZ;   // 沿 x 走的走廊在图上是竖条
                MakeBlock(root.transform, $"Corr_{i}",
                    (c.x1 + c.x2) * 0.5f, (c.z1 + c.z2) * 0.5f,
                    alongX ? Mathf.Max(lenX, CorridorWidth) : CorridorWidth,
                    alongX ? CorridorWidth : Mathf.Max(lenZ, CorridorWidth),
                    CorrColor, false, null, null, 0);
            }

            // 海
            MakeBlock(root.transform, "Sea", SeaX, SeaZ, SeaW, SeaD, SeaColor, false, "海", "Sea", 150);

            // 六厅（字号按"0.5 m 外读得出"给到 170 px：画布 1 px = 0.1 mm，
            // 170 px 约 17 mm 高的字，在图上占厅块的三分之一）
            hallImages = new Image[Blocks.Length];
            for (int i = 0; i < Blocks.Length; i++)
            {
                var b = Blocks[i];
                hallImages[i] = MakeBlock(root.transform, $"Hall_{i}", b.x, b.z, b.w, b.d,
                    b.color.a > 0f ? b.color : HallColor, b.round, b.zh, b.en, 200);
            }

            // 出馆标签：贴在 4×4 门斗的南侧
            MakeBlock(root.transform, "ExitPlate", 30f, 16.6f, 3.4f, 10.0f,
                ExitColor, false, "出馆", "Exit", 104);

            // 标题与"北"
            var title = MakeText(root.transform, "Title", 120, new Color(0.22f, 0.16f, 0.10f), TextAnchor.UpperLeft);
            title.text = "导览图";
            var tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 0.90f);
            tr.anchorMax = new Vector2(0.5f, 1f);
            tr.offsetMin = new Vector2(56f, 0f);
            tr.offsetMax = new Vector2(0f, -24f);
            var titleLoc = title.gameObject.AddComponent<LocalizedLabel>();
            titleLoc.chinese = "导览图";
            titleLoc.english = "Guide";
            titleLoc.englishFontSize = 120;

            var north = MakeText(root.transform, "North", 116, new Color(0.30f, 0.24f, 0.16f), TextAnchor.UpperRight);
            north.text = "北 →";
            var nr = north.rectTransform;
            nr.anchorMin = new Vector2(0.55f, 0.90f);
            nr.anchorMax = new Vector2(1f, 1f);
            nr.offsetMin = new Vector2(0f, 0f);
            nr.offsetMax = new Vector2(-56f, -28f);
            var nl = north.gameObject.AddComponent<LocalizedLabel>();
            nl.chinese = "北 →";
            nl.english = "N →";
            nl.englishFontSize = 118;

            // 红点
            var dotGo = new GameObject("PlayerDot", typeof(RectTransform));
            dotGo.transform.SetParent(root.transform, false);
            dotImage = dotGo.AddComponent<Image>();
            dotImage.color = dotColor;
            dotImage.raycastTarget = false;
            dotImage.sprite = circleSprite;
            dot = dotGo.GetComponent<RectTransform>();
            dot.anchorMin = dot.anchorMax = new Vector2(0.5f, 0.5f);
            dot.sizeDelta = new Vector2(170f, 170f);

            // 底部提示：头显里没有 M 键，提示换成手柄 A
            var hint = MakeText(root.transform, "Hint", 64, new Color(0.36f, 0.30f, 0.22f), TextAnchor.LowerCenter);
            hint.text = XRSettings.isDeviceActive
                ? "红点为当前位置　·　按 A 收起"
                : "红点为当前位置　·　按 M 收起";
            var hr = hint.rectTransform;
            hr.anchorMin = new Vector2(0f, 0f);
            hr.anchorMax = new Vector2(1f, 0.13f);
            hr.offsetMin = new Vector2(56f, 18f);
            hr.offsetMax = new Vector2(-56f, 0f);
        }

        /// <summary>画一块平面块（厅 / 走廊 / 海），可带一个名字。sizeX 是世界 x 向跨度，sizeZ 是 z 向。</summary>
        Image MakeBlock(Transform parent, string name, float x, float z, float sizeX, float sizeZ,
            Color color, bool round, string zh, string en, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            if (round)
            {
                img.sprite = circleSprite;
            }

            var r = go.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            // 图横放：横向是 z、纵向是 x。两个方向的世界跨度不同，换算比例分开算，
            // 不然厅块会被按同一个比例拉长。
            r.sizeDelta = new Vector2(sizeZ * PxPerMeterZ(), sizeX * PxPerMeterX());
            r.anchoredPosition = MapPos(x, z);

            if (!string.IsNullOrEmpty(zh))
            {
                // 字号按块宽收一收：门厅块只有 10 m 宽、出馆牌 3.4 m 高，
                // 一律 200 px 会让字从块里溢出来（旧版"厅名压在块边上"就是这么来的）。
                int fitted = fontSize;
                float avail = r.sizeDelta.x * 0.82f;
                if (zh.Length > 0)
                {
                    fitted = Mathf.Clamp(Mathf.FloorToInt(avail / zh.Length), 40, fontSize);
                }

                // 深色底用浅字、浅色底用深字：海面与"出馆"的红底上深字读不出
                bool dark = color.grayscale < 0.55f;
                var label = MakeText(go.transform, "Name", fitted,
                    dark ? new Color(0.98f, 0.96f, 0.90f) : new Color(0.24f, 0.19f, 0.13f),
                    TextAnchor.MiddleCenter);
                label.text = zh;
                var lr = label.rectTransform;
                lr.anchorMin = Vector2.zero;
                lr.anchorMax = Vector2.one;
                lr.offsetMin = Vector2.zero;
                lr.offsetMax = Vector2.zero;

                // 挂在文字自己身上：LocalizedLabel 取的是同一物体上的 Text
                var loc = label.gameObject.AddComponent<LocalizedLabel>();
                loc.chinese = zh;
                loc.english = en;
                loc.englishFontSize = Mathf.RoundToInt(fitted * 0.62f);
            }

            return img;
        }

        // 图块与红点共用的边距（MapPos 里也用这个数）
        const float PadRatio = 0.06f;

        float PxPerMeterZ()
        {
            return mapWidth / UnitToMeter * (1f - PadRatio * 2f) / (WorldMaxZ - WorldMinZ);
        }

        float PxPerMeterX()
        {
            return mapHeight / UnitToMeter * (1f - PadRatio * 2f) / (WorldMaxX - WorldMinX);
        }

        /// <summary>把世界坐标 (x, z) 映射到地图画布上的局部坐标（图横放：+z 向右、+x 向上）。</summary>
        Vector2 MapPos(float worldX, float worldZ)
        {
            float u = Mathf.InverseLerp(WorldMinZ, WorldMaxZ, worldZ);   // 横向
            float v = Mathf.InverseLerp(WorldMinX, WorldMaxX, worldX);   // 纵向
            float w = mapWidth / UnitToMeter;
            float h = mapHeight / UnitToMeter;
            // 四周留 6% 边距，图和底板不贴边
            float pad = 0.06f;
            return new Vector2((u - 0.5f) * w * (1f - pad * 2f), (v - 0.5f) * h * (1f - pad * 2f));
        }

        /// <summary>运行期生成一个白色圆：山厅是圆楼，红点也是圆的，不该画成方块。</summary>
        static Sprite MakeCircleSprite()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "MapCircle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    // 边缘 1.5 px 做软过渡，硬边在 VR 里会闪
                    float a = Mathf.Clamp01((half - 1.5f - d) / 1.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        Text MakeText(Transform parent, string name, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = UiFont.Resolve(size);
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }

        public void Toggle()
        {
            open = !open;
            if (open)
            {
                canvas.gameObject.SetActive(true);
            }
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            bool keyboardToggle = keyboard != null && keyboard.mKey.wasPressedThisFrame;
            bool controllerToggle = useControllerButtons && ControllerPanelInput.MapTogglePressed(ref mapToggleWasDown);
            if (keyboardToggle || controllerToggle)
            {
                Toggle();
            }

            float target = open ? 1f : 0f;
            if (!Mathf.Approximately(alpha, target))
            {
                alpha = Mathf.MoveTowards(alpha, target, Time.deltaTime / 0.18f);
                group.alpha = alpha;
                if (!open && alpha <= 0.001f)
                {
                    canvas.gameObject.SetActive(false);
                }
            }

            if (!open)
            {
                return;
            }

            var cam = Camera.main;
            if (cam != null)
            {
                var p = cam.transform.position;
                dot.anchoredPosition = MapPos(p.x, p.z);
            }

            // 闪烁：0.35~1 之间呼吸
            float blink = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * blinkHz));
            var c = dotColor;
            c.a = blink;
            dotImage.color = c;

            // 当前所在厅高亮
            if (cam != null && hallImages != null)
            {
                int zone = CurrentHall(cam.transform.position);
                for (int i = 0; i < hallImages.Length; i++)
                {
                    hallImages[i].color = i == zone
                        ? new Color(0.90f, 0.68f, 0.36f, 1f)
                        : (Blocks[i].color.a > 0f ? Blocks[i].color : HallColor);
                }
            }
        }

        /// <summary>算当前在哪一厅：先按块内判定，落在块外时取最近的一块。</summary>
        static int CurrentHall(Vector3 p)
        {
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < Blocks.Length; i++)
            {
                var b = Blocks[i];
                float dx = Mathf.Max(Mathf.Abs(p.x - b.x) - b.w * 0.5f, 0f);
                float dz = Mathf.Max(Mathf.Abs(p.z - b.z) - b.d * 0.5f, 0f);
                float d = dx * dx + dz * dz;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }
    }
}
