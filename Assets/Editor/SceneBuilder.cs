using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using ShanhaiBamin.Core;
using ShanhaiBamin.Environment;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 按《福建民俗馆_大纲》第 2 节的坐标表，程序化生成五个展厅的灰盒。
    ///
    /// 为什么用脚本建而不是手工拖：
    /// 墙、门洞、走廊的尺寸之间有强约束（门洞 2.4 宽、走廊 2.4 宽、墙厚 0.3），
    /// 手工摆二十几面墙必然有对不齐的地方，而 VR 里一条 3 厘米的缝就能看见天空盒。
    /// 脚本按同一份参数生成，改一个数字全场一致。
    ///
    /// 生成的内容不含 XR Origin —— 那个用 GameObject &gt; XR &gt; XR Origin (VR) 生成，
    /// 见 SETUP.md。脚本在这里放一台普通相机，只为编辑器里能预览。
    /// </summary>
    public static class SceneBuilder
    {
        // 12/11 放大过一轮：原尺寸（门厅 8×8、走廊 2.4 宽）在 VR 里像走廊不像展厅，
        // 两个人并排走会擦肩。现在门洞 3.0、走廊 3.0 宽，各厅面积约翻倍，总长 78 m。
        const float WallThickness = 0.3f;
        const float DoorWidth = 3.0f;
        const float DoorHeight = 3.4f;
        const float CorridorWidth = 3.0f;
        const float CorridorHeight = 3.4f;

        const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        const string MaterialDir = "Assets/_Project/Materials";

        class RoomDef
        {
            public int index;
            public string label;
            public float centerX;    // 厅心横向坐标（U 形平面要靠它把厅挪到东西两臂）
            public float centerZ;
            public float width;
            public float depth;
            public float height;
            public bool southDoor;   // 南墙是否开门
            public bool northDoor;   // 北墙是否开门
            public bool eastDoor;    // 东墙是否开门（厝厅通海厅、门厅接出口）
            public bool westDoor;    // 西墙是否开门（海厅西侧进厅）
            public bool openNorth;   // 北墙整面不做（海厅，朝海敞开）
            public bool round;       // 整厅圆形（山厅，土楼意象）
            public bool skywell;     // 中央开天井（厝厅）
            public float cornerCut;  // 四角切斜墙的直角边长（0 = 不切）
        }

        // 坐标：门厅入口地面为原点，+Z 向北、+X 向东。
        //
        // 12/13 第三版：平面从「84 m 一条直线」改成 U 形单向环。
        // 原来四个厅一线排到底，海厅北面朝海没有门，观众必须原路折返 84 m
        // 才出得去——走到最后一段，前面看过的东西全部再看一遍，是白走。
        //
        // 现在：门厅→山厅→茶厅→厝厅一路向北（西臂），厝厅东门横穿 12 m 进海厅，
        // 海厅南门进尾厅，尾厅出南门直对出馆门斗。四厅一廊一线串到底，
        // 不重复任何一段路，海厅也从「路的尽头」变成「回身的地方」。
        //
        // 海厅整体横移到东臂（x=30）：福建面朝台湾海峡，海在东边，
        // 厅名「向海而生」的厅朝东北敞开看海，方向也才对。
        static readonly RoomDef[] Rooms =
        {
            new RoomDef { index = 0, label = "门厅", centerX = 0f,  centerZ = 0f,  width = 12f, depth = 10f, height = 4.5f, southDoor = false, northDoor = true },
            new RoomDef { index = 1, label = "山厅", centerX = 0f,  centerZ = 15f, width = 12f, depth = 12f, height = 6.5f, southDoor = true,  northDoor = true, round = true },
            new RoomDef { index = 2, label = "茶厅", centerX = 0f,  centerZ = 34f, width = 9f,  depth = 18f, height = 5.5f, southDoor = true,  northDoor = true },
            new RoomDef { index = 3, label = "厝厅", centerX = 0f,  centerZ = 53f, width = 16f, depth = 12f, height = 6.5f, southDoor = true,  northDoor = false, eastDoor = true, skywell = true, cornerCut = 2.6f },
            new RoomDef { index = 4, label = "海厅", centerX = 30f, centerZ = 53f, width = 20f, depth = 16f, height = 7.5f, westDoor = true,  southDoor = true, openNorth = true, cornerCut = 4.2f },
            // 尾厅：四厅走完的收束处，单开一间，不再借海厅的斜角墙
            new RoomDef { index = 5, label = "尾厅", centerX = 30f, centerZ = 35f, width = 14f, depth = 12f, height = 5f,   southDoor = true,  northDoor = true },
        };

        // 走廊：起点 → 终点（两端都贴着厅墙）。支持任意方向，
        // 东廊是东西向的，其余仍是南北向。
        static readonly Vector4[] Corridors =
        {
            new Vector4(0f, 5f, 0f, 9f),      // 门厅 → 山厅
            new Vector4(0f, 21f, 0f, 25f),    // 山厅 → 茶厅
            new Vector4(0f, 43f, 0f, 47f),    // 茶厅 → 厝厅
            new Vector4(8f, 53f, 20f, 53f),   // 厝厅东门 → 海厅西门（U 形的横梁）
            new Vector4(30f, 45f, 30f, 41f),  // 海厅南门 → 尾厅北门
            new Vector4(30f, 29f, 30f, 26f),  // 尾厅南门 → 出馆门斗
        };

        static Material matWall;
        static Material matFloor;
        static Material matCeiling;
        static Material matCeilingLow;   // 走廊平顶望板（_Pattern 4，不画梁椽）
        static Material matPlinth;
        static Material matEarth;
        static Material matPlate;
        static Material matGlass;
        static Material matFrame;

        [MenuItem("Shanhai Bamin/2. 生成展厅场景", false, 20)]
        public static void BuildFromMenu()
        {
            Build();
            EditorUtility.DisplayDialog("展厅场景", "Main.unity 已生成。\n下一步：GameObject > XR > XR Origin (VR)。", "好");
        }

        /// <summary>批处理入口，-executeMethod 调这个。</summary>
        public static void BuildBatch()
        {
            Build();
        }

        public static void Build()
        {
            EnsureMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("Museum").transform;

            // 五个展厅
            var zones = new List<GalleryZone>();
            for (int i = 0; i < Rooms.Length; i++)
            {
                BuildRoom(Rooms[i], root, zones);
            }

            // 走廊（Vector4 存的是 起点x,起点z, 终点x,终点z）
            for (int i = 0; i < Corridors.Length; i++)
            {
                var c = Corridors[i];
                BuildCorridor(new Vector3(c.x, 0f, c.y), new Vector3(c.z, 0f, c.w), root);
            }

            // 出馆门斗：尾厅南门外一间 4×4 的小室，南墙一道关着的木门
            HallFinale.BuildExitLobby(root);

            // 海厅外面的海面
            BuildSeaView(root);

            // 观海处的潮汐绞盘与潮汐总控（转手轮 → 海面 / 雾 / 浪声 / 器物湿度一起变）
            TideSetup.Build(root);

            // 尾厅南侧的文创店：货架、篮子、结算台
            ShopBuilder.Build(root);

            // 二十个展位（门厅不放展台，只放地图墙）
            BuildPlinths(root);

            // 二十件器物：一个厅一份，全部 Primitive 自拼，套同一套色板
            HallArtifacts.BuildZ1(root);
            HallArtifacts.BuildZ2(root);
            HallArtifacts.BuildZ3(root);
            HallArtifacts.BuildZ4(root);

            // 四条走廊的挂展（年画/剪纸/图谱/漆线雕/航线图/侨批）
            HallArtifacts.BuildCorridorArt(root);

            // 厝厅东墙的沿墙通柜：一面墙摊开六件小件 + 柜后整幅彩绘壁
            HallArtifacts.BuildZ3VitrineWall(root);

            // 器物都建完了才量得出尺寸：展柜按实物重做，别让桅杆从玻璃顶上扎出来
            FitGlassCases(root.Find("Plinths"));

            // 门厅入馆序：馆名匾、导览图墙、开馆磬
            IntroBuilder.BuildAll(root);

            // 四厅入口的单元说明牌：展览的第一个叙事层级
            HallChapter.BuildAll(root);

            // 展厅墙面图版：茶厅制茶工序/茶路、厝厅材料讲究
            HallWallPanels.BuildAll(root);

            // 海厅东墙：蚵壳厝一整面（条石基脚 + 蚝壳墙 + 格心窗 + 匾额对联 + 渔具 + 梁枋）
            HallSeaWall.Build(root);

            // 海厅西南/西北斜墙、南墙门两侧、西墙：渔具、船材船灯、桅灯斗笠蓑衣、海图罗盘
            HallSeaDecor.Build(root);

            // 尾厅：海厅西北斜角墙的结语墙 + 留言台 + 望海凳
            HallFinale.BuildAll(root);

            // 墙纸与门套：各厅整墙上主题墙纸 + 走廊统一留白 + 每道厅门过渡门套
            HallWallpaper.Apply(root);

            // 灯光
            var sun = BuildMainLight(root);
            BuildZoneSpots(root);

            // 顶部灯具 + 门口总开关（开关受控于这批灯具）
            BuildCeilingLamps(root);
            BuildLightSwitch(root);

            // 光照总控
            var directorGo = new GameObject("LightingDirector");
            directorGo.transform.SetParent(root, false);
            var director = directorGo.AddComponent<LightingDirector>();
            directorGo.AddComponent<ShanhaiBamin.Environment.AmbienceSwitcher>();

            // 语言总控：三态（中 / 英 / 双）一个状态，桌面按 L 与门厅语言牌都改它。
            // 只放一个实例：每张卡自己存语言的话，切一次要遍历全馆找一遍。
            var languageGo = new GameObject("LanguageDirector");
            languageGo.transform.SetParent(root, false);
            languageGo.AddComponent<ShanhaiBamin.UI.LanguageDirector>();

            // 配乐总控：一条床垫式 BGM 从进门放到出门，换厅不停也不重来。
            // 桌面 1/2/3 换曲、M 静音；门厅配乐牌走同一套接口（SelectTrack / ToggleMute）。
            BuildMusicDirector(root);

            var profile = AssetDatabase.LoadAssetAtPath<LightingProfile>("Assets/_Project/Resources/LightingProfile.asset");
            if (profile != null)
            {
                var so = new SerializedObject(director);
                so.FindProperty("profile").objectReferenceValue = profile;
                so.FindProperty("mainLight").objectReferenceValue = sun;
                so.FindProperty("logZoneChanges").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 桌面预览用玩家（带 CharacterController，Play 后可 WASD 走动）
            BuildPlayerRig(root);

            // 头显玩家：XR Origin + 摇杆移动 + 桌面/VR 二选一切换器。
            // 生成后默认关着，进 Play 由 PlayerRigSwitcher 按设备决定开哪一套。
            XrRigBuilder.Build(GameObject.Find("PlayerPreview"));

            // 检视铭牌：拿起器物时在视野右侧浮出名称与讲解
            BuildInspectLabel(root);

            // 演示截图宿主（只在 -autodemo 启动时工作，正常游玩无副作用）
            var demo = new GameObject("DemoCapture");
            demo.transform.SetParent(root, false);
            demo.AddComponent<ShanhaiBamin.UI.DemoCapture>();

            // 环境设置
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.58f);
            RenderSettings.fog = false;
            RenderSettings.skybox = null;

            System.IO.Directory.CreateDirectory("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[SceneBuilder] 已生成 {ScenePath}：{Rooms.Length} 厅 / {Corridors.Length} 走廊 / 20 展位 / {zones.Count} 个 GalleryZone");
        }

        // ---------- 材质 ----------

        static void EnsureMaterials()
        {
            System.IO.Directory.CreateDirectory(MaterialDir);

            // 闽地底色：白灰墙 + 木柱、青石地、木梁天花、灰白展台，山厅另有夯土墙。
            // 12/12 换掉纯色：墙地顶改走 ShanhaiBamin/Surface，图案按世界坐标算，
            // 相邻墙在拐角自动接上，不需要给每面墙单独排 UV。
            matWall = LoadOrCreateSurface("M_SurfWall", Palette.Hex("#E0DACD"), Palette.Hex("#4A3728"), Palette.Hex("#7A7368"), Palette.Hex("#97432E"), 0.06f, 0);
            matFloor = LoadOrCreateSurface("M_SurfFloor", Palette.Hex("#8A867C"), Palette.Hex("#3F3D38"), Palette.Hex("#55524A"), Palette.Hex("#8A867C"), 0.20f, 1);
            matCeiling = LoadOrCreateSurface("M_SurfCeiling", Palette.Hex("#A89676"), Palette.Hex("#5A4433"), Palette.Hex("#3A3028"), Palette.Hex("#A89676"), 0.03f, 2);
            // 走廊顶：净高 3.45、净宽 3，抬头几乎贴着顶。厅里那套 3 m 主梁 +
            // 0.3 m 椽条在这种窄顶上会变成几十条线一起收向消失点，糊成一片
            // （12/14 实机截图里匾额上方那块）。走廊改成平顶望板，只有木纹与板缝。
            matCeilingLow = LoadOrCreateSurface("M_SurfCeilingLow", Palette.Hex("#A89676"), Palette.Hex("#5A4433"), Palette.Hex("#3A3028"), Palette.Hex("#A89676"), 0.03f, 4);
            matEarth = LoadOrCreateSurface("M_SurfEarth", Palette.Hex("#C4A377"), Palette.Hex("#7A5B38"), Palette.Hex("#5E462C"), Palette.Hex("#C4A377"), 0.03f, 3);
            matPlinth = LoadOrCreate("M_Plinth", Palette.Hex("#CFC9BC"), 0.22f);
            matPlate = LoadOrCreate("M_Plate", Palette.Hex("#2E2C28"), 0.02f);

            // 展柜玻璃 + 黄铜边框。玻璃必须在 SceneBuilder 里建：
            // 它的尺寸由台面决定，等 HallArtifacts 摆完器物再包围就晚了。
            matGlass = LoadOrCreateGlass("M_GlassCase", new Color(0.72f, 0.80f, 0.84f, 0.05f), 0.45f);
            matFrame = LoadOrCreate("M_FrameBrass", Palette.Hex("#B08A4A"), 0.65f);
            if (matFrame.HasProperty("_Metallic"))
            {
                matFrame.SetFloat("_Metallic", 0.85f);
                EditorUtility.SetDirty(matFrame);
            }
        }

        /// <summary>玻璃材质：走独立的 ShanhaiBamin/Glass（透明队列、不写深度）。</summary>
        static Material LoadOrCreateGlass(string name, Color color, float gloss)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var shader = Shader.Find("ShanhaiBamin/Glass");
            if (shader == null)
            {
                Debug.LogError("[SceneBuilder] 找不到 ShanhaiBamin/Glass，展柜会变成不透明块。");
                return LoadOrCreate(name, color, gloss);
            }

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

            mat.SetColor("_Color", color);
            mat.SetFloat("_Glossiness", gloss);
            mat.SetFloat("_RimPower", 3.5f);
            mat.SetFloat("_RimStrength", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material LoadOrCreate(string name, Color color, float gloss)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (existing != null)
            {
                // 已有材质也要重刷颜色：改色板之后如果不覆盖，场景看起来还是旧配色，
                // 而且不会有任何提示，只能靠肉眼比对才发现没生效
                if (existing.HasProperty("_Color"))
                {
                    existing.SetColor("_Color", color);
                    EditorUtility.SetDirty(existing);
                }
                return existing;
            }

            var shader = Shader.Find("ShanhaiBamin/Gallery");
            if (shader == null)
            {
                Debug.LogError("[SceneBuilder] 找不到 ShanhaiBamin/Gallery shader，材质会用默认 shader，颜色可能不对。");
                shader = Shader.Find("Standard");
            }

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

        /// <summary>墙 / 地 / 顶三类面用 ShanhaiBamin/Surface，图案编号 0 墙 1 地 2 顶 3 夯土。</summary>
        static Material LoadOrCreateSurface(string name, Color color, Color tint2, Color grout, Color brick, float gloss, float pattern)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var shader = Shader.Find("ShanhaiBamin/Surface");
            if (shader == null)
            {
                Debug.LogError("[SceneBuilder] 找不到 ShanhaiBamin/Surface shader，退回 ShanhaiBamin/Gallery。");
                return LoadOrCreate(name, color, gloss);
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                // 资产是旧 shader 建的（M_Wall 那一批），直接换掉，否则图案参数根本不存在
                mat.shader = shader;
            }

            mat.SetColor("_Color", color);
            mat.SetColor("_Tint2", tint2);
            mat.SetColor("_Grout", grout);
            if (mat.HasProperty("_Brick")) mat.SetColor("_Brick", brick);
            mat.SetFloat("_Glossiness", gloss);
            mat.SetFloat("_Pattern", pattern);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- 房间 ----------

        static void BuildRoom(RoomDef r, Transform parent, List<GalleryZone> zones)
        {
            var roomRoot = new GameObject($"Zone_{r.index}_{r.label}").transform;
            roomRoot.SetParent(parent, false);

            float cx = r.centerX;
            float halfD = r.depth * 0.5f;
            float southZ = r.centerZ - halfD;
            float northZ = r.centerZ + halfD;
            float halfW = r.width * 0.5f;

            // 地板与天花板
            if (r.round)
            {
                // 圆厅：地板和顶板都拿圆柱压扁，半径 6 正好接在走廊两端
                // （走廊 z 5..9 和 21..25，圆盘边缘 z=9 / z=21）。
                CubeOrDisc("Floor", r, -0.05f, 6.0f, 0.1f, matFloor, roomRoot);
                CubeOrDisc("Ceiling", r, r.height + 0.05f, 6.3f, 0.1f, matCeiling, roomRoot);
                BuildRoundWall(roomRoot, r);
                // 山厅配套：天井天空顶 + 南北两樘土楼式木门（石框、木门扇、匾额）
                HallMountainDecor.Build(roomRoot, r.centerX, r.centerZ, r.height);
            }
            else
            {
                Cube("Floor", new Vector3(cx, -0.05f, r.centerZ), new Vector3(r.width, 0.1f, r.depth), matFloor, roomRoot);
                Cube("Ceiling", new Vector3(cx, r.height + 0.05f, r.centerZ), new Vector3(r.width, 0.1f, r.depth), matCeiling, roomRoot);

                // 东西两侧墙（厝厅东墙通海厅、海厅西墙进厅、门厅东墙接出口）
                BuildSideWall("Wall_West", cx - halfW, r.centerZ, r.depth, r.height, r.westDoor, roomRoot);
                BuildSideWall("Wall_East", cx + halfW, r.centerZ, r.depth, r.height, r.eastDoor, roomRoot);

                // 南北墙
                if (r.southDoor)
                {
                    BuildWallWithDoor("Wall_South", cx, southZ, r.width, r.height, roomRoot);
                }
                else
                {
                    Cube("Wall_South", new Vector3(cx, r.height * 0.5f, southZ), new Vector3(r.width + WallThickness, r.height, WallThickness), matWall, roomRoot);
                }

                if (r.openNorth)
                {
                    // 海厅北面敞开，什么都不建
                }
                else if (r.northDoor)
                {
                    BuildWallWithDoor("Wall_North", cx, northZ, r.width, r.height, roomRoot);
                }
                else
                {
                    Cube("Wall_North", new Vector3(cx, r.height * 0.5f, northZ), new Vector3(r.width + WallThickness, r.height, WallThickness), matWall, roomRoot);
                }

                if (r.cornerCut > 0f)
                {
                    BuildCornerCuts(roomRoot, r);
                }

                if (r.skywell)
                {
                    BuildSkywell(roomRoot, r);
                }
            }

            // 区域定义：包围盒用来判断玩家在哪个厅
            var zoneGo = new GameObject("ZoneVolume");
            zoneGo.transform.SetParent(roomRoot, false);
            zoneGo.transform.position = new Vector3(cx, r.height * 0.5f, r.centerZ);

            var box = zoneGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(r.width, r.height, r.depth);

            var zone = zoneGo.AddComponent<GalleryZone>();
            var so = new SerializedObject(zone);
            so.FindProperty("zoneIndex").intValue = r.index;
            so.FindProperty("volume").objectReferenceValue = box;
            so.ApplyModifiedPropertiesWithoutUndo();

            zones.Add(zone);

            // 反射探针：没有它，器物在暗厅里只有一层死板的漫反射，看着像塑料。
            BuildReflectionProbe(roomRoot, r, zone);

            // 厅级环境声：每个厅一段循环底噪，音量靠距离衰减。
            // 挂在厅根节点而不是展台上——展台上的 AudioSource 是走近才响的讲解音，
            // 环境声要一进厅就在，两者用途不同。
            BuildRoomAmbience(roomRoot, r);
        }

        /// <summary>
        /// 厅级反射探针。
        ///
        /// 为什么用 Realtime 而不是烘焙：主光的颜色和强度由 LightingDirector
        /// 在运行时逐帧插值（走进海厅主光转冷蓝、走进厝厅转暖红），
        /// 烘死的 cubemap 是某一时刻的光，走两步就不对了。
        /// 所以设成 ViaScripting，由 GalleryZone 在玩家真正进厅时渲一次，
        /// 既不每帧重算，也不会拿到过期的反射。
        ///
        /// 盒投影必须开：大厅用球形投影的话，反射会像贴在一颗球上，
        /// 墙面和地面的反射方向全错。
        /// </summary>
        static void BuildReflectionProbe(Transform roomRoot, RoomDef r, GalleryZone zone)
        {
            var go = new GameObject("ReflectionProbe");
            go.transform.SetParent(roomRoot, false);
            go.transform.position = new Vector3(r.centerX, r.height * 0.5f, r.centerZ);

            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.size = new Vector3(r.width - 0.6f, r.height - 0.6f, r.depth - 0.6f);
            probe.boxProjection = true;
            probe.resolution = 128;   // 128 在头显里已经看不出块，256 的开销是四倍
            probe.hdr = false;        // 馆内没有超过 1 的亮部，LDR 省一半带宽
            probe.importance = 0;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.5f, 0.5f, 0.52f);
            probe.nearClipPlane = 0.1f;
            probe.farClipPlane = 60f;
            probe.shadowDistance = 0f; // 探针不画阴影，反射里有没有阴影肉眼分不出来

            // 器物是 XRGrabInteractable，属于动态物体，默认不进反射。
            // 打开之后邻台的器物会映在彼此的釉面上，代价只是刷新时多画几十个物体。
            probe.renderDynamicObjects = true;

            var so = new SerializedObject(zone);
            so.FindProperty("probe").objectReferenceValue = probe;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// 每个展厅的环境声。对应关系见 SOURCES.md：
        /// 门厅=静场暖色铺底（进馆先听磬，不放人群）、山厅=风（雾中山路）、
        /// 茶厅=火（炭焙）、厝厅=人群（市井）、海厅=海浪。
        /// 雨声留给走廊，因为福建多雨，但厅内不该下雨。
        ///
        /// 12/15 决定：整层撤掉。原来从进门到出门一直有声音——6 条廊的雨声 +
        /// 5 个厅的底噪 + 配乐，三层叠在一起，观众分不出哪层是展品、哪层是背景，
        /// 器物音效被糊在里面。现在只留器物音效与配乐，馆里安静下来。
        /// 要单独恢复某个厅，把 HallAmbience 打回 true 即可，代码原样都在。
        /// </summary>
        internal const bool HallAmbience = SceneAudioSwitches.HallAmbience;

        /// <summary>走廊雨声，12/15 与厅内底噪一起撤掉。单独想恢复只改这一处。</summary>
        internal const bool CorridorRain = SceneAudioSwitches.CorridorRain;

        static void BuildRoomAmbience(Transform roomRoot, RoomDef r)
        {
            if (!HallAmbience)
            {
                return;
            }

            string clipName = r.index switch
            {
                0 => "amb_intro",   // 门厅：安静的长音铺底，不抢开馆磬
                1 => "amb_wind",    // 山厅：山风穿雾
                2 => "amb_fire",    // 茶厅：炭焙火声
                3 => "amb_crowd",   // 厝厅：市井人声
                4 => "amb_sea",     // 海厅：海浪
                _ => null
            };

            if (string.IsNullOrEmpty(clipName))
            {
                return;
            }

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Resources/Audio/{clipName}.ogg");
            if (clip == null)
            {
                Debug.LogWarning($"[SceneBuilder] 找不到环境声 {clipName}.ogg，{r.label} 将没有声音");
                return;
            }

            var go = new GameObject("Ambience");
            go.transform.SetParent(roomRoot, false);
            go.transform.position = new Vector3(0f, r.height * 0.5f, r.centerZ);

            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = true;
            // 必须全 3D（spatialBlend = 1）。这个参数是 0~1 的 2D/3D 混合权重：
            // 0.35 的意思不是「偏 3D」，而是 65% 不随距离衰减——五个厅的底噪
            // 会同时以接近满音量叠在一起，进门就是一团嘈杂的糊声。
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = r.width * 0.6f;
            src.maxDistance = r.width * 1.8f;
            src.volume = 0.28f;         // 底噪要低，否则盖过讲解和交互反馈
        }

        /// <summary>
        /// 配乐总控。
        ///
        /// 与厅里的 Ambience 分开：环境声是 3D、按厅分布、走近才响；
        /// 配乐是全馆一条 2D 连续音轨，换厅不重来，否则两厅交界会反复淡入淡出。
        /// 曲目首尾在导出前做过 2 s 交叉缝合（Tools/film_encode.sh 里同款做法），
        /// loop 起来接缝听不出来。
        /// </summary>
        static void BuildMusicDirector(Transform root)
        {
            if (!SceneAudioSwitches.Music)
            {
                return;
            }

            var go = new GameObject("MusicDirector");
            go.transform.SetParent(root, false);

            var music = go.AddComponent<ShanhaiBamin.Environment.MusicDirector>();

            string[] names = { "music_a", "music_b", "music_c" };
            var so = new SerializedObject(music);
            var arr = so.FindProperty("tracks");
            arr.arraySize = names.Length;

            for (int i = 0; i < names.Length; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Resources/Audio/{names[i]}.ogg");
                if (clip == null)
                {
                    Debug.LogWarning($"[SceneBuilder] 缺少配乐 {names[i]}.ogg，第 {i + 1} 首留空");
                }

                arr.GetArrayElementAtIndex(i).objectReferenceValue = clip;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// 门楣比门洞长出多少，两端各一半、压进侧墙里。
        ///
        /// 12/14 实机：门楣原先严格等于门洞宽，跟两侧墙是三段平拼，接缝就在门洞
        /// 两根立柱的正上方。墙面图案按世界坐标算，接缝两侧本该连续，但三段
        /// 各自起算后木柱与砖缝正好错开半格，仰视看像同一段木纹贴了两遍。
        /// 过梁两端伸进侧墙，接缝就落到过梁背后，正面只看得到一条门楣。
        /// </summary>
        internal const float LintelOvershoot = 0.5f;

        /// <summary>
        /// 门楣比墙薄多少，两面各退一半（4 mm）。
        ///
        /// 第一版是往外凸 3 cm 当作线脚，实机仰视时它那两面侧壁被光压成两竖条暗缝，
        /// 比接缝本身还显眼。改成微退：正面仍贴着墙面，但错开 4 mm 深度，
        /// 既不与墙共面争深度，也不会在门洞边立起一道 3 cm 的坎。
        /// </summary>
        internal const float LintelRecess = 0.008f;

        /// <summary>
        /// 门楣底面比门洞高再下沉 4 mm。
        /// DoorHeight 与 CorridorHeight 都是 3.4，门楣底面和走廊顶板底面正好共面，
        /// 两者在走廊口重叠 0.18 m，仰视时两层像素互相争深度，渲出来是一排锯齿。
        /// 门楣压住走廊顶，两层错开 4 mm 就稳定了，肉眼看不出来。
        /// </summary>
        internal const float LintelDrop = 0.004f;

        /// <summary>
        /// 东西侧墙。door=true 时在墙中央（沿 Z 居中）开一道 DoorWidth 宽的门洞，
        /// 用前后两段 + 门楣拼，跟南北墙一个做法。
        /// </summary>
        static void BuildSideWall(string name, float x, float centerZ, float depth, float height, bool door, Transform parent)
        {
            if (!door)
            {
                Cube(name, new Vector3(x, height * 0.5f, centerZ), new Vector3(WallThickness, height, depth + WallThickness), matWall, parent);
                return;
            }

            float sideDepth = (depth - DoorWidth) * 0.5f;
            if (sideDepth > 0.01f)
            {
                Cube($"{name}_S", new Vector3(x, height * 0.5f, centerZ - (DoorWidth * 0.5f + sideDepth * 0.5f)),
                    new Vector3(WallThickness, height, sideDepth), matWall, parent);
                Cube($"{name}_N", new Vector3(x, height * 0.5f, centerZ + (DoorWidth * 0.5f + sideDepth * 0.5f)),
                    new Vector3(WallThickness, height, sideDepth), matWall, parent);
            }

            float lintelHeight = height - DoorHeight;
            if (lintelHeight > 0.01f)
            {
                float lh = lintelHeight + LintelDrop;
                Cube($"{name}_Lintel", new Vector3(x, DoorHeight - LintelDrop + lh * 0.5f, centerZ),
                    new Vector3(WallThickness - LintelRecess, lh, DoorWidth + LintelOvershoot), matWall, parent);
            }
        }

        /// <summary>南北墙，中央开 3.0 × 3.4 的门洞。用左右两段 + 门楣三段拼，不用布尔运算。</summary>
        static void BuildWallWithDoor(string name, float cx, float z, float width, float height, Transform parent)
        {
            float sideWidth = (width - DoorWidth) * 0.5f;
            if (sideWidth <= 0f)
            {
                sideWidth = 0f;
            }

            if (sideWidth > 0.01f)
            {
                Cube($"{name}_L", new Vector3(cx - (DoorWidth * 0.5f + sideWidth * 0.5f), height * 0.5f, z),
                    new Vector3(sideWidth, height, WallThickness), matWall, parent);
                Cube($"{name}_R", new Vector3(cx + (DoorWidth * 0.5f + sideWidth * 0.5f), height * 0.5f, z),
                    new Vector3(sideWidth, height, WallThickness), matWall, parent);
            }

            float lintelHeight = height - DoorHeight;
            if (lintelHeight > 0.01f)
            {
                float lh = lintelHeight + LintelDrop;
                Cube($"{name}_Lintel", new Vector3(cx, DoorHeight - LintelDrop + lh * 0.5f, z),
                    new Vector3(DoorWidth + LintelOvershoot, lh, WallThickness - LintelRecess), matWall, parent);
            }
        }

        /// <summary>
        /// 圆厅墙体（山厅）：一整圈「土楼内景」环绕壁画，半径 5.85（与旧 24 段
        /// 薄板的内表面齐平），圆心 (0, centerZ)。
        ///
        /// 用一张 5.8:1 的长卷（3704×636）沿柱面 UV 绕满一周：u = (角度-90°)/360°，
        /// 接缝正好落在正北门洞的 30° 空缺里，站在厅里看不到拼缝。画里的底层
        /// 夯土墙与石基、二三层木廊、红灯笼与晾衣，就是站在土楼天井里抬头看到
        /// 的那一圈；中间还摆着土楼剖面模型，人走在环里像给内景围住。
        ///
        /// 南北两个门洞（90°±15°、270°±15°）在 3.4 m 以下留空，门洞上方继续
        /// 用同一长卷把墙面补到顶（代替原来的白墙过梁），墙是一张不断开的画。
        /// </summary>
        static void BuildRoundWall(Transform parent, RoomDef r)
        {
            const float radius = 5.85f;   // 旧弧段中心 6.0、厚 0.3 → 内表面 5.85
            const int divisions = 144;    // 每 2.5° 一段，75/90/105 都落在格点上
            const float stepDeg = 360f / divisions;

            var root = new GameObject("Wall_Round").transform;
            root.SetParent(parent, false);

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var norms = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i < divisions; i++)
            {
                float d0 = i * stepDeg;
                float d1 = d0 + stepDeg;
                float mid = (d0 + d1) * 0.5f;

                // 南门 270°±15°、北门 90°±15°：3.4 m 以下留出门洞，以上照画
                bool inDoor = (mid > 75f && mid < 105f) || (mid > 255f && mid < 285f);
                float y0 = inDoor ? DoorHeight : 0f;
                float y1 = r.height;

                float a0 = d0 * Mathf.Deg2Rad;
                float a1 = d1 * Mathf.Deg2Rad;

                // u 从正北门洞（90°）起算为 0，绕一圈到 1：首尾接缝藏在门洞里。
                // 每格单独把 u1 算成 u0 + 步长并夹在 1，跨 90° 的那一格不会拉花。
                float u0 = Mathf.Repeat((d0 - 90f) / 360f, 1f);
                float u1 = Mathf.Min(1f, u0 + stepDeg / 360f);

                int b = verts.Count;
                verts.Add(new Vector3(r.centerX + radius * Mathf.Cos(a0), y0, r.centerZ + radius * Mathf.Sin(a0)));
                verts.Add(new Vector3(r.centerX + radius * Mathf.Cos(a0), y1, r.centerZ + radius * Mathf.Sin(a0)));
                verts.Add(new Vector3(r.centerX + radius * Mathf.Cos(a1), y0, r.centerZ + radius * Mathf.Sin(a1)));
                verts.Add(new Vector3(r.centerX + radius * Mathf.Cos(a1), y1, r.centerZ + radius * Mathf.Sin(a1)));

                uvs.Add(new Vector2(u0, y0 / r.height));
                uvs.Add(new Vector2(u0, 1f));
                uvs.Add(new Vector2(u1, y0 / r.height));
                uvs.Add(new Vector2(u1, 1f));

                // 法线朝厅心，灯才照得亮这幅画
                norms.Add(new Vector3(-Mathf.Cos(a0), 0f, -Mathf.Sin(a0)));
                norms.Add(new Vector3(-Mathf.Cos(a0), 0f, -Mathf.Sin(a0)));
                norms.Add(new Vector3(-Mathf.Cos(a1), 0f, -Mathf.Sin(a1)));
                norms.Add(new Vector3(-Mathf.Cos(a1), 0f, -Mathf.Sin(a1)));

                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
            }

            var mesh = new Mesh { name = "Wall_Round_Mural" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            const string meshPath = "Assets/_Project/Art/Meshes/Wall_Round_Mural.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            // 壁画材质与贴图：一次建好，之后每次重建场景只更新引用
            const string matPath = MaterialDir + "/M_Z1_RoundMural.mat";
            var pano = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/_Project/Art/Textures/Murals/RoundWall_TulouPanorama.jpg");
            var shader = Shader.Find("ShanhaiBamin/Mural");
            if (shader == null || pano == null)
            {
                Debug.LogWarning("[SceneBuilder] 山厅环绕壁画缺 shader 或贴图，圆墙退回白灰墙");
                for (int i = 0; i < divisions; i++)
                {
                    float d = i * stepDeg + stepDeg * 0.5f;
                    float mid = d;
                    if ((mid > 75f && mid < 105f) || (mid > 255f && mid < 285f)) continue;
                    float a = d * Mathf.Deg2Rad;
                    float segLen = 2f * radius * Mathf.Sin(Mathf.PI / divisions) * 1.05f;
                    Cube($"Arc_{i:00}", new Vector3(r.centerX + radius * Mathf.Cos(a), r.height * 0.5f, r.centerZ + radius * Mathf.Sin(a)),
                        new Vector3(segLen, r.height, WallThickness), matWall, root)
                        .transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                }
                return;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "M_Z1_RoundMural" };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            mat.SetTexture("_MainTex", pano);
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_Glossiness", 0.04f);
            mat.SetFloat("_Emission", 0.16f);
            EditorUtility.SetDirty(mat);

            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = root.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            root.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>
        /// 厝厅的四道切角斜墙：每个墙角放一条 45° 短墙（弦长 3.68 m），
        /// 把矩形的四个直角切成八角形的四个斜面。
        /// 斜墙内侧才是可走区域，墙角外的三角死区玩家进不去。
        /// 角落展台在 (±5.33, ±4)，离切线还有 1 m 余量，不用挪。
        /// </summary>
        static void BuildCornerCuts(Transform roomRoot, RoomDef r)
        {
            var root = new GameObject("Wall_CornerCuts").transform;
            root.SetParent(roomRoot, false);

            float halfW = r.width * 0.5f;
            float halfD = r.depth * 0.5f;
            float cut = r.cornerCut;               // 切角直角边长（厝厅 2.6，海厅 4.2）
            float chord = cut * Mathf.Sqrt(2f) + 0.1f; // 斜墙长度，多 4% 防拼缝

            // 四个角：(+x,+z) (+x,-z) (-x,+z) (-x,-z)
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0) ? 1f : -1f;
                float sz = (i < 2) ? 1f : -1f;

                // 弦中点：角点往中心方向各收 cut 的一半
                var mid = new Vector3(r.centerX + sx * (halfW - cut * 0.5f), r.height * 0.5f, r.centerZ + sz * (halfD - cut * 0.5f));
                var wall = Cube($"Cut_{i:00}", mid, new Vector3(chord, r.height, WallThickness), matWall, root);

                // 墙面法线朝厅心：45° 斜墙，朝向按象限镜像
                wall.transform.localRotation = Quaternion.LookRotation(new Vector3(-sx, 0f, -sz));
            }
        }

        /// <summary>
        /// 厝厅的天井：中央 4×4 的屋顶开口，四周一圈女儿墙，
        /// 顶上一盏大角度射灯从洞口直灌下来，模拟闽南天井的"四水归堂"采光。
        ///
        /// 原来的整块天花板要先删掉，换成四块围着洞口拼的板——
        /// 直接在整板上开洞做不了布尔运算，拼板是唯一的办法。
        /// </summary>
        static void BuildSkywell(Transform roomRoot, RoomDef r)
        {
            var old = roomRoot.Find("Ceiling");
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            const float holeHalf = 2f;   // 开口半宽，4×4
            float halfW = r.width * 0.5f;
            float halfD = r.depth * 0.5f;
            float y = r.height + 0.05f;

            // 东西两块通长板
            Cube("Ceiling_W", new Vector3(r.centerX - (holeHalf + halfW) * 0.5f, y, r.centerZ),
                new Vector3(halfW - holeHalf, 0.1f, r.depth), matCeiling, roomRoot);
            Cube("Ceiling_E", new Vector3(r.centerX + (holeHalf + halfW) * 0.5f, y, r.centerZ),
                new Vector3(halfW - holeHalf, 0.1f, r.depth), matCeiling, roomRoot);
            // 南北两块补在开口上下：从厅墙一直铺到洞口边。
            // 12/12 晚的第一版把板长写成了 holeHalf，洞口南北各漏出一条
            // 2×4 m 的天窗——天空直接从展厅顶上透进来。
            float nsLen = halfD - holeHalf;
            Cube("Ceiling_S", new Vector3(r.centerX, y, r.centerZ - holeHalf - nsLen * 0.5f),
                new Vector3(holeHalf * 2f, 0.1f, nsLen), matCeiling, roomRoot);
            Cube("Ceiling_N", new Vector3(r.centerX, y, r.centerZ + holeHalf + nsLen * 0.5f),
                new Vector3(holeHalf * 2f, 0.1f, nsLen), matCeiling, roomRoot);

            // 女儿墙：洞口四周一圈 0.5 m 高的矮墙，防"屋顶上开天窗没有边"的裸感
            float py = y + 0.25f;
            Cube("SkywellParapet_W", new Vector3(r.centerX - holeHalf - 0.04f, py, r.centerZ), new Vector3(0.08f, 0.5f, holeHalf * 2f + 0.16f), matPlinth, roomRoot);
            Cube("SkywellParapet_E", new Vector3(r.centerX + holeHalf + 0.04f, py, r.centerZ), new Vector3(0.08f, 0.5f, holeHalf * 2f + 0.16f), matPlinth, roomRoot);
            Cube("SkywellParapet_S", new Vector3(r.centerX, py, r.centerZ - holeHalf - 0.04f), new Vector3(holeHalf * 2f + 0.16f, 0.5f, 0.08f), matPlinth, roomRoot);
            Cube("SkywellParapet_N", new Vector3(r.centerX, py, r.centerZ + holeHalf + 0.04f), new Vector3(holeHalf * 2f + 0.16f, 0.5f, 0.08f), matPlinth, roomRoot);

            // 天光：从洞口正上方直灌。厅高 6.5，灯放到 8.5 高，光斑直径正好罩住天井地面
            var sky = new GameObject("SkywellLight");
            sky.transform.SetParent(roomRoot, false);
            sky.transform.position = new Vector3(r.centerX, r.height + 2f, r.centerZ);
            sky.transform.LookAt(new Vector3(r.centerX, 0f, r.centerZ));

            var light = sky.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 55f;
            light.range = 14f;
            light.intensity = 4.5f;
            light.color = new Color(1f, 0.97f, 0.90f);
            // 同茶厅顶光：3 m 宽的船投一片软影很好看，但射灯阴影是按整灯
            // 渲 cube map 的，预览与 Quest 都扛不住。船的立体感靠双灯照明补。
            light.shadows = LightShadows.None;

            // 洞口正上方 3.5 m 铺一张天顶图。原来抬头看到的是相机背景色的
            // 一整块纯蓝，天井开口就像一块贴上去的色板，没有"天"的感觉。
            // 板做到 12×12，走到洞口边低头或侧头看都不会穿帮。
            BuildBackdrop("SkywellSky", roomRoot,
                new Vector3(r.centerX, r.height + 3.5f, r.centerZ),
                new Vector2(12f, 12f), Quaternion.Euler(90f, 0f, 0f),
                "Skywell_Sky.png", Color.white);
        }

        /// <summary>圆厅用的扁圆盘（地板/顶板）。圆柱默认直径 1 高 2，缩放换成半径 r、厚 t。</summary>
        static GameObject CubeOrDisc(string name, RoomDef r, float y, float radius, float thickness, Material mat, Transform parent)
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = name;
            disc.transform.SetParent(parent, false);
            disc.transform.position = new Vector3(r.centerX, y, r.centerZ);
            disc.transform.localScale = new Vector3(radius * 2f, thickness * 0.5f, radius * 2f);

            var mr = disc.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
            }

            // 圆柱侧面的 CapsuleCollider 在压扁后是个薄饼且不贴合盘缘，
            // 所以当初在这里删掉了它——但删掉后山厅地板就没有任何碰撞，
            // 玩家一走进圆厅就穿过地板掉出场景。换成一个覆盖整盘的
            // BoxCollider（Cube 的做法）：薄饼高度只有 10 cm，方形盒在
            // 圆盘内的四个角略微探出盘缘，但那正是墙脚线以内，走不进去。
            var col = disc.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
            var box = disc.AddComponent<BoxCollider>();
            box.size = new Vector3(radius * 2f, thickness, radius * 2f);

            return disc;
        }

        /// <summary>
        /// 一段走廊：地板 + 天花 + 两侧墙，按 起点→终点 定向。
        ///
        /// 早先只支持南北向（zStart/zEnd），平面改成 U 形之后东廊是东西向的，
        /// 干脆换成线段：方向由两端点定，宽度沿 Cross(up, dir) 铺开。
        /// Cube() 摆的是世界坐标，所以墙和中段都要自己换算到世界位置再转。
        /// </summary>
        static void BuildCorridor(Vector3 a, Vector3 b, Transform parent)
        {
            Vector3 delta = b - a;
            float length = delta.magnitude;
            if (length < 0.01f)
            {
                return;
            }

            Vector3 dir = delta / length;
            Vector3 mid = (a + b) * 0.5f;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

            var corridor = new GameObject($"Corridor_{a.x:0}_{a.z:0}__{b.x:0}_{b.z:0}").transform;
            corridor.SetParent(parent, false);

            var floor = Cube("Floor", mid + Vector3.down * 0.05f,
                new Vector3(CorridorWidth, 0.1f, length), matFloor, corridor);
            floor.transform.rotation = rot;

            var ceil = Cube("Ceiling", mid + Vector3.up * (CorridorHeight + 0.05f),
                new Vector3(CorridorWidth, 0.1f, length), matCeilingLow, corridor);
            ceil.transform.rotation = rot;

            // 门槛石：山厅是圆盘地板，盘边在门洞两侧比走廊端面缩进约 0.19 m，
            // 露出两块楔形天光缝（人在走廊望向圆厅时看得一清二楚）。两端各铺
            // 一条 0.6 m 的地板补掉它，顺带把直墙厅门洞下墙厚处的潜在地缝
            // 一起封死。顶面抬高 5 mm：叠在厅地板上方不会 z-fighting，
            // 看起来是一道磨旧的门槛石，福建老宅门口本来就有。
            foreach (var end in new[] { a, b })
            {
                var sill = Cube("Floor_Sill", end + Vector3.up * -0.045f,
                    new Vector3(CorridorWidth, 0.1f, 0.6f), matFloor, corridor);
                sill.transform.rotation = rot;
            }

            float halfW = CorridorWidth * 0.5f;
            float wallLen = length + 0.7f;
            // 侧墙往两端各多伸 0.35 m，插进门洞里。圆墙和走廊墙在门洞两侧
            // 接不上（圆的边缘在门洞处比走廊端面缩进去约 0.2 m），插进去一段
            // 既是门框边墩，也顺手把别的厅的门洞边缝一起消了。
            var west = Cube("Wall_West", mid + right * -halfW + Vector3.up * (CorridorHeight * 0.5f),
                new Vector3(WallThickness, CorridorHeight, wallLen), matWall, corridor);
            west.transform.rotation = rot;

            var east = Cube("Wall_East", mid + right * halfW + Vector3.up * (CorridorHeight * 0.5f),
                new Vector3(WallThickness, CorridorHeight, wallLen), matWall, corridor);
            east.transform.rotation = rot;

            // 走廊放雨声：福建多雨，厅内不宜下雨，走廊正好作为气候过渡。
            // 同时它把相邻两个厅的底噪隔开，避免两段环境声在门洞处直接拼接。
            // 12/15：随厅内底噪一起撤。两层都去掉后只剩配乐，走廊再挂雨声反而
            // 成了全馆最响的一段，把「安静」做成了「一会儿有雨一会儿没雨」。
            var rain = CorridorRain
                ? AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Resources/Audio/amb_rain.ogg")
                : null;
            if (rain != null)
            {
                var go = new GameObject("Ambience_Rain");
                go.transform.SetParent(corridor, false);
                go.transform.position = mid + Vector3.up * (CorridorHeight * 0.5f);

                var src = go.AddComponent<AudioSource>();
                src.clip = rain;
                src.loop = true;
                src.playOnAwake = true;
                // 同 BuildRoomAmbience：全 3D 才随距离衰减；0.25 会让六条走廊的雨声满音量叠在一起
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 3f;
                src.maxDistance = 12f;
                src.volume = 0.18f;   // 走廊是过渡空间，雨声要压得比厅内更轻
            }
        }

        static void BuildSeaView(Transform parent)
        {
            var seaRoot = new GameObject("SeaView").transform;
            seaRoot.SetParent(parent, false);

            // 远景海面：一块大平面，位置在海厅北侧外面。
            // 茶厅拉长 6 m 后海厅北墙移到 z=79，海面跟着外推。
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "SeaPlane";
            plane.transform.SetParent(seaRoot, false);
            // 海面只比地板低 15 cm：原来低 0.6 m，站在厅里近处海面全被地板边缘挡住，
            // 只剩远处一条窄窄的蓝带，看着像贴了张海的照片。
            plane.transform.position = new Vector3(30f, -0.15f, 115f);
            plane.transform.localScale = new Vector3(40f, 1f, 12f);

            var col = plane.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Sea.mat");
            if (mat == null)
            {
                mat = new Material(Shader.Find("ShanhaiBamin/SeaWater") ?? Shader.Find("Standard")) { name = "M_Sea" };
                AssetDatabase.CreateAsset(mat, $"{MaterialDir}/M_Sea.mat");
            }
            else if (Shader.Find("ShanhaiBamin/SeaWater") != null && mat.shader != Shader.Find("ShanhaiBamin/SeaWater"))
            {
                mat.shader = Shader.Find("ShanhaiBamin/SeaWater");
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", new Color(0.22f, 0.38f, 0.48f));
            }
            if (mat.HasProperty("_Glossiness"))
            {
                mat.SetFloat("_Glossiness", 0.55f);
            }
            if (mat.HasProperty("_HazeColor"))
            {
                mat.SetColor("_HazeColor", new Color(0.59f, 0.71f, 0.76f));
            }
            EditorUtility.SetDirty(mat);

            var mr = plane.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            // 观海边界：海厅北面按设计敞开，但地板到 z=61 就完了，海面又没有
            // 碰撞体——玩家从敞开处走出去会掉穿海面落进虚空，再也回不来。
            // 石缘、矮栏与门洞框架由 HallSeaView 负责；这里只留隐形挡墙。
            var blocker = new GameObject("SeaEdgeBlocker");
            blocker.transform.SetParent(seaRoot, false);
            blocker.transform.position = new Vector3(30f, 3f, 61.1f);
            var blockerBox = blocker.AddComponent<BoxCollider>();
            blockerBox.size = new Vector3(12.2f, 6f, 0.4f);

            // 远岛：原来这里摆三块压扁的长方体，想用"比海浅、比天深"的色块
            // 撑出远近。实际看是三块硬边的灰砖头浮在海平线上——12/13 加了远景板，
            // 远岛的剪影已经画进图里（还带雾化），这三块就没有存在的意义了，
            // 一并撤掉。M_SeaFar 材质仍留在工程里，别的远景还要用。

            // 北面望出去：170 m 外一块 800×250 的海天远景板。
            // 宽高比仍是 2048:640 = 3.2，地平线落在板高 51.6% 处；
            // 板心 y=3.85 时地平线正好在 -0.15 m（与满潮海面同高）。
            // 放大到 800 m 宽后，70° FOV 抬头、贴近栏边斜看都看不到板边。
            BuildBackdrop("SeaBackdrop", seaRoot,
                new Vector3(30f, 3.85f, 170f),
                new Vector2(800f, 250f), Quaternion.identity,
                "FarSea_Sky.png", Color.white);

            // 观海廊：双墩 + 双柱 + 条石过梁 + 红砖墙额 + 青瓦小檐 + 条石矮栏 + 匾额
            HallSeaView.Build(seaRoot);
        }

        /// <summary>
        /// 远景贴图板：一块不吃光、不投影的平面，把画好的远景当成"远处真的有的东西"。
        ///
        /// 用 Quad 而不是 Cube：Cube 有六个面、还带 BoxCollider，远景板两样都不需要。
        /// 碰撞体一律删掉，否则玩家走到海厅边会撞在 170 m 外的空气上。
        /// </summary>
        static GameObject BuildBackdrop(string name, Transform parent, Vector3 pos, Vector2 size,
            Quaternion rot, string textureName, Color tint)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.position = pos;
            quad.transform.rotation = rot;
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);

            var col = quad.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = LoadOrCreateBackdrop($"M_{name}", textureName, tint);

            // 远景板只负责"看得见"：不投影、不接受阴影。
            // 影子里落进来一块 240 m 宽的方形影子，比没有影子难看十倍。
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return quad;
        }

        static Material LoadOrCreateBackdrop(string name, string textureName, Color tint)
        {
            string path = $"{MaterialDir}/{name}.mat";

            var shader = Shader.Find("ShanhaiBamin/Backdrop");
            if (shader == null)
            {
                // 兜底用 Unlit/Texture：至少颜色是对的，只是会变成双面渲染。
                Debug.LogError("[SceneBuilder] 找不到 ShanhaiBamin/Backdrop，远景板退回 Unlit/Texture。");
                shader = Shader.Find("Unlit/Texture");
            }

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

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Textures/Generated/{textureName}");
            if (tex == null)
            {
                Debug.LogError($"[SceneBuilder] 缺远景贴图 Assets/_Project/Art/Textures/Generated/{textureName}");
            }

            mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Tint"))
            {
                mat.SetColor("_Tint", tint);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- 展位 ----------

        static void BuildPlinths(Transform parent)
        {
            var plinthRoot = new GameObject("Plinths").transform;
            plinthRoot.SetParent(parent, false);

            int count = 0;
            for (int i = 0; i < Rooms.Length; i++)
            {
                var r = Rooms[i];
                if (r.index == 0 || r.index == 5)
                {
                    continue; // 门厅只放展终指示，尾厅只放回望与留言，都不摆展台
                }

                bool longHall = r.depth > r.width * 1.4f;

                // 横向间距：宽厅不再贴着四角摆。原来 offsetX = 宽/3，厝厅到了 5.3、
                // 海厅 6.7，展台散在四角，观众沿中轴直走一个都碰不到——"不在动线上"。
                // 改成宽/5.5（厝厅 2.9、海厅 3.6），展台分成东西两列夹着中央通道，
                // 走一步一件，跟茶厅画廊式一个道理。
                float offsetX = longHall ? r.width / 3f : r.width * 0.18f;
                float offsetZ = r.depth / 3f;

                // 本厅实际摆下的展台，最后统一转向用
                var roomPlinths = new List<Transform>();

                // 5 个展位：东西两列（西二东三），中路留空走人。
                Vector2[] slots =
                {
                    new Vector2(-1f, -1f),
                    new Vector2(1f, -1f),
                    new Vector2(-1f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(1f, 0f),
                };

                // 长厅（茶厅 9×18）用画廊式排布：沿长轴左右交替、贴两边墙，
                // 中间留 3 米通道。四角摆法在 18 米进深里会显得空，观众站在门口
                // 只看得到两个台子，剩下三个被墙角的暗处吃掉。
                if (longHall)
                {
                    slots = new Vector2[]
                    {
                        new Vector2(-0.86f, -0.84f),
                        new Vector2(0.86f, -0.42f),
                        new Vector2(-0.86f, 0.00f),
                        new Vector2(0.86f, 0.42f),
                        new Vector2(-0.86f, 0.84f),
                    };
                }

                // 厝厅：南门在正南（x=0），东门在正东（z=53）——厅内两条不能占的
                // 走线是 x=0（南北向）和 z=53（去东门的东西向）。12/13 实机：
                // 北半三台挤在 (±2.88, 53~55.2)，正压在去东门的路线上，观众要侧身绕。
                // 收进四角：南两件贴南墙根，北两件退到 55.6 让出 z=53 走带，
                // 第五件放到东北角贴东墙，跟北东件凑成一组但不挡门（东门洞 z 51.5~54.5）。
                // 通柜上了北墙（见 HallVitrine），柜前仍留 2.3 m 站位。
                if (r.index == 3)
                {
                    slots = new Vector2[]
                    {
                        new Vector2(-1.30f, -1.08f),
                        new Vector2(1.30f, -1.08f),
                        new Vector2(-1.35f, 0.65f),
                        new Vector2(1.35f, 0.65f),
                        new Vector2(1.95f, 0.50f),
                    };
                }

                // 海厅：北段整片让给福船、尾厅和望海，器物全挤在南段，
                // 而且主要排在东侧——西侧北端是尾厅结语墙，摆一件台子就挡住
                // 从南门望过去的那条视线（实机截图里那块玻璃正好糊在结语墙上）。
                // 0 号位是福船船台（下面跳过不建）。
                if (r.index == 4)
                {
                    // 展柜整体向后（东，+x）退 1.2 m：原来四台玻璃柜停在厅中腰，
                    // 站在西门看蚵壳墙，柜子正好挡在窗与匾之间。1.2 / offsetX(3.6) = 0.333。
                    const float back = 1.2f / 3.6f;
                    slots = new Vector2[]
                    {
                        new Vector2(0f + back, -1f),
                        new Vector2(1f + back, -1f),
                        new Vector2(1f + back, -0.45f),
                        new Vector2(1f + back, 0f),
                        new Vector2(-1f + back, -0.9f),
                    };
                }

                for (int s = 0; s < slots.Length; s++)
                {
                    // 海厅 0 号槽位让位给福船大件的船台（名字 Plinth_15_Z4
                    // 由 BuildHeroFuchuan 自己建），这里只跳过不编号
                    if (r.index == 4 && s == 0)
                    {
                        count++;
                        continue;
                    }

                    float x = r.centerX + slots[s].x * offsetX;
                    float z = r.centerZ + slots[s].y * offsetZ;
                    BuildSinglePlinth(plinthRoot, i, count, x, z, r.height);
                    roomPlinths.Add(plinthRoot.Find($"Plinth_{count:00}_Z{i}"));
                    count++;
                }

                // 山厅改圆厅后，展位沿半径 4.4 m 的圆周摆：东西各一对、正东一个，
                // 南北两门的走线（x=0）上不摆任何东西，进门抬眼正对中央的土楼剖面。
                if (r.round)
                {
                    float[,] roundLayout =
                    {
                        {  4.40f,  0.00f },
                        {  3.37f,  2.83f },
                        { -3.37f,  2.83f },
                        { -3.37f, -2.83f },
                        {  3.37f, -2.83f },
                    };

                    for (int s = 0; s < 5; s++)
                    {
                        // 展台命名规则是 Plinth_{编号:00}_Z{厅号}，三部分都要对上
                        var p = plinthRoot.Find($"Plinth_{count - 5 + s:00}_Z{r.index}");
                        if (p == null)
                        {
                            Debug.LogWarning($"[SceneBuilder] 找不到 Plinth_{count - 5 + s:00}_Z{r.index}，山厅展位未重排");
                            continue;
                        }

                        var pos = new Vector3(r.centerX + roundLayout[s, 0], 0f, r.centerZ + roundLayout[s, 1]);
                        p.localPosition = pos;

                        var spot = p.Find("Spot");
                        if (spot != null)
                        {
                            spot.position = new Vector3(pos.x, Mathf.Min(3.2f, r.height - 0.4f), pos.z);
                        }
                    }
                }

                // 摆完之后统一转向：每个展台的 -Z（铭牌面）朝厅心。
                // 原来所有铭牌都朝正南，站在厅中间走的时候，东西两侧与圆厅北半
                // 的牌子全是背对观众——只能看到一块空黑板。
                // 朝厅心等于"朝中间那条路"，四角台是斜向内，茶厅两列是正对通道。
                // 长厅（茶厅 9×18）不能按“朝厅心”转：厅心在九米外的正前方，
                // 每座台子都被转成朝长廊轴线，铭牌侧对通道——从南门走进来只看到牌的边。
                // 长厅改成“朝中间通道、同时朝南门（进厅方向）各偏 45°”：
                // 进门一路都是正面，站到台边侧头也读得到。
                // （longHall 在上面算间距时已经定过，这里不再重复声明）

                foreach (var p in roomPlinths)
                {
                    if (p == null)
                    {
                        continue;
                    }

                    Vector3 face;
                    if (r.index == 4)
                    {
                        // 海厅横置在东臂，观众从西门进来往东走：铭牌一律朝西，
                        // 进门第一眼全是正面。「朝厅心」在这里不成立——
                        // 厅心不是走线，南侧一排台子会全转成朝北的侧脸。
                        face = new Vector3(-1f, 0f, 0f);
                    }
                    else if (longHall)
                    {
                        float lateral = -Mathf.Sign(p.position.x - r.centerX);   // 指向中间通道
                        face = new Vector3(lateral * 0.7071f, 0f, -0.7071f); // -Z 为南（门口）
                    }
                    else
                    {
                        var d = new Vector3(p.position.x - r.centerX, 0f, p.position.z - r.centerZ);
                        if (d.sqrMagnitude < 0.01f)
                        {
                            continue;
                        }
                        face = -d.normalized;   // 铭牌法线指向厅心
                    }

                    // 铭牌长在局部 -Z 面上：把 +Z 转到 -face，-Z 就正对 face
                    p.rotation = Quaternion.LookRotation(-face, Vector3.up);
                }
            }

            Debug.Log($"[SceneBuilder] 展位 {count} 个");
        }

        static void BuildSinglePlinth(Transform parent, int zoneIndex, int number, float x, float z, float roomHeight)
        {
            var go = new GameObject($"Plinth_{number:00}_Z{zoneIndex}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, 0f, z);

            // 台体：1.0 × 1.1 × 1.0。厅放大之后 0.8 的台子在 16 米宽的厅里显得很小。
            // 12/13 实机看：0.95 台面在大屏 VR 里低于视线很多，展品要弯腰看——
            // 抬到 1.1（博物馆标准视线高度的下沿），器物再叠在台面上正好落进视野。
            // 注意 Cube() 是按世界坐标摆的（建墙时父节点都在原点，所以一直没暴露），
            // 这里的父节点已经挪到 (x,0,z)，必须再补一次 localPosition，
            // 否则二十个台体会全部堆在世界原点——表现是器物悬空、地上只剩射灯光斑。
            var body = Cube("Body", Vector3.zero, new Vector3(1.0f, 1.1f, 1.0f), matPlinth, go.transform);
            body.transform.localPosition = new Vector3(0f, 0.55f, 0f);

            // 铭牌：贴在正面（朝南），向上仰 18 度。
            // 12/13 实机：原来 -15 度是朝下倾的，站在 1.6 m 视线高度看 0.9 m 的牌子
            // 正好是掠射角，字被压扁、发暗，读不出来。改成向上仰，正对站立视线。
            var plate = Cube("Plate", Vector3.zero, new Vector3(0.42f, 0.2f, 0.02f), matPlate, go.transform);
            plate.transform.localPosition = new Vector3(0f, 0.9f, -0.52f);
            plate.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);

            // 射灯：展台正上方，朝下打
            var spotGo = new GameObject("Spot");
            spotGo.transform.SetParent(go.transform, false);
            spotGo.transform.position = new Vector3(x, Mathf.Min(3.2f, roomHeight - 0.4f), z);
            spotGo.transform.LookAt(new Vector3(x, 1.1f, z));

            var light = spotGo.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 38f;
            light.range = 5f;
            light.intensity = 2.6f;   // 12/13：加玻璃罩后柜内偏暗，从 2.1 提到 2.6，仍不进投影（Quest 上 20 盏投影扛不住）
            light.color = new Color(1f, 0.94f, 0.85f);
            light.shadows = LightShadows.None; // 20 盏投影在 Quest 上是吃不消的，实测后再定

            // 展柜：台面以上的玻璃罩 + 黄铜边框（放最后建，方便在 Hierarchy 里单独调）
            BuildGlassCase(go.transform);
        }

        /// <summary>
        /// 展柜玻璃罩：台面 (y=1.1) 上罩一个 0.92 × 0.64 × 0.92 的盒子，
        /// 四角黄铜立柱 + 上下各一圈横档，玻璃片比边框缩进半个厚度避免 Z-fighting。
        ///
        /// 玻璃不带碰撞体：器物自己的 Collider 在台面上，
        /// 玻璃若带碰撞会挡住抓取射线，表现是"隔着玻璃抓不到展品"。
        /// </summary>
        /// <summary>
        /// 按器物实际尺寸重做玻璃罩。
        ///
        /// 原来所有展柜都是固定的 0.92 × 0.92 × 0.64。器物是分批加的，
        /// 一旦高过罩顶或宽过半米（送王船的桅杆、船身就从玻璃里扎出来），
        /// 玻璃罩被模型穿过去，比没有罩子还难看。
        /// 这里在器物建完之后统一量一遍：罩子按器物包围盒加 6 cm 余量重做，
        /// 台体跟着长一圈、铭牌挪到新的台沿，信息卡片推到罩子前方并压到 1.6 m 平视高度。
        ///
        /// 于是展柜不再全是同一个方盒子：长条船得长柜，高花瓶得高柜，尺寸跟着器物走。
        /// </summary>
        static void FitGlassCases(Transform plinthRoot)
        {
            if (plinthRoot == null)
            {
                return;
            }

            int refit = 0;
            foreach (Transform plinth in plinthRoot)
            {
                var caseRoot = plinth.Find("GlassCase");
                if (caseRoot == null)
                {
                    continue; // 福船船台没有玻璃罩
                }

                bool has = false;
                Vector3 lmin = Vector3.positiveInfinity;
                Vector3 lmax = Vector3.negativeInfinity;

                foreach (var r in plinth.GetComponentsInChildren<Renderer>())
                {
                    if (r.transform.IsChildOf(caseRoot))
                    {
                        continue;
                    }

                    var n = r.transform.name;
                    if (n == "Body" || n == "Plate" || n.StartsWith("Spot"))
                    {
                        continue;
                    }

                    // 在展台局部空间里量定向包围盒。
                    // 之前是先把所有渲染器的世界 AABB 合并、再把它的八个角转回来——
                    // 展台若转了角度（厝厅的展台是转 220° 贴墙摆的），世界 AABB 本身
                    // 就被"撑大"成外接方盒，转回来得到 1.83 × 1.70 这种假尺寸，
                    // 于是 1.4 米的燕尾脊被误判成"过大件"，玻璃罩被删掉。
                    // 逐个网格取局部包围盒的八个角、变换到展台空间，才是真实尺寸。
                    var meshFilter = r.GetComponent<MeshFilter>();
                    var localBounds = meshFilter != null && meshFilter.sharedMesh != null
                        ? meshFilter.sharedMesh.bounds
                        : new Bounds(Vector3.zero, Vector3.one * 0.05f);

                    Vector3 c0 = localBounds.center;
                    Vector3 e0 = localBounds.extents;
                    for (int k = 0; k < 8; k++)
                    {
                        var corner = new Vector3(
                            c0.x + (((k & 1) == 0) ? -e0.x : e0.x),
                            c0.y + (((k & 2) == 0) ? -e0.y : e0.y),
                            c0.z + (((k & 4) == 0) ? -e0.z : e0.z));
                        var lp = plinth.InverseTransformPoint(r.transform.TransformPoint(corner));
                        lmin = Vector3.Min(lmin, lp);
                        lmax = Vector3.Max(lmax, lp);
                    }

                    has = true;
                }

                if (!has)
                {
                    continue;
                }

                float hx = Mathf.Max(Mathf.Abs(lmin.x), Mathf.Abs(lmax.x));
                float hz = Mathf.Max(Mathf.Abs(lmin.z), Mathf.Abs(lmax.z));
                float topY = lmax.y;

                const float top = 1.1f;
                float halfX = Mathf.Max(0.46f, hx + 0.06f);
                float halfZ = Mathf.Max(0.46f, hz + 0.06f);
                float h = Mathf.Max(0.64f, topY - top + 0.08f);

                // 两米以上的建筑构件（燕尾脊 2.95 m）塞不进柜子：硬套一个三米玻璃盒
                // 只会变成一个鱼缸。这类改成敞开的低展台——台面按构件放宽，
                // 不加玻璃罩，本来也是博物馆里大木构件的常规摆法。
                // 分界线从 1.6 提到 2.0：燕尾脊实测 1.70 m，1.6 的线把它判成"过大件"、
                // 连玻璃罩都删了。2.0 m 以内配大柜仍然合理（1.8 × 0.6 的罩子不算鱼缸），
                // 福船 3.1 m 这类还是走低地台。
                bool oversized = hx * 2f > 2.0f || hz * 2f > 2.0f;

                bool defaultSize = halfX <= 0.465f && halfZ <= 0.465f && h <= 0.645f;
                float cardZ;

                if (oversized)
                {
                    Object.DestroyImmediate(caseRoot.gameObject);

                    // 台高从 1.1 降到 0.32：2.9 m 的燕尾脊摆在 1.1 m 的方墩上，
                    // 墩体本身就是一面挡路的墙（实机截图里占了半个画面）。
                    // 建筑构件在馆里本来就是"低地台"摆法——构件贴近地面，
                    // 观众绕一圈看它的起翘，不必仰视。
                    const float dais = 0.32f;

                    var body = plinth.Find("Body");
                    float w = Mathf.Max(1.0f, hx * 2f + 0.3f);
                    float d = Mathf.Max(1.0f, hz * 2f + 0.3f);
                    if (body != null)
                    {
                        body.localScale = new Vector3(w, dais, d);
                        body.localPosition = new Vector3(0f, dais * 0.5f, 0f);

                        var plate = plinth.Find("Plate");
                        if (plate != null)
                        {
                            plate.localPosition = new Vector3(0f, dais * 0.55f, -(d * 0.5f + 0.011f));
                        }
                    }

                    // 器物根跟着降下来（它原本摆在 1.1 m 台面上）
                    foreach (Transform child in plinth)
                    {
                        if (child.name == "Body" || child.name == "Plate" || child.name.StartsWith("Spot"))
                        {
                            continue;
                        }
                        var cp = child.localPosition;
                        cp.y -= 1.1f - dais;
                        child.localPosition = cp;
                    }

                    cardZ = -(d * 0.5f + 0.42f);
                    Debug.Log($"[SceneBuilder] 展台 {plinth.name}：器物 {hx * 2f:0.00}×{hz * 2f:0.00} 过大，改低地台 {w:0.00}×{d:0.00}×{dais:0.00}");
                    refit++;
                }
                else if (!defaultSize)
                {
                    Object.DestroyImmediate(caseRoot.gameObject);
                    BuildGlassCase(plinth, halfX, halfZ, h);

                    // 罩子比台面大时，台体跟着长——不然罩子悬在半空
                    var body = plinth.Find("Body");
                    if (body != null)
                    {
                        body.localScale = new Vector3(halfX * 2f + 0.08f, 1.1f, halfZ * 2f + 0.08f);
                        var plate = plinth.Find("Plate");
                        if (plate != null)
                        {
                            plate.localPosition = new Vector3(0f, 0.9f, -(halfZ + 0.05f));
                        }
                    }

                    cardZ = -(halfZ + 0.4f);
                    Debug.Log($"[SceneBuilder] 展柜 {plinth.name}：器物 {hx * 2f:0.00}×{hz * 2f:0.00}、高 {topY - top:0.00} → 罩 {halfX * 2f:0.00}×{halfZ * 2f:0.00}×{h:0.00}");
                    refit++;
                }
                else
                {
                    cardZ = -0.86f;
                }

                // 卡片：1.6 m 平视高度，推到罩子前方 0.4 m。
                // 罩子加宽后原来的 -0.85 会插进玻璃里；加高的大件也不用仰头看字。
                var panel = plinth.GetComponentInChildren<ShanhaiBamin.UI.InfoPanel>(true);
                if (panel != null)
                {
                    var soP = new SerializedObject(panel);
                    soP.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            Debug.Log($"[SceneBuilder] 展柜按器物尺寸放大 {refit} 个");
        }

        static void BuildGlassCase(Transform plinth, float halfX = 0.46f, float halfZ = 0.46f, float height = 0.64f)
        {
            const float top = 1.1f;       // 台面高度，与 Body 的 1.1 一致
            const float pane = 0.008f;    // 玻璃厚度
            const float bar = 0.022f;     // 黄铜边框截面

            var caseRoot = new GameObject("GlassCase");
            caseRoot.transform.SetParent(plinth, false);
            caseRoot.transform.localPosition = new Vector3(0f, top, 0f);

            Pane(caseRoot.transform, "Glass_Front", new Vector3(0f, height * 0.5f, -halfZ + pane * 0.5f),
                new Vector3(halfX * 2f, height, pane));
            Pane(caseRoot.transform, "Glass_Back", new Vector3(0f, height * 0.5f, halfZ - pane * 0.5f),
                new Vector3(halfX * 2f, height, pane));
            Pane(caseRoot.transform, "Glass_Left", new Vector3(-halfX + pane * 0.5f, height * 0.5f, 0f),
                new Vector3(pane, height, halfZ * 2f - pane * 2f));
            Pane(caseRoot.transform, "Glass_Right", new Vector3(halfX - pane * 0.5f, height * 0.5f, 0f),
                new Vector3(pane, height, halfZ * 2f - pane * 2f));
            Pane(caseRoot.transform, "Glass_Top", new Vector3(0f, height - pane * 0.5f, 0f),
                new Vector3(halfX * 2f, pane, halfZ * 2f));

            for (int i = 0; i < 4; i++)
            {
                float sx = (i == 0 || i == 2) ? -1f : 1f;
                float sz = (i < 2) ? -1f : 1f;
                var post = Cube($"Frame_Post_{i}", Vector3.zero, new Vector3(bar, height, bar), matFrame, caseRoot.transform);
                post.transform.localPosition = new Vector3(sx * (halfX - bar * 0.5f), height * 0.5f, sz * (halfZ - bar * 0.5f));
            }

            // 柜内补光：展台射灯被顶盖挡掉一部分，器物在玻璃里会发闷。
            // 一盏小点光贴在顶盖下方，只照亮柜内，range 刚好不出玻璃。
            var glowGo = new GameObject("CaseLight");
            glowGo.transform.SetParent(caseRoot.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, height * 0.55f, 0f);
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 0.5f;   // 只照展品，别打到顶玻璃上形成一块白斑
            glow.intensity = 0.75f;
            glow.color = new Color(1f, 0.92f, 0.80f);
            glow.shadows = LightShadows.None;

            for (int i = 0; i < 4; i++)
            {
                bool alongX = i < 2;
                float sign = (i % 2 == 0) ? -1f : 1f;
                var size = alongX
                    ? new Vector3(halfX * 2f, bar, bar)
                    : new Vector3(bar, bar, halfZ * 2f);
                float ox = alongX ? 0f : sign * (halfX - bar * 0.5f);
                float oz = alongX ? sign * (halfZ - bar * 0.5f) : 0f;

                var bottom = Cube($"Frame_Bottom_{i}", Vector3.zero, size, matFrame, caseRoot.transform);
                bottom.transform.localPosition = new Vector3(ox, bar * 0.5f, oz);
                Object.DestroyImmediate(bottom.GetComponent<Collider>());

                var topBar = Cube($"Frame_Top_{i}", Vector3.zero, size, matFrame, caseRoot.transform);
                topBar.transform.localPosition = new Vector3(ox, height - bar * 0.5f, oz);
                Object.DestroyImmediate(topBar.GetComponent<Collider>());
            }
        }

        static void Pane(Transform parent, string name, Vector3 localPos, Vector3 size)
        {
            var go = Cube(name, Vector3.zero, size, matGlass, parent);
            go.transform.localPosition = localPos;

            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        // ---------- 灯光 ----------

        static Light BuildMainLight(Transform parent)
        {
            var go = new GameObject("MainLight");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 12f, 20f);
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;
            light.color = new Color(1f, 0.98f, 0.95f);
            light.shadows = LightShadows.Soft;
            return light;
        }

        static void BuildZoneSpots(Transform parent)
        {
            // 茶厅的"一束顶光"：天花板正中开洞打下来的效果，用一盏窄角射灯模拟。
            // 茶厅 12/12 拉成 9×18 长条后，顶光跟着挪到新厅心。
            var tea = new GameObject("Spot_TeaTop");
            tea.transform.SetParent(parent, false);
            tea.transform.position = new Vector3(0f, 4.2f, 34f + 2.6f);
            tea.transform.LookAt(new Vector3(0f, 0.9f, 34f + 2.6f));

            var light = tea.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 14f;
            light.intensity = 3.2f;
            light.color = new Color(1f, 0.86f, 0.68f);
            // 一束窄顶光投影的收益（一小圈影子）远小于开销（整灯进 shadow pass），
            // 桌面预览实测掉帧，关掉。
            light.shadows = LightShadows.None;

            // 山厅中央的土楼剖面模型：整个厅的灯都打在外墙上，厅心是暗的，
            // 1.46 m 高的土楼站在中间整个陷进阴影里，瓦顶黑成一片，三层回廊也看不见。
            //
            // 观众是绕着它走一圈的，所以不能只补一盏侧光——单侧光会让转过去的那一面全黑。
            // 四盏 45°/135°/225°/315° 的等角射灯加一盏顶光，像展厅里给独立展品的环形布光。
            // 全部关阴影：四盏投影直接进 shadow pass，Quest 上跑不动，收益也只是一圈小影子。
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + 90f * i) * Mathf.Deg2Rad;
                var ring = new GameObject($"Spot_Tulou_{i}");
                ring.transform.SetParent(parent, false);
                ring.transform.position = new Vector3(Mathf.Cos(a) * 2.85f, 2.65f, 15f + Mathf.Sin(a) * 2.85f);
                ring.transform.LookAt(new Vector3(0f, 0.80f, 15f));

                var li = ring.AddComponent<Light>();
                li.type = LightType.Spot;
                li.spotAngle = 58f;
                li.intensity = 2.6f;
                li.range = 10f;
                li.color = new Color(1f, 0.94f, 0.84f);
                li.shadows = LightShadows.None;
            }

            // 顶上这盏原来是 3.6 m 高、62° 的射灯。射灯罩不住下面的院子：
            // 它离瓦面最近，先照到的是屋面，青瓦被抬成一块浅灰塑料板，
            // 瓦垄（TulouSkin 的径向图案）也糊成了一片。
            // 改成挂在瓦檐底下的点光——位置压在屋脊 1.42 m 之下，光只能往院里走，
            // 照亮天井、祖堂和三面回廊，屋面照不到，青瓦才留得住那个"近黑"。
            var tulouTop = new GameObject("Light_TulouCourt");
            tulouTop.transform.SetParent(parent, false);
            tulouTop.transform.position = new Vector3(0f, 1.22f, 15f);

            var topLight = tulouTop.AddComponent<Light>();
            topLight.type = LightType.Point;
            topLight.intensity = 1.15f;
            topLight.range = 2.7f;
            topLight.color = new Color(1f, 0.95f, 0.87f);
            topLight.shadows = LightShadows.None;
        }

        // ---------- 顶部灯具与灯光开关 ----------

        static Material matLampShade;
        static Material matLampBulb;
        static readonly List<Light> ceilingLights = new List<Light>();

        /// <summary>
        /// 各厅顶部吊灯：吊线 + 灯罩 + 发光灯球 + 一盏点光。
        /// 原来只有射灯看不到灯，抬头找不到光源；灯具本身也做成实体，
        /// 关灯后灯具还在、只是不亮，开关的效果才读得出来。
        /// </summary>
        static void BuildCeilingLamps(Transform parent)
        {
            matLampShade = LoadOrCreate("M_LampShade", Palette.Hex("#3B3A36"), 0.45f);

            matLampBulb = LoadOrCreate("M_LampBulb", new Color(1f, 0.90f, 0.72f), 0.3f);
            if (matLampBulb.HasProperty("_EmissionColor"))
            {
                matLampBulb.EnableKeyword("_EMISSION");
                matLampBulb.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.60f) * 1.6f);
                matLampBulb.SetFloat("_EmissionStrength", 1.6f);
                EditorUtility.SetDirty(matLampBulb);
            }

            var lampRoot = new GameObject("CeilingLamps").transform;
            lampRoot.SetParent(parent, false);
            ceilingLights.Clear();

            foreach (var r in Rooms)
            {
                int perRow = r.width > 12f ? 2 : 1;
                int rows = Mathf.Clamp(Mathf.RoundToInt(r.depth / 5.5f), 2, 4);
                float spanZ = r.depth * 0.55f;

                for (int row = 0; row < rows; row++)
                {
                    float z = r.centerZ - spanZ * 0.5f + (rows == 1 ? 0f : spanZ * row / (rows - 1f));

                    for (int col = 0; col < perRow; col++)
                    {
                        float x = perRow == 1 ? 0f : (col == 0 ? -r.width * 0.22f : r.width * 0.22f);
                        MakeLamp(lampRoot, new Vector3(x, r.height, z));
                    }
                }
            }

            Debug.Log($"[SceneBuilder] 顶部灯具 {ceilingLights.Count} 盏");
        }

        static void MakeLamp(Transform parent, Vector3 ceilingPos)
        {
            const float cordLength = 0.55f;
            const float shadeRadius = 0.20f;
            const float shadeHeight = 0.16f;

            var root = new GameObject("CeilingLamp");
            root.transform.SetParent(parent, false);
            root.transform.position = ceilingPos;

            var cord = Cube("Cord", Vector3.zero, new Vector3(0.012f, cordLength, 0.012f), matFrame, root.transform);
            cord.transform.localPosition = new Vector3(0f, -cordLength * 0.5f, 0f);
            Object.DestroyImmediate(cord.GetComponent<Collider>());

            var shade = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shade.name = "Shade";
            shade.transform.SetParent(root.transform, false);
            shade.transform.localPosition = new Vector3(0f, -cordLength - shadeHeight * 0.5f, 0f);
            shade.transform.localScale = new Vector3(shadeRadius * 2f, shadeHeight * 0.5f, shadeRadius * 2f);
            var shadeRenderer = shade.GetComponent<MeshRenderer>();
            if (shadeRenderer != null)
            {
                shadeRenderer.sharedMaterial = matLampShade;
            }
            Object.DestroyImmediate(shade.GetComponent<Collider>());

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "Bulb";
            bulb.transform.SetParent(root.transform, false);
            bulb.transform.localPosition = new Vector3(0f, -cordLength - shadeHeight * 0.9f, 0f);
            bulb.transform.localScale = Vector3.one * 0.16f;
            var bulbRenderer = bulb.GetComponent<MeshRenderer>();
            if (bulbRenderer != null)
            {
                bulbRenderer.sharedMaterial = matLampBulb;
                bulbRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            Object.DestroyImmediate(bulb.GetComponent<Collider>());

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -cordLength - shadeHeight, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 9f;
            light.intensity = 1.5f;
            light.color = new Color(1f, 0.90f, 0.76f);
            light.shadows = LightShadows.None;   // 二十多盏投影在 Quest 上跑不动

            ceilingLights.Add(light);
        }

        /// <summary>
        /// 门厅左手墙上的灯光总开关：底板 + 拨杆 + GazeInteractable。
        /// 进门面向 +Z，左手是 -X，所以贴在 x = -width/2 的内侧墙面。
        /// </summary>
        static void BuildLightSwitch(Transform parent)
        {
            var doorHall = Rooms[0];
            var go = new GameObject("LightSwitch");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-doorHall.width * 0.5f + 0.16f, 1.35f, -doorHall.depth * 0.18f);
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);   // 墙面朝 +X，开关正面朝厅内

            var plateMat = LoadOrCreate("M_SwitchPlate", Palette.Hex("#E8E2D2"), 0.25f);
            var plate = Cube("Plate", Vector3.zero, new Vector3(0.20f, 0.28f, 0.03f), plateMat, go.transform);
            plate.transform.localPosition = new Vector3(0f, 0f, 0.015f);

            var pivot = new GameObject("LeverPivot");
            pivot.transform.SetParent(go.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.06f, 0.05f);

            var lever = Cube("Lever", Vector3.zero, new Vector3(0.035f, 0.11f, 0.025f), matFrame, pivot.transform);
            lever.transform.localPosition = new Vector3(0f, -0.055f, 0f);
            Object.DestroyImmediate(lever.GetComponent<Collider>());

            var switchComp = go.AddComponent<ShanhaiBamin.Environment.LightSwitch>();
            switchComp.lever = pivot.transform;
            switchComp.controlled = ceilingLights.ToArray();

            var gaze = go.AddComponent<ShanhaiBamin.Interaction.GazeInteractable>();
            gaze.prompt = "按 [F] 开 / 关展厅灯光";
            gaze.promptHeight = 0.30f;

            var soGaze = new SerializedObject(gaze);
            soGaze.FindProperty("prompt").stringValue = gaze.prompt;
            gaze.promptEn = "Press [F] — hall lights on / off";
            soGaze.FindProperty("promptHeight").floatValue = gaze.promptHeight;
            soGaze.ApplyModifiedPropertiesWithoutUndo();

            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(gaze.onActivate, switchComp.Toggle);
        }

        /// <summary>
        /// 桌面预览玩家：一个带 CharacterController 的根物体，子物体挂相机。
        /// 相机不能直接当根物体：CharacterController 必须和相机分处两层，
        /// 因为行走时根物体负责位移与碰撞，头部只负责俯仰，
        /// 两者混在一起会让上下看的时候整个人跟着转。
        /// </summary>
        static void BuildPlayerRig(Transform parent)
        {
            var rig = new GameObject("PlayerPreview");
            rig.transform.SetParent(parent, false);

            // 出生点：门厅入口内侧。门厅 z 从 -5 到 5，站在 -3.2 处离北门 8.2 米
            rig.transform.position = new Vector3(0f, 0f, -3.2f);

            var controller = rig.AddComponent<CharacterController>();
            controller.height = 1.7f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.85f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;

            var head = new GameObject("Head");
            head.transform.SetParent(rig.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.6f, 0f);

            var cam = head.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            // 不用天空盒：馆内看不到天，只有海厅北面那一整面开口能看到外面。
            // 用纯色背景，颜色取远景板上沿的天色（#5086A9）：海厅的板 240×75，
            // 站在海厅边上仰头时能看到板的上沿，背景同色才不会露出一条硬边。
            // 原来取的是 #A8C8DA，比板上的天浅一大截，抬头就是一道直线。
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Hex("#5086A9");
            head.tag = "MainCamera";

            // 场景里只能有一个 AudioListener，否则控制台会一直刷警告
            head.AddComponent<AudioListener>();

            // 准星 + 悬停提示 + F 详情。挂在相机上，桌面预览与 XR 相机都能用。
            head.AddComponent<ShanhaiBamin.UI.GazePromptController>();

            // 收藏手机（P）与俯视地图（M）。都挂在相机下，跟着头走。
            head.AddComponent<ShanhaiBamin.UI.PhonePanel>();
            head.AddComponent<ShanhaiBamin.UI.MapPanel>();

            rig.AddComponent<ShanhaiBamin.Player.DesktopPreviewWalker>();
        }

        /// <summary>
        /// 检视铭牌。面板本身在运行时才建（字体、画布尺寸都靠代码算），
        /// 场景里只需要一个持久的宿主物体。
        ///
        /// 挂在 Museum 下而不是玩家下：VR 里玩家根节点由 XR Origin 生成，
        /// 重建场景时手工挂的东西会丢。宿主不绑定相机，运行时自己找 Camera.main 跟随。
        /// </summary>
        static void BuildInspectLabel(Transform parent)
        {
            var go = new GameObject("InspectLabel");
            go.transform.SetParent(parent, false);
            go.AddComponent<ShanhaiBamin.UI.InspectLabelPanel>();
        }

        // ---------- 工具 ----------

        static GameObject Cube(string name, Vector3 position, Vector3 size, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null)
            {
                mr.sharedMaterial = mat;
            }

            // 碰撞体必须保留：没有它，CharacterController 会直接穿过地板和墙。
            // 之前这里把 Collider 删掉了，表现是按 Play 后玩家掉出场景、
            // 或者能穿墙走进展厅外面，很容易误判成"移动代码写错了"。
            // 静态方盒碰撞体的查询成本极低，这批一共不到 90 个，不用优化。
            return go;
        }
    }
}
