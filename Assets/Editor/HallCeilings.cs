using UnityEditor;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 各厅、走廊与出馆门斗的天花主题化：不再全馆共用同一种深褐木板顶，
    /// 而是在 HallWall shader 的 _Mapping=2 天花模式下，按厅铺各自的无缝顶面图案。
    /// 山厅保留 HallMountainDecor 的土楼天井天空顶，这里不动。
    /// </summary>
    public static class HallCeilings
    {
        const string MatDir = "Assets/_Project/Materials";
        const string TexDir = "Assets/_Project/Art/Textures/Generated";

        struct CeilDef
        {
            public string zone;
            public string matName;
            public string texPath;
            public Color color;
            public float saturation;
            public Vector2 tile;      // 一张贴图覆盖的世界尺寸（米）
            public Vector2 roomMin;   // 房间最小 XZ，用来对齐世界坐标
            public bool mirror;       // 1=三角形波镜像平铺，0=整张铺满（尾厅月夜壁面）
            public float gloss;
        }

        static readonly CeilDef[] Defs =
        {
            new CeilDef
            {
                zone = "Zone_0_门厅", matName = "M_HallCeil_Intro",
                texPath = $"{TexDir}/Ceilings/CeilingIntro_CloudCoffer.jpg",
                color = new Color(1f, 0.97f, 0.92f, 1f), saturation = 0.92f,
                tile = new Vector2(5.0f, 5.0f), roomMin = new Vector2(-6f, -5f), mirror = true, gloss = 0.04f
            },
            new CeilDef
            {
                zone = "Zone_2_茶厅", matName = "M_HallCeil_Tea",
                texPath = $"{TexDir}/Ceilings/CeilingTea_BambooMat.jpg",
                color = new Color(0.88f, 0.83f, 0.76f, 1f), saturation = 0.78f,
                tile = new Vector2(3.6f, 3.6f), roomMin = new Vector2(-4.5f, 25f), mirror = true, gloss = 0.05f
            },
            new CeilDef
            {
                zone = "Zone_3_厝厅", matName = "M_HallCeil_House",
                texPath = $"{TexDir}/Ceilings/CeilingHouse_TileTimber.jpg",
                color = new Color(0.92f, 0.88f, 0.84f, 1f), saturation = 0.90f,
                tile = new Vector2(4.4f, 4.4f), roomMin = new Vector2(-8f, 47f), mirror = true, gloss = 0.03f
            },
            new CeilDef
            {
                zone = "Zone_4_海厅", matName = "M_HallCeil_Sea",
                texPath = $"{TexDir}/Ceilings/CeilingSea_BoatWood.jpg",
                color = new Color(0.80f, 0.86f, 0.93f, 1f), saturation = 0.85f,
                tile = new Vector2(4.8f, 4.8f), roomMin = new Vector2(20f, 45f), mirror = true, gloss = 0.05f
            },
            new CeilDef
            {
                zone = "Zone_5_尾厅", matName = "M_HallCeil_Finale",
                texPath = $"{TexDir}/Ceilings/CeilingFinale_MoonSky.jpg",
                color = new Color(0.94f, 0.96f, 1f, 1f), saturation = 0.88f,
                tile = new Vector2(14f, 12f), roomMin = new Vector2(23f, 29f), mirror = false, gloss = 0.04f
            },
        };

        public static void Apply(Transform museumRoot)
        {
            int n = 0;
            foreach (var d in Defs)
            {
                var zone = museumRoot.Find(d.zone);
                if (zone == null) { Debug.LogWarning($"[HallCeilings] 找不到 {d.zone}"); continue; }
                var mat = MakeMat(d.matName, d.texPath, d.color, d.saturation, d.tile, d.roomMin, d.mirror, d.gloss);
                if (mat == null) continue;
                n += ReplaceOnZone(zone, mat);
            }

            // 走廊与出馆门斗：暖白宣纸灰泥平顶，和走廊统一留白墙面衔接，不再压一层深褐木板顶。
            var corrMat = MakeMat("M_HallCeil_Corridor", $"{TexDir}/Seamless_Plaster.png",
                new Color(0.93f, 0.89f, 0.82f, 1f), 1f,
                new Vector2(2.6f, 2.6f), Vector2.zero, true, 0.03f);
            if (corrMat != null)
            {
                foreach (Transform child in museumRoot)
                {
                    if (child.name.StartsWith("Corridor_")) n += ReplaceOnZone(child, corrMat);
                }
                var exitLobby = museumRoot.Find("ExitLobby");
                if (exitLobby != null) n += ReplaceOnZone(exitLobby, corrMat);
            }

            Debug.Log($"[HallCeilings] 已换顶面 {n} 块（门厅/茶厅/厝厅/海厅/尾厅 + 6 走廊 + 门斗；山厅保留天井天空顶）");
        }

        static int ReplaceOnZone(Transform zone, Material mat)
        {
            int count = 0;
            foreach (var r in zone.GetComponentsInChildren<MeshRenderer>(true))
            {
                string nm = r.gameObject.name;
                if (nm == "Ceiling" || nm.StartsWith("Ceiling_"))
                {
                    r.sharedMaterial = mat;
                    count++;
                }
            }
            return count;
        }

        static Material MakeMat(string name, string texPath, Color color, float saturation,
            Vector2 tile, Vector2 roomMin, bool mirror, float gloss)
        {
            var sh = Shader.Find("ShanhaiBamin/HallWall");
            if (sh == null)
            {
                Debug.LogError("[HallCeilings] 找不到 ShanhaiBamin/HallWall shader");
                return null;
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                Debug.LogWarning($"[HallCeilings] 缺顶面贴图 {texPath}，{name} 跳过");
                return null;
            }
            string path = $"{MatDir}/{name}.mat";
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
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Saturation")) mat.SetFloat("_Saturation", saturation);
            if (mat.HasProperty("_Mapping")) mat.SetFloat("_Mapping", 2f);
            if (mat.HasProperty("_MirrorUV")) mat.SetFloat("_MirrorUV", mirror ? 1f : 0f);
            if (mat.HasProperty("_TileSize")) mat.SetVector("_TileSize", new Vector4(tile.x, tile.y, 0f, 0f));
            if (mat.HasProperty("_RoomMin")) mat.SetVector("_RoomMin", new Vector4(roomMin.x, roomMin.y, 0f, 0f));
            if (mat.HasProperty("_BaseHeight")) mat.SetFloat("_BaseHeight", 0f);
            if (mat.HasProperty("_PostSpacing")) mat.SetFloat("_PostSpacing", 0f);
            if (mat.HasProperty("_CorniceY")) mat.SetFloat("_CorniceY", 0f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", gloss);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}