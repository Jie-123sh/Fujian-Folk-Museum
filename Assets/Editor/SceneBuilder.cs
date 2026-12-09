using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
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
        const float WallThickness = 0.3f;
        const float DoorWidth = 2.4f;
        const float DoorHeight = 3.0f;
        const float CorridorWidth = 2.4f;
        const float CorridorHeight = 3.2f;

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

        static readonly RoomDef[] Rooms =
        {
            new RoomDef { index = 0, label = "门厅", centerZ = 0f,  width = 8f,  depth = 8f,  height = 4.0f, southDoor = false, northDoor = true },
            new RoomDef { index = 1, label = "山厅", centerZ = 12f, width = 12f, depth = 10f, height = 5.0f, southDoor = true,  northDoor = true, skipWestWall = true },
            new RoomDef { index = 2, label = "茶厅", centerZ = 24f, width = 8f,  depth = 8f,  height = 4.5f, southDoor = true,  northDoor = true },
            new RoomDef { index = 3, label = "厝厅", centerZ = 34f, width = 12f, depth = 8f,  height = 5.0f, southDoor = true,  northDoor = true },
            new RoomDef { index = 4, label = "海厅", centerZ = 46f, width = 14f, depth = 10f, height = 6.0f, southDoor = true,  northDoor = false, openNorth = true },
        };

        // 走廊：起点 z、终点 z（两端都贴着厅墙）
        static readonly Vector2[] Corridors =
        {
            new Vector2(4f, 7f),
            new Vector2(17f, 20f),
            new Vector2(28f, 30f),
            new Vector2(38f, 41f),
        };

        static Material matWall;
        static Material matFloor;
        static Material matCeiling;
        static Material matPlinth;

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

            matWall = LoadOrCreate("M_Wall", new Color(0.72f, 0.71f, 0.68f), 0.10f);
            matFloor = LoadOrCreate("M_Floor", new Color(0.38f, 0.37f, 0.35f), 0.05f);
            matCeiling = LoadOrCreate("M_Ceiling", new Color(0.60f, 0.60f, 0.58f), 0.02f);
            matPlinth = LoadOrCreate("M_Plinth", new Color(0.80f, 0.79f, 0.76f), 0.22f);
        }

        static Material LoadOrCreate(string name, Color color, float gloss)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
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
        /// 山厅的半个土楼：一段半径 5 米的弧形夯土墙。
        /// 做法是一个反向圆柱内壁（把 X/Z 缩放取负，法线朝内），
        /// 这样站在里面看到的是弧面的内侧，正是土楼内部的样子。
        /// </summary>
        static void BuildArcWall(Transform parent, RoomDef r)
        {
            float radius = 5f;
            float centerZ = r.centerZ;
            float centerX = -r.width * 0.5f + radius;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Wall_Arc";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(centerX, r.height * 0.5f, centerZ);
            go.transform.localScale = new Vector3(-radius * 2f, r.height * 0.5f, radius * 2f);

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = matWall;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }

            // 圆柱自带胶囊碰撞体，对静态墙没用，删掉省一层
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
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
        }

        static void BuildSeaView(Transform parent)
        {
            var seaRoot = new GameObject("SeaView").transform;
            seaRoot.SetParent(parent, false);

            // 远景海面：一块大平面，位置在海厅北侧外面
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "SeaPlane";
            plane.transform.SetParent(seaRoot, false);
            plane.transform.position = new Vector3(0f, -0.6f, 51f + 25f);
            plane.transform.localScale = new Vector3(6f, 1f, 4f);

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

                float halfD = r.depth * 0.5f;
                float offsetX = r.width / 3f;
                float offsetZ = r.depth / 3f;

                // 南侧两件、北侧三件，中间留出从南门到北门的通道
                Vector2Int[] slots =
                {
                    new Vector2Int(-1, -1),
                    new Vector2Int(1, -1),
                    new Vector2Int(-1, 1),
                    new Vector2Int(0, 1),
                    new Vector2Int(1, 1),
                };

                for (int s = 0; s < slots.Length; s++)
                {
                    float x = slots[s].x * offsetX;
                    float z = r.centerZ + slots[s].y * offsetZ;
                    BuildSinglePlinth(plinthRoot, i, count, x, z, r.height);
                    count++;
                }

                // 山厅的弧墙占了西侧，把最靠西的一件移到东侧
                if (r.skipWestWall)
                {
                    // 展台命名规则是 Plinth_{编号:00}_Z{厅号}，这里三部分都要对上。
                    // 之前写成 "Plinth_{count - 5}"，Find 找不到会返回 null 而不报错，
                    // 表现是移位完全没生效、也看不到任何警告
                    var westmost = plinthRoot.Find($"Plinth_{count - 5:00}_Z{r.index}");
                    if (westmost != null)
                    {
                        // y 必须是 0：台体本身已在根节点上方 0.45 处，
                        // 根节点再抬 0.45 会让整个展台悬空半米
                        westmost.localPosition = new Vector3(offsetX, 0f, r.centerZ - offsetZ);
                        var spot = westmost.Find("Spot");
                        if (spot != null)
                        {
                            spot.position = new Vector3(offsetX, 3.2f, r.centerZ - offsetZ);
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

            // 台体
            Cube("Body", new Vector3(0f, 0.45f, 0f), new Vector3(0.8f, 0.9f, 0.8f), matPlinth, go.transform);

            // 铭牌：贴在正面（朝南），向外倾 15 度
            var plate = Cube("Plate", new Vector3(0f, 0.70f, -0.42f), new Vector3(0.3f, 0.15f, 0.02f), matPlinth, go.transform);
            plate.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);

            // 射灯：展台正上方，朝下打
            var spotGo = new GameObject("Spot");
            spotGo.transform.SetParent(go.transform, false);
            spotGo.transform.position = new Vector3(x, Mathf.Min(3.2f, roomHeight - 0.4f), z);
            spotGo.transform.LookAt(new Vector3(x, 0.9f, z));

            var light = spotGo.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 38f;
            light.range = 5f;
            light.intensity = 1.6f;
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

            // 出生点：门厅入口内侧。门厅 z 从 -4 到 4，站在 -2.2 处离门 1.8 米
            rig.transform.position = new Vector3(0f, 0f, -2.2f);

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
            head.tag = "MainCamera";

            // 场景里只能有一个 AudioListener，否则控制台会一直刷警告
            head.AddComponent<AudioListener>();

            rig.AddComponent<ShanhaiBamin.Player.DesktopPreviewWalker>();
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
