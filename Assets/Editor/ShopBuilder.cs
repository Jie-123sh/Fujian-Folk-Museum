using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.Shop;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 尾厅南侧的文创店：一组货架、一张柜台、一只篮子、一块结算面板。
    ///
    /// 为什么放在尾厅而不是门厅：门厅是入馆的第一眼，摆货架会先把观众的注意力
    /// 引到买东西上；尾厅是动线收束处，看完海再挑一件带走，顺序才对。
    /// 也不放在出馆门斗——那间只有 4×4，塞下柜台就走不过人了。
    ///
    /// 商品全部用基本几何体拼，和展厅器物同一套色板与着色器；
    /// 价格是整数，结算面板不出现小数，投影上更好读。
    /// </summary>
    public static class ShopBuilder
    {
        const string MaterialDir = "Assets/_Project/Materials";

        // 尾厅：centerX 30 / centerZ 35 / 14×12 / 南门在 z=29 正中
        // 12/13 深夜重排：柜台原来悬在厅心 (35.6, 31.4)，从南门进来先看到一张
        // 孤零零的桌子。改成贴东墙、靠南角，让出中间的通道；货架留在原处不动。
        static readonly Vector3 CounterPos = new Vector3(36.0f, 0f, 30.7f);
        static readonly Vector3 ShelfPos = new Vector3(36.3f, 0f, 35.2f);

        public static void Build(Transform parent)
        {
            var root = new GameObject("SouvenirShop").transform;
            root.SetParent(parent, false);

            var wood = Mat("M_ShopWood", new Color(0.42f, 0.31f, 0.19f), 0.22f);
            var dark = Mat("M_ShopDark", new Color(0.20f, 0.14f, 0.10f), 0.15f);
            var cloth = Mat("M_ShopCloth", new Color(0.34f, 0.44f, 0.52f), 0.10f);
            var brass = Mat("M_ShopBrass", new Color(0.62f, 0.50f, 0.24f), 0.62f);

            BuildShelf(root, wood, dark, brass, cloth);
            var basket = BuildBasket(root, wood, cloth);
            BuildCounter(root, wood, dark, basket);
        }

        // ---------- 货架 ----------

        static void BuildShelf(Transform root, Material wood, Material dark, Material brass, Material cloth)
        {
            var shelf = new GameObject("Shelf").transform;
            shelf.SetParent(root, false);
            shelf.position = ShelfPos;

            float width = 0.5f;    // 沿 X 的进深
            float length = 3.0f;   // 沿 Z 的长度
            float height = 1.95f;

            // 背板 + 两侧立板 + 三层隔板
            Box(shelf, "Back", new Vector3(width * 0.5f, height * 0.5f, 0f),
                new Vector3(0.06f, height, length), dark);
            Box(shelf, "SideS", new Vector3(0f, height * 0.5f, -length * 0.5f),
                new Vector3(width, height, 0.06f), wood);
            Box(shelf, "SideN", new Vector3(0f, height * 0.5f, length * 0.5f),
                new Vector3(width, height, 0.06f), wood);

            float[] boardY = { 0.40f, 0.86f, 1.32f };
            for (int i = 0; i < boardY.Length; i++)
            {
                Box(shelf, $"Board{i}", new Vector3(0f, boardY[i], 0f),
                    new Vector3(width, 0.05f, length), wood);
            }

            // 顶部小檐，给货架一个收口
            Box(shelf, "Cornice", new Vector3(0.02f, height + 0.04f, 0f),
                new Vector3(width + 0.12f, 0.08f, length + 0.12f), wood);

            // 五件商品，分三层摆：大件在下、小件在上，视线扫过去不会互相遮
            MakeItem(shelf, new Vector3(-0.06f, 0.40f, -1.05f), "土楼木雕", "Tulou carving", 68f, wood, brass,
                BuildTulou);
            MakeItem(shelf, new Vector3(-0.06f, 0.40f, -0.30f), "漆线雕小盘", "Lacquerware plate", 120f, dark, brass,
                BuildLacquerPlate);
            MakeItem(shelf, new Vector3(-0.06f, 0.86f, 0.55f), "福船模型", "Fuchuan ship model", 260f, wood, brass,
                BuildBoat);
            MakeItem(shelf, new Vector3(-0.06f, 0.86f, 1.15f), "武夷岩茶", "Wuyi rock tea", 45f, dark, brass,
                BuildTeaTin);
            MakeItem(shelf, new Vector3(-0.06f, 1.32f, -0.55f), "蓝衫书签", "Indigo shirt bookmark", 18f, cloth, brass,
                BuildBookmark);

            // 柜签：告诉观众这里能拿。
            // 12/14 夜间改位置：原来挂在 (35.3, 1.72)，离货架面板 0.75 m，
            // 像一块悬在半空的板——站在货架前它正好横在视线上，把商品全挡住。
            // 现在贴到货架前沿 (36.02)、抬到最上层隔板之上，缩到 1.9×0.22：
            // 2.4×0.34 的板在 1.6 m 外要占掉四成画面高度，一样是挡。
            var sign = MakeSign(root, new Vector3(36.02f, 1.84f, 35.2f),
                "文创 · 可拿起放入篮子", "Pick up · drop into the basket", 44, 38,
                new Color(0.99f, 0.90f, 0.70f), 1.9f, 0.22f);
            sign.rotation = Quaternion.LookRotation(Vector3.right); // 面向厅内（西侧）：可读面在 -Z，forward 必须指 +X

            // 店招：挂在货架顶部，进门第一眼看到的是店名而不是一排空架子
            // 同一批改：原在 (35.32, 2.10)，改到檐口上沿，成为真正的架顶店招。
            var masthead = MakeSign(root, new Vector3(36.02f, 2.24f, 35.2f),
                "山海文创", "MUSEUM SHOP", 96, 84, new Color(0.96f, 0.86f, 0.62f), 2.9f, 0.56f);
            masthead.rotation = Quaternion.LookRotation(Vector3.right);

            // 价格牌：五件商品原来只有柜签，看不出卖多少钱。
            // 挂在各自隔板前沿，跟商品同一列，抬头就能对上。
            string[] tagName = { "土楼木雕", "漆线雕小盘", "福船模型", "武夷岩茶", "蓝衫书签" };
            string[] tagNameEn = { "Tulou carving", "Lacquerware plate", "Fuchuan ship", "Wuyi rock tea", "Indigo bookmark" };
            float[] tagPrice = { 68f, 120f, 260f, 45f, 18f };
            float[] tagBoardY = { 0.40f, 0.40f, 0.86f, 0.86f, 1.32f };
            float[] tagZ = { -1.05f, -0.30f, 0.55f, 1.15f, -0.55f };
            for (int i = 0; i < tagName.Length; i++)
            {
                var tag = MakeSign(root, new Vector3(36.03f, tagBoardY[i] - 0.075f, ShelfPos.z + tagZ[i]),
                    $"{tagName[i]}　¥{tagPrice[i]:0}", $"{tagNameEn[i]}　¥{tagPrice[i]:0}", 34, 30,
                    new Color(0.94f, 0.90f, 0.80f), 0.46f, 0.11f);
                tag.rotation = Quaternion.LookRotation(Vector3.right);
            }
        }

        static void BuildTulou(Transform root, Material wood, Material brass)
        {
            Cylinder(root, "Body", new Vector3(0f, 0.15f, 0f), new Vector3(0.34f, 0.15f, 0.34f), wood);
            Cylinder(root, "Roof", new Vector3(0f, 0.31f, 0f), new Vector3(0.42f, 0.03f, 0.42f), brass);
        }

        static void BuildLacquerPlate(Transform root, Material wood, Material brass)
        {
            Cylinder(root, "Plate", new Vector3(0f, 0.025f, 0f), new Vector3(0.42f, 0.025f, 0.42f), brass);
            Cylinder(root, "Stand", new Vector3(0f, 0.05f, 0f), new Vector3(0.10f, 0.03f, 0.10f), wood);
        }

        static void BuildBoat(Transform root, Material wood, Material brass)
        {
            Box(root, "Hull", new Vector3(0f, 0.05f, 0f), new Vector3(0.48f, 0.10f, 0.16f), wood);
            Box(root, "Deck", new Vector3(0f, 0.12f, 0f), new Vector3(0.40f, 0.02f, 0.13f), brass);
            Cylinder(root, "Mast", new Vector3(0.02f, 0.28f, 0f), new Vector3(0.022f, 0.18f, 0.022f), wood);
            Box(root, "Sail", new Vector3(0.02f, 0.30f, 0f), new Vector3(0.005f, 0.22f, 0.20f), brass);
        }

        static void BuildTeaTin(Transform root, Material wood, Material brass)
        {
            Cylinder(root, "Tin", new Vector3(0f, 0.12f, 0f), new Vector3(0.24f, 0.12f, 0.24f), wood);
            Cylinder(root, "Lid", new Vector3(0f, 0.245f, 0f), new Vector3(0.25f, 0.015f, 0.25f), brass);
        }

        static void BuildBookmark(Transform root, Material wood, Material brass)
        {
            Box(root, "Card", new Vector3(0f, 0.12f, 0f), new Vector3(0.18f, 0.26f, 0.008f), wood);
            Box(root, "Tassel", new Vector3(0f, -0.03f, 0f), new Vector3(0.03f, 0.07f, 0.03f), brass);
        }

        /// <summary>摆一件商品：锚点挂在货架上，商品在锚点下，回位就是回锚点。</summary>
        static void MakeItem(Transform shelf, Vector3 localPos, string name, string nameEn, float price,
            Material body, Material accent, System.Action<Transform, Material, Material> shaper)
        {
            var anchor = new GameObject($"Anchor_{name}").transform;
            anchor.SetParent(shelf, false);
            anchor.localPosition = localPos;

            var go = new GameObject(name);
            go.transform.SetParent(anchor, false);
            shaper(go.transform, body, accent);

            // 碰撞体按拼出来的包围盒给：手抓要有个能碰到的壳，太小会抓空
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (first)
                {
                    bounds = r.bounds;
                    first = false;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }
            var box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(bounds.center);
            box.size = bounds.size * 1.05f;

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var grab = go.AddComponent<XRGrabInteractable>();
            grab.throwOnDetach = false;

            var item = go.AddComponent<ShopItem>();
            item.displayName = name;
            item.displayNameEn = nameEn;
            item.price = price;
            item.home = anchor;
        }

        // ---------- 篮子 ----------

        static ShoppingBasket BuildBasket(Transform root, Material wood, Material cloth)
        {
            var basket = new GameObject("Basket").transform;
            basket.SetParent(root, false);
            basket.position = new Vector3(CounterPos.x, 1.12f, CounterPos.z + 0.30f);

            Cylinder(basket, "Body", Vector3.zero, new Vector3(0.34f, 0.10f, 0.34f), cloth);
            Cylinder(basket, "Rim", new Vector3(0f, 0.10f, 0f), new Vector3(0.36f, 0.015f, 0.36f), wood);

            // 篮内落位：三格沿 Z 排开，商品进篮后按序摆，不叠在一起
            var slots = new Transform[3];
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = new GameObject($"Slot{i}").transform;
                slot.SetParent(basket, false);
                slot.localPosition = new Vector3(0f, 0.105f + i * 0.10f, -0.10f + i * 0.10f);
                slots[i] = slot;
            }

            var counter = basket.gameObject.AddComponent<ShoppingBasket>();
            var so = new SerializedObject(counter);
            so.FindProperty("mouth").objectReferenceValue = basket;
            so.FindProperty("reach").floatValue = 0.42f;
            var arr = so.FindProperty("slots");
            arr.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                arr.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            return counter;
        }

        // ---------- 柜台 ----------

        static void BuildCounter(Transform root, Material wood, Material dark, ShoppingBasket basket)
        {
            var counter = new GameObject("Counter").transform;
            counter.SetParent(root, false);
            counter.position = CounterPos;

            Box(counter, "Body", new Vector3(0f, 0.52f, 0f), new Vector3(0.72f, 1.04f, 1.60f), wood);
            Box(counter, "Top", new Vector3(0f, 1.06f, 0f), new Vector3(0.80f, 0.06f, 1.68f), dark);

            // 面板：两行 Text，构建期就生成，批处理截图与编辑器里都能看见
            var canvas = MakeCanvas(counter, new Vector3(0f, 1.62f, -0.1f), 1.7f, 0.62f);
            var line = MakeText(canvas, "Line", new Vector2(0f, 150f), new Vector2(1600f, 120f), 58,
                new Color(1f, 0.88f, 0.62f));
            var detail = MakeText(canvas, "Detail", new Vector2(0f, -40f), new Vector2(1600f, 260f), 42,
                new Color(0.88f, 0.88f, 0.86f));

            var checkout = counter.gameObject.AddComponent<CheckoutCounter>();
            var so = new SerializedObject(checkout);
            so.FindProperty("basket").objectReferenceValue = basket;
            so.FindProperty("line").objectReferenceValue = line;
            so.FindProperty("detail").objectReferenceValue = detail;
            so.ApplyModifiedPropertiesWithoutUndo();
            checkout.Refresh();

            var gaze = counter.gameObject.AddComponent<GazeInteractable>();
            gaze.prompt = "按 [F] 结账　·　手柄扳机亦可";
            gaze.promptHeight = 1.95f;
            var soGaze = new SerializedObject(gaze);
            soGaze.FindProperty("prompt").stringValue = gaze.prompt;
            gaze.promptEn = "Press [F] to check out　·　trigger works too";
            soGaze.FindProperty("promptHeight").floatValue = gaze.promptHeight;
            soGaze.ApplyModifiedPropertiesWithoutUndo();
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(gaze.onActivate, checkout.Checkout);
        }

        // ---------- UI 与几何小工具 ----------

        static Transform MakeCanvas(Transform parent, Vector3 localPos, float width, float height)
        {
            var go = new GameObject("ShopCanvas", typeof(Canvas));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            // 可读面在画布局部 -Z：观众站在柜台北侧（+Z），画布 forward 必须指 -Z
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 3;

            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width / 0.001f, height / 0.001f);
            rect.localScale = Vector3.one * 0.001f;

            var bg = new GameObject("BG", typeof(RectTransform));
            bg.transform.SetParent(go.transform, false);
            var img = bg.AddComponent<Image>();
            img.color = new Color(0.05f, 0.05f, 0.06f, 0.82f);
            img.raycastTarget = false;
            Stretch(bg.GetComponent<RectTransform>());
            return go.transform;
        }

        static Transform MakeSign(Transform parent, Vector3 localPos, string text, int fontSize,
            Color color, float width, float height)
        {
            return MakeSign(parent, localPos, text, "", fontSize, 0, color, width, height);
        }

        /// <summary>
        /// 带英文的标牌。英文挂 LocalizedLabel，跟着全馆语言态换——
        /// 店招、柜签、价签都是"设施文字"，纯英文演示片里必须跟着变成英文；
        /// 展品本体上的字（侨批正文、印章数字）不在此列，那些不该翻译。
        /// </summary>
        static Transform MakeSign(Transform parent, Vector3 localPos, string text, string textEn,
            int fontSize, int fontSizeEn, Color color, float width, float height)
        {
            var canvas = MakeCanvas(parent, localPos, width, height);
            var label = MakeText(canvas, "Label", Vector2.zero,
                new Vector2(width / 0.001f, height / 0.001f), fontSize, color);
            label.text = text;

            if (!string.IsNullOrEmpty(textEn))
            {
                // 挂在 Label 上，不是画布上：LocalizedLabel 带 [RequireComponent(typeof(Text))]，
                // 加到画布上会顺手建一个空 Text，然后去改那个空 Text，
                // 屏幕上真正显示字的子物体一个字都不会变（第一版就是这么白改的）。
                var loc = label.gameObject.AddComponent<ShanhaiBamin.UI.LocalizedLabel>();
                loc.chinese = text;
                loc.english = textEn;
                loc.englishFontSize = fontSizeEn > 0 ? fontSizeEn : fontSize;
            }

            return canvas;
        }

        static Text MakeText(Transform canvas, string name, Vector2 anchored, Vector2 size,
            int fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(canvas, false);

            var t = go.AddComponent<Text>();
            t.font = UiFont.Resolve(fontSize);
            t.fontSize = fontSize;
            t.color = color;
            t.text = "";
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.raycastTarget = false;

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchored;
            rect.sizeDelta = size;
            return t;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static GameObject Box(Transform parent, string name, Vector3 local, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            Paint(go, mat);
            return go;
        }

        static GameObject Cylinder(Transform parent, string name, Vector3 local, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            Paint(go, mat);
            return go;
        }

        static void Paint(GameObject go, Material mat)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
            }
        }

        static Material Mat(string name, Color color, float gloss)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            var shader = Shader.Find("ShanhaiBamin/Gallery") ?? Shader.Find("Standard");
            var mat = new Material(shader) { name = name };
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
    }
}
