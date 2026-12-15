using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 海厅东墙：蚵壳厝一面墙。
    ///
    /// 为什么换材质而不是再挂两块图版：厅里已有福船、手抄网、妈祖像、蟳埔女头饰，
    /// 讲的都是"讨海"，可墙面是整片白灰——展厅语言盖过了地方语言。
    /// 泉州蟳埔的蚵壳厝（壳是海船压舱带回来的，"千年砖，万年蚵"）与厅里的蟳埔头饰同一条故事线。
    ///
    /// 层次照实物：条石基脚 → 蚵壳墙 → 红砖格心窗 → 匾额与木对联，墙顶补梁枋、椽头、瓦檐，
    /// 三盏洗墙灯斜打——蚵壳没有斜光就是一片灰麻点。
    ///
    /// 东墙内皮 x=39.85、厅深 16（z 45..61）、四角切 4.2，可用直段只有 z 49.2..56.8。
    /// </summary>
    public static class HallSeaWall
    {
        const float WallX = 39.85f;
        const float ZMin = 49.3f;
        const float ZMax = 56.7f;
        const float SkirtTop = 0.34f;
        const float ShellTop = 4.05f;
        const string TexPath = "Assets/_Project/Art/Textures/Generated/Seamless_OysterWall.png";
        const string PlasterTexPath = "Assets/_Project/Art/Textures/Generated/Seamless_LimePlaster.png";
        const string BrickTexPath = "Assets/_Project/Art/Textures/Generated/Seamless_RedBrick.png";
        const string MatDir = "Assets/_Project/Materials";

        static Material matShell, matBrick, matStone, matWood, matGold, matDark, matTile, matBamboo, matRope, matWinDark, matPlaster, matSeal;

        public static void Build(Transform museumRoot)
        {
            EnsureMaterials();

            var root = new GameObject("SeaWall").transform;
            root.SetParent(museumRoot, false);

            float zc = (ZMin + ZMax) * 0.5f;
            float span = ZMax - ZMin;

            // 条石基脚
            Box(root, "ShellSkirt", new Vector3(WallX - 0.06f, SkirtTop * 0.5f, zc),
                new Vector3(0.12f, SkirtTop, span), matStone);

            // 蚵壳墙本体（平铺次数写在材质上：Standard 的 _MainTex_ST 走材质常量，
            // 用 MaterialPropertyBlock 逐物体改是不生效的，之前砖缝调了半天没反应就是这个坑）
            Box(root, "OysterPanel", new Vector3(WallX - 0.03f, (SkirtTop + ShellTop) * 0.5f, zc),
                new Vector3(0.06f, ShellTop - SkirtTop, span), matShell);

            // 壳墙顶的木压边条
            Box(root, "ShellCap", new Vector3(WallX - 0.07f, ShellTop, zc),
                new Vector3(0.16f, 0.10f, span), matWood);

            // 两扇红砖格心窗
            RedLatticeWindow(root, 50.40f);
            RedLatticeWindow(root, 55.60f);

            // 匾额 + 一对木对联
            BuildPlaque(root, zc);
            BuildCouplet(root, 51.55f, "一帆浮碧海", "A single sail on the emerald sea");
            BuildCouplet(root, 54.45f, "万壳叠沧桑", "A myriad shells piled through the ages");

            // 两端红砖壁柱：把蚵壳板收进墙体，不然两侧断面像贴上去的一块板
            Box(root, "PierL", new Vector3(WallX - 0.13f, 3.75f, ZMin + 0.02f),
                new Vector3(0.28f, 7.50f, 0.28f), matBrick);
            Box(root, "PierR", new Vector3(WallX - 0.13f, 3.75f, ZMax - 0.02f),
                new Vector3(0.28f, 7.50f, 0.28f), matBrick);

            // 柱础：砖柱落在石础上，不然红柱像直接插进地面
            Box(root, "PierBaseL", new Vector3(WallX - 0.15f, 0.13f, ZMin + 0.02f), new Vector3(0.36f, 0.26f, 0.36f), matStone);
            Box(root, "PierBaseR", new Vector3(WallX - 0.15f, 0.13f, ZMax - 0.02f), new Vector3(0.36f, 0.26f, 0.36f), matStone);

            // 渔具
            BuildFishingGear(root);

            // 东墙挂件：梁上大渔网（带浮子）、竹鱼篓、挂缆、窗下竹簸箕
            HallSeaDecor.BuildEastHangings(root);

            // 梁枋 + 椽头 + 瓦檐：墙顶收边
            Box(root, "WallBeam", new Vector3(WallX - 0.14f, 4.20f, zc),
                new Vector3(0.38f, 0.30f, span + 0.4f), matWood);
            BuildWallWashers(root, zc, span);
            BuildUpperWashers(root, zc, span);

            // 整面墙都换材质：蚵壳墙只到梁下，梁上和白灰斜角墙原来是没有贴图的纯色墙，
            // 远看就是一大片灰。这里给东墙梁上、以及东墙两端两块 45° 斜墙各贴一层"墙衣"，
            // 斜墙照样分两段：梁下蚵壳、梁上白灰，跟正墙接得上。
            BuildWallSkins(root);

            Debug.Log("[HallSeaWall] 海厅东墙：蚵壳墙 + 格心窗 + 匾额对联 + 渔具 + 梁枋 + 斜墙/梁上墙衣 + 洗墙灯");
        }

        static void RedLatticeWindow(Transform parent, float z)
        {
            const float y = 1.80f, w = 1.05f, h = 1.22f;

            // 内凹暗底（最深，x 最大）
            Box(parent, $"WinDark_{z:F1}", new Vector3(WallX - 0.045f, y, z),
                new Vector3(0.03f, h - 0.14f, w - 0.14f), matWinDark);

            // 红砖窗套：四条砖边，中间镂空，格心才看得见
            const float t = 0.13f;   // 砖边宽
            Box(parent, $"WinFrameT_{z:F1}", new Vector3(WallX - 0.085f, y + h * 0.5f - t * 0.5f, z),
                new Vector3(0.06f, t, w), matBrick);
            Box(parent, $"WinFrameB_{z:F1}", new Vector3(WallX - 0.085f, y - h * 0.5f + t * 0.5f, z),
                new Vector3(0.06f, t, w), matBrick);
            Box(parent, $"WinFrameL_{z:F1}", new Vector3(WallX - 0.085f, y, z - w * 0.5f + t * 0.5f),
                new Vector3(0.06f, h - t * 2f, t), matBrick);
            Box(parent, $"WinFrameR_{z:F1}", new Vector3(WallX - 0.085f, y, z + w * 0.5f - t * 0.5f),
                new Vector3(0.06f, h - t * 2f, t), matBrick);

            // 格心：3 竖 3 横，比窗套退 4 cm、比暗底凸 3 cm
            float iw = w - t * 2f, ih = h - t * 2f;
            for (int i = 1; i <= 2; i++)
            {
                float off = -iw * 0.5f + i * iw / 3f;
                Box(parent, $"WinV_{z:F1}_{i}", new Vector3(WallX - 0.062f, y, z + off),
                    new Vector3(0.035f, ih, 0.045f), matBrick);
            }
            for (int i = 1; i <= 2; i++)
            {
                float off = -ih * 0.5f + i * ih / 3f;
                Box(parent, $"WinH_{z:F1}_{i}", new Vector3(WallX - 0.062f, y + off, z),
                    new Vector3(0.035f, 0.045f, iw), matBrick);
            }
        }

        static void BuildPlaque(Transform parent, float zc)
        {
            // 匾体本身是缩放过的，边框与文字挂在同位置的空节点下，按真实米数摆，不能被匾的 scale 带跑
            var group = new GameObject("Plaque").transform;
            group.SetParent(parent, false);
            group.position = new Vector3(WallX - 0.10f, 2.92f, zc);

            Box(group, "PlaqueBody", Vector3.zero, new Vector3(0.10f, 0.56f, 2.20f), matDark);

            // 匾框：外沿一圈金线
            Box(group, "PlaqueEdgeT", new Vector3(-0.05f, 0.29f, 0f), new Vector3(0.03f, 0.04f, 2.26f), matGold);
            Box(group, "PlaqueEdgeB", new Vector3(-0.05f, -0.29f, 0f), new Vector3(0.03f, 0.04f, 2.26f), matGold);
            Box(group, "PlaqueEdgeL", new Vector3(-0.05f, 0f, -1.12f), new Vector3(0.03f, 0.62f, 0.04f), matGold);
            Box(group, "PlaqueEdgeR", new Vector3(-0.05f, 0f, 1.12f), new Vector3(0.03f, 0.62f, 0.04f), matGold);

            // 内圈细金线：离匾边再收一道，黑底不至于空
            Box(group, "PlaqueLineT", new Vector3(-0.058f, 0.225f, 0f), new Vector3(0.012f, 0.012f, 2.04f), matGold);
            Box(group, "PlaqueLineB", new Vector3(-0.058f, -0.225f, 0f), new Vector3(0.012f, 0.012f, 2.04f), matGold);
            Box(group, "PlaqueLineL", new Vector3(-0.058f, 0f, -1.02f), new Vector3(0.012f, 0.462f, 0.012f), matGold);
            Box(group, "PlaqueLineR", new Vector3(-0.058f, 0f, 1.02f), new Vector3(0.012f, 0.462f, 0.012f), matGold);

            // 引首章、压角章
            Box(group, "SealA", new Vector3(-0.060f, -0.12f, -0.90f), new Vector3(0.014f, 0.115f, 0.115f), matSeal);
            Box(group, "SealB", new Vector3(-0.060f, -0.12f, 0.90f), new Vector3(0.014f, 0.115f, 0.115f), matSeal);

            WallText(group, "PlaqueText", "海不扬波",
                new Vector3(-0.064f, 0.075f, 0f), 1.72f, 0.30f, 175,
                new Color(0.94f, 0.86f, 0.60f), 1f);
            WallText(group, "PlaqueTextEn", "CALM SEAS, FAIR WINDS",
                new Vector3(-0.064f, -0.145f, 0f), 1.72f, 0.08f, 52,
                new Color(0.82f, 0.74f, 0.52f), 1f);
        }

        static void BuildCouplet(Transform parent, float z, string text, string en)
        {
            var group = new GameObject($"Couplet_{z:F1}").transform;
            group.SetParent(parent, false);
            group.position = new Vector3(WallX - 0.09f, 2.40f, z);

            Box(group, "CoupletBody", Vector3.zero, new Vector3(0.06f, 1.16f, 0.30f), matDark);
            Box(group, "CoupletEdgeL", new Vector3(-0.035f, 0f, -0.16f), new Vector3(0.02f, 1.20f, 0.02f), matGold);
            Box(group, "CoupletEdgeR", new Vector3(-0.035f, 0f, 0.16f), new Vector3(0.02f, 1.20f, 0.02f), matGold);

            // 竖排：一个字一行
            var vertical = string.Join("\n", text.ToCharArray());
            WallText(group, "CoupletText", vertical,
                new Vector3(-0.042f, 0.02f, 0f), 0.26f, 1.00f, 84,
                new Color(0.94f, 0.86f, 0.60f), 0.86f);
            // 联尾小红章
            Box(group, "CoupletSeal", new Vector3(-0.036f, -0.50f, 0f), new Vector3(0.014f, 0.07f, 0.07f), matSeal);

            // 联下英文小牌：黑底金边，与匾额同一气
            var cap = new GameObject($"CoupletEn_{z:F1}").transform;
            cap.SetParent(parent, false);
            cap.position = new Vector3(WallX - 0.085f, 1.64f, z);
            Box(cap, "CapBody", Vector3.zero, new Vector3(0.035f, 0.16f, 0.98f), matDark);
            Box(cap, "CapEdgeT", new Vector3(-0.02f, 0.085f, 0f), new Vector3(0.012f, 0.012f, 1.0f), matGold);
            Box(cap, "CapEdgeB", new Vector3(-0.02f, -0.085f, 0f), new Vector3(0.012f, 0.012f, 1.0f), matGold);
            WallText(cap, "CapText", en, new Vector3(-0.024f, 0f, 0f), 0.92f, 0.11f, 34,
                new Color(0.86f, 0.78f, 0.56f), 1f);
        }

        static void BuildFishingGear(Transform parent)
        {
            // 竹篙：斜靠墙面
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "BambooPole";
            pole.transform.SetParent(parent, false);
            pole.transform.position = new Vector3(WallX - 0.30f, 1.60f, 56.40f);
            pole.transform.rotation = Quaternion.Euler(0f, 0f, 7f);
            pole.transform.localScale = new Vector3(0.045f, 1.40f, 0.045f);
            pole.GetComponent<Renderer>().sharedMaterial = matBamboo;

            // 缆绳盘：三个环叠在墙脚
            for (int i = 0; i < 3; i++)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = $"Coil_{i}";
                ring.transform.SetParent(parent, false);
                ring.transform.position = new Vector3(WallX - 0.42f, 0.03f + i * 0.055f, 56.05f);
                ring.transform.localScale = new Vector3(0.72f, 0.018f, 0.72f);
                ring.GetComponent<Renderer>().sharedMaterial = matRope;
                Object.DestroyImmediate(ring.GetComponent<Collider>());
            }
        }

