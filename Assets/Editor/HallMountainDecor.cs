using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 山厅（圆厅）的两件配套装饰：
    ///   1. 天花：把原来的木望板圆顶换成「土楼天井仰视」圆图——中央一圈晴空白云，
    ///      四边环形灰瓦檐口、木椽与深色檐影，正好接住环墙长卷顶部的瓦檐，
    ///      站在厅里抬头就像站在土楼天井里看天。
    ///   2. 南北两道门：把原来只有洞口的门面做成一樘闽西土楼式木门——
    ///      石墙裙柱础 + 石门框/石过梁 + 石门枕 + 门槛石，两扇向内敞开的厚木门扇
    ///      （竖板拼缝、铁箍、铜钉、铺首衔环），门楣上方悬金字木匾「山厅」。
    ///      匾额走 LocalizedLabel，随语言按钮在中 / 英 / 双语之间切换。
    /// </summary>
    public static class HallMountainDecor
    {
        const string MatDir = "Assets/_Project/Materials";
        const string MeshDir = "Assets/_Project/Art/Meshes";
        const float Radius = 5.85f;

        static Material matStone;
        static Material matStoneLight;
        static Material matWood;
        static Material matWoodDark;
        static Material matIron;
        static Material matBrass;

        public static void Build(Transform roomRoot, float cx, float cz, float height)
        {
            EnsureMaterials();
            BuildSkyCeiling(roomRoot, cx, cz, height);
            // +Z 是北门（通往茶厅），-Z 是南门（回门厅）
            BuildDoor(roomRoot, cx, cz, +1f, "Door_North");
            BuildDoor(roomRoot, cx, cz, -1f, "Door_South");
        }

        static void EnsureMaterials()
        {
            matStone = LoadOrCreateColor("M_Z1DoorStone", new Color(0.58f, 0.56f, 0.51f), 0.22f);
            matStoneLight = LoadOrCreateColor("M_Z1DoorStoneLight", new Color(0.68f, 0.65f, 0.59f), 0.16f);
            matWood = LoadOrCreateColor("M_Z1DoorWood", new Color(0.25f, 0.12f, 0.075f), 0.26f);
            matWoodDark = LoadOrCreateColor("M_Z1DoorWoodDark", new Color(0.13f, 0.08f, 0.055f), 0.18f);
            matIron = LoadOrCreateColor("M_Z1DoorIron", new Color(0.11f, 0.10f, 0.095f), 0.42f);
            matBrass = LoadOrCreateColor("M_Z1DoorBrass", new Color(0.72f, 0.54f, 0.22f), 0.62f);
        }

        // ---------- 天花：土楼天井仰视 ----------

        static void BuildSkyCeiling(Transform roomRoot, float cx, float cz, float height)
        {
            var old = roomRoot.Find("Ceiling");
            var oldRenderer = old != null ? old.GetComponent<MeshRenderer>() : null;
            if (oldRenderer != null) oldRenderer.enabled = false;

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/_Project/Art/Textures/Murals/RoundCeiling_Skywell.jpg");
            var shader = Shader.Find("ShanhaiBamin/Mural");
            if (tex == null || shader == null)
            {
                Debug.LogWarning("[HallMountainDecor] 天井天空顶缺贴图或 Mural shader，保留原木顶");
                if (oldRenderer != null) oldRenderer.enabled = true;
                return;
            }

            const int seg = 96;
            const float R = 6.3f;              // 与原圆盘顶同径
            float y = height - 0.012f;         // 贴在旧顶底面下 1.2 cm，避免闪面

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var norms = new List<Vector3>();
            var tris = new List<int>();

            verts.Add(new Vector3(cx, y, cz));
            uvs.Add(new Vector2(0.5f, 0.5f));
            norms.Add(Vector3.down);
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                float x = cx + R * Mathf.Cos(a);
                float z = cz + R * Mathf.Sin(a);
                verts.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2((x - cx) / (2f * R) + 0.5f, (z - cz) / (2f * R) + 0.5f));
                norms.Add(Vector3.down);
            }
            for (int i = 0; i < seg; i++)
            {
                int a = 1 + i;
                int b = 1 + (i + 1) % seg;
                tris.Add(0); tris.Add(a); tris.Add(b);
            }

            var mesh = new Mesh { name = "Ceiling_Round_Skywell" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            SaveMesh(mesh, "Ceiling_Round_Skywell");

            string matPath = MatDir + "/M_Z1_SkyCeiling.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "M_Z1_SkyCeiling" };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_Glossiness", 0.02f);
            // 天空要像“亮着的”：比墙面多给一点自发光，抬头看是一圈天光
            mat.SetFloat("_Emission", 0.52f);
            EditorUtility.SetDirty(mat);

            var go = new GameObject("Ceiling_Skywell");
            go.transform.SetParent(roomRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // ---------- 土楼式木门 ----------

        static void BuildDoor(Transform roomRoot, float cx, float cz, float dir, string name)
        {
            float zDoor = cz + dir * Radius;

            var group = new GameObject(name).transform;
            group.SetParent(roomRoot, false);

            // 门框尺寸：净宽 2.68、净高 3.12；墙洞宽 3.03/高 3.4，门框刚好把洞口包住
            const float clearHalf = 1.34f;
            const float jambW = 0.24f;
            const float jambH = 3.12f;
            const float jambD = 0.36f;
            float jambX = clearHalf + jambW * 0.5f;      // 1.46
            float zFrame = zDoor - dir * 0.02f;

            // 石门枕（柱础）
            for (int s = -1; s <= 1; s += 2)
            {
                HallSeaDecor.Box(group, s < 0 ? "DoorBase_L" : "DoorBase_R",
                    new Vector3(cx + s * jambX, 0.12f, zFrame), new Vector3(0.32f, 0.24f, 0.46f), matStone);
                // 石门柱
                HallSeaDecor.Box(group, s < 0 ? "Jamb_L" : "Jamb_R",
                    new Vector3(cx + s * jambX, jambH * 0.5f + 0.24f - 0.02f, zFrame),
                    new Vector3(jambW, jambH - 0.20f, jambD), matStoneLight);
            }

            // 石过梁：压在门柱上，两端各出 0.16 m
            const float lintelY = 3.26f;
            HallSeaDecor.Box(group, "Lintel", new Vector3(cx, lintelY, zFrame),
                new Vector3(clearHalf * 2f + jambW * 2f + 0.32f, 0.28f, 0.40f), matStone);
            // 过梁上下的浅线脚，别让石头看上去像一块白砖
            HallSeaDecor.Box(group, "LintelCap", new Vector3(cx, lintelY + 0.155f, zFrame),
                new Vector3(clearHalf * 2f + jambW * 2f + 0.44f, 0.035f, 0.46f), matStoneLight);

            // 门槛石（只做装饰、无碰撞，免得绊脚 / 卡角色控制器）
            HallSeaDecor.Box(group, "Threshold", new Vector3(cx, 0.028f, zDoor),
                new Vector3(clearHalf * 2f + 0.06f, 0.056f, 0.30f), matStoneLight);

            // 两扇向内敞开的厚木门扇：绕门柱内侧铰接，打开约 90° 贴门洞两侧
            const float leafT = 0.07f;
            const float leafLen = 1.28f;
            const float leafH = 3.04f;
            float hingeZ = zDoor - dir * 0.13f;
            for (int s = -1; s <= 1; s += 2)
            {
                string side = s < 0 ? "L" : "R";
                float leafX = cx + s * (clearHalf - leafT * 0.5f - 0.01f);
                float leafZ = hingeZ - dir * (leafLen * 0.5f);

                // 门芯（深色底）：竖板之间露出来的缝就是它
                HallSeaDecor.Box(group, $"Leaf_{side}_Core", new Vector3(leafX, 0.03f + leafH * 0.5f, leafZ),
                    new Vector3(0.038f, leafH - 0.02f, leafLen - 0.02f), matWoodDark);

                // 四块竖拼厚木板
                for (int k = 0; k < 4; k++)
                {
                    float along = 0.02f + 0.16f + k * 0.32f;   // 距铰链一侧
                    float pz = hingeZ - dir * along;
                    HallSeaDecor.Box(group, $"Leaf_{side}_Plank{k}", new Vector3(leafX, 0.03f + leafH * 0.5f, pz),
                        new Vector3(leafT, leafH, 0.305f), matWood);
                }

                // 两道铁箍（横带），上下各一道，把竖板箍成一体
                foreach (float by in new[] { 0.72f, 2.34f })
                {
                    HallSeaDecor.Box(group, $"Leaf_{side}_Band_{by:F1}", new Vector3(leafX, by, leafZ),
                        new Vector3(leafT + 0.022f, 0.10f, leafLen + 0.015f), matIron);
                }

                // 铜钉（门钉）：只钉朝通道/厅内的那一面
                float faceX = cx + s * (clearHalf - leafT - 0.012f);
                for (int r = 0; r < 5; r++)
                {
                    float sy = 0.48f + r * 0.52f;
                    for (int c = 0; c < 3; c++)
                    {
                        float sz = hingeZ - dir * (0.22f + c * 0.42f);
                        var stud = HallSeaDecor.Cyl(group, $"Leaf_{side}_Stud_{r}_{c}",
                            new Vector3(faceX, sy, sz), new Vector3(0.070f, 0.008f, 0.070f), matBrass,
                            Quaternion.Euler(0f, 0f, 90f));
                    }
                }

                // 铺首衔环：铜圆牌 + 垂下来的圆环
                float kz = hingeZ - dir * 0.86f;
                float kx = cx + s * (clearHalf - leafT - 0.020f);
                HallSeaDecor.Cyl(group, $"Leaf_{side}_Boss", new Vector3(kx, 1.42f, kz),
                    new Vector3(0.105f, 0.018f, 0.105f), matBrass, Quaternion.Euler(0f, 0f, 90f));
                AddTorus(group, $"Leaf_{side}_Ring", new Vector3(kx - s * 0.012f, 1.36f, kz), 0.085f, 0.014f, matBrass);
            }

            // 门楣匾额：深木底、铜边、金字，中英随语言切换
            float zPlaque = zDoor - dir * 0.27f;
            const float plaqueY = 3.84f;
            HallSeaDecor.Box(group, "PlaqueBoard", new Vector3(cx, plaqueY, zPlaque),
                new Vector3(1.64f, 0.54f, 0.075f), matWoodDark);
            HallSeaDecor.Box(group, "PlaqueEdgeT", new Vector3(cx, plaqueY + 0.245f, zPlaque),
                new Vector3(1.72f, 0.032f, 0.092f), matBrass);
            HallSeaDecor.Box(group, "PlaqueEdgeB", new Vector3(cx, plaqueY - 0.245f, zPlaque),
                new Vector3(1.72f, 0.032f, 0.092f), matBrass);
            HallSeaDecor.Box(group, "PlaqueEdgeL", new Vector3(cx - 0.81f, plaqueY, zPlaque),
                new Vector3(0.032f, 0.50f, 0.092f), matBrass);
            HallSeaDecor.Box(group, "PlaqueEdgeR", new Vector3(cx + 0.81f, plaqueY, zPlaque),
                new Vector3(0.032f, 0.50f, 0.092f), matBrass);

            // 文字画布：面朝厅心；与海厅匾额同一套镜像修正（tr.scale.x = -1）
            var canvasGo = new GameObject("PlaqueText", typeof(RectTransform));
            canvasGo.transform.SetParent(group, false);
            canvasGo.transform.localPosition = new Vector3(cx, plaqueY - 0.012f, zPlaque - dir * 0.043f);
            canvasGo.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 0f, -dir));
            canvasGo.transform.localScale = Vector3.one * 0.001f;
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 6;
            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1500f, 430f);

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(canvasGo.transform, false);
            var tr = textGo.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            tr.localScale = new Vector3(-1f, 1f, 1f);

            var t = textGo.AddComponent<Text>();
            t.font = UiFont.Resolve(210);
            t.fontSize = 210;
            t.color = new Color(0.95f, 0.83f, 0.52f);
            t.alignment = TextAnchor.MiddleCenter;
            t.lineSpacing = 1f;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.text = "山厅";
            LocalizedText.Attach(t, "山厅", "MOUNTAIN HALL",
                englishFontSize: 86, englishLineSpacing: 1.0f,
                bothLayout: BothLayout.Stack, bothScale: 0.58f, bothLineSpacing: 1.22f);
        }

        static void AddTorus(Transform parent, string name, Vector3 localPos, float majorR, float minorR, Material mat)
        {
            string mp = MeshDir + "/Z1_DoorRing.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
            if (mesh == null)
            {
                // 圆环轴线沿 X：环面落在 YZ 平面，正对走廊里走过的人
                const int segU = 20, segV = 8;
                var verts = new List<Vector3>();
                var norms = new List<Vector3>();
                var tris = new List<int>();
                for (int u = 0; u < segU; u++)
                {
                    float tu = u * Mathf.PI * 2f / segU;
                    float cy = Mathf.Cos(tu), sz = Mathf.Sin(tu);
                    for (int v = 0; v < segV; v++)
                    {
                        float tv = v * Mathf.PI * 2f / segV;
                        float cxv = Mathf.Cos(tv), syv = Mathf.Sin(tv);
                        verts.Add(new Vector3(minorR * cxv, (majorR + minorR * syv) * cy, (majorR + minorR * syv) * sz));
                        norms.Add(new Vector3(cxv, syv * cy, syv * sz).normalized);
                    }
                }
                for (int u = 0; u < segU; u++)
                {
                    for (int v = 0; v < segV; v++)
                    {
                        int a = u * segV + v;
                        int b = ((u + 1) % segU) * segV + v;
                        int c = u * segV + (v + 1) % segV;
                        int d = ((u + 1) % segU) * segV + (v + 1) % segV;
                        tris.Add(a); tris.Add(b); tris.Add(c);
                        tris.Add(c); tris.Add(b); tris.Add(d);
                    }
                }
                mesh = new Mesh { name = "Z1_DoorRing" };
                mesh.SetVertices(verts);
                mesh.SetNormals(norms);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                AssetDatabase.DeleteAsset(mp);
                AssetDatabase.CreateAsset(mesh, mp);
                mesh = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static void SaveMesh(Mesh mesh, string assetName)
        {
            if (!AssetDatabase.IsValidFolder(MeshDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Meshes");
            }
            string mp = $"{MeshDir}/{assetName}.asset";
            AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(mesh, mp);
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
            mat.SetFloat("_Metallic", name.Contains("Brass") ? 0.65f : 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}