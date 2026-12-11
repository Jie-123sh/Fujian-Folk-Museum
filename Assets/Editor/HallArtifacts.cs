using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using ShanhaiBamin.Core;
using ShanhaiBamin.Exhibits;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 山厅（Z1 · 闽西客家）的五件器物，全部用 Unity Primitive 拼。
    ///
    /// 为什么用脚本拼而不是下载模型：
    /// 1. 下载件来自五六个作者，写实和卡通混在一起风格会散。这里统一套 Palette 六色、
    ///    去掉原生贴图，全馆视觉立刻一致，Quest 上也没有贴图带宽开销。
    /// 2. 器物都是旋转体和方盒的组合，一个圆柱加一个球就是陶钵，拼一件十几秒。
    /// 3. 尺寸写在代码里，20 件不会出现某件高到穿出射灯锥、某件小到看不见。
    ///
    /// 一条硬约束：检视（Inspectable）与摇转（HandCrank）不能挂同一件器物。
    /// Inspectable 把器物吸附到相机前，HandCrank 原地转 transform，同时生效会互相覆盖姿态。
    /// 所以这里每件只选一种。
    /// </summary>
    public static partial class HallArtifacts
    {
        const float PlinthTop = 0.95f;
        const string MaterialDir = "Assets/_Project/Materials";
        const string InfoDir = "Assets/_Project/Resources/Exhibits";

        static Material matEarth, matIndigo, matBamboo, matWood, matClay, matStone, matBrass;

        /// <summary>在山厅的 5 个展台上建器物。必须在 BuildPlinths 之后调用。</summary>
        public static void BuildZ1(Transform museumRoot)
        {
            var plinthRoot = museumRoot.Find("Plinths");
            if (plinthRoot == null)
            {
                Debug.LogError("[HallArtifacts] 找不到 Plinths 根节点，山厅器物未生成");
                return;
            }

            EnsureMaterials();
            Directory.CreateDirectory(InfoDir);

            BuildRammer(plinthRoot, 0);
            BuildTeaMortar(plinthRoot, 1);
            BuildIndigoShirt(plinthRoot, 2);
            BuildGenealogyBox(plinthRoot, 3);
            BuildGrainBasket(plinthRoot, 4);

            Debug.Log("[HallArtifacts] 山厅 5 件器物已就位");
        }

        // ---------- 器物 ----------

        /// <summary>1 夯杵：平放在台面上，杵头朝东。竖起来 1.8 米会顶到射灯，平放才看得清形制。</summary>
        static void BuildRammer(Transform plinthRoot, int index)
        {
            var root = MakeArtifact(plinthRoot, index, "Artifact_Rammer");

            // 杵柄：圆柱默认高 2，缩放 y 取一半得到实际高度
            Part(root, "Shaft", PrimitiveType.Cylinder,
                new Vector3(0f, 0.12f, -0.15f), new Vector3(0.09f, 0.55f, 0.09f), matWood, new Vector3(90f, 0f, 0f));

            // 杵头：石制，套在柄的一端
            Part(root, "Head", PrimitiveType.Cylinder,
                new Vector3(0f, 0.12f, 0.5f), new Vector3(0.24f, 0.15f, 0.24f), matStone, new Vector3(90f, 0f, 0f));

            FitCollider(root);
            var info = MakeInfo("Z1_01_Rammer", "夯杵", "清末至民国", "闽西客家",
                "土楼墙用生土夯筑，一杵一杵打实，一天只能起一层。");
            WireExhibit(root, info, 2.0f, 0.55f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.55f);
        }

        /// <summary>2 擂茶钵：钵身固定，杵头单独做成一节，抓住画圈就是磨茶。</summary>
        static void BuildTeaMortar(Transform plinthRoot, int index)
        {
            var root = MakeArtifact(plinthRoot, index, "Artifact_TeaMortar");

            Part(root, "Bowl", PrimitiveType.Cylinder,
                new Vector3(0f, 0.12f, 0f), new Vector3(0.42f, 0.12f, 0.42f), matClay, Vector3.zero);
            Part(root, "Rim", PrimitiveType.Cylinder,
                new Vector3(0f, 0.245f, 0f), new Vector3(0.46f, 0.015f, 0.46f), matClay, Vector3.zero);

            FitCollider(root);

            // 杵头单独一节：轴心放在钵心，转它等于让杵在钵里画圈
            var pivot = new GameObject("Pestle");
            pivot.transform.SetParent(root, false);
            pivot.transform.localPosition = new Vector3(0f, 0.12f, 0f);

            Part(pivot.transform, "Stick", PrimitiveType.Cylinder,
                new Vector3(0.07f, 0.16f, 0.03f), new Vector3(0.05f, 0.21f, 0.05f), matWood, new Vector3(0f, 0f, 22f));

            var col = pivot.AddComponent<BoxCollider>();
            col.center = new Vector3(0.07f, 0.16f, 0.03f);
            col.size = new Vector3(0.09f, 0.44f, 0.09f);

            var rb = pivot.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var grab = pivot.AddComponent<XRGrabInteractable>();
            // 手转、物不动：这是摇柄，不是可以拿走的物件
            grab.trackPosition = false;
            grab.trackRotation = false;
            grab.throwOnDetach = false;

            var crank = pivot.AddComponent<HandCrank>();
            var so = new SerializedObject(crank);
            so.FindProperty("axis").vector3Value = Vector3.up;
            so.FindProperty("maxAngle").floatValue = 720f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var info = MakeInfo("Z1_02_TeaMortar", "擂茶钵", "清末", "闽西客家",
                "茶叶、花生、芝麻同擂成糊，冲开水即是客家待客第一碗。");
            WireExhibit(root, info, 2.0f, 0.6f);
        }

        /// <summary>3 客家蓝衫：衣服连衣架一起拿起来看，不做摇转。</summary>
        static void BuildIndigoShirt(Transform plinthRoot, int index)
        {
            var root = MakeArtifact(plinthRoot, index, "Artifact_IndigoShirt");

            Part(root, "Body", PrimitiveType.Cube,
                new Vector3(0f, 0.42f, 0f), new Vector3(0.58f, 0.8f, 0.04f), matIndigo, new Vector3(-8f, 0f, 0f));
            Part(root, "Sleeve_L", PrimitiveType.Cube,
                new Vector3(-0.35f, 0.6f, 0.03f), new Vector3(0.16f, 0.42f, 0.04f), matIndigo, new Vector3(-8f, 0f, 12f));
            Part(root, "Sleeve_R", PrimitiveType.Cube,
                new Vector3(0.35f, 0.6f, 0.03f), new Vector3(0.16f, 0.42f, 0.04f), matIndigo, new Vector3(-8f, 0f, -12f));
            Part(root, "Collar", PrimitiveType.Cube,
                new Vector3(0f, 0.83f, 0.04f), new Vector3(0.14f, 0.05f, 0.05f), matIndigo, Vector3.zero);

            // 衣架横杆：没有它蓝衫像一块悬空的布
            Part(root, "Hanger", PrimitiveType.Cylinder,
                new Vector3(0f, 0.88f, -0.02f), new Vector3(0.03f, 0.36f, 0.03f), matWood, new Vector3(0f, 0f, 90f));

            FitCollider(root);
            var info = MakeInfo("Z1_03_IndigoShirt", "客家蓝衫", "民国", "闽西客家",
                "靛蓝染，耐脏耐磨，客家人下田上山都穿这一件。");
            WireExhibit(root, info, 2.0f, 1.05f);

            // 衣服连衣架一起拿起来，能看到肩线与背面；杆长 0.8 米，
            // 锚点必须比小件远一点，否则拿到眼前只剩一块布，看不出是哪件
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.55f);
        }

        /// <summary>4 族谱箱：木箱加铜扣，可以拿起来看背面。</summary>
        static void BuildGenealogyBox(Transform plinthRoot, int index)
        {
            var root = MakeArtifact(plinthRoot, index, "Artifact_GenealogyBox");

            Part(root, "Box", PrimitiveType.Cube,
                new Vector3(0f, 0.14f, 0f), new Vector3(0.5f, 0.28f, 0.36f), matWood, Vector3.zero);
            Part(root, "Lid", PrimitiveType.Cube,
                new Vector3(0f, 0.305f, 0f), new Vector3(0.54f, 0.05f, 0.4f), matWood, Vector3.zero);
            Part(root, "Band", PrimitiveType.Cube,
                new Vector3(0f, 0.2f, 0f), new Vector3(0.52f, 0.03f, 0.38f), matBrass, Vector3.zero);
            Part(root, "Latch", PrimitiveType.Cube,
                new Vector3(0f, 0.25f, -0.19f), new Vector3(0.07f, 0.09f, 0.02f), matBrass, Vector3.zero);

            FitCollider(root);
            var info = MakeInfo("Z1_04_GenealogyBox", "族谱箱", "清代", "闽西客家",
                "谱在人在，迁徙时先抬谱箱，再抬祖宗牌。");
            WireExhibit(root, info, 2.0f, 0.55f);
            MakeGrabbable(root, info, inspect: true);
        }

        /// <summary>5 竹编谷箩：竹篾编的圆箩，可以拿起来看底部的编法。</summary>
        static void BuildGrainBasket(Transform plinthRoot, int index)
        {
            var root = MakeArtifact(plinthRoot, index, "Artifact_GrainBasket");

            Part(root, "Body", PrimitiveType.Cylinder,
                new Vector3(0f, 0.24f, 0f), new Vector3(0.6f, 0.24f, 0.6f), matBamboo, Vector3.zero);
            Part(root, "Rim", PrimitiveType.Cylinder,
                new Vector3(0f, 0.49f, 0f), new Vector3(0.64f, 0.03f, 0.64f), matBamboo, Vector3.zero);
            Part(root, "Handle_L", PrimitiveType.Cylinder,
                new Vector3(-0.3f, 0.55f, 0f), new Vector3(0.04f, 0.06f, 0.04f), matWood, Vector3.zero);
            Part(root, "Handle_R", PrimitiveType.Cylinder,
                new Vector3(0.3f, 0.55f, 0f), new Vector3(0.04f, 0.06f, 0.04f), matWood, Vector3.zero);

            FitCollider(root);
            var info = MakeInfo("Z1_05_GrainBasket", "竹编谷箩", "民国", "闽西客家",
                "秋收装谷，一箩约三十斤，两人抬一担。");
            WireExhibit(root, info, 2.0f, 0.6f);
            MakeGrabbable(root, info, inspect: true);
        }

        // ---------- 组装 ----------

        static Transform MakeArtifact(Transform plinthRoot, int index, string name)
        {
            var plinth = plinthRoot.Find($"Plinth_{index:00}_Z1");
            if (plinth == null)
            {
                Debug.LogError($"[HallArtifacts] 找不到 Plinth_{index:00}_Z1");
                return null;
            }

            var go = new GameObject(name);
            go.transform.SetParent(plinth, false);
            // 抬 2 mm 离开台面。器物底面与台面顶面正好重合时会出现 Z-fighting——
            // 两个深度相同的面交替盖住对方，表现为器物底部一条边持续闪烁。
            // 教程里给的做法是错开 0.01，这里 0.002 就够：目视看不出来，但足以拉开深度缓冲。
            go.transform.localPosition = new Vector3(0f, PlinthTop + 0.002f, 0f);
            return go.transform;
        }

        static GameObject Part(Transform parent, string name, PrimitiveType type,
            Vector3 localPos, Vector3 localScale, Material mat, Vector3 euler)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = Quaternion.Euler(euler);

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null)
            {
                mr.sharedMaterial = mat;
            }

            // 每个部件各带一个碰撞体，抓取时会有十几个，互相打架。
            // 统一删掉，最后在根节点放一个包住整件的 BoxCollider。
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            return go;
        }

        /// <summary>按所有部件的包围盒，在根节点放一个碰撞体。</summary>
        static void FitCollider(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = root.InverseTransformPoint(bounds.center);
            box.size = bounds.size;
        }

        static void WireExhibit(Transform root, InspectableInfo info, float radius, float panelY)
        {
            var trigger = root.gameObject.AddComponent<ProximityTrigger>();
            var soTrigger = new SerializedObject(trigger);
            soTrigger.FindProperty("radius").floatValue = radius;
            soTrigger.ApplyModifiedPropertiesWithoutUndo();

            var panel = root.gameObject.AddComponent<InfoPanel>();
            var soPanel = new SerializedObject(panel);
            soPanel.FindProperty("sizeMeters").vector2Value = new Vector2(0.6f, 0.4f);
            soPanel.FindProperty("offset").vector3Value = new Vector3(0f, panelY, 0f);
            soPanel.FindProperty("titleFontSize").intValue = 30;
            soPanel.FindProperty("bodyFontSize").intValue = 20;
            soPanel.ApplyModifiedPropertiesWithoutUndo();

            var exhibit = root.gameObject.AddComponent<ExhibitPoint>();
            var so = new SerializedObject(exhibit);
            so.FindProperty("info").objectReferenceValue = info;
            so.FindProperty("panel").objectReferenceValue = panel;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void MakeGrabbable(Transform root, InspectableInfo info, bool inspect, float anchorDistance = 0.35f)
        {
            var rb = root.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            root.gameObject.AddComponent<XRGrabInteractable>();

            if (inspect)
            {
                var insp = root.gameObject.AddComponent<Inspectable>();
                var so = new SerializedObject(insp);
                so.FindProperty("info").objectReferenceValue = info;
                // 大件要退远才装得下视野，小件靠近才看得清纹路，所以距离按件给
                so.FindProperty("anchorLocalPosition").vector3Value = new Vector3(0f, -0.08f, anchorDistance);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 悬停描边：视线停留 0.4 秒亮一圈，提示"这件能拿"
            var hover = root.gameObject.AddComponent<HoverHighlight>();
            var renderers = root.GetComponentsInChildren<Renderer>();
            var soHover = new SerializedObject(hover);
            var arr = soHover.FindProperty("targets");
            arr.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++)
            {
                arr.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            }
            soHover.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- 资源 ----------

        static void EnsureMaterials()
        {
            matEarth = LoadOrCreate("M_ArtEarth", Palette.Hex("#B98B5E"));
            matIndigo = LoadOrCreate("M_ArtIndigo", Palette.Hex("#2C4A6E"));
            matBamboo = LoadOrCreate("M_ArtBamboo", Palette.Hex("#C6A45C"));
            matWood = LoadOrCreate("M_ArtWood", Palette.Hex("#5B3B24"));
            matClay = LoadOrCreate("M_ArtClay", Palette.Hex("#9C5B3C"));
            matStone = LoadOrCreate("M_ArtStone", Palette.Hex("#7D8489"));
            matBrass = LoadOrCreate("M_ArtBrass", Palette.Hex("#A98A4E"));
        }

        static Material LoadOrCreate(string name, Color color)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                if (existing.HasProperty("_Color"))
                {
                    existing.SetColor("_Color", color);
                    EditorUtility.SetDirty(existing);
                }
                return existing;
            }

            var shader = Shader.Find("ShanhaiBamin/Gallery") ?? Shader.Find("Standard");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            Directory.CreateDirectory(MaterialDir);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static InspectableInfo MakeInfo(string assetName, string display, string period, string region, string description)
        {
            string path = $"{InfoDir}/{assetName}.asset";
            var info = AssetDatabase.LoadAssetAtPath<InspectableInfo>(path);
            if (info == null)
            {
                info = ScriptableObject.CreateInstance<InspectableInfo>();
                AssetDatabase.CreateAsset(info, path);
            }

            info.displayName = display;
            info.period = period;
            info.region = region;
            info.description = description;
            info.isReplica = false;
            EditorUtility.SetDirty(info);
            return info;
        }
    }
}
