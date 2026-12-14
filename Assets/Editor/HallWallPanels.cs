using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.Core;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 展厅墙面挂屏：把大片空墙填成"可读的第二层"。
    ///
    /// 12/13 实机看下来，四个厅的地面摆满了，可 1 米以上到天花之间是整片白灰墙——
    /// 尤其茶厅 18 米长的两面墙，站门口看过去就是两条空墙夹一条通道。
    /// 真实馆不会让展线只有地面一层：靠墙的展柜之上挂图版、图解、工序图，
    /// 观众看完实物抬头能接着读，动线才连贯。
    ///
    /// 这里做的是"图版"而不是"展柜"：木框 + 纸色板 + 一段话，
    /// 一件实物配一块，讲的是它怎么做出来的、从哪儿来。
    /// 茶厅西墙六块（制茶六道工序）、东墙四块（茶从山到海的路）、
    /// 厝厅西墙三块（红砖、燕尾脊、木雕的讲究）——正好补上三厅器物缺的"组说明"。
    /// </summary>
    public static class HallWallPanels
    {
        const string MaterialDir = "Assets/_Project/Materials";

        const float PanelW = 0.96f;
        const float PanelH = 1.05f;
        const float PanelT = 0.05f;
        const float PanelY = 1.95f;

        static Material matPaper;
        static Material matFrame;
        static Material matInk;

        public static void BuildAll(Transform museumRoot)
        {
            EnsureMaterials();

            // 茶厅：宽 9（内皮 x=±4.35），深 18（z 25..43）
            float teaWest = -(4.5f - 0.15f - PanelT * 0.5f);
            float teaEast = 4.5f - 0.15f - PanelT * 0.5f;

            string[] craftTitle = { "采 青", "晾 青", "摇 青", "炒 青", "揉 捻", "烘 焙" };
            string[] craftTitleEn = { "Picking", "Withering", "Shaking", "Firing", "Rolling", "Baking" };
            string[] craftBody =
            {
                "清明前后采一芽两叶，露水干了才动手，雨天不采。",
                "摊在竹筛上吹风，叶子软下去，才摇得动。",
                "筛里摇到叶缘泛红，青味转成花香，这一道最考手感。",
                "高温下锅，翻得快，把香气定在叶子里。",
                "趁热揉成条索，茶汁裹上叶面，冲出来才有味。",
                "炭火低温慢焙，焙一道退一道火，能存一年。",
            };
            string[] craftBodyEn =
            {
                "Around Qingming, pick one bud and two leaves. Wait for the dew to dry; never pick in rain.",
                "Spread on bamboo trays to catch the air until the leaf goes soft enough to shake.",
                "Shake in the tray until the leaf edges redden and the green smell turns to flowers. " +
                "This is the step that lives in the hands.",
                "Into a hot wok, turned fast, to fix the aroma in the leaf.",
                "Rolled while still hot into twisted strips, juice on the surface, so the infusion has body.",
                "Charcoal, low and slow, resting between firings. Tea keeps a year.",
            };

            for (int i = 0; i < 6; i++)
            {
                Build(museumRoot, $"TeaCraft_{i}", new Vector3(teaWest, PanelY, 26.5f + i * 2.6f),
                    Quaternion.LookRotation(new Vector3(-1f, 0f, 0f), Vector3.up),
                    Numeral(i + 1), craftTitle[i], craftTitleEn[i], craftBody[i], craftBodyEn[i]);
            }

            string[] roadTitle = { "茶 山", "茶 市", "茶 船", "茶 亭" };
            string[] roadTitleEn = { "Tea hills", "Tea market", "Tea ship", "Tea pavilion" };
            string[] roadBody =
            {
                "闽地茶山多在海拔五六百米，雾大、日照短，叶厚耐泡。",
                "茶庄收茶过秤，一季一价，看的是条索、香气和汤色。",
                "茶箱装船出海，下南洋多用锡罐，防潮也防串味。",
                "官道上的免费茶亭，施茶的人家积德，也积人客。",
            };
            string[] roadBodyEn =
            {
                "Fujian's tea hills sit at five or six hundred metres: heavy mist, short sun, " +
                "thick leaves that last many infusions.",
                "The tea house weighs what it buys; the price is set each season by twist, aroma and liquor colour.",
                "Crated and shipped. For the South Seas the leaf went into tin, against damp and borrowed smells.",
                "Free tea pavilions on the official road: the family that gave tea earned merit, and custom.",
            };

            for (int i = 0; i < 4; i++)
            {
                Build(museumRoot, $"TeaRoad_{i}", new Vector3(teaEast, PanelY, 28.6f + i * 3.1f),
                    Quaternion.LookRotation(new Vector3(1f, 0f, 0f), Vector3.up),
                    Numeral(i + 1), roadTitle[i], roadTitleEn[i], roadBody[i], roadBodyEn[i]);
            }

            // 厝厅：宽 16（东墙内皮 x=7.85），深 12（z 47..59），四角切 2.6。
            // 12/13 第三版：东墙中间开了通海厅的门洞（z 51.5..54.5），西墙让给
            // 沿墙通柜，剩下能挂的只有门洞两侧各 1.9 m——正好一块图版。
            // 原来第三块「木雕」取消：通柜里本身就摆着木雕小件，正文也写了。
            float houseEast = 8f - 0.15f - PanelT * 0.5f;

            string[] houseTitle = { "红 砖", "燕 尾 脊" };
            string[] houseTitleEn = { "Red brick", "Swallowtail ridge" };
            string[] houseBody =
            {
                "闽南红砖偏红带紫，砖缝用白灰勾，讲究的人家做“出砖入石”。",
                "正脊两端起翘如燕尾，脊上多剪粘人物花鸟，越富的人家越热闹。",
            };
            string[] houseBodyEn =
            {
                "Minnan brick runs red towards purple, joints struck in white lime. " +
                "Grander houses mix brick and stone in one wall.",
                "Both ends of the main ridge lift and split like a swallow's tail, dressed with " +
                "cut-and-paste figures and birds. The richer the house, the busier the ridge.",
            };
            float[] houseZ = { 50.55f, 55.45f };

            for (int i = 0; i < 2; i++)
            {
                Build(museumRoot, $"HouseCraft_{i}", new Vector3(houseEast, PanelY, houseZ[i]),
                    Quaternion.LookRotation(new Vector3(1f, 0f, 0f), Vector3.up),
                    Numeral(i + 1), houseTitle[i], houseTitleEn[i], houseBody[i], houseBodyEn[i]);
            }

            // 厝厅北墙：封掉北门之后剩下 16 m 白墙，正对南门进来那条中轴，
            // 是全场最大的一块空墙。照通柜那面壁画的样子做一幅 7.2 × 2.6 的红砖厝壁，
            // 图案走 ArtPlate 的 Mural（白灰底 + 三层山 + 云气 + 红砖金线边框）。
            BuildHouseMural(museumRoot);

            Debug.Log("[HallWallPanels] 墙面图版 12 块：茶厅工序 6 / 茶路 4 / 厝厅材料 2，另加厝厅西墙壁画 1 幅");
        }

        /// <summary>
        /// 厝厅西墙整幅壁画（12/13 与北墙通柜对调：北墙让给通柜，画来西墙）。
        /// 西墙两角有 2.6 m 的 45° 切角，净跨只剩 6.8 m，画从 7.2 收到 6.6。
        /// 木框 + ArtPlate Mural + 两盏洗墙灯。
        /// </summary>
        static void BuildHouseMural(Transform root)
        {
            const float w = 6.6f;
            const float h = 2.6f;
            const float bottom = 1.35f;
            // 西墙内皮 x=-7.85，画心厚 4.5 cm，凸出墙面 2.25 cm
            float x = -7.85f + 0.15f + 0.0225f;

            // 12/14 实机：这一幅原来走 ArtPlate 的 pattern 7（程序化的三层山）。
            // 6.6 × 2.6 的尺度上程序化图案只剩几条横向渐变，看着像一块褪色的遮阳布——
            // 与通柜上方那张长卷并排，一眼就看得出是占位图。
            // 换成 ImageGen 出的天井长卷（1536×605，正好 2.54:1）：白石天井、红砖墙、
            // 燕尾脊围合、廊下一对灯笼。贴图在 Art/Textures/Generated/Mural_Z3North.png，
            // 找不到才退回程序化版本。
            const string texPath = "Assets/_Project/Art/Textures/Generated/Mural_Z3North.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null)
            {
                AssetDatabase.ImportAsset(texPath);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }

            Shader shader = tex != null ? Shader.Find("Standard") : Shader.Find("ShanhaiBamin/ArtPlate");
            if (shader == null)
            {
                Debug.LogError("[HallWallPanels] 壁画的着色器都找不到，厝厅西墙壁画未生成");
                return;
            }

            var mat = new Material(shader) { name = "M_Mural_Z3North" };
            if (tex != null)
            {
                mat.SetTexture("_MainTex", tex);
                mat.SetFloat("_Glossiness", 0.02f);
                mat.SetFloat("_Metallic", 0f);
                mat.mainTextureScale = Vector2.one;
                mat.mainTextureOffset = Vector2.zero;
            }
            else
            {
                mat.SetFloat("_Pattern", 7f);
                mat.SetFloat("_Glossiness", 0.04f);
            }
            AssetDatabase.DeleteAsset("Assets/_Project/Materials/M_Mural_Z3North.mat");
            AssetDatabase.CreateAsset(mat, "Assets/_Project/Materials/M_Mural_Z3North.mat");
            Debug.Log($"[HallWallPanels] 西墙壁画材质：{(tex != null ? "贴图 Mural_Z3North.png" : "程序化 pattern 7")}");

            var wood = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_MuralFrame.mat");
            if (wood == null)
            {
                var sh = Shader.Find("ShanhaiBamin/Gallery") ?? Shader.Find("Standard");
                wood = new Material(sh) { name = "M_MuralFrame" };
                if (wood.HasProperty("_Color"))
                {
                    wood.SetColor("_Color", Palette.Hex("#4A3826"));
                }
                AssetDatabase.CreateAsset(wood, $"{MaterialDir}/M_MuralFrame.mat");
            }

            var go = new GameObject("HouseMural");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(x, bottom + h * 0.5f, 53f);
            var t = go.transform;

            // 画面立在 x 平面里：厚 4.5 cm 沿 x，宽 6.6 沿 z，可读面朝东（厅内）
            Box("Panel", Vector3.zero, new Vector3(0.045f, h, w), mat, t);

            const float fr = 0.08f;
            const float fx = 0.026f;   // 木框压在画芯前 3.5 mm
            Box("Frame_Top", new Vector3(fx, h * 0.5f + fr * 0.5f, 0f), new Vector3(0.03f, fr, w + fr * 2f), wood, t);
            Box("Frame_Bottom", new Vector3(fx, -h * 0.5f - fr * 0.5f, 0f), new Vector3(0.03f, fr, w + fr * 2f), wood, t);
            Box("Frame_S", new Vector3(fx, 0f, -w * 0.5f - fr * 0.5f), new Vector3(0.03f, h, fr), wood, t);
            Box("Frame_N", new Vector3(fx, 0f, w * 0.5f + fr * 0.5f), new Vector3(0.03f, h, fr), wood, t);

            for (int i = 0; i < 2; i++)
            {
                var pos = new Vector3(x + 0.55f, bottom + h + 0.6f, 53f + (i == 0 ? -1f : 1f) * w * 0.26f);
                var lamp = new GameObject($"HouseMural_Spot_{i}");
                lamp.transform.SetParent(root, false);
                lamp.transform.position = pos;
                lamp.transform.LookAt(new Vector3(x, bottom + h * 0.55f, pos.z));

                var li = lamp.AddComponent<Light>();
                li.type = LightType.Spot;
                li.range = 8f;
                li.spotAngle = 72f;
                li.intensity = 1.6f;
                li.color = new Color(1f, 0.94f, 0.84f);
                li.shadows = LightShadows.None;

                // 灯体挂着一根短杆，不然墙上凭空一片光
                Box("Lamp", new Vector3(pos.x, pos.y, pos.z), new Vector3(0.22f, 0.14f, 0.14f), wood, root);
            }
        }

        static string Numeral(int i)
        {
            // 用大写数字当底纹，不能用"一二三"——那三个字就是一横、两横、三横，
            // 放到 43 cm 的底纹尺寸上只剩几道细线，看着像版面上误留的横杠。
            string[] n = { "壹", "贰", "叁", "肆", "伍", "陆" };
            return i >= 1 && i <= 6 ? n[i - 1] : i.ToString();
        }

        static void Build(Transform root, string name, Vector3 pos, Quaternion rot,
            string index, string title, string titleEn, string body, string bodyEn)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            // 可读面在局部 -Z：+Z 朝墙
            go.transform.rotation = rot;
            var t = go.transform;

            Box("Board", Vector3.zero, new Vector3(PanelW, PanelH, PanelT), matPaper, t);

            const float f = 0.045f;
            float fx = -PanelT * 0.5f - 0.006f;
            Box("Frame_T", new Vector3(0f, PanelH * 0.5f + f * 0.5f, fx),
                new Vector3(PanelW + f * 2f, f, 0.022f), matFrame, t);
            Box("Frame_B", new Vector3(0f, -PanelH * 0.5f - f * 0.5f, fx),
                new Vector3(PanelW + f * 2f, f, 0.022f), matFrame, t);
            Box("Frame_L", new Vector3(-PanelW * 0.5f - f * 0.5f, 0f, fx),
                new Vector3(f, PanelH, 0.022f), matFrame, t);
            Box("Frame_R", new Vector3(PanelW * 0.5f + f * 0.5f, 0f, fx),
                new Vector3(f, PanelH, 0.022f), matFrame, t);

            var canvas = MakeCanvas(t, "Canvas", new Vector2(PanelW - 0.04f, PanelH - 0.04f),
                new Vector3(0f, 0f, -PanelT * 0.5f - 0.005f), Quaternion.identity);
            var ct = canvas.transform;

            // 图版底子很空：一段百来字的说明配一块 1 米见方的板，下面大半是留白。
            // 真实图版的解法是压一枚大字号编号当底纹——编号本身就是版面的一部分，
            // 观众远远看见"五"就知道走到第五道工序了，不必凑近读小字。
            var stampColor = Palette.Hex("#C9B48A");
            stampColor.a = 0.20f;
            // 430 在这个 0.92 m 宽、anchor 横跨 0.34~1.10 的框里会把数字顶出板外，
            // 底纹一旦压到木框上就露馅（能看出是"贴上去的字"而不是印在纸上）。
            // 300 号刚好收在 0.70 m 内，四周仍有板面露出来。
            var stamp = MakeText(ct, "Stamp", 300, stampColor, TextAnchor.MiddleCenter);
            var st = stamp.rectTransform;
            st.anchorMin = new Vector2(0.34f, 0.02f);
            st.anchorMax = new Vector2(1.10f, 0.62f);
            st.offsetMin = Vector2.zero;
            st.offsetMax = Vector2.zero;
            stamp.text = index;

            var head = MakeText(ct, "Title", 78, Palette.Hex("#2E2C28"), TextAnchor.MiddleLeft);
            var hr = head.rectTransform;
            hr.anchorMin = new Vector2(0f, 0.84f);
            hr.anchorMax = new Vector2(1f, 0.99f);
            hr.offsetMin = new Vector2(34f, 0f);
            hr.offsetMax = new Vector2(-30f, 0f);
            // 图版只有 0.92 m 宽，英文长标题（Swallowtail ridge）78 号要 0.66 m，
            // 顶到板边，降到 62 号给它留出两端的呼吸。
            LocalizedText.Attach(head, title, titleEn, 62, 1.0f, BothLayout.Stack, 0.62f, 2.0f);

            // 横线压在标题与正文之间（画布 0.92 × 1.01，anchor 0.815 ≈ y=0.32）
            Box("Rule", new Vector3(0f, 0.318f, -PanelT * 0.5f - 0.004f),
                new Vector3(PanelW - 0.12f, 0.003f, 0.002f), matFrame, t);

            var text = MakeText(ct, "Body", 52, Palette.Hex("#3E3A33"), TextAnchor.UpperLeft);
            text.lineSpacing = 1.85f;
            var tr = text.rectTransform;
            tr.anchorMin = new Vector2(0f, 0.30f);
            tr.anchorMax = new Vector2(1f, 0.79f);
            tr.offsetMin = new Vector2(34f, 0f);
            tr.offsetMax = new Vector2(-34f, -6f);
            // 图版正文只有两三行，双语叠起来也放得下，段落间空一行区分中文与英文。
            // 英文字形比中文矮，行距要比中文更松（1.85 → 2.0），否则三行挤成一片灰。
            LocalizedText.Attach(text, body, bodyEn, 42, 1.70f, BothLayout.Stack, 0.78f, 2.05f, true);
        }

        static void EnsureMaterials()
        {
            matPaper = LoadSimple("M_WallPanelPaper", Palette.Hex("#E8E0CC"), 0.04f);
            matFrame = LoadSimple("M_WallPanelFrame", Palette.Hex("#4A3826"), 0.18f);
            matInk = LoadSimple("M_WallPanelInk", Palette.Hex("#2E2C28"), 0.02f);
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
            canvas.sortingOrder = 5;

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
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }
    }
}
