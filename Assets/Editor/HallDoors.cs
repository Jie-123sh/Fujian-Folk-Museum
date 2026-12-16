using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShanhaiBamin.Core;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 各厅门楼：在 HallWallpaper 换完墙纸后，把 10 道素门套重做成各厅自己的门面。
    ///
    /// 局部坐标约定：原点在门洞中心地面，+Z 朝向该厅厅内，-Z 朝向走廊/来路；
    /// 所有门扇向厅内打开贴到门洞两侧，通道净宽保持 2.7 m 以上，全部无碰撞。
    /// 匾额文字一律 LocalizedText.Attach，中 / 英 / 双语随全局语言切换。
    /// </summary>
    public static class HallDoors
    {
        const string MatDir = "Assets/_Project/Materials";
        const string GenTex = "Assets/_Project/Art/Textures/Generated";
        const float OpenHalf = 1.5f;
        const float OpenH = 3.4f;
        const float FrameOverlap = 0.025f;
        const float LeafLen = 1.16f;
        const float LeafX = 1.405f;
        const float LeafStartZ = 0.20f;

        enum DoorStyle { Intro, Tea, House, Sea, Finale, Exit }
        enum LeafKind { PaperLattice, BambooLattice, PlankHouse, PlankSea, MoonLattice }

        struct PortalDef
        {
            public string name;
            public Vector3 pos;
            public Vector3 hallDir;
            public DoorStyle style;
            public PortalDef(string n, Vector3 p, Vector3 d, DoorStyle s)
            {
                name = n; pos = p; hallDir = d; style = s;
            }
        }

        static Material mWoodDark, mWoodWarm, mWoodLight, mWoodDeepRed, mWoodWeathered, mBamboo, mBambooDark;
        static Material mStoneWhite, mStoneBlue, mStoneWeathered, mStoneDark, mIron, mBrass;
        static Material mTileGrey, mTileGreyDark, mTileHouse, mTileHouseDark, mPaintTeal;
        static Material mPaperWarm, mPaperSoft, mPaperLantern, mLanternRed, mRedTassel, mRedBrick, mOyster;
        static Mesh ringMesh;

        public static void Build(Transform museumRoot)
        {
            EnsureMaterials();
            LoadSharedMeshes();

            var root = new GameObject("Portals").transform;
            root.SetParent(museumRoot, false);

            // hallDir 指向该厅厅内：匾额、灯笼、瓦檐都挂在厅内侧；走廊侧看到门框与门扇侧面。
            var portals = new[]
            {
                new PortalDef("Portal_Intro_N", new Vector3(0f, 0f, 5f), new Vector3(0f, 0f, -1f), DoorStyle.Intro),
                new PortalDef("Portal_Tea_S", new Vector3(0f, 0f, 25f), new Vector3(0f, 0f, 1f), DoorStyle.Tea),
                new PortalDef("Portal_Tea_N", new Vector3(0f, 0f, 43f), new Vector3(0f, 0f, -1f), DoorStyle.Tea),
                new PortalDef("Portal_House_S", new Vector3(0f, 0f, 47f), new Vector3(0f, 0f, 1f), DoorStyle.House),
                new PortalDef("Portal_House_E", new Vector3(8f, 0f, 53f), new Vector3(-1f, 0f, 0f), DoorStyle.House),
                new PortalDef("Portal_Sea_W", new Vector3(20f, 0f, 53f), new Vector3(1f, 0f, 0f), DoorStyle.Sea),
                new PortalDef("Portal_Sea_S", new Vector3(30f, 0f, 45f), new Vector3(0f, 0f, 1f), DoorStyle.Sea),
                new PortalDef("Portal_Finale_N", new Vector3(30f, 0f, 41f), new Vector3(0f, 0f, -1f), DoorStyle.Finale),
                new PortalDef("Portal_Finale_S", new Vector3(30f, 0f, 29f), new Vector3(0f, 0f, 1f), DoorStyle.Finale),
                new PortalDef("Portal_ExitLobby_N", new Vector3(30f, 0f, 26f), new Vector3(0f, 0f, -1f), DoorStyle.Exit),
            };

            foreach (var p in portals)
            {
                BuildPortal(root, p);
            }

            AddMountainLanterns(museumRoot);
            DecorateExitLobbySouthDoor(museumRoot);

            Debug.Log("[HallDoors] 已重做 10 道厅门（门厅/茶厅/厝厅/海厅/尾厅/出馆门斗），补山厅一对灯笼与出馆门斗南门木门。");
        }

        // ---------- 材质与网格 ----------

        static void EnsureMaterials()
        {
            mWoodDark = Gallery("M_DoorWoodDark", Palette.Hex("#3F2E21"), 0.18f);
            mWoodWarm = Gallery("M_DoorWoodWarm", Palette.Hex("#7B5A3A"), 0.16f);
            mWoodLight = Gallery("M_DoorWoodLight", Palette.Hex("#B39A76"), 0.15f);
            mWoodDeepRed = Gallery("M_DoorWoodDeepRed", Palette.Hex("#5A2D21"), 0.24f);
            mWoodWeathered = Gallery("M_DoorWoodWeathered", Palette.Hex("#5E5144"), 0.12f);
            mBamboo = Gallery("M_DoorBamboo", Palette.Hex("#A78B54"), 0.18f);
            mBambooDark = Gallery("M_DoorBambooDark", Palette.Hex("#7F683E"), 0.12f);

            mStoneWhite = Gallery("M_DoorStoneWhite", Palette.Hex("#CBC6B8"), 0.18f);
            mStoneBlue = Gallery("M_DoorStoneBlue", Palette.Hex("#7D867F"), 0.16f);
            mStoneWeathered = Gallery("M_DoorStoneWeathered", Palette.Hex("#969181"), 0.12f);
            mStoneDark = Gallery("M_DoorStoneDark", Palette.Hex("#5A605B"), 0.12f);
            mIron = Gallery("M_DoorIron", Palette.Hex("#2E302C"), 0.32f, 0.35f);
            mBrass = Gallery("M_DoorBrass", Palette.Hex("#B08A48"), 0.50f, 0.55f);

            mTileGrey = Gallery("M_DoorTileGrey", Palette.Hex("#5F5F5A"), 0.10f);
            mTileGreyDark = Gallery("M_DoorTileGreyDark", Palette.Hex("#4C4C48"), 0.08f);
            mTileHouse = Gallery("M_DoorTileHouse", Palette.Hex("#8C6350"), 0.12f);
            mTileHouseDark = Gallery("M_DoorTileHouseDark", Palette.Hex("#684538"), 0.08f);
            mPaintTeal = Gallery("M_DoorPaintTeal", Palette.Hex("#2E6A63"), 0.20f);

            mPaperWarm = Gallery("M_DoorPaperWarm", Palette.Hex("#EFE4C9"), 0.04f, 0f, 0.35f);
            mPaperSoft = Gallery("M_DoorPaperSoft", Palette.Hex("#E7DECB"), 0.04f, 0f, 0.22f);
            mPaperLantern = Gallery("M_DoorPaperLantern", Palette.Hex("#F0D9A8"), 0.04f, 0f, 0.58f);
            mLanternRed = Gallery("M_DoorLanternRed", Palette.Hex("#B83B2B"), 0.06f, 0f, 0.34f);
            mRedTassel = Gallery("M_DoorRedTassel", Palette.Hex("#8E2620"), 0.10f);

            mRedBrick = Textured("M_DoorRedBrick", $"{GenTex}/Seamless_RedBrick.png",
                new Color(0.82f, 0.74f, 0.69f, 1f), 0.06f, 2.2f);
            mOyster = Textured("M_DoorOyster", $"{GenTex}/Seamless_OysterWall.png",
                new Color(1.05f, 1.02f, 0.96f, 1f), 0.04f, 0.35f);
        }

        static void LoadSharedMeshes()
        {
            ringMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/Z1_DoorRing.asset");
        }

        static Material Gallery(string name, Color color, float gloss, float metallic = 0f, float emission = 0f)
        {
            string path = $"{MatDir}/{name}.mat";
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
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_EmissionStrength")) mat.SetFloat("_EmissionStrength", emission);
            if (mat.HasProperty("_HighlightColor")) mat.SetColor("_HighlightColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material Textured(string name, string texPath, Color color, float gloss, float tiling)
        {
            string path = $"{MatDir}/{name}.mat";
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

        // ---------- 门楼分厅 ----------

        static void BuildPortal(Transform root, PortalDef def)
        {
            var g = new GameObject(def.name).transform;
            g.SetParent(root, false);
            g.position = def.pos;
            // 局部 +Z 指向厅内，局部 +X 沿门洞宽度。
            g.rotation = Quaternion.LookRotation(def.hallDir, Vector3.up);

            switch (def.style)
            {
                case DoorStyle.Intro: BuildIntro(g); break;
                case DoorStyle.Tea: BuildTea(g); break;
                case DoorStyle.House: BuildHouse(g); break;
                case DoorStyle.Sea: BuildSea(g); break;
                case DoorStyle.Finale: BuildFinale(g); break;
                default: BuildExitPortal(g); break;
            }
        }

        static void BuildIntro(Transform g)
        {
            // 青石条门框 + 石抱鼓 + 杉木横披 + 宣纸木格门
            float jambW = 0.26f;
            float jx = InnerHalf(jambW);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(g, s < 0 ? "Jamb_L" : "Jamb_R", new Vector3(s * jx, 1.57f, 0f),
                    new Vector3(jambW, 3.14f, 0.38f), mStoneBlue);
                Box(g, s < 0 ? "JambFoot_L" : "JambFoot_R", new Vector3(s * jx, 0.15f, 0f),
                    new Vector3(jambW + 0.06f, 0.30f, 0.46f), mStoneWhite);
                Box(g, s < 0 ? "JambCap_L" : "JambCap_R", new Vector3(s * jx, 3.09f, 0f),
                    new Vector3(jambW + 0.04f, 0.06f, 0.42f), mStoneWhite);

                // 石抱鼓（厅内侧）
                float bx = s * 1.63f;
                Box(g, s < 0 ? "DrumBase_L" : "DrumBase_R", new Vector3(bx, 0.09f, 0.28f),
                    new Vector3(0.34f, 0.18f, 0.36f), mStoneWhite);
                Cyl(g, s < 0 ? "Drum_L" : "Drum_R", new Vector3(bx, 0.30f, 0.28f),
                    new Vector3(0.34f, 0.075f, 0.34f), mStoneWhite, Quaternion.Euler(90f, 0f, 0f));
                Cyl(g, s < 0 ? "DrumInset_L" : "DrumInset_R", new Vector3(bx, 0.30f, 0.295f),
                    new Vector3(0.20f, 0.08f, 0.20f), mStoneBlue, Quaternion.Euler(90f, 0f, 0f));
            }

            float span = jx * 2f + jambW + 0.32f;
            Box(g, "Header", new Vector3(0f, 3.27f, 0f), new Vector3(span, 0.26f, 0.38f), mStoneBlue);
            Box(g, "HeaderTrim", new Vector3(0f, 3.155f, 0f), new Vector3(span - 0.12f, 0.035f, 0.40f), mStoneWhite);
            // 厅内侧杉木横披
            Box(g, "TransomBeam", new Vector3(0f, 3.27f, 0.205f), new Vector3(3.20f, 0.16f, 0.045f), mWoodDark);
            for (int i = -2; i <= 2; i++)
            {
                Box(g, $"TransomBar_{i + 2}", new Vector3(i * 0.62f, 3.27f, 0.232f),
                    new Vector3(0.05f, 0.16f, 0.022f), mWoodWarm);
            }

            Box(g, "Threshold", new Vector3(0f, 0.028f, 0.04f), new Vector3(2.94f, 0.055f, 0.32f), mStoneWhite);
            BuildLeaves(g, LeafKind.PaperLattice, mWoodDark, mPaperWarm, mIron, mBrass);

            
            HangLantern(g, "Lantern_Intro_L", new Vector3(-1.08f, 2.80f, 0.46f), 0.27f, 0.34f,
                mPaperLantern, mWoodDark, 3.14f, false, false);
            HangLantern(g, "Lantern_Intro_R", new Vector3(1.08f, 2.80f, 0.46f), 0.27f, 0.34f,
                mPaperLantern, mWoodDark, 3.14f, false, false);
        }

        static void BuildTea(Transform g)
        {
            // 杉木门框 + 半卷竹帘 + 上格下板木门 + 竹编吊灯 + 一主一副两匾
            float jambW = 0.24f;
            float jx = InnerHalf(jambW);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(g, s < 0 ? "Jamb_L" : "Jamb_R", new Vector3(s * jx, 1.57f, 0f),
                    new Vector3(jambW, 3.14f, 0.36f), mWoodWarm);
                Box(g, s < 0 ? "JambFoot_L" : "JambFoot_R", new Vector3(s * jx, 0.13f, 0f),
                    new Vector3(jambW + 0.05f, 0.26f, 0.42f), mWoodDark);
                Box(g, s < 0 ? "JambEdge_L" : "JambEdge_R", new Vector3(s * (1.49f), 1.57f, 0.185f),
                    new Vector3(0.035f, 3.08f, 0.025f), mBamboo);
            }
            float span = jx * 2f + jambW + 0.30f;
            Box(g, "Header", new Vector3(0f, 3.27f, 0f), new Vector3(span, 0.26f, 0.36f), mWoodWarm);
            Box(g, "HeaderCap", new Vector3(0f, 3.155f, 0f), new Vector3(span - 0.10f, 0.035f, 0.40f), mWoodDark);

            // 门楣下卷起的竹帘（只占顶部 ~0.22 m，不挡人）
            Cyl(g, "BambooBlind", new Vector3(0f, 3.01f, 0.21f),
                new Vector3(0.115f, 1.29f, 0.115f), mBamboo, Quaternion.Euler(0f, 0f, 90f));
            for (int i = -5; i <= 5; i++)
            {
                Cyl(g, $"BlindBand_{i + 5}", new Vector3(i * 0.22f, 3.01f, 0.21f),
                    new Vector3(0.124f, 0.016f, 0.124f), mBambooDark, Quaternion.Euler(0f, 0f, 90f));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Cyl(g, s < 0 ? "BlindCord_L" : "BlindCord_R", new Vector3(s * 0.82f, 3.075f, 0.21f),
                    new Vector3(0.016f, 0.065f, 0.016f), mBambooDark, Quaternion.identity);
                // 两端木托
                Box(g, s < 0 ? "BlindBracket_L" : "BlindBracket_R", new Vector3(s * 1.33f, 3.01f, 0.21f),
                    new Vector3(0.12f, 0.14f, 0.10f), mWoodDark);
            }

            Box(g, "Threshold", new Vector3(0f, 0.028f, 0.04f), new Vector3(2.94f, 0.055f, 0.32f), mStoneBlue);
            BuildLeaves(g, LeafKind.BambooLattice, mWoodWarm, mPaperWarm, mIron, mBrass);

            AddPlaque(g, "Plaque_Tea", new Vector3(0f, 3.95f, 0.21f), 1.45f, 0.48f,
                mWoodDark, mBrass, new Color(0.95f, 0.85f, 0.58f),
                228, 96, 0.68f, "茶厅", "TEA HALL");
            AddPlaque(g, "Plaque_TeaSub", new Vector3(0f, 3.56f, 0.21f), 1.62f, 0.25f,
                mWoodDark, mBamboo, new Color(0.93f, 0.85f, 0.66f),
                122, 66, 0.68f, "一叶山海", "LEAF, MOUNTAIN, SEA", 0.045f);
            
            // 门侧一盏竹编吊灯（厅内侧右上方）
            Cyl(g, "TeaLampCord", new Vector3(1.16f, 2.98f, 0.42f), new Vector3(0.016f, 0.16f, 0.016f), mWoodDark, Quaternion.identity);
            HangLantern(g, "Lantern_Tea", new Vector3(1.16f, 2.74f, 0.42f), 0.20f, 0.26f,
                mPaperWarm, mBambooDark, 3.14f, false, true, false);
        }

        static void BuildHouse(Transform g)
        {
            // 白石门框 + 烟炙红砖门垛 + 石匾门簪 + 彩绘木作 + 灰瓦小檐 + 抱鼓石 + 红灯笼
            float stoneW = 0.22f;
            float sjx = InnerHalf(stoneW);                 // 1.585
            float bx = sjx + stoneW * 0.5f + 0.14f;         // 1.835
            for (int s = -1; s <= 1; s += 2)
            {
                Box(g, s < 0 ? "StoneJamb_L" : "StoneJamb_R", new Vector3(s * sjx, 1.57f, 0f),
                    new Vector3(stoneW, 3.14f, 0.44f), mStoneWhite);
                Box(g, s < 0 ? "BrickPier_L" : "BrickPier_R", new Vector3(s * bx, 1.57f, 0f),
                    new Vector3(0.28f, 3.14f, 0.38f), mRedBrick);
                Box(g, s < 0 ? "PierBase_L" : "PierBase_R", new Vector3(s * bx, 0.24f, 0f),
                    new Vector3(0.32f, 0.48f, 0.44f), mStoneBlue);
                Box(g, s < 0 ? "PierCap_L" : "PierCap_R", new Vector3(s * bx, 3.10f, 0f),
                    new Vector3(0.32f, 0.08f, 0.42f), mStoneWhite);

                // 抱鼓石（厅内侧，位于石门框与砖垛之间）
                float dx = s * 1.64f;
                Box(g, s < 0 ? "DrumBase_L" : "DrumBase_R", new Vector3(dx, 0.11f, 0.34f),
                    new Vector3(0.34f, 0.22f, 0.40f), mStoneBlue);
                Cyl(g, s < 0 ? "Drum_L" : "Drum_R", new Vector3(dx, 0.42f, 0.34f),
                    new Vector3(0.34f, 0.075f, 0.34f), mStoneWhite, Quaternion.Euler(90f, 0f, 0f));
                Cyl(g, s < 0 ? "DrumInset_L" : "DrumInset_R", new Vector3(dx, 0.42f, 0.358f),
                    new Vector3(0.20f, 0.08f, 0.20f), mStoneBlue, Quaternion.Euler(90f, 0f, 0f));
            }

            float span = bx * 2f + 0.28f + 0.30f;
            Box(g, "Header", new Vector3(0f, 3.27f, 0f), new Vector3(span, 0.26f, 0.46f), mStoneWhite);
            Box(g, "HeaderTrim", new Vector3(0f, 3.155f, 0f), new Vector3(span - 0.14f, 0.035f, 0.49f), mStoneBlue);

            // 门簪一对
            for (int s = -1; s <= 1; s += 2)
            {
                Cyl(g, s < 0 ? "DoorPin_L" : "DoorPin_R", new Vector3(s * 0.58f, 3.26f, 0.27f),
                    new Vector3(0.13f, 0.10f, 0.13f), mWoodDark, Quaternion.Euler(90f, 0f, 0f));
                Cyl(g, s < 0 ? "DoorPinCap_L" : "DoorPinCap_R", new Vector3(s * 0.58f, 3.26f, 0.375f),
                    new Vector3(0.085f, 0.012f, 0.085f), mBrass, Quaternion.Euler(90f, 0f, 0f));
            }

            // 白石匾额
            AddPlaque(g, "Plaque_House", new Vector3(0f, 3.64f, 0.235f), 1.62f, 0.42f,
                mStoneWhite, mStoneBlue, new Color(0.16f, 0.15f, 0.13f),
                205, 80, 0.66f, "厝厅", "HOUSE HALL");
            
            // 彩绘木作：青绿彩梁 + 金线；雀替
            Box(g, "PaintedBeam", new Vector3(0f, 3.94f, 0.23f), new Vector3(3.76f, 0.12f, 0.08f), mPaintTeal);
            Box(g, "PaintedBeamGold", new Vector3(0f, 3.875f, 0.23f), new Vector3(3.76f, 0.032f, 0.09f), mBrass);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(g, s < 0 ? "Bracket_L" : "Bracket_R", new Vector3(s * 1.76f, 3.86f, 0.24f),
                    new Vector3(0.20f, 0.14f, 0.12f), mWoodDark);
                Box(g, s < 0 ? "BracketTip_L" : "BracketTip_R", new Vector3(s * 1.70f, 3.80f, 0.24f),
                    new Vector3(0.12f, 0.07f, 0.12f), mPaintTeal);
            }

            // 灰瓦小檐（厅内侧，檐口向外挑出）
            AddRoofHood(g, "RoofHood", 3.95f, 0.82f, 4.02f, 0.17f, 14f, mTileHouse, mTileHouseDark, mWoodDark);

            Box(g, "Threshold", new Vector3(0f, 0.032f, 0.04f), new Vector3(3.08f, 0.064f, 0.40f), mStoneWhite);
            BuildLeaves(g, LeafKind.PlankHouse, mWoodDeepRed, mPaperWarm, mIron, mBrass);

            HangLantern(g, "Lantern_House_L", new Vector3(-1.16f, 2.82f, 0.58f), 0.29f, 0.36f,
                mLanternRed, mBrass, 4.02f, true, true);
            HangLantern(g, "Lantern_House_R", new Vector3(1.16f, 2.82f, 0.58f), 0.29f, 0.36f,
                mLanternRed, mBrass, 4.02f, true, true);
        }

        static void BuildSea(Transform g)
        {
            // 红砖包边 + 蚵壳墙门垛 + 条石门枕 + 深褐旧木门 + 竹编暖光灯 + 麻绳浮球
            float brickW = 0.18f;
            float bjx = InnerHalf(brickW);                  // 1.565
            float ox = bjx + brickW * 0.5f + 0.14f;         // 1.795
            for (int s = -1; s <= 1; s += 2)
            {
                Box(g, s < 0 ? "StoneFoot_L" : "StoneFoot_R", new Vector3(s * bjx, 0.21f, 0f),
                    new Vector3(brickW + 0.03f, 0.42f, 0.44f), mStoneWeathered);
                Box(g, s < 0 ? "BrickJamb_L" : "BrickJamb_R", new Vector3(s * bjx, (0.42f + 3.14f) * 0.5f, 0f),
                    new Vector3(brickW, 3.14f - 0.42f, 0.40f), mRedBrick);
                Box(g, s < 0 ? "OysterPier_L" : "OysterPier_R", new Vector3(s * ox, 1.57f, 0f),
                    new Vector3(0.28f, 3.14f, 0.36f), mOyster);
                Box(g, s < 0 ? "OysterBase_L" : "OysterBase_R", new Vector3(s * ox, 0.24f, 0f),
                    new Vector3(0.32f, 0.48f, 0.44f), mStoneWeathered);
                Box(g, s < 0 ? "OysterCap_L" : "OysterCap_R", new Vector3(s * ox, 3.10f, 0f),
                    new Vector3(0.32f, 0.08f, 0.40f), mStoneWeathered);
            }

            float span = ox * 2f + 0.28f + 0.05f;
            Box(g, "Header", new Vector3(0f, 3.27f, 0f), new Vector3(span, 0.26f, 0.44f), mStoneWeathered);
            Box(g, "HeaderTrim", new Vector3(0f, 3.155f, 0f), new Vector3(span - 0.12f, 0.035f, 0.47f), mStoneBlue);

            AddPlaque(g, "Plaque_Sea", new Vector3(0f, 3.77f, 0.205f), 1.50f, 0.46f,
                mWoodWeathered, mIron, new Color(0.91f, 0.86f, 0.73f),
                222, 92, 0.68f, "海厅", "SEA HALL");
            
            Box(g, "Threshold", new Vector3(0f, 0.032f, 0.04f), new Vector3(3.02f, 0.064f, 0.38f), mStoneWeathered);
            BuildLeaves(g, LeafKind.PlankSea, mWoodWeathered, mPaperWarm, mIron, mIron);

            // 厅内侧右门垛：麻绳挂木浮球，一小处海味即可
            Cyl(g, "FloatPeg", new Vector3(1.79f, 2.24f, 0.21f), new Vector3(0.07f, 0.065f, 0.07f), mWoodDark,
                Quaternion.Euler(90f, 0f, 0f));
            Cyl(g, "FloatCord", new Vector3(1.79f, 1.95f, 0.225f), new Vector3(0.026f, 0.24f, 0.026f), mBambooDark,
                Quaternion.identity);
            var fl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fl.name = "WoodFloat";
            fl.transform.SetParent(g, false);
            fl.transform.localPosition = new Vector3(1.79f, 1.66f, 0.24f);
            fl.transform.localScale = new Vector3(0.17f, 0.20f, 0.17f);
            fl.GetComponent<Renderer>().sharedMaterial = mWoodLight;
            Object.DestroyImmediate(fl.GetComponent<Collider>());

            HangLantern(g, "Lantern_Sea_L", new Vector3(-1.15f, 2.78f, 0.48f), 0.20f, 0.26f,
                mPaperLantern, mBambooDark, 3.14f, false, true, false);
            HangLantern(g, "Lantern_Sea_R", new Vector3(1.15f, 2.78f, 0.48f), 0.20f, 0.26f,
                mPaperLantern, mBambooDark, 3.14f, false, true, false);
        }

        static void BuildFinale(Transform g)
        {
            // 青石框 + 浅木外框 + 浅木格扇门 + 圆形月窗 + 一对宣纸灯 + 主副匾
            float stoneW = 0.20f;
            float sjx = InnerHalf(stoneW);                 // 1.575
            float wx = sjx + stoneW * 0.5f + 0.05f;         // 1.725
            for (int s = -1; s <= 1; s += 2)
            {
                Box(g, s < 0 ? "StoneJamb_L" : "StoneJamb_R", new Vector3(s * sjx, 1.57f, 0f),
                    new Vector3(stoneW, 3.14f, 0.38f), mStoneBlue);
                Box(g, s < 0 ? "WoodCasing_L" : "WoodCasing_R", new Vector3(s * wx, 1.57f, 0.01f),
                    new Vector3(0.10f, 3.14f, 0.41f), mWoodLight);
                Box(g, s < 0 ? "JambFoot_L" : "JambFoot_R", new Vector3(s * sjx, 0.15f, 0f),
                    new Vector3(stoneW + 0.04f, 0.30f, 0.44f), mStoneWhite);
            }
            float span = wx * 2f + 0.10f + 0.26f;
            Box(g, "Header", new Vector3(0f, 3.26f, 0f), new Vector3(span, 0.24f, 0.38f), mStoneBlue);
            Box(g, "HeaderWoodTrim", new Vector3(0f, 3.27f, 0.20f), new Vector3(3.02f, 0.12f, 0.035f), mWoodLight);

            Box(g, "Threshold", new Vector3(0f, 0.028f, 0.04f), new Vector3(2.96f, 0.055f, 0.32f), mStoneWhite);
            BuildLeaves(g, LeafKind.MoonLattice, mWoodLight, mPaperSoft, mIron, mBrass);

            AddPlaque(g, "Plaque_Finale", new Vector3(0f, 3.86f, 0.21f), 1.45f, 0.44f,
                mWoodDark, mWoodLight, new Color(0.94f, 0.88f, 0.72f),
                212, 82, 0.68f, "尾厅", "FINALE HALL");
            AddPlaque(g, "Plaque_FinaleSub", new Vector3(0f, 3.52f, 0.21f), 1.95f, 0.25f,
                mWoodDark, mWoodLight, new Color(0.90f, 0.85f, 0.72f),
                116, 52, 0.66f, "山尽见海　月满归舟", "SEA'S END · MOONLIT HOMECOMING", 0.045f);
            
            // 门楣上方圆形月窗（只作装饰）
            float moonY = 4.38f;
            Cyl(g, "MoonRim", new Vector3(0f, moonY, 0.185f),
                new Vector3(0.64f, 0.022f, 0.64f), mWoodLight, Quaternion.Euler(90f, 0f, 0f));
            Cyl(g, "MoonPaper", new Vector3(0f, moonY, 0.212f),
                new Vector3(0.50f, 0.022f, 0.50f), mPaperSoft, Quaternion.Euler(90f, 0f, 0f));
            Box(g, "MoonBarH", new Vector3(0f, moonY, 0.242f), new Vector3(0.50f, 0.026f, 0.02f), mWoodLight);
            Box(g, "MoonBarV", new Vector3(0f, moonY, 0.242f), new Vector3(0.026f, 0.50f, 0.02f), mWoodLight);
            Box(g, "MoonDiagA", new Vector3(0f, moonY, 0.244f), new Vector3(0.36f, 0.022f, 0.018f), mWoodLight)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Box(g, "MoonDiagB", new Vector3(0f, moonY, 0.244f), new Vector3(0.36f, 0.022f, 0.018f), mWoodLight)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -45f);

            HangLantern(g, "Lantern_Finale_L", new Vector3(-1.10f, 2.80f, 0.46f), 0.25f, 0.34f,
                mPaperSoft, mWoodLight, 3.14f, false, false);
            HangLantern(g, "Lantern_Finale_R", new Vector3(1.10f, 2.80f, 0.46f), 0.25f, 0.34f,
                mPaperSoft, mWoodLight, 3.14f, false, false);
        }

        static void BuildExitPortal(Transform g)
        {
            // 出馆门斗北门：青石门框 + 厚木门扇，简洁收束
            float jambW = 0.24f;
            float jx = InnerHalf(jambW);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(g, s < 0 ? "Jamb_L" : "Jamb_R", new Vector3(s * jx, 1.57f, 0f),
                    new Vector3(jambW, 3.14f, 0.38f), mStoneBlue);
                Box(g, s < 0 ? "JambFoot_L" : "JambFoot_R", new Vector3(s * jx, 0.14f, 0f),
                    new Vector3(jambW + 0.05f, 0.28f, 0.44f), mStoneWhite);
            }
            float span = jx * 2f + jambW + 0.30f;
            Box(g, "Header", new Vector3(0f, 3.27f, 0f), new Vector3(span, 0.26f, 0.38f), mStoneBlue);
                        Box(g, "Threshold", new Vector3(0f, 0.03f, 0.04f), new Vector3(2.96f, 0.06f, 0.34f), mStoneWhite);
            BuildLeaves(g, LeafKind.PlankHouse, mWoodDeepRed, mPaperWarm, mIron, mBrass);
        }

        // ---------- 通用构件 ----------

        static float InnerHalf(float jambWidth)
        {
            // 门框内边压在洞口边上 2.5 cm
            return OpenHalf - FrameOverlap + jambWidth * 0.5f;
        }

        static void BuildLeaves(Transform parent, LeafKind kind, Material woodMat, Material paperMat,
            Material bandMat, Material studMat)
        {
            float cz = LeafStartZ + LeafLen * 0.5f;
            float h = 2.96f;
            float yMid = 0.05f + h * 0.5f;
            bool plank = kind == LeafKind.PlankHouse || kind == LeafKind.PlankSea;

            for (int s = -1; s <= 1; s += 2)
            {
                string side = s < 0 ? "L" : "R";
                var leaf = new GameObject($"Leaf_{side}").transform;
                leaf.SetParent(parent, false);
                float lx = s * LeafX;

                if (plank)
                {
                    // 门芯 + 四块竖拼厚板
                    Box(leaf, "Core", new Vector3(lx, yMid, cz), new Vector3(0.036f, h, LeafLen), mWoodDark);
                    for (int k = 0; k < 4; k++)
                    {
                        float pz = cz - 0.42f + k * 0.28f;
                        Box(leaf, $"Plank_{k}", new Vector3(lx, yMid, pz),
                            new Vector3(0.070f, h - 0.02f, 0.272f), woodMat);
                    }

                    // 两道铁箍 / 木带
                    foreach (float by in new[] { 0.66f, 2.42f })
                    {
                        Box(leaf, $"Band_{by:0.0}", new Vector3(lx, by, cz),
                            new Vector3(0.084f, 0.105f, LeafLen + 0.015f), bandMat);
                    }

                    // 门钉：正反两面各 3×3 颗
                    for (int face = -1; face <= 1; face += 2)
                    {
                        float fx = lx + face * 0.044f;
                        Quaternion rot = Quaternion.Euler(0f, 0f, 90f);
                        for (int r = 0; r < 3; r++)
                        {
                            for (int c = 0; c < 3; c++)
                            {
                                float sy = 0.98f + r * 0.58f;
                                float sz = cz + (c - 1) * 0.34f;
                                Cyl(leaf, $"Stud_{face}_{r}_{c}", new Vector3(fx, sy, sz),
                                    new Vector3(0.064f, 0.009f, 0.064f), studMat, rot);
                            }
                        }
                    }

                    // 铺首衔环（两面）
                    for (int face = -1; face <= 1; face += 2)
                    {
                        float fx = lx + face * 0.045f;
                        float hz = cz + 0.26f;
                        Cyl(leaf, $"Boss_{face}", new Vector3(fx, 1.38f, hz),
                            new Vector3(0.11f, 0.012f, 0.11f), studMat, Quaternion.Euler(0f, 0f, 90f));
                        AddRing(leaf, $"Ring_{face}", new Vector3(fx + face * 0.012f, 1.32f, hz), 0.95f, studMat);
                    }
                }
                else
                {
                    // 木格心门：核心 + 上部纸芯 + 双面格条 + 下部裙板
                    Box(leaf, "Core", new Vector3(lx, yMid, cz), new Vector3(0.048f, h, LeafLen), woodMat);
                    Box(leaf, "Paper", new Vector3(lx, 2.02f, cz), new Vector3(0.062f, 1.78f, 0.90f), paperMat);

                    Material barMat = kind == LeafKind.BambooLattice ? mBamboo : woodMat;
                    // 竖棂
                    for (int i = -2; i <= 2; i++)
                    {
                        Box(leaf, $"Mullion_{i + 2}", new Vector3(lx, 2.02f, cz + i * 0.205f),
                            new Vector3(0.078f, 1.82f, 0.032f), barMat);
                    }
                    // 横棂
                    for (int i = 0; i < 4; i++)
                    {
                        float yy = 1.20f + i * 0.55f;
                        Box(leaf, $"Rail_{i}", new Vector3(lx, yy, cz),
                            new Vector3(0.078f, 0.032f, 0.94f), barMat);
                    }

                    // 边框与中槛
                    for (int e = -1; e <= 1; e += 2)
                    {
                        Box(leaf, $"Stile_{e}", new Vector3(lx, yMid, cz + e * 0.535f),
                            new Vector3(0.082f, h, 0.070f), woodMat);
                        Box(leaf, $"SideTrim_{e}", new Vector3(lx, yMid, cz + e * 0.565f),
                            new Vector3(0.086f, h, 0.026f), woodMat);
                    }
                    Box(leaf, "TopRail", new Vector3(lx, 2.985f, cz), new Vector3(0.082f, 0.085f, LeafLen), woodMat);
                    Box(leaf, "BottomRail", new Vector3(lx, 0.095f, cz), new Vector3(0.082f, 0.09f, LeafLen), woodMat);
                    Box(leaf, "MidRail", new Vector3(lx, 1.07f, cz), new Vector3(0.086f, 0.11f, LeafLen), woodMat);
                    // 下部裙板起线
                    Box(leaf, "LowerPanel", new Vector3(lx, 0.58f, cz),
                        new Vector3(0.082f, 0.62f, 0.82f), kind == LeafKind.BambooLattice ? mWoodWarm : woodMat);
                    Box(leaf, "LowerInset", new Vector3(lx, 0.58f, cz),
                        new Vector3(0.092f, 0.46f, 0.64f), kind == LeafKind.BambooLattice ? mBamboo : mWoodLight);

                    // 铜拉手（两面）
                    for (int face = -1; face <= 1; face += 2)
                    {
                        float fx = lx + face * 0.046f;
                        Cyl(leaf, $"Knob_{face}", new Vector3(fx, 1.45f, cz + 0.34f),
                            new Vector3(0.075f, 0.012f, 0.075f), mBrass, Quaternion.Euler(0f, 0f, 90f));
                        AddRing(leaf, $"Ring_{face}", new Vector3(fx + face * 0.012f, 1.39f, cz + 0.34f), 0.80f, mBrass);
                    }
                }
            }
        }

        static void AddRing(Transform parent, string name, Vector3 localPos, float scale, Material mat,
            Quaternion? localRot = null)
        {
            Quaternion rot = localRot ?? Quaternion.identity;
            if (ringMesh != null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localPos;
                go.transform.localRotation = rot;
                go.transform.localScale = Vector3.one * scale;
                go.AddComponent<MeshFilter>().sharedMesh = ringMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                return;
            }
            // 退化方案：12 段细木条围成一圈
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = localPos;
            g.localRotation = rot;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                var seg = Box(g, $"Seg_{i}", new Vector3(0f, Mathf.Sin(a) * 0.085f, Mathf.Cos(a) * 0.085f),
                    new Vector3(0.016f, 0.016f, 0.052f), mat);
                seg.transform.localRotation = Quaternion.Euler(i * 30f, 0f, 0f);
            }
        }

        static void AddPlaque(Transform parent, string name, Vector3 center, float w, float h,
            Material boardMat, Material frameMat, Color textColor,
            int zhFont, int enFont, float bothScale, string zh, string en, float depth = 0.06f)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = center;

            Box(g, "Board", Vector3.zero, new Vector3(w, h, depth), boardMat);
            float fw = 0.036f;
            float fd = depth + 0.018f;
            Box(g, "FrameT", new Vector3(0f, h * 0.5f - fw * 0.5f, 0f), new Vector3(w, fw, fd), frameMat);
            Box(g, "FrameB", new Vector3(0f, -h * 0.5f + fw * 0.5f, 0f), new Vector3(w, fw, fd), frameMat);
            Box(g, "FrameL", new Vector3(-w * 0.5f + fw * 0.5f, 0f, 0f), new Vector3(fw, h - fw * 2f, fd), frameMat);
            Box(g, "FrameR", new Vector3(w * 0.5f - fw * 0.5f, 0f, 0f), new Vector3(fw, h - fw * 2f, fd), frameMat);

            var cgo = new GameObject("TextCanvas", typeof(RectTransform));
            cgo.transform.SetParent(g, false);
            cgo.transform.localPosition = new Vector3(0f, 0f, depth * 0.5f + 0.008f);
            cgo.transform.localRotation = Quaternion.identity;
            cgo.transform.localScale = Vector3.one * 0.001f;

            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 8;
            var rect = cgo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2((w - 0.10f) / 0.001f, (h - 0.05f) / 0.001f);

            var tgo = new GameObject("Text", typeof(RectTransform));
            tgo.transform.SetParent(cgo.transform, false);
            var tr = tgo.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            tr.localScale = new Vector3(-1f, 1f, 1f);

            var t = tgo.AddComponent<Text>();
            t.font = UiFont.Resolve(zhFont);
            t.fontSize = zhFont;
            t.color = textColor;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.text = zh;
            LocalizedText.Attach(t, zh, en,
                englishFontSize: enFont, englishLineSpacing: 1.0f,
                bothLayout: BothLayout.Stack, bothScale: bothScale, bothLineSpacing: 1.16f);
        }

        static void AddRoofHood(Transform parent, string name, float width, float length,
            float y, float zStart, float tiltDeg, Material tileMat, Material ribMat, Material trimMat)
        {
            var roof = new GameObject(name).transform;
            roof.SetParent(parent, false);
            roof.localPosition = new Vector3(0f, y, zStart);
            roof.localRotation = Quaternion.Euler(tiltDeg, 0f, 0f);

            Box(roof, "Slab", new Vector3(0f, 0f, length * 0.5f), new Vector3(width, 0.05f, length), tileMat);
            Box(roof, "UnderBoard", new Vector3(0f, -0.028f, length * 0.5f),
                new Vector3(width - 0.06f, 0.025f, length - 0.05f), trimMat);
            int n = Mathf.Max(4, Mathf.RoundToInt(width / 0.27f));
            for (int i = 0; i < n; i++)
            {
                float x = -width * 0.5f + (i + 0.5f) * (width / n);
                Cyl(roof, $"TileRib_{i}", new Vector3(x, 0.052f, length * 0.5f + 0.032f),
                    new Vector3(0.076f, length * 0.5f + 0.032f, 0.076f), ribMat, Quaternion.Euler(90f, 0f, 0f));
            }
            Box(roof, "EaveTrim", new Vector3(0f, -0.015f, length + 0.012f),
                new Vector3(width + 0.06f, 0.075f, 0.07f), trimMat);
        }

        static void HangLantern(Transform parent, string name, Vector3 center, float dia, float height,
            Material bodyMat, Material capMat, float cordTopY, bool tassel, bool cage, bool useCord = true)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = center;

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            body.transform.SetParent(g, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(dia, height, dia);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            Cyl(g, "CapTop", new Vector3(0f, height * 0.5f + 0.012f, 0f),
                new Vector3(dia * 0.58f, 0.022f, dia * 0.58f), capMat, Quaternion.identity);
            Cyl(g, "CapBottom", new Vector3(0f, -height * 0.5f - 0.012f, 0f),
                new Vector3(dia * 0.50f, 0.022f, dia * 0.50f), capMat, Quaternion.identity);

            if (cage)
            {
                float r = dia * 0.40f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Box(g, $"CageV{ s }", new Vector3(s * r, 0f, 0f), new Vector3(0.018f, height * 1.04f, 0.018f), capMat);
                    Box(g, $"CageZ{ s }", new Vector3(0f, 0f, s * r), new Vector3(0.018f, height * 1.04f, 0.018f), capMat);
                }
            }

            if (useCord)
            {
                float top = height * 0.5f + 0.03f;
                float cordLen = cordTopY - (center.y + top);
                if (cordLen > 0.02f)
                {
                    Cyl(g, "Cord", new Vector3(0f, top + cordLen * 0.5f, 0f),
                        new Vector3(0.014f, cordLen * 0.5f, 0.014f), capMat, Quaternion.identity);
                }
            }

            if (tassel)
            {
                Cyl(g, "Tassel", new Vector3(0f, -height * 0.5f - 0.15f, 0f),
                    new Vector3(0.045f, 0.115f, 0.045f), mRedTassel, Quaternion.identity);
                var knot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                knot.name = "TasselKnot";
                knot.transform.SetParent(g, false);
                knot.transform.localPosition = new Vector3(0f, -height * 0.5f - 0.045f, 0f);
                knot.transform.localScale = Vector3.one * 0.055f;
                knot.GetComponent<Renderer>().sharedMaterial = mBrass;
                Object.DestroyImmediate(knot.GetComponent<Collider>());
            }
        }

        // ---------- 山厅与出馆门斗补饰 ----------

        static void AddMountainLanterns(Transform museumRoot)
        {
            var zone = museumRoot.Find("Zone_1_山厅");
            if (zone == null) return;
            AddMountainPair(zone, "Door_North", "North", 15f, +1f);
            AddMountainPair(zone, "Door_South", "South", 15f, -1f);
        }

        static void AddMountainPair(Transform zone, string doorName, string tag, float cz, float dir)
        {
            var door = zone.Find(doorName);
            if (door == null) return;
            if (door.Find($"Lantern_{tag}_L") != null) return;
            float zIn = cz + dir * 6f - dir * 0.36f;
            HangLantern(door, $"Lantern_{tag}_L", new Vector3(-1.08f, 2.78f, zIn), 0.29f, 0.36f,
                mLanternRed, mBrass, 3.12f, true, true);
            HangLantern(door, $"Lantern_{tag}_R", new Vector3(1.08f, 2.78f, zIn), 0.29f, 0.36f,
                mLanternRed, mBrass, 3.12f, true, true);
        }

        static void DecorateExitLobbySouthDoor(Transform museumRoot)
        {
            var lobby = museumRoot.Find("ExitLobby");
            if (lobby == null) return;

            string[] stale = { "DoorLeaf", "DoorKnob", "Threshold", "ExitSignBoard", "ExitSign", "ExitDoorAssembly" };
            foreach (var nm in stale)
            {
                var old = lobby.Find(nm);
                while (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                    old = lobby.Find(nm);
                }
            }

            var g = new GameObject("ExitDoorAssembly").transform;
            g.SetParent(lobby, false);
            g.localPosition = Vector3.zero;

            const float Lh = 2f;
            const float zWall = -Lh;          // 南墙中心 z=-2，墙厚 0.3
            float zFace = zWall + 0.15f;      // 厅内侧墙面 z=-1.85

            // 青石框
            float jambW = 0.20f;
            for (int s = -1; s <= 1; s += 2)
            {
                Box(g, s < 0 ? "Jamb_L" : "Jamb_R", new Vector3(s * (1.20f + jambW * 0.5f), 1.40f, zWall + 0.015f),
                    new Vector3(jambW, 2.80f, 0.34f), mStoneBlue);
                Box(g, s < 0 ? "JambFoot_L" : "JambFoot_R", new Vector3(s * (1.20f + jambW * 0.5f), 0.14f, zWall + 0.03f),
                    new Vector3(jambW + 0.05f, 0.28f, 0.40f), mStoneWhite);
            }
            Box(g, "Header", new Vector3(0f, 2.93f, zWall + 0.015f),
                new Vector3(2.84f, 0.26f, 0.36f), mStoneBlue);
            Box(g, "HeaderTrim", new Vector3(0f, 2.81f, zWall + 0.02f),
                new Vector3(2.66f, 0.035f, 0.38f), mStoneWhite);

            // 关着的深木双扇门（四块竖板 × 2）+ 铁箍 + 门钉 + 铜环
            float leafT = 0.07f;
            float leafZ = zWall + 0.12f;   // 门扇中心
            for (int s = -1; s <= 1; s += 2)
            {
                string side = s < 0 ? "L" : "R";
                float lx = s * 0.60f;
                Box(g, $"LeafCore_{side}", new Vector3(lx, 1.40f, leafZ),
                    new Vector3(1.16f, 2.78f, 0.036f), mWoodDark);
                for (int k = 0; k < 4; k++)
                {
                    float px = s * (0.15f + k * 0.30f);
                    Box(g, $"Plank_{side}_{k}", new Vector3(px, 1.40f, leafZ),
                        new Vector3(0.272f, 2.76f, leafT), mWoodDeepRed);
                }
                foreach (float by in new[] { 0.66f, 2.28f })
                {
                    Box(g, $"Band_{side}_{by:0.0}", new Vector3(lx, by, leafZ + 0.012f),
                        new Vector3(1.16f, 0.105f, 0.086f), mIron);
                }
                // 门钉正面（朝厅内 +Z）
                for (int r = 0; r < 3; r++)
                {
                    for (int c = 0; c < 3; c++)
                    {
                        float sx = s * (0.20f + c * 0.34f);
                        float sy = 0.98f + r * 0.58f;
                        Cyl(g, $"Stud_{side}_{r}_{c}", new Vector3(sx, sy, leafZ + 0.045f),
                            new Vector3(0.064f, 0.009f, 0.064f), mBrass, Quaternion.Euler(90f, 0f, 0f));
                    }
                }
                // 铺首衔环
                float hx = s * 0.20f;
                float hz = leafZ + 0.045f;
                Cyl(g, $"Boss_{side}", new Vector3(hx, 1.32f, hz),
                    new Vector3(0.11f, 0.012f, 0.11f), mBrass, Quaternion.Euler(90f, 0f, 0f));
                AddRing(g, $"Ring_{side}", new Vector3(hx, 1.26f, hz + 0.018f), 1.0f, mBrass,
                    Quaternion.Euler(0f, 90f, 0f));
            }

            Box(g, "Threshold", new Vector3(0f, 0.045f, zFace + 0.20f),
                new Vector3(2.86f, 0.09f, 0.44f), mStoneBlue);

            // 出馆匾：保留名字 ExitSign（SceneAudit 会找它）
            Box(g, "ExitSignBoard", new Vector3(0f, 3.21f, zFace + 0.04f),
                new Vector3(1.55f, 0.38f, 0.05f), mWoodDark);
            Box(g, "ExitSignTrimT", new Vector3(0f, 3.385f, zFace + 0.04f),
                new Vector3(1.60f, 0.032f, 0.06f), mBrass);
            Box(g, "ExitSignTrimB", new Vector3(0f, 3.035f, zFace + 0.04f),
                new Vector3(1.60f, 0.032f, 0.06f), mBrass);

            var cgo = new GameObject("ExitSign", typeof(RectTransform));
            cgo.transform.SetParent(lobby, false);
            cgo.transform.localPosition = new Vector3(0f, 3.20f, zFace + 0.072f);
            cgo.transform.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            cgo.transform.localScale = Vector3.one * 0.001f;
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 8;
            var rect = cgo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1450f, 340f);

            var tgo = new GameObject("Text", typeof(RectTransform));
            tgo.transform.SetParent(cgo.transform, false);
            var tr = tgo.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            var txt = tgo.AddComponent<Text>();
            txt.font = UiFont.Resolve(128);
            txt.fontSize = 128;
            txt.color = Palette.Hex("#E8E2D2");
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.supportRichText = false;
            txt.raycastTarget = false;
            txt.text = "出　馆";
            LocalizedText.Attach(txt, "出　馆", "E X I T", 150, 1.0f, BothLayout.ChineseOnly);

            // 青瓦小门檐（贴墙，不挡匾）
            AddRoofHood(g, "ExitRoof", 2.96f, 0.54f, 3.535f, zWall + 0.23f, 10f, mTileGrey, mTileGreyDark, mWoodDark);

            // 一对低亮壁灯
            for (int s = -1; s <= 1; s += 2)
            {
                string side = s < 0 ? "L" : "R";
                Box(g, $"SconceArm_{side}", new Vector3(s * 1.52f, 2.20f, zFace + 0.07f),
                    new Vector3(0.10f, 0.05f, 0.14f), mWoodDark);
                Box(g, $"SconceBody_{side}", new Vector3(s * 1.52f, 2.13f, zFace + 0.13f),
                    new Vector3(0.13f, 0.20f, 0.13f), mPaperLantern);
                Box(g, $"SconceCap_{side}", new Vector3(s * 1.52f, 2.25f, zFace + 0.13f),
                    new Vector3(0.16f, 0.035f, 0.16f), mWoodDark);
                Box(g, $"SconceBase_{side}", new Vector3(s * 1.52f, 2.015f, zFace + 0.13f),
                    new Vector3(0.14f, 0.03f, 0.14f), mWoodDark);
            }
        }

        // ---------- 基础几何 ----------

        static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Cyl(Transform parent, string name, Vector3 localPos, Vector3 scale,
            Material mat, Quaternion localRot)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
    }
}