static void BuildWallSkins(Transform parent)
        {
            const float cx = 30f, cz = 53f;          // 海厅中心（与 RoomDef 一致）
            const float halfW = 10f, halfD = 8f;     // 20×16
            const float cut = 4.2f;
            const float H = 7.5f;
            float chord = cut * Mathf.Sqrt(2f) + 0.1f;
            float span = ZMax - ZMin;

            // 梁上那段也是壳墙，不做白灰。
            // 理由：这面墙是厅里唯一的"地方材质"，梁上留一段白灰就等于把墙重新切成
            // 一块板；而且 7.5 m 的厅，壳墙只到 4 m 看着像被人为锯断。
            // 这块是一层 4 cm 的薄壳面，四边都被梁、壁柱和两块斜墙挡住，看不到断面。
            var upper = Box(parent, "OysterUpper", Vector3.zero, Vector3.zero, matShell);
            upper.transform.position = new Vector3(WallX - 0.02f, (ShellTop + H) * 0.5f, cz);
            upper.transform.localScale = new Vector3(0.04f, H - ShellTop, span);

            // 东墙两端的两块 45° 斜墙（sz = ±1）。
            // 斜墙斜了 45°，SceneBuilder 那套按世界坐标画砖缝的墙材质在上面接不上，
            // 所以整块是纯色——远看就是两面白板。这里按厅里其余墙的分段补上：
            // 下段红砖墙裙（1.55 m，跟厅里砖裙同高），上段白灰，接缝落在腰线上。
            const float skirtH = 1.55f;
            var lime = LoadOrCreateTinted("M_SeaCutLime", PlasterTexPath, new Color(0.83f, 0.80f, 0.74f),
                (chord - 0.1f) / 2.4f, (H - skirtH) / 2.4f);
            var brick = LoadOrCreateTinted("M_SeaCutBrick", BrickTexPath, Color.white,
                (chord - 0.1f) / 1.0f, skirtH / 1.0f);

            for (int k = 0; k < 2; k++)
            {
                float sz = k == 0 ? 1f : -1f;
                var mid = new Vector3(cx + (halfW - cut * 0.5f), 0f, cz + sz * (halfD - cut * 0.5f));
                var normal = new Vector3(-1f, 0f, -sz).normalized;
                var rot = Quaternion.LookRotation(normal);
                var face = mid + normal * 0.16f;

                var skirt = Box(parent, $"CutBrick_{k}", Vector3.zero, Vector3.zero, brick);
                skirt.transform.position = face + new Vector3(0f, skirtH * 0.5f, 0f);
                skirt.transform.rotation = rot;
                skirt.transform.localScale = new Vector3(chord - 0.1f, skirtH, 0.04f);

                var limeSkin = Box(parent, $"CutLime_{k}", Vector3.zero, Vector3.zero, lime);
                limeSkin.transform.position = face + new Vector3(0f, (skirtH + H) * 0.5f, 0f);
                limeSkin.transform.rotation = rot;
                limeSkin.transform.localScale = new Vector3(chord - 0.1f, H - skirtH, 0.04f);
            }
        }

        static Material LoadOrCreateTinted(string name, string texPath, Color tint, float tilesX, float tilesY)
        {
            string path = $"{MatDir}/{name}.mat";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard")) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }

            if (tex != null)
            {
                mat.SetTexture("_MainTex", tex);
            }
            else
            {
                Debug.LogWarning($"[HallSeaWall] 找不到贴图 {texPath}");
            }

            mat.mainTextureScale = new Vector2(tilesX, tilesY);
            mat.color = tint;
            mat.SetFloat("_Glossiness", 0.03f);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>梁上蚵壳墙的洗墙灯：从檐下斜打，把大渔网、鱼篓、挂缆照亮。</summary>
        static void BuildUpperWashers(Transform parent, float zc, float span)
        {
            for (int i = 0; i < 3; i++)
            {
                float z = zc - span * 0.31f + i * span * 0.31f;
                var go = new GameObject($"UpperWasher_{i}");
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(WallX - 0.95f, 7.10f, z);
                go.transform.LookAt(new Vector3(WallX - 0.02f, 5.45f, z));

                var light = go.AddComponent<Light>();
                light.type = LightType.Spot;
                light.spotAngle = 82f;
                light.innerSpotAngle = 48f;
                light.range = 5.2f;
                light.intensity = 1.25f;
                light.color = new Color(1f, 0.94f, 0.84f);
                light.shadows = LightShadows.None;
            }
        }
        static void BuildWallWashers(Transform parent, float zc, float span)
        {
            for (int i = 0; i < 3; i++)
            {
                float z = zc - span * 0.31f + i * span * 0.31f;
                var go = new GameObject($"WallWasher_{i}");
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(WallX - 0.60f, 4.15f, z);
                // 直接朝墙面中下段：蚵壳的壳面朝下叠压，正打只剩一片灰
                go.transform.LookAt(new Vector3(WallX - 0.02f, 1.30f, z));

                var light = go.AddComponent<Light>();
                light.type = LightType.Spot;
                light.spotAngle = 70f;
                light.innerSpotAngle = 40f;
                light.range = 6.0f;
                light.intensity = 1.7f;
                light.color = new Color(1f, 0.94f, 0.84f);
                light.shadows = LightShadows.None;
            }
        }

        /// <summary>墙面文字：世界空间画布 + 旧版 Text，字体走 UiFont（与铭牌同一份）。</summary>
        static void WallText(Transform parent, string name, string content, Vector3 localPos,
            float widthMeters, float heightMeters, int fontSize, Color color, float lineSpacing)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            // 可读面朝厅内（-X）：绕 Y 转 -90°，+Z 转到 -X
            go.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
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

            var t = textGo.AddComponent<Text>();
            t.font = UiFont.Resolve(fontSize);
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.lineSpacing = lineSpacing;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.text = content;
            // 画布绕 Y 转 -90° 后面朝厅内，但文字会被镜像；X 轴再翻一次才正读
            tr.localScale = new Vector3(-1f, 1f, 1f);
        }

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void EnsureMaterials()
        {
            if (matShell != null)
            {
                return;
            }

            matShell = LoadOrCreateTextured("M_SeaShellWall", TexPath);
            // 壳墙约 2.8 m 一个循环（单只壳 11 cm 左右）；Standard 的平铺必须写在材质上
            matShell.mainTextureScale = new Vector2(2.6f, 1.35f);
            EditorUtility.SetDirty(matShell);
            matPlaster = LoadOrCreateTextured("M_SeaLimePlaster", PlasterTexPath);
            matPlaster.mainTextureScale = new Vector2(3.2f, 2.2f);
            EditorUtility.SetDirty(matPlaster);
            matBrick = LoadOrCreateColor("M_SeaBrick", new Color(0.48f, 0.26f, 0.21f), 0.05f);
            matStone = LoadOrCreateColor("M_SeaStone", new Color(0.62f, 0.60f, 0.55f), 0.12f);
            matWood = LoadOrCreateColor("M_SeaWood", new Color(0.36f, 0.25f, 0.17f), 0.10f);
            matGold = LoadOrCreateColor("M_SeaGold", new Color(0.66f, 0.49f, 0.22f), 0.60f);
            matDark = LoadOrCreateColor("M_SeaDark", new Color(0.14f, 0.11f, 0.09f), 0.15f);
            matWinDark = LoadOrCreateColor("M_SeaWinDark", new Color(0.20f, 0.17f, 0.14f), 0.05f);
            matRope = LoadOrCreateColor("M_SeaRope", new Color(0.34f, 0.30f, 0.24f), 0.04f);
            matBamboo = LoadOrCreateColor("M_SeaBamboo", new Color(0.64f, 0.53f, 0.33f), 0.08f);
            matTile = LoadOrCreateColor("M_SeaTile", new Color(0.38f, 0.37f, 0.35f), 0.10f);
            matSeal = LoadOrCreateColor("M_SeaSealRed", new Color(0.58f, 0.11f, 0.09f), 0.10f);
        }

        static Material LoadOrCreateTextured(string name, string texPath)
        {
            string path = $"{MatDir}/{name}.mat";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard")) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }

            if (tex != null)
            {
                mat.SetTexture("_MainTex", tex);
                mat.color = Color.white;
                mat.SetFloat("_Glossiness", 0.03f);
                mat.SetFloat("_Metallic", 0f);
            }
            else
            {
                Debug.LogWarning($"[HallSeaWall] 找不到贴图 {texPath}，蚵壳墙会是一块灰");
                mat.color = new Color(0.80f, 0.78f, 0.74f);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material LoadOrCreateColor(string name, Color color, float gloss)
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
