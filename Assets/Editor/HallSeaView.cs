using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 海厅北侧观海廊：把原来 11.6 × 7.5 m 的整面空口收成三开间石构渡口。
    /// 两墩 + 两柱 + 条石过梁 + 红砖墙额 + 青瓦小檐 + 条石矮栏，
    /// 既保留「向海而生」的敞开视线（栏高 0.58 m，不挡 1.6 m 视线的海平线），
    /// 又给厅的北端一个真实可读的建筑收口。
    /// </summary>
    public static class HallSeaView
    {
        const float CX = 30f;
        const float OpenL = 24.2f;
        const float OpenR = 35.8f;
        const float WallFrontZ = 60.46f;
        const float BeamBottom = 5.04f;
        const float BeamTop = 5.46f;
        const float CeilY = 7.48f;

        static Material matStone, matStoneLight, matBrickTex, matOysterTex, matWood, matWoodDark, matTile, matTileDark, matGold, matDark;

        public static void Build(Transform seaRoot)
        {
            EnsureMaterials();

            var root = new GameObject("SeaPortal").transform;
            root.SetParent(seaRoot, false);

            BuildSidePiers(root);
            BuildColumns(root);
            BuildLintelAndSpandrel(root);
            BuildParapet(root);
            BuildEave(root);
            BuildPlaque(root);
            BuildLights(root);

            Debug.Log("[HallSeaView] 海厅观海口：双墩 + 双石柱三开间 + 条石过梁 + 红砖墙额 + 青瓦檐 + 条石矮栏 + 「观海」匾 + 檐下/海面补光");
        }

        static void BuildSidePiers(Transform root)
        {
            float[] xs = { 24.8f, 35.2f };
            for (int i = 0; i < xs.Length; i++)
            {
                float x = xs[i];
                string side = i == 0 ? "W" : "E";

                // 条石墩脚
                Box(root, $"PierBase_{side}", new Vector3(x, 0.275f, 60.78f),
                    new Vector3(1.26f, 0.55f, 0.64f), matStoneLight);
                // 蚵壳墩身
                Box(root, $"PierShell_{side}", new Vector3(x, (0.55f + 4.92f) * 0.5f, 60.74f),
                    new Vector3(1.20f, 4.37f, 0.56f), matOysterTex);
                // 墩顶石帽
                Box(root, $"PierCap_{side}", new Vector3(x, 4.98f, 60.75f),
                    new Vector3(1.28f, 0.12f, 0.62f), matStoneLight);
            }
        }

        static void BuildColumns(Transform root)
        {
            float[] xs = { 27.72f, 32.28f };
            for (int i = 0; i < xs.Length; i++)
            {
                float x = xs[i];
                string side = i == 0 ? "W" : "E";

                Box(root, $"ColumnBase_{side}", new Vector3(x, 0.13f, 60.66f),
                    new Vector3(0.52f, 0.26f, 0.50f), matStoneLight);
                Box(root, $"ColumnShaft_{side}", new Vector3(x, 2.55f, 60.66f),
                    new Vector3(0.36f, 4.58f, 0.40f), matStone);
                Box(root, $"ColumnCap_{side}", new Vector3(x, 4.94f, 60.66f),
                    new Vector3(0.50f, 0.20f, 0.52f), matStoneLight);
                // 柱顶雀替：两小段石托，给梁柱交接一点层次
                Box(root, $"ColumnBracketL_{side}", new Vector3(x - 0.27f, 4.92f, 60.64f),
                    new Vector3(0.20f, 0.16f, 0.30f), matStone);
                Box(root, $"ColumnBracketR_{side}", new Vector3(x + 0.27f, 4.92f, 60.64f),
                    new Vector3(0.20f, 0.16f, 0.30f), matStone);
            }
        }

        static void BuildLintelAndSpandrel(Transform root)
        {
            // 条石过梁：横跨三开间，压在两墩两柱之上
            Box(root, "LintelStone", new Vector3(CX, (BeamBottom + BeamTop) * 0.5f, 60.75f),
                new Vector3(OpenR - OpenL + 0.02f, BeamTop - BeamBottom, 0.58f), matStone);
            // 梁下细木线，压一道阴影
            Box(root, "LintelShadowLine", new Vector3(CX, BeamBottom - 0.025f, 60.47f),
                new Vector3(OpenR - OpenL - 0.16f, 0.05f, 0.035f), matWoodDark);
            // 梁上红砖墙额，封到天花，遮住原来直通天空的断面
            float spH = CeilY - BeamTop;
            Box(root, "SpandrelBrick", new Vector3(CX, BeamTop + spH * 0.5f, 60.68f),
                new Vector3(OpenR - OpenL, spH, 0.44f), matBrickTex);
            // 墙额顶一条压顶石线
            Box(root, "SpandrelCornice", new Vector3(CX, CeilY - 0.06f, 60.70f),
                new Vector3(OpenR - OpenL + 0.12f, 0.12f, 0.52f), matStoneLight);
        }

        static void BuildParapet(Transform root)
        {
            // SeaEdgeCurb 这个名字保留：场景自检会检查它带渲染器与碰撞体
            Box(root, "SeaEdgeCurb", new Vector3(CX, 0.08f, 60.84f),
                new Vector3(9.20f, 0.16f, 0.44f), matStone);
            Box(root, "ParapetBody", new Vector3(CX, 0.33f, 60.84f),
                new Vector3(9.20f, 0.34f, 0.28f), matStone);
            Box(root, "ParapetCoping", new Vector3(CX, 0.54f, 60.82f),
                new Vector3(9.36f, 0.08f, 0.40f), matStoneLight);

            // 栏板分段线脚：三道浅凹缝，避免 9.2 m 长条石一整块像水泥
            for (int i = 1; i <= 3; i++)
            {
                float x = 25.4f + i * (9.2f / 4f);
                Box(root, $"ParapetJoint_{i}", new Vector3(x, 0.33f, 60.69f),
                    new Vector3(0.025f, 0.30f, 0.02f), matDark, false);
            }
        }

        static void BuildEave(Transform root)
        {
            // 青瓦小檐：从北口外挑 1.5 m，遮住墙额顶与天花收口
            var eave = new GameObject("SeaEave").transform;
            eave.SetParent(root, false);
            eave.localPosition = new Vector3(CX, 5.50f, 60.98f);
            eave.localRotation = Quaternion.Euler(12f, 0f, 0f);

            const float width = 12.70f;
            const float length = 1.50f;
            Box(eave, "Slab", new Vector3(0f, 0f, length * 0.5f),
                new Vector3(width, 0.06f, length), matTile, false);
            Box(eave, "UnderBoard", new Vector3(0f, -0.032f, length * 0.5f),
                new Vector3(width - 0.08f, 0.03f, length - 0.06f), matWoodDark, false);
            int n = Mathf.RoundToInt(width / 0.34f);
            for (int i = 0; i < n; i++)
            {
                float x = -width * 0.5f + (i + 0.5f) * (width / n);
                Cyl(eave, $"TileRib_{i:00}", new Vector3(x, 0.055f, length * 0.5f + 0.03f),
                    new Vector3(0.075f, length * 0.5f + 0.03f, 0.075f), matTileDark,
                    Quaternion.Euler(90f, 0f, 0f));
            }
            Box(eave, "EaveTrim", new Vector3(0f, -0.01f, length + 0.01f),
                new Vector3(width + 0.06f, 0.08f, 0.07f), matWoodDark, false);
            // 檐口封板，压住瓦条端头
            Box(eave, "EaveFascia", new Vector3(0f, 0.015f, length + 0.005f),
                new Vector3(width + 0.08f, 0.11f, 0.04f), matDark, false);
        }

        static void BuildPlaque(Transform root)
        {
            // 匾额挂在砖墙额正中、面向厅内（-Z）。整体绕 Y 转 180°，沿用加匾的本地 +Z 朝向。
            var g = new GameObject("SeaPortalPlaque").transform;
            g.SetParent(root, false);
            g.position = new Vector3(CX, 6.45f, 60.40f);
            g.rotation = Quaternion.Euler(0f, 180f, 0f);

            const float w = 2.45f, h = 0.74f, depth = 0.075f;
            Box(g, "Board", Vector3.zero, new Vector3(w, h, depth), matDark);
            const float fw = 0.05f;
            float fd = depth + 0.02f;
            Box(g, "FrameT", new Vector3(0f, h * 0.5f - fw * 0.5f, 0f), new Vector3(w, fw, fd), matGold);
            Box(g, "FrameB", new Vector3(0f, -h * 0.5f + fw * 0.5f, 0f), new Vector3(w, fw, fd), matGold);
            Box(g, "FrameL", new Vector3(-w * 0.5f + fw * 0.5f, 0f, 0f), new Vector3(fw, h - fw * 2f, fd), matGold);
            Box(g, "FrameR", new Vector3(w * 0.5f - fw * 0.5f, 0f, 0f), new Vector3(fw, h - fw * 2f, fd), matGold);

            var cgo = new GameObject("TextCanvas", typeof(RectTransform));
            cgo.transform.SetParent(g, false);
            cgo.transform.localPosition = new Vector3(0f, 0f, depth * 0.5f + 0.009f);
            cgo.transform.localRotation = Quaternion.identity;
            cgo.transform.localScale = Vector3.one * 0.001f;

            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 8;
            var rect = cgo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2((w - 0.12f) / 0.001f, (h - 0.06f) / 0.001f);

            var tgo = new GameObject("Text", typeof(RectTransform));
            tgo.transform.SetParent(cgo.transform, false);
            var tr = tgo.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            tr.localScale = new Vector3(-1f, 1f, 1f);

            var t = tgo.AddComponent<Text>();
            t.font = UiFont.Resolve(240);
            t.fontSize = 240;
            t.color = new Color(0.95f, 0.86f, 0.58f);
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.text = "观海";
            LocalizedText.Attach(t, "观海", "SEA VIEW",
                englishFontSize: 62, englishLineSpacing: 1f,
                bothLayout: BothLayout.Stack, bothScale: 0.62f, bothLineSpacing: 1.18f);
        }

        static void BuildLights(Transform root)
        {
            // 檐下三盏暖光洗地/洗柱，避免新做的梁柱在厅内暗部里一团黑
            for (int i = 0; i < 3; i++)
            {
                float x = 27.1f + i * 2.9f;
                var go = new GameObject($"PortalCove_{i}");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(x, 4.96f, 60.22f);
                go.transform.LookAt(new Vector3(x, 0.4f, 59.55f));
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = 82f;
                l.innerSpotAngle = 50f;
                l.range = 5.5f;
                l.intensity = 1.45f;
                l.color = new Color(1f, 0.86f, 0.68f);
                l.shadows = LightShadows.None;
            }

            // 匾额小射灯
            var plaqueLightGo = new GameObject("PortalPlaqueSpot");
            plaqueLightGo.transform.SetParent(root, false);
            plaqueLightGo.transform.position = new Vector3(CX, 7.20f, 59.55f);
            plaqueLightGo.transform.LookAt(new Vector3(CX, 6.45f, 60.42f));
            var pl = plaqueLightGo.AddComponent<Light>();
            pl.type = LightType.Spot;
            pl.spotAngle = 46f;
            pl.innerSpotAngle = 24f;
            pl.range = 4.2f;
            pl.intensity = 1.7f;
            pl.color = new Color(1f, 0.90f, 0.74f);
            pl.shadows = LightShadows.None;

            // 北口冷色天光：从海面方向补进厅内，给船尾、石柱和地面一道冷色逆光
            var coolGo = new GameObject("PortalSeaFill");
            coolGo.transform.SetParent(root, false);
            coolGo.transform.position = new Vector3(CX, 3.8f, 63.2f);
            var cl = coolGo.AddComponent<Light>();
            cl.type = LightType.Point;
            cl.range = 10.5f;
            cl.intensity = 1.35f;
            cl.color = new Color(0.62f, 0.80f, 0.95f);
            cl.shadows = LightShadows.None;
        }

        // ---------- 材质 ----------

        static void EnsureMaterials()
        {
            if (matStone != null)
            {
                return;
            }

            matStone = Gallery("M_PortalStone", GalleryColor(0.57f, 0.55f, 0.50f), 0.10f);
            matStoneLight = Gallery("M_PortalStoneLight", GalleryColor(0.68f, 0.66f, 0.60f), 0.12f);
            matWoodDark = Gallery("M_PortalWoodDark", GalleryColor(0.20f, 0.14f, 0.10f), 0.12f);
            matWood = Gallery("M_PortalWood", GalleryColor(0.34f, 0.24f, 0.16f), 0.10f);
            matTile = Gallery("M_PortalTile", GalleryColor(0.42f, 0.30f, 0.24f), 0.10f);
            matTileDark = Gallery("M_PortalTileRib", GalleryColor(0.29f, 0.20f, 0.17f), 0.08f);
            matGold = Gallery("M_PortalGold", GalleryColor(0.66f, 0.49f, 0.22f), 0.58f);
            matDark = Gallery("M_PortalDark", GalleryColor(0.12f, 0.10f, 0.08f), 0.14f);

            matOysterTex = Textured("M_PortalOyster", "Assets/_Project/Art/Textures/Generated/Seamless_OysterWall.png",
                new Color(1.02f, 0.99f, 0.93f, 1f), 0.04f, 0.35f);
            matBrickTex = Textured("M_PortalRedBrick", "Assets/_Project/Art/Textures/Generated/Seamless_RedBrick.png",
                new Color(0.72f, 0.61f, 0.55f, 1f), 0.06f, 2.2f);
        }

        static Color GalleryColor(float r, float g, float b)
        {
            return new Color(r, g, b, 1f);
        }

        static Material Gallery(string name, Color color, float gloss)
        {
            string path = $"Assets/_Project/Materials/{name}.mat";
            var sh = Shader.Find("ShanhaiBamin/Gallery") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", gloss);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material Textured(string name, string texPath, Color color, float gloss, float tiling)
        {
            string path = $"Assets/_Project/Materials/{name}.mat";
            var sh = Shader.Find("ShanhaiBamin/Textured") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null && mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", gloss);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Tiling")) mat.SetFloat("_Tiling", tiling);
            if (mat.HasProperty("_TextureStrength")) mat.SetFloat("_TextureStrength", 1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- 基础构件 ----------

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool solid = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            if (!solid)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        static GameObject Cyl(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Quaternion rot)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = rot;
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            var c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
            return go;
        }
    }
}