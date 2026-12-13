using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.Core;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 尾厅：海厅西北斜角墙上的结语墙。
    ///
    /// 原来动线止于海面开口——观众看完海一转身，身后什么都没有，只能原路走回门厅，
    /// 78 米的路退回去，展览没有"收住"。规范里中小馆用「序厅—主展区—尾厅」三幕，
    /// 序厅管进场，尾厅管收束（结语 + 留言 + 出口指向）。
    ///
    /// 为什么不新起一间房：海厅北面整面敞开对着海，再加墙就把海挡了；
    /// 而西北那面 4.2 m 的切角斜墙本来就空着，位置正在"看完海转身"的视线里，
    /// 把它做成结语墙，等于让整个展览以海为背景收尾。
    ///
    /// 三件东西：结语墙（大字 + 一段话 + 出口指向）、留言台（簿 + 笔）、望海凳。
    /// 都贴着斜墙摆 1.5 m 的进深，不占中轴，福船照样绕得过去。
    /// </summary>
    public static class HallFinale
    {
        const string MaterialDir = "Assets/_Project/Materials";

        // 海厅：宽 20（西墙内皮 x=-9.85）、深 16（z 63..79）、四角切 4.2。
        // 西北斜墙从 (-10,74.8) 到 (-5.8,79)，中点 (-7.9,76.9)，
        // 墙面法线朝厅内 = (0.707, 0, -0.707)。墙厚 0.3，内皮在中点前 0.15。
        static readonly Vector3 WallMid = new Vector3(-7.9f, 0f, 76.9f);
        static readonly Vector3 FaceDir = new Vector3(0.7071068f, 0f, -0.7071068f);

        const float PanelW = 4.4f;
        const float PanelH = 2.5f;
        const float PanelY = 1.55f;
        const float PanelT = 0.06f;

        static Material matPanel;
        static Material matFrame;
        static Material matStone;
        static Material matDesk;
        static Material matPaper;

        public static void BuildAll(Transform museumRoot)
        {
            EnsureMaterials();

            // 结语墙中心：沿法线让出"墙内皮 0.15 + 板厚一半"，背面贴住墙面
            Vector3 center = WallMid + FaceDir * (0.15f + PanelT * 0.5f) + Vector3.up * PanelY;

            BuildPanel(museumRoot, center);

            // 留言台与望海凳都摆开，别压在结语文字上：
            // 台在牌南端外 1.5 m（有人写东西不挡别人看牌），凳正对海面开口。
            BuildDesk(museumRoot, new Vector3(-5.75f, 0f, 76.1f),
                new Vector3(0.83f, 0f, -0.55f));
            BuildBench(museumRoot, new Vector3(-3.55f, 0f, 76.2f),
                new Vector3(-0.12f, 0f, 1f));
        }

        // ---------- 结语墙 ----------

        static void BuildPanel(Transform root, Vector3 center)
        {
            var go = new GameObject("FinalePanel");
            go.transform.SetParent(root, false);
            go.transform.position = center;
            // 画布可读面在局部 -Z，所以 +Z 要背对厅内
            go.transform.rotation = Quaternion.LookRotation(-FaceDir, Vector3.up);
            var t = go.transform;

            Box("Board", Vector3.zero, new Vector3(PanelW, PanelH, PanelT), matPanel, t, false);

            // 木框：四边各一根，压在板面上
            const float f = 0.09f;
            float fx = -PanelT * 0.5f - 0.012f;
            Box("Frame_T", new Vector3(0f, PanelH * 0.5f + f * 0.5f, fx),
                new Vector3(PanelW + f * 2f, f, 0.03f), matFrame, t, false);
            Box("Frame_B", new Vector3(0f, -PanelH * 0.5f - f * 0.5f, fx),
                new Vector3(PanelW + f * 2f, f, 0.03f), matFrame, t, false);
            Box("Frame_L", new Vector3(-PanelW * 0.5f - f * 0.5f, 0f, fx),
                new Vector3(f, PanelH, 0.03f), matFrame, t, false);
            Box("Frame_R", new Vector3(PanelW * 0.5f + f * 0.5f, 0f, fx),
                new Vector3(f, PanelH, 0.03f), matFrame, t, false);

            // 画布挂在根节点（Board 是非均匀缩放，挂进去会被再乘一次）
            var canvas = MakeCanvas(t, "FinaleCanvas", new Vector2(PanelW - 0.1f, PanelH - 0.1f),
                new Vector3(0f, 0f, -PanelT * 0.5f - 0.006f), Quaternion.identity);
            var ct = canvas.transform;

            var label = MakeText(ct, "Label", 104, Palette.Hex("#C9B48A"), TextAnchor.UpperLeft);
            var lr = label.rectTransform;
            lr.anchorMin = new Vector2(0f, 0.875f);
            lr.anchorMax = new Vector2(1f, 1f);
            lr.offsetMin = new Vector2(90f, 0f);
            lr.offsetMax = new Vector2(-70f, -8f);
            label.text = "结 语　·　尾厅 望海";

            // 两句大字分成两个 Text，不用 \n：
            // 工程里的中文字体是静态图集，行高不随 fontSize 放大，
            // 300 号字挤在同一段里两行会压到一起（第一版就是这样重叠的）。
            var big1 = MakeText(ct, "Big1", 300, Palette.Hex("#EDE6D6"), TextAnchor.MiddleLeft);
            var b1 = big1.rectTransform;
            b1.anchorMin = new Vector2(0f, 0.715f);
            b1.anchorMax = new Vector2(1f, 0.868f);
            b1.offsetMin = new Vector2(88f, 0f);
            b1.offsetMax = new Vector2(-60f, 0f);
            big1.text = "山不够吃，就下海";

            var big2 = MakeText(ct, "Big2", 300, Palette.Hex("#EDE6D6"), TextAnchor.MiddleLeft);
            var b2 = big2.rectTransform;
            b2.anchorMin = new Vector2(0f, 0.565f);
            b2.anchorMax = new Vector2(1f, 0.712f);
            b2.offsetMin = new Vector2(88f, 0f);
            b2.offsetMax = new Vector2(-60f, 0f);
            big2.text = "船走再远，也认这个门";

            // 分隔线：画布高 2.4（±1.2），anchor 0.542 ≈ y=0.10
            Box("Rule", new Vector3(0f, 0.10f, -PanelT * 0.5f - 0.008f),
                new Vector3(PanelW - 0.3f, 0.004f, 0.002f), matFrame, t, false);

            // 正文三句各占一个 Text，理由同上：字体行高不随字号走，多行挤在一段里会叠
            string[] lines =
            {
                "四个厅走完，闽南人的日子大概就这两句：",
                "山里的土楼把人聚住，海边的船把人送出去。",
                "过番的人从南洋寄回一封信、一笔银，信上第一句多半是平安。",
            };

            for (int i = 0; i < lines.Length; i++)
            {
                var line = MakeText(ct, $"Body{i}", 112, Palette.Hex("#DDD5C4"), TextAnchor.MiddleLeft);
                var rr = line.rectTransform;
                float top = 0.490f - i * 0.095f;
                rr.anchorMin = new Vector2(0f, top - 0.095f);
                rr.anchorMax = new Vector2(1f, top);
                rr.offsetMin = new Vector2(88f, 0f);
                rr.offsetMax = new Vector2(-72f, 0f);
                line.text = lines[i];
            }

            var foot = MakeText(ct, "Foot", 90, Palette.Hex("#A79E8C"), TextAnchor.LowerLeft);
            var fr = foot.rectTransform;
            fr.anchorMin = new Vector2(0f, 0f);
            fr.anchorMax = new Vector2(1f, 0.165f);
            fr.offsetMin = new Vector2(88f, 12f);
            fr.offsetMax = new Vector2(-72f, 0f);
            foot.text = "出口沿原路回门厅　·　路上还有没看完的展台";

            // 洗墙灯：两盏从下往上洗，不装在天花——斜墙 7.5 m 高，
            // 顶上的灯打下来会在牌面中间留下一条硬边阴影。
            for (int i = -1; i <= 1; i += 2)
            {
                var pos = center + new Vector3(-FaceDir.z, 0f, FaceDir.x) * (i * 1.35f)
                          - FaceDir * 1.9f + Vector3.up * 0.35f;
                var target = center + new Vector3(-FaceDir.z, 0f, FaceDir.x) * (i * 1.1f);

                var lamp = new GameObject($"Finale_Wash_{i}");
                lamp.transform.SetParent(root, false);
                lamp.transform.position = pos;
                lamp.transform.rotation = Quaternion.LookRotation((target - pos).normalized, Vector3.up);

                var li = lamp.AddComponent<Light>();
                li.type = LightType.Spot;
                li.range = 5.2f;
                li.spotAngle = 78f;
                li.intensity = 1.5f;
                li.color = new Color(1f, 0.93f, 0.82f);
                li.shadows = LightShadows.None;

                // 灯体本身露出来（落地小射灯），不然地上凭空有光
                Box("Body", new Vector3(0f, 0f, 0f), new Vector3(0.10f, 0.10f, 0.14f), matStone, lamp.transform, false);
            }
        }

        // ---------- 留言台 ----------

        static void BuildDesk(Transform root, Vector3 pos, Vector3 face)
        {
            var go = new GameObject("FinaleDesk");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            // +Z 背对厅内：桌面上的牌子与画布可读面都在局部 -Z
            go.transform.rotation = Quaternion.LookRotation(-face.normalized, Vector3.up);
            var t = go.transform;

            // 桌面 1.3 × 0.46，高 0.76（站着手能搭上去）
            Box("Top", new Vector3(0f, 0.745f, 0f), new Vector3(1.30f, 0.03f, 0.46f), matDesk, t, true);
            Box("Skirt", new Vector3(0f, 0.60f, 0f), new Vector3(1.16f, 0.26f, 0.38f), matDesk, t, true);
            for (int i = -1; i <= 1; i += 2)
            {
                Box("Leg", new Vector3(i * 0.52f, 0.30f, 0f), new Vector3(0.06f, 0.60f, 0.36f), matDesk, t, true);
            }

            // 留言簿：摊开的一本，压在台面中间
            Box("Book", new Vector3(-0.12f, 0.775f, 0.04f), new Vector3(0.34f, 0.022f, 0.24f), matPaper, t, false);
            Box("BookSpine", new Vector3(-0.12f, 0.769f, 0.04f), new Vector3(0.02f, 0.010f, 0.24f), matStone, t, false);

            // 笔筒 + 一支斜插的笔
            var cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cup.name = "PenCup";
            cup.transform.SetParent(t, false);
            cup.transform.localPosition = new Vector3(0.30f, 0.825f, 0.02f);
            cup.transform.localScale = new Vector3(0.055f, 0.05f, 0.055f);
            cup.GetComponent<MeshRenderer>().sharedMaterial = matDesk;
            Object.DestroyImmediate(cup.GetComponent<Collider>());

            var pen = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pen.name = "Pen";
            pen.transform.SetParent(t, false);
            pen.transform.localPosition = new Vector3(0.315f, 0.885f, 0.015f);
            pen.transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
            pen.transform.localScale = new Vector3(0.014f, 0.11f, 0.014f);
            pen.GetComponent<MeshRenderer>().sharedMaterial = matStone;
            Object.DestroyImmediate(pen.GetComponent<Collider>());

            // 台前一块 30 cm 高的铜牌：写"留言"两个字，站远了也看得见这是干什么的
            Box("Sign", new Vector3(0.02f, 0.79f, -0.24f), new Vector3(0.30f, 0.09f, 0.012f), matFrame, t, false);
            var canvas = MakeCanvas(t, "DeskSign", new Vector2(0.28f, 0.07f),
                new Vector3(0.02f, 0.79f, -0.248f), Quaternion.identity);
            var txt = MakeText(canvas.transform, "Txt", 60, Palette.Hex("#2A2723"), TextAnchor.MiddleCenter);
            var r = txt.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            txt.text = "留　言";
        }

        // ---------- 望海凳 ----------

        static void BuildBench(Transform root, Vector3 pos, Vector3 face)
        {
            var go = new GameObject("FinaleBench");
            go.transform.SetParent(root, false);
            // 正对海面开口，坐下抬头就是海
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(face.normalized, Vector3.up);
            var t = go.transform;

            Box("Seat", new Vector3(0f, 0.42f, 0f), new Vector3(1.90f, 0.08f, 0.44f), matDesk, t, true);
            for (int i = -1; i <= 1; i += 2)
            {
                Box("Leg", new Vector3(i * 0.78f, 0.19f, 0f), new Vector3(0.09f, 0.38f, 0.38f), matStone, t, true);
            }
            // 靠背在 -Z 一侧略后仰（+Z 是坐着的朝向）
            Box("Back", new Vector3(0f, 0.66f, -0.23f), new Vector3(1.90f, 0.30f, 0.06f), matDesk, t, true)
                .transform.localRotation = Quaternion.Euler(-9f, 0f, 0f);
        }

        // ---------- 通用 ----------

        static void EnsureMaterials()
        {
            matPanel = LoadSimple("M_FinalePanel", Palette.Hex("#2A2723"), 0.03f);
            matFrame = LoadSimple("M_FinaleFrame", Palette.Hex("#8A6A3C"), 0.35f);
            matStone = LoadSimple("M_FinaleStone", Palette.Hex("#6F6A60"), 0.10f);
            matDesk = LoadSimple("M_FinaleDesk", Palette.Hex("#4A3A2A"), 0.22f);
            matPaper = LoadSimple("M_FinalePaper", Palette.Hex("#EFE8D8"), 0.05f);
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

        static GameObject Box(string name, Vector3 localPosition, Vector3 size, Material mat,
            Transform parent, bool collide)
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

            if (!collide)
            {
                var col = go.GetComponent<Collider>();
                if (col != null)
                {
                    Object.DestroyImmediate(col);
                }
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
            canvas.sortingOrder = 7;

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
