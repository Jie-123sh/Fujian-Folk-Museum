using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.Core;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 四个展厅入口的「单元说明牌」。
    ///
    /// 真实博物馆的展览是分层讲故事的：单元说明（一厅一块，讲这一厅要说什么）
    /// —— 组说明（一组器物一块）—— 件说明（一件一张标牌）。
    /// 观众可以先读单元决定要不要细看，也可以直接钻到某一件跟前。
    ///
    /// 我们原本只有"件"这一层：每件器物都有铭牌和卡片，但走进一个厅，
    /// 没有任何东西告诉观众"这是第几单元、这一厅为什么把这些东西放在一起"。
    /// 结果四个厅变成四堆器物，动线只剩"走过"，没有"读下去"。
    ///
    /// 所以每厅门口立一块牌：编号 + 单元名 + 副题 + 导言 + 器物清单。
    ///
    /// 12/13 实机改位：原来四块牌都放在进门右手 1.5–2 m 的空地上，
    /// 四面都不靠——厝厅那块离中轴 4 m，观众沿中轴直走根本不会经过它，
    /// 从厅里看就是大厅正中间杵着一块黑板。真实馆的单元说明要么上墙、
    /// 要么顺着动线立：牌面**平行于参观方向**，贴在门洞右侧 0.6 m，
    /// 进门侧头就是正面，走过路过不会撞上，也不占厅心。
    /// </summary>
    public static class HallChapter
    {
        const string MaterialDir = "Assets/_Project/Materials";

        // 四块牌的落点：门洞右边（x=+2.15，门宽 3、右门垛 x=1.5），
        // 进厅 0.95 m。牌面法线朝西偏北 10°——正对进门的人，也让
        // 已经走到厅里的观众回头看得到。
        static readonly Vector3 FaceNormal = new Vector3(-0.985f, 0f, 0.17f);

        static Material matBoard;
        static Material matPost;

        /// <summary>一块立牌上的全部文字，中英各一条。</summary>
        public struct BoardCopy
        {
            public string numeral, numeralEn;
            public string title, titleEn;
            public string subtitle, subtitleEn;
            public string lead, leadEn;
            public string inventory, inventoryEn;
        }

        public static void BuildAll(Transform museumRoot)
        {
            EnsureMaterials();

            // 12/14 凌晨：山厅原来立两块牌——门口这块「壹 山中的家」，加圆厅西侧
            // 一块「壹 土楼」。两块都标「壹」，讲的又是同一座圆楼，观众进厅读完门口
            // 那块，走到模型跟前又被同一件事讲一遍，反而不知道哪块才是这一厅的说明。
            // 合并成一块：留在门口，把土楼那块独有的夯土版筑、墙厚、守御写进导言，
            // 西侧那块撤掉（模型本身另有四张环绕卡片）。
            Build(museumRoot, "Z1", new BoardCopy
            {
                numeral = "壹", numeralEn = "I",
                title = "山中的家", titleEn = "Home in the Mountains",
                subtitle = "闽西客家 · 土楼 · 夯土版筑",
                subtitleEn = "Hakka, West Fujian · Tulou · Rammed earth",
                lead = "夯土墙、竹木骨，一座圆楼住下整个宗族。墙厚近一米，门只开一处，遇匪能守；" +
                       "落雨四水归堂，天井把光、雨、风收进楼心。一圈都是房，间间朝里，三四层叠上去——" +
                       "客家人迁到闽西，先筑楼再修谱，人、粮、谱都在同一圈墙里。",
                leadEn = "Rammed earth over a bamboo frame: one round house for a whole clan. " +
                         "Walls near a metre thick, a single gate that can be held. Rain falls inward " +
                         "to the skywell at the heart of the ring. Rooms all the way round, every door " +
                         "facing in, three or four storeys stacked. The Hakka built the tulou first and " +
                         "compiled the register second: people, grain and genealogy inside one wall.",
                inventory = "土楼剖面 · 夯杵 · 蓝衫 · 族谱",
                inventoryEn = "Tulou model · Rammed pestle · Blue shirt · Register",
            }, new Vector3(2.60f, 0f, 10.90f));

            Build(museumRoot, "Z2", new BoardCopy
            {
                numeral = "贰", numeralEn = "II",
                title = "一叶山海", titleEn = "Leaf, Mountain, Sea",
                subtitle = "闽南茶事 · 从茶山到码头",
                subtitleEn = "Minnan tea · from the hills to the wharf",
                lead = "山这头采青、焙火，海那头装船外销。一泡茶从茶山走到码头，中间是炒、揉、焙、拣四道手，" +
                       "和一套只属于闽南的吃茶规矩。工夫茶三只杯摆成品字，冲的人不喝，喝的人不冲。",
                leadEn = "Picked and fired on this side of the hills, crated and shipped on the other. " +
                         "Between the tea hill and the wharf lie four hand processes — fry, roll, fire, sort — " +
                         "and a set of drinking rules found nowhere else. In gongfu tea three cups stand in " +
                         "a triangle: whoever pours does not drink, whoever drinks does not pour.",
                inventory = "焙笼 · 茶盏 · 茶则 · 茶担",
                inventoryEn = "Roasting basket · Tea bowl · Tea scoop · Tea chest",
            },
                // 12/13 深夜：牌原先贴在门垛正前 (x=2.15)，观众从走廊过来时
                // 牌面压住门洞右沿，进门要先偏一下头。往西挪 0.43，退到门垛侧面。
                new Vector3(1.72f, 0f, 25.95f), 0f, new Vector3(-0.915f, 0f, -0.404f));

            Build(museumRoot, "Z3", new BoardCopy
            {
                numeral = "叁", numeralEn = "III",
                title = "天井里的日子", titleEn = "Days by the Skywell",
                subtitle = "红砖古厝 · 聚族而居",
                subtitleEn = "Red-brick house · One clan, one roof",
                lead = "燕尾脊翘起来，红砖墙围起来，天井把光、雨和风收进屋里。一厝之内，正厅待客、" +
                       "厢房住人、灶间煮饭，日子围着一方天井转。落雨时四水归堂，水聚天心，闽南人说这是聚财。",
                leadEn = "Swallowtail ridges lift, red-brick walls close in, and the skywell gathers light, " +
                         "rain and air. Inside one courtyard house the main hall receives guests, the side " +
                         "rooms sleep the family, the kitchen feeds it; the day turns around that open square. " +
                         "When it rains four roofs pour into one centre: water at the heart of the house, " +
                         "which Minnan people read as wealth.",
                inventory = "燕尾脊 · 红砖 · 木雕 · 眠床",
                inventoryEn = "Swallowtail ridge · Red brick · Woodcarving · Bed",
            }, new Vector3(2.15f, 0f, 47.95f));

            Build(museumRoot, "Z4", new BoardCopy
            {
                numeral = "肆", numeralEn = "IV",
                title = "向海而生", titleEn = "Born to the Sea",
                subtitle = "福船与下南洋",
                subtitleEn = "Junks and the voyage south",
                lead = "船造得比浪高，舱隔得比命密。从月港解缆，一船瓷器、茶叶和一封侨批，" +
                       "把闽南人的生计铺到了南洋。海不是边界，是路。船回来时，带的是银元和一句平安。",
                leadEn = "Hulls built higher than the swell, holds sealed tighter than fate. Casting off " +
                         "from Yuegang with porcelain, tea and a qiaopi letter, Minnan people laid their " +
                         "living across the South Seas. The sea was never a border; it was a road. " +
                         "A ship came home carrying silver dollars and one line saying all is well.",
                inventory = "福船 · 送王船 · 妈祖 · 侨批",
                inventoryEn = "Junk · Wangchuan boat · Mazu · Qiaopi",
            },
                // U 形平面：海厅入口从南门换成西门，牌跟着贴到西门内侧南墙边。
                // 12/13 深夜：原来朝北（yaw 90），站在走廊里看到的是牌子的背面；
                // 改成正对西门——法线朝西偏北，进门第一眼就是正面。
                // 12/14：用户在编辑器里把这块牌挪到了海厅西侧靠玻璃罩的位置。
                // 位置与朝向按他挪完的实测值折算（原 20.95/50.9，法线朝西北 -0.90/0.44）；
                // 底座抬了 21 cm，立牌不合悬空，y 归 0 落地。
                new Vector3(22.54f, 0f, 50.63f), 0f, new Vector3(-0.705f, 0f, 0.710f));
        }

        /// <summary>别的模块要立一块同款说明牌时走这里（土楼、福船各一块）。</summary>
        public static void BuildStandingBoard(Transform root, string id, BoardCopy copy, Vector3 pos,
            float yaw = 0f, Vector3? faceNormal = null)
        {
            // 材质必须在这里再建一次：本方法会被 HallArtifacts 先调，
            // 那时 BuildAll 还没跑，matBoard 仍是 null，牌面会掉成默认白材质，
            // 浅色字压在白色板上等于没字。
            if (matBoard == null || matPost == null)
            {
                EnsureMaterials();
            }
            Build(root, id, copy, pos, yaw, faceNormal);
        }

        static void Build(Transform root, string id, BoardCopy copy, Vector3 pos,
            float yaw = 0f, Vector3? faceNormal = null)
        {
            var go = new GameObject($"HallChapter_{id}");
            go.transform.SetParent(root, false);
            go.transform.position = pos;

            // 牌面平行于参观方向，可读面朝行进路线。
            // 基准朝向是「朝西偏北」（西臂三厅都是南北向进门）；
            // 海厅从西门进、往里走是往东，整块牌要绕 Y 转 90°，
            // 牌面才落到「朝北」——走过时侧头就是正面。
            // 画布的可读面在局部 -Z 一侧，所以 +Z 要背对法线；再上仰 8°。
            var normal = faceNormal ?? Quaternion.Euler(0f, yaw, 0f) * FaceNormal;
            go.transform.rotation = Quaternion.LookRotation(-normal, Vector3.up)
                                    * Quaternion.Euler(8f, 0f, 0f);
            var t = go.transform;

            // 落地立牌：石基座 + 方柱 + 牌面。立柱在牌后，不挡正面。
            Box("Base", new Vector3(0f, 0.06f, 0f), new Vector3(0.62f, 0.12f, 0.40f), matPost, t);
            Box("Post", new Vector3(0f, 0.72f, 0.06f), new Vector3(0.09f, 1.32f, 0.09f), matPost, t);

            var board = Box("Board", new Vector3(0f, 1.55f, 0.04f),
                new Vector3(1.05f, 1.25f, 0.045f), matBoard, t);

            // 画布不能挂在 board 底下：board 是非均匀缩放（0.92 × 1.2 × 0.045），
            // 子画布的 0.001 缩放会被父级再乘一次，整块画布缩到不足 1 毫米——
            // 第一版渲染出来就是一块纯黑的牌。挂在根节点上，用世界尺寸摆位置。
            // 牌面中心 y=1.55、厚 0.045，正面在 z=0.0175，画布再往外 3 毫米。
            var canvas = MakeCanvas(t, "ChapterCanvas",
                new Vector2(0.99f, 1.19f), new Vector3(0f, 1.55f, 0.0145f), Quaternion.identity);
            var ct = canvas.transform;

            // ---- 第一行：编号 + 单元名 ----
            // 编号是「壹贰叁肆」的版面元素，英文态给 I/II/III/IV，双语态仍用中文——
            // 一行字号 140 的罗马数字摞在「壹」下面，只会把标题挤下去。
            var num = MakeText(ct, "Numeral", 140, Palette.Hex("#C9B48A"), TextAnchor.MiddleLeft);
            var nr = num.rectTransform;
            nr.anchorMin = new Vector2(0f, 0.82f);
            nr.anchorMax = new Vector2(0.21f, 1f);
            nr.offsetMin = new Vector2(26f, 0f);
            nr.offsetMax = new Vector2(0f, -6f);
            LocalizedText.Attach(num, copy.numeral, copy.numeralEn, 126, 0f, BothLayout.ChineseOnly);

            // 单元名：104 号中文 4–6 字占 0.44–0.66 m；英文同号要 1.0 m 以上，缩到 68。
            var name = MakeText(ct, "Title", 104, Palette.Hex("#EDE6D6"), TextAnchor.MiddleLeft);
            var tr = name.rectTransform;
            tr.anchorMin = new Vector2(0.21f, 0.82f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.offsetMin = new Vector2(0f, 0f);
            tr.offsetMax = new Vector2(-22f, -6f);
            LocalizedText.Attach(name, copy.title, copy.titleEn, 68, 0f, BothLayout.Stack, 0.62f, 2.0f);

            // ---- 分隔线：一条 3 毫米的细金线，压在牌面上（不挂画布，画布缩放会吃掉它）----
            Box("Rule", new Vector3(0f, 1.900f, 0.019f),
                new Vector3(0.90f, 0.003f, 0.002f), matPost, t);

            // ---- 副题：这一厅的地域与主题 ----
            var sub = MakeText(ct, "Sub", 46, Palette.Hex("#C9B48A"), TextAnchor.UpperLeft);
            var sr = sub.rectTransform;
            sr.anchorMin = new Vector2(0f, 0.69f);
            sr.anchorMax = new Vector2(1f, 0.79f);
            sr.offsetMin = new Vector2(26f, 0f);
            sr.offsetMax = new Vector2(-22f, 0f);
            LocalizedText.Attach(sub, copy.subtitle, copy.subtitleEn, 34, 1.2f, BothLayout.Stack, 0.74f, 1.95f);

            // ---- 导言：这一单元要说的事 ----
            // 英文比中文长三到五成，36 号 + 1.5 行距刚好落在 8 行内；
            // 双语态不叠英文（叠了必然压到下面的器物清单），只切英文态看全文。
            var body = MakeText(ct, "Lead", 44, Palette.Hex("#DDD5C4"), TextAnchor.UpperLeft);
            body.lineSpacing = 1.7f;
            var br = body.rectTransform;
            br.anchorMin = new Vector2(0f, 0.26f);
            br.anchorMax = new Vector2(1f, 0.68f);
            br.offsetMin = new Vector2(26f, 0f);
            br.offsetMax = new Vector2(-22f, 0f);
            LocalizedText.Attach(body, copy.lead, copy.leadEn, 36, 1.72f, BothLayout.ChineseOnly);

            // ---- 器物清单：这一单元看什么 ----
            var inv = MakeText(ct, "Inventory", 30, Palette.Hex("#AEA695"), TextAnchor.LowerLeft);
            var ir = inv.rectTransform;
            ir.anchorMin = new Vector2(0f, 0.10f);
            ir.anchorMax = new Vector2(1f, 0.24f);
            ir.offsetMin = new Vector2(26f, 0f);
            ir.offsetMax = new Vector2(-22f, 0f);
            LocalizedText.Attach(inv, copy.inventory, copy.inventoryEn, 24, 1.35f, BothLayout.Stack, 0.8f, 1.95f);

            // 牌不参与走近判定，也不要碰撞：观众能贴到跟前读，不会卡在牌上
            var col = board.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
        }

        // ---------- 通用 ----------

        static void EnsureMaterials()
        {
            matBoard = LoadSimple("M_ChapterBoard", Palette.Hex("#2A2723"), 0.03f);
            matPost = LoadSimple("M_ChapterPost", Palette.Hex("#3C3831"), 0.06f);
        }

        static Material LoadSimple(string name, Color color, float gloss)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                return mat;
            }

            var shader = Shader.Find("ShanhaiBamin/Gallery") ?? Shader.Find("Standard");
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
            return mat;
        }

        static GameObject Box(string name, Vector3 localPosition, Vector3 size, Material mat, Transform parent)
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
                Object.DestroyImmediate(col);
            }
            return go;
        }

        static GameObject MakeCanvas(Transform parent, string name, Vector2 sizeMeters,
            Vector3 localPosition, Quaternion localRotation)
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
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }
    }
}
