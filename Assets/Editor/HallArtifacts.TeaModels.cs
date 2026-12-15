using UnityEditor;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 茶厅五件（Z2_06–Z2_10）的 Sculta 模型接入与收尾。
    ///
    /// 模型由外部工具生成，约定 Z-up、原点在底面中心、不带材质与贴图，
    /// 材质名沿用 M_Art* 调色板，导入后按网格名映射回工程里已有的那几个材质，
    /// 不新建材质，也不给单件调色——换色只改 EnsureMaterials / EnsureFarMaterials。
    ///
    /// 找不到 obj 时 TryBuildScultaModel 返回 false，调用方回退到 Primitive 拼法，
    /// 少一次导入、或者文件被挪走，场景都还能照常构建。
    /// </summary>
    public static partial class HallArtifacts
    {
        /// <summary>Sculta 通道的落盘目录，与 README「落地」一节一致。</summary>
        const string ScultaDir = "Assets/_Project/Art/Models/Sculta";

        /// <summary>
        /// 有 obj 就实例化并挂材质，返回 true；没有就返回 false 让调用方回退。
        /// 只负责摆位和材质，碰撞体与交互由 FinishTeaX 统一收尾。
        /// </summary>
        static bool TryBuildScultaModel(Transform root, string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ScultaDir}/{name}.obj");
            if (asset == null)
            {
                Debug.LogWarning($"[HallArtifacts] 没有 {ScultaDir}/{name}.obj，茶厅这件回退到 Primitive 拼法");
                return false;
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
            model.name = name;
            model.transform.localPosition = Vector3.zero;
            // obj 是 Z-up，Unity 是 Y-up：绕 X 转 -90°，底部正好落在展台面上
            model.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            model.transform.localScale = Vector3.one;

            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0)
            {
                // 导出的模型只剩空节点，留着只会多一层空物体
                Debug.LogWarning($"[HallArtifacts] {name}.obj 里没有渲染器，回退到 Primitive 拼法");
                Object.DestroyImmediate(model);
                return false;
            }

            foreach (var renderer in renderers)
            {
                var meshFilter = renderer.GetComponent<MeshFilter>();
                if (meshFilter == null || meshFilter.sharedMesh == null)
                {
                    continue;
                }

                // 一个 obj 里可能有多段 usemtl（竹 + 木 + 铁），导入后就是一个网格带多个子网格，
                // 材质名按子网格顺序留在 renderer.sharedMaterials 上，必须逐个子网格换，
                // 不能整件套同一个颜色。
                var mesh = meshFilter.sharedMesh;
                var imported = renderer.sharedMaterials;
                var materials = new Material[mesh.subMeshCount];
                var used = string.Empty;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = (imported != null && i < imported.Length) ? imported[i] : null;
                    materials[i] = ScultaMaterial(mesh, source, i == 0);
                    used += (i > 0 ? "/" : string.Empty) + materials[i].name;
                }
                renderer.sharedMaterials = materials;
                Debug.Log($"[HallArtifacts] {name} 子网格 {materials.Length} → {used}");

                // obj 导入时如果带了碰撞生成，会和下面 FitCollider 的盒子撞在一起
                var meshCollider = renderer.GetComponent<MeshCollider>();
                if (meshCollider != null)
                {
                    Object.DestroyImmediate(meshCollider);
                }
            }

            // 外部文件可能夹带相机灯光，obj 一般没有，防御一下
            foreach (var light in model.GetComponentsInChildren<Light>(true))
            {
                Object.DestroyImmediate(light.gameObject);
            }
            foreach (var camera in model.GetComponentsInChildren<Camera>(true))
            {
                Object.DestroyImmediate(camera.gameObject);
            }

            return true;
        }

        /// <summary>把 obj 里的 M_Art* 名字映射到工程已有的材质实例，不新建。</summary>
        static Material ScultaMaterial(Mesh mesh, Material imported, bool allowMeshName)
        {
            if (imported != null && TryMapScultaMaterial(imported.name, out var fromImport))
            {
                return fromImport;
            }
            if (allowMeshName && mesh != null && TryMapScultaMaterial(mesh.name, out var fromMesh))
            {
                return fromMesh;
            }

            Debug.LogWarning($"[HallArtifacts] 认不出模型的材质（网格 {mesh?.name} / 导入材质 {imported?.name}），按木色处理");
            return matWood;
        }

        static bool TryMapScultaMaterial(string paletteName, out Material material)
        {
            switch (paletteName)
            {
                case "M_ArtBamboo": material = matBamboo; return true;
                case "M_ArtWood": material = matWood; return true;
                // 12/15 福船接入：船壳、桅、帆三色本来就是调色板里的名字，
                // 之前没有 obj 用到过，映射表里缺这三条会整船回落成木色
                case "M_ArtHull": material = matHull; return true;
                case "M_ArtMast": material = matMast; return true;
                case "M_ArtSail": material = matSail; return true;
                case "M_ArtClay": material = matClay; return true;
                case "M_ArtIron": material = matIron; return true;
                case "M_ArtIronDark": material = matIronDark; return true;
                case "M_ArtGlaze": material = matGlaze; return true;
                case "M_ArtBrick": material = matBrick; return true;
                case "M_ArtStone": material = matStone; return true;
                default: material = null; return false;
            }
        }

        // ---------- 收尾：碰撞体、信息卡、交互 ----------
        // 下面五个是 Primitive 版和 Sculta 版共用的尾巴，参数与改动前逐字一致。

        static void FinishTeaRoaster(Transform root)
        {
            FitCollider(root);
            var info = MakeInfo("Z2_06_TeaRoaster", "焙茶笼", "清末", "闽北武夷",
                "岩茶炭焙，笼置焙坑上，翻焙三次，火候差一分味道就变。",
                "毛竹", "竹篾编制，笼底留炭火孔");
            WireExhibit(root, info, 2.0f);
            MakeCrank(root, Vector3.up, 540f, springBack: false);
            AddProximityAudio(root, "z2_roaster", 0.42f);
        }

        static void FinishTeaSieve(Transform root)
        {
            FitCollider(root);
            var info = MakeInfo("Z2_07_TeaSieve", "茶筛", "民国", "闽北武夷",
                "筛分茶末，粗的留，细的走，一筛分出三个等级。",
                "竹篾·细绢", "双层篾圈绷绢，按筛目分级");
            WireExhibit(root, info, 2.0f);
            MakeCrank(root, Vector3.up, 360f, springBack: true);
            AddProximityAudio(root, "z2_sieve", 0.40f);
        }

        static void FinishJianBowl(Transform root)
        {
            FitCollider(root);
            var info = MakeInfo("Z2_08_JianBowl", "建盏", "宋代", "闽北建阳",
                "宋代斗茶首选，兔毫、油滴都是窑变，一窑难得几只好盏。",
                "铁胎黑釉", "龙窑柴烧，窑变出兔毫油滴");
            WireExhibit(root, info, 1.6f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.28f);
            AddProximityAudio(root, "z2_bowl", 0.38f);
        }

        static void FinishTeaPan(Transform root)
        {
            FitCollider(root);
            var info = MakeInfo("Z2_09_TeaFryingPan", "炒茶锅", "清末", "闽北武夷",
                "岩茶看青做青、双炒双揉，高温锁香全在这一口锅，火候差一分味道就变。",
                "生铁", "翻砂浇铸，锅底厚、锅沿薄");
            WireExhibit(root, info, 1.8f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.35f);
            AddProximityAudio(root, "z2_pan", 0.45f);
        }

        static void FinishTeaBasket(Transform root)
        {
            FitCollider(root);
            var info = MakeInfo("Z2_10_TeaBasket", "竹焙篓", "民国", "闽北武夷",
                "装茶运输，竹壁透气防潮，一篓装到山下不返青。",
                "毛竹", "六角眼编法，篓口加盖");
            WireExhibit(root, info, 2.0f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.55f);
            AddProximityAudio(root, "z2_basket", 0.40f);
        }
    }
}
