using UnityEditor;
using UnityEngine;
using ShanhaiBamin.Core;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 整馆墙纸与门洞过渡。
    ///
    /// 每个厅不再把主题画面作为局部面板贴在墙前，而是直接替换该厅墙块（四面墙、
    /// 门楣、45° 切角、门洞两侧墙段）的材质：整面上墙皮换主题墙纸，墙脚按厅换
    /// 青石条石 / 杉木板壁 / 花岗岩条石，木柱与檐口线由 HallWall shader 画出来。
    /// 这样不会出现上次窗户那种共面 z-fighting，也不会在转角/门楣处露出一截旧白墙。
    ///
    /// 走廊统一留白：暖白宣纸灰泥 + 0.35 m 青石压脚；厅与厅之间的过渡靠每道厅门的
    /// 0.38 m 厚门套完成——门洞四边包 18 cm 深色木/石门套，跨过门槛即换景。
    ///
    /// 山厅已换 360° 土楼内景壁画与木门，这里不动。
    /// </summary>
    public static class HallWallpaper
    {
        const string MatDir = "Assets/_Project/Materials";
        const string TexDir = "Assets/_Project/Art/Textures";

        static Material matIntro, matTea, matHouse, matSea, matFinale, matCorridor;
        static Material matPortalStone, matPortalWood;

        public static void Apply(Transform museumRoot)
        {
            EnsureMaterials();

            // 1) 各厅 / 走廊 / 出馆门斗：把共用白灰墙材质换成各自墙纸材质。
            ReplaceWalls(museumRoot.Find("Zone_0_门厅"), matIntro);
            // Zone_1 山厅：圆墙已是环绕壁画，不动。
            ReplaceWalls(museumRoot.Find("Zone_2_茶厅"), matTea);
            ReplaceWalls(museumRoot.Find("Zone_3_厝厅"), matHouse);
            ReplaceWalls(museumRoot.Find("Zone_4_海厅"), matSea);
            ReplaceWalls(museumRoot.Find("Zone_5_尾厅"), matFinale);

            foreach (Transform child in museumRoot)
            {
                if (child.name.StartsWith("Corridor_"))
                {
                    ReplaceCorridorWalls(child, matCorridor);
                }
            }
            ReplaceWalls(museumRoot.Find("ExitLobby"), matCorridor);

            // 2) 海厅东墙：原来的蚵壳板与梁上壳面也纳入同一套世界坐标蚵壳材质，
            //    与四面新壳墙纹理尺度一致；旧东斜墙的砖/白灰贴皮不再需要。
            ConvertSeaWall(museumRoot);

            // 3) 每道厅门做各厅自己的门楼（门框、门扇、匾额、灯笼/瓦檐），跨过门槛就换景。
            HallDoors.Build(museumRoot);

            // 4) 各厅/走廊/门斗天花换主题顶面（山厅天井天空顶不动）。
            HallCeilings.Apply(museumRoot);

            Debug.Log("[HallWallpaper] 墙纸已上墙：门厅/茶厅/厝厅/海厅/尾厅 + 6 走廊 + 门斗，门楼已由 HallDoors 重做");
        }

        // ---------- 材质 ----------

        static void EnsureMaterials()
        {
            var sh = Shader.Find("ShanhaiBamin/HallWall");
            if (sh == null)
            {
                Debug.LogError("[HallWallpaper] 找不到 ShanhaiBamin/HallWall shader，墙纸不会生效。");
                return;
            }

            Color wood = Palette.Hex("#4A3728");
            Color blueStone = Palette.Hex("#99A09A");
            Color blueStoneDark = Palette.Hex("#666D67");
            Color granite = Palette.Hex("#A49F96");
            Color graniteDark = Palette.Hex("#777268");

            // 门厅：宣纸淡彩「山海序」，绕厅一周（镜像 2 次，接缝落在西南/东北两角），
            // 0.80 m 青石条石墙脚 + 深色木柱 + 檐口线。
            matIntro = MakeWallMat("M_HallWall_Intro",
                $"{TexDir}/Murals/WallIntro_ShanhaiScroll.png",
                Color.white, wood, blueStone, blueStoneDark,
                baseH: 0.80f, baseCap: 0.05f, baseStyle: 0f, mapping: 1f,
                tile: new Vector2(2f, 2f), repeatU: 2f, mirrorU: 1f,
                roomMin: new Vector4(-6f, -5f, 0f, 0f),
                roomSize: new Vector4(12f, 10f, 4.5f, 0f),
                postSpacing: 3.2f, postWidth: 0.16f,
                corniceY: 4.14f, corniceW: 0.09f, gloss: 0.05f);

            // 茶厅：青绿淡彩「茶垄云岚」，0.95 m 杉木板壁墙裙。
            matTea = MakeWallMat("M_HallWall_Tea",
                $"{TexDir}/Murals/WallTea_TerracesScroll.png",
                Color.white, wood, Palette.Hex("#8A6746"), Palette.Hex("#5A4029"),
                baseH: 0.95f, baseCap: 0.05f, baseStyle: 1f, mapping: 1f,
                tile: new Vector2(2f, 2f), repeatU: 2f, mirrorU: 1f,
                roomMin: new Vector4(-4.5f, 25f, 0f, 0f),
                roomSize: new Vector4(9f, 18f, 5.5f, 0f),
                postSpacing: 3.2f, postWidth: 0.16f,
                corniceY: 5.14f, corniceW: 0.09f, gloss: 0.05f);

            // 厝厅：出砖入石整墙，0.55 m 花岗岩条石墙脚。
            matHouse = MakeWallMat("M_HallWall_House",
                $"{TexDir}/Generated/Seamless_ChuzhuanRushi.png",
                new Color(0.82f, 0.78f, 0.74f, 1f), wood, granite, graniteDark,
                baseH: 0.55f, baseCap: 0.05f, baseStyle: 0f, mapping: 0f,
                tile: new Vector2(2.65f, 2.65f), repeatU: 1f, mirrorU: 0f,
                roomMin: Vector4.zero, roomSize: Vector4.zero,
                postSpacing: 3.2f, postWidth: 0.16f,
                corniceY: 6.14f, corniceW: 0.09f, gloss: 0.04f, saturation: 0.52f);

            // 海厅：整厅蚵壳墙（与东墙同尺度），0.34 m 条石压脚；壳墙不画木柱，通高完整。
            matSea = MakeWallMat("M_HallWall_Sea",
                $"{TexDir}/Generated/Seamless_OysterWall.png",
                Color.white, wood, Palette.Hex("#9E9A8D"), Palette.Hex("#6B685F"),
                baseH: 0.34f, baseCap: 0.04f, baseStyle: 0f, mapping: 0f,
                tile: new Vector2(2.85f, 2.75f), repeatU: 1f, mirrorU: 0f,
                roomMin: Vector4.zero, roomSize: Vector4.zero,
                postSpacing: 0f, postWidth: 0.16f,
                corniceY: 0f, corniceW: 0.09f, gloss: 0.03f);

            // 尾厅：水墨长卷「山海回望」，0.80 m 青石条石墙脚，与门厅首尾呼应。
            matFinale = MakeWallMat("M_HallWall_Finale",
                $"{TexDir}/Murals/WallFinale_ShanhaiScroll.png",
                Color.white, wood, blueStone, blueStoneDark,
                baseH: 0.80f, baseCap: 0.05f, baseStyle: 0f, mapping: 1f,
                tile: new Vector2(2f, 2f), repeatU: 2f, mirrorU: 1f,
                roomMin: new Vector4(23f, 29f, 0f, 0f),
                roomSize: new Vector4(14f, 12f, 5.0f, 0f),
                postSpacing: 3.2f, postWidth: 0.16f,
                corniceY: 4.64f, corniceW: 0.09f, gloss: 0.05f);

            // 走廊 / 门斗：暖白宣纸灰泥上墙，0.35 m 青石压脚；保留深色木柱。
            matCorridor = MakeWallMat("M_HallWall_Corridor",
                $"{TexDir}/Generated/Seamless_Plaster.png",
                new Color(1.15f, 1.12f, 1.05f, 1f), wood, blueStone, blueStoneDark,
                baseH: 0.35f, baseCap: 0.045f, baseStyle: 0f, mapping: 0f,
                tile: new Vector2(3.6f, 2.8f), repeatU: 1f, mirrorU: 0f,
                roomMin: Vector4.zero, roomSize: Vector4.zero,
                postSpacing: 3.2f, postWidth: 0.16f,
                corniceY: 0f, corniceW: 0.09f, gloss: 0.04f);

            matPortalStone = MakeSimpleMat("M_PortalStone", Palette.Hex("#6B706A"), 0.12f);
            matPortalWood = MakeSimpleMat("M_PortalWood", wood, 0.10f);
        }

        static Material MakeWallMat(string name, string texPath, Color color, Color tint2,
            Color baseColor, Color baseColor2, float baseH, float baseCap, float baseStyle,
            float mapping, Vector2 tile, float repeatU, float mirrorU,
            Vector4 roomMin, Vector4 roomSize, float postSpacing, float postWidth,
            float corniceY, float corniceW, float gloss, float saturation = 1f)
        {
            string path = $"{MatDir}/{name}.mat";
            var shader = Shader.Find("ShanhaiBamin/HallWall");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null)
            {
                mat.SetTexture("_MainTex", tex);
            }
            else
            {
                Debug.LogWarning($"[HallWallpaper] 找不到墙纸贴图 {texPath}（{name}）");
            }

            mat.SetColor("_Color", color);
            mat.SetFloat("_Saturation", saturation);
            mat.SetColor("_Tint2", tint2);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_BaseColor2", baseColor2);
            mat.SetFloat("_BaseHeight", baseH);
            mat.SetFloat("_BaseCap", baseCap);
            mat.SetFloat("_BaseStyle", baseStyle);
            mat.SetFloat("_Mapping", mapping);
            mat.SetVector("_TileSize", new Vector4(tile.x, tile.y, 0f, 0f));
            mat.SetFloat("_RepeatU", repeatU);
            mat.SetFloat("_MirrorU", mirrorU);
            mat.SetVector("_RoomMin", roomMin);
            mat.SetVector("_RoomSize", roomSize);
            mat.SetFloat("_PostSpacing", postSpacing);
            mat.SetFloat("_PostWidth", postWidth);
            mat.SetFloat("_CorniceY", corniceY);
            mat.SetFloat("_CorniceW", corniceW);
            mat.SetFloat("_Glossiness", gloss);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material MakeSimpleMat(string name, Color color, float gloss)
        {
            string path = $"{MatDir}/{name}.mat";
            var shader = Shader.Find("ShanhaiBamin/Gallery") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", gloss);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- 材质替换 ----------

        static void ReplaceWalls(Transform root, Material newMat)
        {
            if (root == null || newMat == null)
            {
                return;
            }

            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name == "M_SurfWall")
                    {
                        mats[i] = newMat;
                        changed = true;
                    }
                }
                if (changed)
                {
                    mr.sharedMaterials = mats;
                }
            }
        }

        static void ReplaceCorridorWalls(Transform corridor, Material newMat)
        {
            // 走廊里除了墙还有地/顶/挂画，只换 M_SurfWall。
            ReplaceWalls(corridor, newMat);
        }

        static void ConvertSeaWall(Transform museumRoot)
        {
            // 东墙蚵壳板与梁上壳面换成世界坐标同款材质，四面墙纹理尺度一致。
            foreach (var mr in museumRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr.sharedMaterials != null && mr.sharedMaterials.Length > 0
                    && mr.sharedMaterials[0] != null
                    && mr.sharedMaterials[0].name == "M_SeaShellWall")
                {
                    mr.sharedMaterial = matSea;
                }
            }

            // 旧东斜墙红砖/白灰贴皮（若存在）移除，实际切角墙已由 Zone_4 换成蚵壳。
            var seaRoot = museumRoot.Find("SeaWall");
            if (seaRoot != null)
            {
                var toDelete = new System.Collections.Generic.List<GameObject>();
                foreach (Transform t in seaRoot)
                {
                    if (t.name.StartsWith("CutBrick_") || t.name.StartsWith("CutLime_"))
                    {
                        toDelete.Add(t.gameObject);
                    }
                }
                foreach (var go in toDelete)
                {
                    Object.DestroyImmediate(go);
                }
            }
        }

        // ---------- 门套 ----------

        static void BuildPortals(Transform museumRoot)
        {
            var root = new GameObject("Portals").transform;
            root.SetParent(museumRoot, false);

            // alongX=true：门在北/南墙上，门洞宽沿 X；false：门在东/西墙上，宽度沿 Z。
            AddPortal(root, "Portal_Intro_N", 0f, 5f, true, matPortalStone);
            AddPortal(root, "Portal_Tea_S", 0f, 25f, true, matPortalWood);
            AddPortal(root, "Portal_Tea_N", 0f, 43f, true, matPortalWood);
            AddPortal(root, "Portal_House_S", 0f, 47f, true, matPortalStone);
            AddPortal(root, "Portal_House_E", 8f, 53f, false, matPortalStone);
            AddPortal(root, "Portal_Sea_W", 20f, 53f, false, matPortalStone);
            AddPortal(root, "Portal_Sea_S", 30f, 45f, true, matPortalStone);
            AddPortal(root, "Portal_Finale_N", 30f, 41f, true, matPortalStone);
            AddPortal(root, "Portal_Finale_S", 30f, 29f, true, matPortalStone);
            AddPortal(root, "Portal_ExitLobby_N", 30f, 26f, true, matPortalStone);
        }

        static void AddPortal(Transform parent, string name, float x, float z, bool alongX, Material mat)
        {
            const float openW = 3.0f;       // 与 SceneBuilder.DoorWidth 一致
            const float openH = 3.4f;       // 与 SceneBuilder.DoorHeight 一致
            const float frameW = 0.18f;     // 门套可见宽度
            const float overlap = 0.025f;   // 向门洞内收 2.5 cm，盖住洞壁断面
            const float wallT = 0.30f;
            const float depth = wallT + 0.08f;  // 比墙厚两边各凸 4 cm，不再共面

            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.position = new Vector3(x, 0f, z);

            float jambOffset = openW * 0.5f - overlap + frameW * 0.5f;
            float jambH = openH;
            float jambY = jambH * 0.5f;

            float lintelBottom = openH - overlap;
            float lintelC = lintelBottom + frameW * 0.5f;
            float lintelSpan = (openW - overlap * 2f) + frameW * 2f;

            if (alongX)
            {
                Box(group, "Jamb_L", new Vector3(-jambOffset, jambY, 0f),
                    new Vector3(frameW, jambH, depth), mat);
                Box(group, "Jamb_R", new Vector3(jambOffset, jambY, 0f),
                    new Vector3(frameW, jambH, depth), mat);
                Box(group, "Lintel", new Vector3(0f, lintelC, 0f),
                    new Vector3(lintelSpan, frameW, depth), mat);
            }
            else
            {
                Box(group, "Jamb_L", new Vector3(0f, jambY, -jambOffset),
                    new Vector3(depth, jambH, frameW), mat);
                Box(group, "Jamb_R", new Vector3(0f, jambY, jambOffset),
                    new Vector3(depth, jambH, frameW), mat);
                Box(group, "Lintel", new Vector3(0f, lintelC, 0f),
                    new Vector3(depth, frameW, lintelSpan), mat);
            }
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
    }
}