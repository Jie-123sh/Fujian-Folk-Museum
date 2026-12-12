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
            public float centerZ;
            public float width;
            public float depth;
            public float height;
            public bool southDoor;   // 南墙（入口侧）是否开门
            public bool northDoor;   // 北墙（出口侧）是否开门
            public bool openNorth;   // 北墙整面不做（海厅）
            public bool skipWestWall; // 西墙改用弧墙（山厅）
        }

        // 坐标：以门厅入口地面中心为原点，+Z 为前进方向。
        // centerZ 是厅中心，走廊统一 4 m 长、3 m 宽，接在两厅墙面之间。
        static readonly RoomDef[] Rooms =
        {
            new RoomDef { index = 0, label = "门厅", centerZ = 0f,  width = 12f, depth = 10f, height = 4.5f, southDoor = false, northDoor = true },
            new RoomDef { index = 1, label = "山厅", centerZ = 15f, width = 16f, depth = 12f, height = 6.5f, southDoor = true,  northDoor = true, skipWestWall = true },
            new RoomDef { index = 2, label = "茶厅", centerZ = 31f, width = 12f, depth = 12f, height = 5.5f, southDoor = true,  northDoor = true },
            new RoomDef { index = 3, label = "厝厅", centerZ = 47f, width = 16f, depth = 12f, height = 6.5f, southDoor = true,  northDoor = true },
            new RoomDef { index = 4, label = "海厅", centerZ = 65f, width = 20f, depth = 16f, height = 7.5f, southDoor = true,  northDoor = false, openNorth = true },
        };

        // 走廊：起点 z、终点 z（两端都贴着厅墙）
        static readonly Vector2[] Corridors =
        {
            new Vector2(5f, 9f),
            new Vector2(21f, 25f),
            new Vector2(37f, 41f),
            new Vector2(53f, 57f),
        };

        static Material matWall;
        static Material matFloor;
        static Material matCeiling;
        static Material matPlinth;
        static Material matEarth;
        static Material matPlate;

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

            // 四条走廊
            for (int i = 0; i < Corridors.Length; i++)
            {
                BuildCorridor(Corridors[i].x, Corridors[i].y, root);
            }

            // 海厅外面的海面
            BuildSeaView(root);

            // 二十个展位（门厅不放展台，只放地图墙）
            BuildPlinths(root);

            // 二十件器物：一个厅一份，全部 Primitive 自拼，套同一套色板
            HallArtifacts.BuildZ1(root);
            HallArtifacts.BuildZ2(root);
            HallArtifacts.BuildZ3(root);
            HallArtifacts.BuildZ4(root);

            // 灯光
            var sun = BuildMainLight(root);
            BuildZoneSpots(root);

            // 光照总控
            var directorGo = new GameObject("LightingDirector");
            directorGo.transform.SetParent(root, false);
            var director = directorGo.AddComponent<LightingDirector>();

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

            // 检视铭牌：拿起器物时在视野右侧浮出名称与讲解
            BuildInspectLabel(root);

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
            matEarth = LoadOrCreateSurface("M_SurfEarth", Palette.Hex("#C4A377"), Palette.Hex("#7A5B38"), Palette.Hex("#5E462C"), Palette.Hex("#C4A377"), 0.03f, 3);
            matPlinth = LoadOrCreate("M_Plinth", Palette.Hex("#CFC9BC"), 0.22f);
            matPlate = LoadOrCreate("M_Plate", Palette.Hex("#2E2C28"), 0.02f);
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

            float halfD = r.depth * 0.5f;
            float southZ = r.centerZ - halfD;
            float northZ = r.centerZ + halfD;
            float halfW = r.width * 0.5f;

            // 地板与天花板
            Cube("Floor", new Vector3(0f, -0.05f, r.centerZ), new Vector3(r.width, 0.1f, r.depth), matFloor, roomRoot);
            Cube("Ceiling", new Vector3(0f, r.height + 0.05f, r.centerZ), new Vector3(r.width, 0.1f, r.depth), matCeiling, roomRoot);

            // 东西两侧墙
            BuildSideWall("Wall_West", -halfW, r.centerZ, r.depth, r.height, roomRoot);
            BuildSideWall("Wall_East", halfW, r.centerZ, r.depth, r.height, roomRoot);

            // 山厅的西墙换成弧墙：先删掉刚建的直墙，再做弧
            if (r.skipWestWall)
            {
                var west = roomRoot.Find("Wall_West");
                if (west != null)
                {
                    Object.DestroyImmediate(west.gameObject);
                }
                BuildArcWall(roomRoot, r);
            }

            // 南北墙
            if (r.southDoor)
            {
                BuildWallWithDoor("Wall_South", southZ, r.width, r.height, roomRoot);
            }
            else
            {
                Cube("Wall_South", new Vector3(0f, r.height * 0.5f, southZ), new Vector3(r.width + WallThickness, r.height, WallThickness), matWall, roomRoot);
            }

            if (r.openNorth)
            {
                // 海厅北面敞开，什么都不建
            }
            else if (r.northDoor)
            {
                BuildWallWithDoor("Wall_North", northZ, r.width, r.height, roomRoot);
            }
            else
            {
                Cube("Wall_North", new Vector3(0f, r.height * 0.5f, northZ), new Vector3(r.width + WallThickness, r.height, WallThickness), matWall, roomRoot);
            }

            // 区域定义：包围盒用来判断玩家在哪个厅
            var zoneGo = new GameObject("ZoneVolume");
            zoneGo.transform.SetParent(roomRoot, false);
            zoneGo.transform.position = new Vector3(0f, r.height * 0.5f, r.centerZ);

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
            go.transform.position = new Vector3(0f, r.height * 0.5f, r.centerZ);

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
        /// 门厅=人群（进场）、山厅=风（雾中山路）、茶厅=火（炭焙）、
        /// 厝厅=人群（市井）、海厅=海浪。
        /// 雨声留给走廊，因为福建多雨，但厅内不该下雨。
        /// </summary>
        static void BuildRoomAmbience(Transform roomRoot, RoomDef r)
        {
            string clipName = r.index switch
            {
                0 => "amb_crowd",   // 门厅：人流与低语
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
            src.spatialBlend = 0.35f;   // 略偏 3D，保留方向感但不至于走进角落就没声
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = r.width * 0.6f;
            src.maxDistance = r.width * 1.8f;
            src.volume = 0.28f;         // 底噪要低，否则盖过讲解和交互反馈
        }

        static void BuildSideWall(string name, float x, float centerZ, float depth, float height, Transform parent)
        {
            Cube(name, new Vector3(x, height * 0.5f, centerZ), new Vector3(WallThickness, height, depth + WallThickness), matWall, parent);
        }

        /// <summary>南北墙，中央开 2.4 × 3.0 的门洞。用左右两段 + 门楣三段拼，不用布尔运算。</summary>
        static void BuildWallWithDoor(string name, float z, float width, float height, Transform parent)
        {
            float sideWidth = (width - DoorWidth) * 0.5f;
            if (sideWidth <= 0f)
            {
                sideWidth = 0f;
            }

            if (sideWidth > 0.01f)
            {
                Cube($"{name}_L", new Vector3(-(DoorWidth * 0.5f + sideWidth * 0.5f), height * 0.5f, z),
                    new Vector3(sideWidth, height, WallThickness), matWall, parent);
                Cube($"{name}_R", new Vector3(+(DoorWidth * 0.5f + sideWidth * 0.5f), height * 0.5f, z),
                    new Vector3(sideWidth, height, WallThickness), matWall, parent);
            }

            float lintelHeight = height - DoorHeight;
            if (lintelHeight > 0.01f)
            {
                Cube($"{name}_Lintel", new Vector3(0f, DoorHeight + lintelHeight * 0.5f, z),
                    new Vector3(DoorWidth, lintelHeight, WallThickness), matWall, parent);
            }
        }

        /// <summary>
        /// 山厅的半个土楼：西侧一段凹向东的夯土弧墙。
        ///
        /// 做法改了：原来是一个缩放取负的圆柱内壁，问题是圆柱是**整圈**的，
        /// 弧的另一半会从房间中间穿过去，把南门到北门的通道截断两次。
        /// 现在用 18 块薄板沿半圆排，只占西侧，弧的两端正好落在南北墙上。
        ///
        /// 圆心放在 x = -halfW + r，半径 r = 6，弧从南墙 x=-2 处起，绕到西墙中点，
        /// 再到北墙 x=-2 处止。弧以西是封闭死区，玩家进不去，也不影响展位。
        /// </summary>
        static void BuildArcWall(Transform parent, RoomDef r)
        {
            const float radius = 6f;
            const int segments = 18;

            float centerX = -r.width * 0.5f + radius; // -2，弧终点落在 x=-2 的南北墙上
            float centerZ = r.centerZ;

            var root = new GameObject("Wall_Arc").transform;
            root.SetParent(parent, false);

            float segLen = 2f * radius * Mathf.Sin(Mathf.PI / (segments * 2f)) * 1.04f; // 4% 重叠，避免拼缝漏光

            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * 0.5f + Mathf.PI * (i + 0.5f) / segments; // 90° → 270°
                float x = centerX + radius * Mathf.Cos(a);
                float z = centerZ + radius * Mathf.Sin(a);

                var seg = Cube($"Arc_{i:00}", new Vector3(x, r.height * 0.5f, z),
                    new Vector3(segLen, r.height, WallThickness), matEarth, root);

                // 立方体的 +Z 朝外（背离圆心），宽度方向自动落在切线上
                seg.transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }
        }

        static void BuildCorridor(float zStart, float zEnd, Transform parent)
        {
            float centerZ = (zStart + zEnd) * 0.5f;
            float length = zEnd - zStart;

            var corridor = new GameObject($"Corridor_{zStart:0}_{zEnd:0}").transform;
            corridor.SetParent(parent, false);

            Cube("Floor", new Vector3(0f, -0.05f, centerZ), new Vector3(CorridorWidth, 0.1f, length), matFloor, corridor);
            Cube("Ceiling", new Vector3(0f, CorridorHeight + 0.05f, centerZ), new Vector3(CorridorWidth, 0.1f, length), matCeiling, corridor);

            float halfW = CorridorWidth * 0.5f;
            Cube("Wall_West", new Vector3(-halfW, CorridorHeight * 0.5f, centerZ), new Vector3(WallThickness, CorridorHeight, length), matWall, corridor);
            Cube("Wall_East", new Vector3(halfW, CorridorHeight * 0.5f, centerZ), new Vector3(WallThickness, CorridorHeight, length), matWall, corridor);

            // 走廊放雨声：福建多雨，厅内不宜下雨，走廊正好作为气候过渡。
            // 同时它把相邻两个厅的底噪隔开，避免两段环境声在门洞处直接拼接。
            var rain = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Resources/Audio/amb_rain.ogg");
            if (rain != null)
            {
                var go = new GameObject("Ambience_Rain");
                go.transform.SetParent(corridor, false);
                go.transform.position = new Vector3(0f, CorridorHeight * 0.5f, centerZ);

                var src = go.AddComponent<AudioSource>();
                src.clip = rain;
                src.loop = true;
                src.playOnAwake = true;
                src.spatialBlend = 0.25f;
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

            // 远景海面：一块大平面，位置在海厅北侧外面
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "SeaPlane";
            plane.transform.SetParent(seaRoot, false);
            plane.transform.position = new Vector3(0f, -0.6f, 78f);
            plane.transform.localScale = new Vector3(10f, 1f, 6f);

            var col = plane.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Sea.mat");
            if (mat == null)
            {
                var shader = Shader.Find("ShanhaiBamin/Gallery");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }
                mat = new Material(shader) { name = "M_Sea" };
                if (mat.HasProperty("_Color"))
                {
                    mat.SetColor("_Color", new Color(0.22f, 0.38f, 0.48f));
                }
                if (mat.HasProperty("_Glossiness"))
                {
                    mat.SetFloat("_Glossiness", 0.55f);
                }
                AssetDatabase.CreateAsset(mat, $"{MaterialDir}/M_Sea.mat");
            }

            var mr = plane.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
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
                if (r.index == 0)
                {
                    continue; // 门厅只放地图墙，不放展台
                }

                float offsetX = r.width / 3f;
                float offsetZ = r.depth / 3f;

                // 5 个展位：四角 + 一个偏东的中位。
                // 中位不能放在 x=0：南北门都在 x=0，正中摆一个 0.8 米的台子
                // 会把唯一通道堵死，玩家进门就顶住。
                Vector2[] slots =
                {
                    new Vector2(-1f, -1f),
                    new Vector2(1f, -1f),
                    new Vector2(-1f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(0.55f, 0f),
                };

                for (int s = 0; s < slots.Length; s++)
                {
                    float x = slots[s].x * offsetX;
                    float z = r.centerZ + slots[s].y * offsetZ;
                    BuildSinglePlinth(plinthRoot, i, count, x, z, r.height);
                    count++;
                }

                // 山厅西侧被弧墙占了 6 米，5 个展位全部改到东侧与中线以东。
                // 位置写死而不是按比例算，是因为弧墙半径是固定 6 m，
                // 按比例算出来的点会落进弧墙里。
                if (r.skipWestWall)
                {
                    float[,] eastLayout =
                    {
                        { 2.6f, -4f },
                        { 2.6f,  4f },
                        { 5.6f, -4f },
                        { 5.6f,  4f },
                        { 4.1f,  0f },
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

                        var pos = new Vector3(eastLayout[s, 0], 0f, r.centerZ + eastLayout[s, 1]);
                        p.localPosition = pos;

                        var spot = p.Find("Spot");
                        if (spot != null)
                        {
                            spot.position = new Vector3(pos.x, Mathf.Min(3.2f, r.height - 0.4f), pos.z);
                        }
                    }
                }
            }

            Debug.Log($"[SceneBuilder] 展位 {count} 个");
        }

        static void BuildSinglePlinth(Transform parent, int zoneIndex, int number, float x, float z, float roomHeight)
        {
            var go = new GameObject($"Plinth_{number:00}_Z{zoneIndex}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, 0f, z);

            // 台体：1.0 × 1.0 × 0.95。厅放大之后 0.8 的台子在 16 米宽的厅里显得很小。
            // 注意 Cube() 是按世界坐标摆的（建墙时父节点都在原点，所以一直没暴露），
            // 这里的父节点已经挪到 (x,0,z)，必须再补一次 localPosition，
            // 否则二十个台体会全部堆在世界原点——表现是器物悬空、地上只剩射灯光斑。
            var body = Cube("Body", Vector3.zero, new Vector3(1.0f, 0.95f, 1.0f), matPlinth, go.transform);
            body.transform.localPosition = new Vector3(0f, 0.475f, 0f);

            // 铭牌：贴在正面（朝南），向外倾 15 度。
            // 12/12 改成深色底板：原来和台体同色，2 厘米厚的浅色板在展厅里只看得见一条边，
            // 上面又没有字，观众根本认不出那是铭牌——深底浅字才读得出。
            var plate = Cube("Plate", Vector3.zero, new Vector3(0.42f, 0.2f, 0.02f), matPlate, go.transform);
            plate.transform.localPosition = new Vector3(0f, 0.74f, -0.52f);
            plate.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);

            // 射灯：展台正上方，朝下打
            var spotGo = new GameObject("Spot");
            spotGo.transform.SetParent(go.transform, false);
            spotGo.transform.position = new Vector3(x, Mathf.Min(3.2f, roomHeight - 0.4f), z);
            spotGo.transform.LookAt(new Vector3(x, 0.95f, z));

            var light = spotGo.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 38f;
            light.range = 5f;
            light.intensity = 2.1f;   // 12/12 从 1.6 提上来：厅放大后又加了雾，1.6 的光斑落在器物上已经看不出来
            light.color = new Color(1f, 0.94f, 0.85f);
            light.shadows = LightShadows.None; // 20 盏投影在 Quest 上是吃不消的，实测后再定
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
            // 茶厅的"一束顶光"：天花板正中开洞打下来的效果，用一盏窄角射灯模拟
            var tea = new GameObject("Spot_TeaTop");
            tea.transform.SetParent(parent, false);
            tea.transform.position = new Vector3(0f, 4.2f, 24f + 2.6f);
            tea.transform.LookAt(new Vector3(0f, 0.9f, 24f + 2.6f));

            var light = tea.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 14f;
            light.range = 6f;
            light.intensity = 3.2f;
            light.color = new Color(1f, 0.86f, 0.68f);
            light.shadows = LightShadows.Soft;
        }

        /// <summary>
        /// 桌面预览玩家：一个带 CharacterController 的根物体，子物体挂相机。
        ///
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
            // 用纯色背景，颜色取海天冷蓝，正好接上海厅的远景海面
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Hex("#A8C8DA");
            head.tag = "MainCamera";

            // 场景里只能有一个 AudioListener，否则控制台会一直刷警告
            head.AddComponent<AudioListener>();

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
