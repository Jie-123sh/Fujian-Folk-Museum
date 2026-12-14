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
        // 12/13 晚把展台从 0.95 抬到 1.1（SceneBuilder.BuildSinglePlinth 体高 1.1、台面 y=1.1），
        // 这里跟着改，否则薄件（茶筛 9 cm、建盏 12 cm）整个埋进台体，展柜里看不见器物。
        const float PlinthTop = 1.10f;
        const string MaterialDir = "Assets/_Project/Materials";
        const string InfoDir = "Assets/_Project/Resources/Exhibits";

        static Material matEarth, matIndigo, matBamboo, matWood, matClay, matStone, matBrass, matPaste;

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

            BuildHeroTulou(museumRoot);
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
                "土楼生土夯筑，一杵一杵打实，一天只起一层。秋后土半干最黏，全村轮工。",
                "硬木杵头·石质杵身", "整木削制，杵头包铁箍");
            WireExhibit(root, info, 2.0f);
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.55f);
            AddProximityAudio(root, "z1_rammer", 0.5f);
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

            // 茶糊：藏在钵口下的一层薄饼。建的时候缩到最小，摇起来由 PasteReveal 放大。
            // 必须在 FitCollider 之后建：先建会把 12 厘米的小饼算进碰撞包围盒，
            // 观众伸手抓钵时会提前抓到空气。
            var paste = Part(root, "Paste", PrimitiveType.Cylinder,
                new Vector3(0f, 0.225f, 0f), new Vector3(0.34f, 0.006f, 0.34f), matPaste, Vector3.zero);
            paste.transform.localScale = new Vector3(0.12f, 0.006f, 0.12f);

            var reveal = root.gameObject.AddComponent<PasteReveal>();
            var soReveal = new SerializedObject(reveal);
            soReveal.FindProperty("crank").objectReferenceValue = crank;
            soReveal.FindProperty("paste").objectReferenceValue = paste.transform;
            soReveal.FindProperty("pasteRenderer").objectReferenceValue = paste.GetComponent<Renderer>();
            soReveal.ApplyModifiedPropertiesWithoutUndo();

            // 悬停描边。茶厅的焙笼、茶筛（HallArtifacts.Far.MakeCrank）都挂了，
            // 这里原来漏了：全场只有擂茶钵盯着看不会亮圈，观众不知道它能动。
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

            var info = MakeInfo("Z1_02_TeaMortar", "擂茶钵", "清末", "闽西客家",
                "茶叶、花生、芝麻同擂成糊，冲开水即是待客第一碗。进门先上擂茶，再谈事。",
                "陶钵·硬木擂棍", "手工拉坯，内壁刻放射纹");
            WireExhibit(root, info, 2.0f);
            AddProximityAudio(root, "z1_grind", 0.45f);
        }

        /// <summary>3 客家蓝衫：衣服连衣架一起拿起来看，不做摇转。</summary>
        static void BuildIndigoShirt(Transform plinthRoot, int index)
        {
            EnsureTexturedMaterials();
            var root = MakeArtifact(plinthRoot, index, "Artifact_IndigoShirt");

            // 深一号的靛蓝做襟线、袖口与领：衣身换了织物贴图，这些细节用纯色压边才读得出边界
            var trim = LoadOrCreate("M_ArtIndigoTrim", Palette.Hex("#1C2F49"));

            // 衣身前倾 8°，像真挂在衣架上；所有贴在衣身正面的部件都用同一个姿态对齐
            var lean = Quaternion.Euler(-8f, 0f, 0f);
            var bodyCenter = new Vector3(0f, 0.40f, 0f);
            Vector3 OnBody(float x, float y, float z) => bodyCenter + lean * new Vector3(x, y, z);

            Part(root, "Body", PrimitiveType.Cube, bodyCenter,
                new Vector3(0.50f, 0.78f, 0.04f), matDenimTex, new Vector3(-8f, 0f, 0f));
            // 下摆往外阔 2 cm：直身衣服也是下摆比胸口宽
            Part(root, "Hem", PrimitiveType.Cube, OnBody(0f, -0.35f, 0f),
                new Vector3(0.54f, 0.08f, 0.042f), matDenimTex, new Vector3(-8f, 0f, 0f));
            // 肩线：把衣身与袖子之间那条缝盖住（原来两片布浮在身子两边）
            Part(root, "Shoulder", PrimitiveType.Cube, OnBody(0f, 0.35f, 0.001f),
                new Vector3(0.56f, 0.06f, 0.045f), matDenimTex, new Vector3(-8f, 0f, 0f));

            // 大襟（右衽）：一条窄襟线从领口落到右肋，襟上三颗布纽。
            // 观众站在展台局部 -Z 一侧，所以"正面"是负 Z；写在正 Z 会整面看不见。
            Part(root, "Placket", PrimitiveType.Cube, OnBody(0.10f, -0.02f, -0.022f),
                new Vector3(0.026f, 0.62f, 0.006f), trim, new Vector3(-8f, 0f, 0f));
            foreach (float by in new[] { 0.22f, 0.0f, -0.22f })
            {
                Part(root, "Button", PrimitiveType.Sphere, OnBody(0.10f, by, -0.027f),
                    new Vector3(0.022f, 0.022f, 0.010f), matBrass, Vector3.zero);
            }

            // 立领：两片斜领围出一个 V 口
            foreach (var cs in new[] { -1f, 1f })
            {
                Part(root, cs < 0 ? "Collar_L" : "Collar_R", PrimitiveType.Cube,
                    OnBody(cs * 0.055f, 0.395f, -0.02f),
                    new Vector3(0.11f, 0.04f, 0.05f), trim, new Vector3(-8f, 0f, cs * 26f));
            }

            // 袖子拆成上袖 + 袖口两段：上袖略窄，袖口收一圈深色边。
            // 袖口必须落在上袖的下端延长线上——之前写成了往外平移，看着像侧边贴了两块小牌子
            foreach (var ss in new[] { -1f, 1f })
            {
                var side = ss < 0 ? "L" : "R";
                Part(root, $"Sleeve_{side}", PrimitiveType.Cube,
                    new Vector3(ss * 0.295f, 0.62f, 0.02f), new Vector3(0.14f, 0.32f, 0.04f),
                    matDenimTex, new Vector3(-8f, 0f, ss * -9f));
                Part(root, $"Cuff_{side}", PrimitiveType.Cube,
                    new Vector3(ss * 0.2645f, 0.427f, 0.02f), new Vector3(0.15f, 0.07f, 0.045f),
                    trim, new Vector3(-8f, 0f, ss * -9f));
            }

            // 衣架：两根斜臂 + 颈柱 + 挂钩，不再是光秃秃一根横杆
            Part(root, "Hanger_L", PrimitiveType.Cube, new Vector3(-0.15f, 0.845f, -0.02f),
                new Vector3(0.30f, 0.025f, 0.025f), matWood, new Vector3(0f, 0f, 12f));
            Part(root, "Hanger_R", PrimitiveType.Cube, new Vector3(0.15f, 0.845f, -0.02f),
                new Vector3(0.30f, 0.025f, 0.025f), matWood, new Vector3(0f, 0f, -12f));
            Part(root, "Hanger_Neck", PrimitiveType.Cube, new Vector3(0f, 0.885f, -0.02f),
                new Vector3(0.035f, 0.06f, 0.028f), matWood, Vector3.zero);
            Part(root, "Hanger_Hook", PrimitiveType.Cylinder, new Vector3(0f, 0.945f, -0.02f),
                new Vector3(0.012f, 0.04f, 0.012f), matBrass, Vector3.zero);
            Part(root, "Hanger_HookTip", PrimitiveType.Cube, new Vector3(0.02f, 0.99f, -0.02f),
                new Vector3(0.04f, 0.012f, 0.012f), matBrass, new Vector3(0f, 0f, 30f));

            FitCollider(root);
            var info = MakeInfo("Z1_03_IndigoShirt", "客家蓝衫", "民国", "闽西客家",
                "靛蓝染，耐脏耐磨，下田上山都穿这一件。染料取山间蓝草，旧了再染一遍。",
                "手织土布", "蓝草靛染，七染七晒");
            WireExhibit(root, info, 2.0f);

            // 衣服连衣架一起拿起来，能看到肩线与背面；杆长 0.8 米，
            // 锚点必须比小件远一点，否则拿到眼前只剩一块布，看不出是哪件
            MakeGrabbable(root, info, inspect: true, anchorDistance: 0.55f);
            AddProximityAudio(root, "z1_cloth", 0.4f);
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
                "谱在人在，迁徙时先抬谱箱，再抬祖宗牌。厚木箱体，为的是躲闽西的潮气。",
                "樟木", "榫卯拼板，内置防潮夹层");
            WireExhibit(root, info, 2.0f);
            MakeGrabbable(root, info, inspect: true);
            AddProximityAudio(root, "z1_box", 0.45f);
        }

        /// <summary>5 竹编谷箩：竹篾编的圆箩，可以拿起来看底部的编法。</summary>
        static void BuildGrainBasket(Transform plinthRoot, int index)
        {
            var root = MakeArtifact(plinthRoot, index, "Artifact_GrainBasket");

            const float R = 0.30f;
            const float H = 0.48f;

            // 箩身缩 6 mm，好让竖篾浮在外面——原来是一根光溜溜的圆柱，
            // 看不出是竹编的，也分不出篾条的层次
            Part(root, "Body", PrimitiveType.Cylinder, new Vector3(0f, H * 0.5f, 0f),
                new Vector3((R - 0.006f) * 2f, H * 0.5f, (R - 0.006f) * 2f), matBamboo, Vector3.zero);

            // 口沿一圈更粗的篾，底下再加一道底箍
            Part(root, "Rim", PrimitiveType.Cylinder, new Vector3(0f, H + 0.018f, 0f),
                new Vector3(R * 2f + 0.03f, 0.035f, R * 2f + 0.03f), matBamboo, Vector3.zero);
            Part(root, "Foot", PrimitiveType.Cylinder, new Vector3(0f, 0.012f, 0f),
                new Vector3(R * 2f + 0.02f, 0.012f, R * 2f + 0.02f), matWood, Vector3.zero);

            // 三道横篾：颜色压深，把「一层一层编上去」的层次读出来
            foreach (float bandY in new[] { 0.14f, 0.27f, 0.39f })
            {
                Part(root, "Band", PrimitiveType.Cylinder, new Vector3(0f, bandY, 0f),
                    new Vector3(R * 2f + 0.012f, 0.009f, R * 2f + 0.012f), matWood, Vector3.zero);
            }

            // 18 根竖篾：绕一圈，相邻两根之间留出篾缝
            for (int i = 0; i < 18; i++)
            {
                float a = i * (Mathf.PI * 2f / 18f);
                Part(root, $"Rib_{i}", PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(a) * (R - 0.004f), H * 0.5f, Mathf.Sin(a) * (R - 0.004f)),
                    new Vector3(0.012f, H - 0.04f, 0.018f), matBamboo,
                    new Vector3(0f, -a * Mathf.Rad2Deg, 0f));
            }

            // 提梁：两根立柱 + 一根横梁，替代原来那两个小凸起
            foreach (var ps in new[] { -1f, 1f })
            {
                Part(root, ps < 0 ? "Post_L" : "Post_R", PrimitiveType.Cylinder,
                    new Vector3(ps * 0.27f, H + 0.065f, 0f), new Vector3(0.035f, 0.055f, 0.035f),
                    matWood, Vector3.zero);
            }
            Part(root, "Handle", PrimitiveType.Cylinder, new Vector3(0f, H + 0.14f, 0f),
                new Vector3(0.04f, 0.28f, 0.04f), matWood, new Vector3(0f, 0f, 90f));

            FitCollider(root);
            var info = MakeInfo("Z1_05_GrainBasket", "竹编谷箩", "民国", "闽西客家",
                "秋收装谷，一箩约三十斤，两人抬一担。篾条泡软才编得紧，缝大了就漏谷。",
                "毛竹篾条", "十字编底，口沿加双层篾");
            WireExhibit(root, info, 2.0f);
            MakeGrabbable(root, info, inspect: true);
            AddProximityAudio(root, "z1_bamboo", 0.42f);
        }

        // ---------- 组装 ----------

        /// <summary>
        /// 山厅中央的土楼剖面模型，整厅的主角大件。
        ///
        /// 山厅本身就是照土楼做的圆形大厅，中央摆一座 1:12 的剖面：
        /// 外圈夯土环墙切开 90° 露出内部三层房间的木地板和隔墙，
        /// 圆心是祖堂。玩家从南门进来绕着它走一圈，正好读完一圈展台。
        /// 与福船大件一样不可抓取，走近弹卡片。
        /// </summary>
        static void BuildHeroTulou(Transform museumRoot)
        {
            EnsureTexturedMaterials();

            var root = new GameObject("Hero_Tulou").transform;
            root.SetParent(museumRoot, false);
            root.localPosition = new Vector3(0f, 0f, 15f); // 圆厅圆心

            // 石基座
            Part(root, "Base", PrimitiveType.Cylinder,
                new Vector3(0f, 0.05f, 0f), new Vector3(3.2f, 0.05f, 3.2f), matClay, Vector3.zero);

            // 夯土环墙：20 段拼 270°，缺口朝正东（0°），从那里能看进楼内
            const float ringR = 1.35f;
            // 12/13 深夜实拍：20 段时每段弦长 0.65 m，段与段之间的夹角在
            // 内表面留下一条条斜向暗缝，凑近看像贴图被撕成条。加到 48 段，
            // 弦长降到 0.27 m，缝隙细到看不出，环墙读起来才是一整面夯土。
            const int segments = 48;
            float segLen = 2f * ringR * Mathf.Sin((270f / (segments - 1f)) * 0.5f * Mathf.Deg2Rad) * 1.10f;

            for (int i = 0; i < segments; i++)
            {
                float deg = 45f + 270f * i / (segments - 1f); // 45° → 315°，缺口 90°
                float a = deg * Mathf.Deg2Rad;

                var seg = Part(root, $"Wall_{i:00}", PrimitiveType.Cube,
                    new Vector3(ringR * Mathf.Cos(a), 0.95f, ringR * Mathf.Sin(a)),
                    new Vector3(segLen, 1.7f, 0.08f), matEarthTex, Vector3.zero);
                seg.transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }

            // 内部三层木楼板 + 一层半高的隔墙：剖面想交代的是"一圈土墙里塞满房间"
            Part(root, "Floor_L1", PrimitiveType.Cylinder,
                new Vector3(0f, 0.62f, 0f), new Vector3(2.1f, 0.015f, 2.1f), matWood, Vector3.zero);
            Part(root, "Floor_L2", PrimitiveType.Cylinder,
                new Vector3(0f, 1.14f, 0f), new Vector3(2.1f, 0.015f, 2.1f), matWood, Vector3.zero);
            Part(root, "Floor_L3", PrimitiveType.Cylinder,
                new Vector3(0f, 1.62f, 0f), new Vector3(2.1f, 0.015f, 2.1f), matWood, Vector3.zero);

            for (int i = 0; i < 5; i++)
            {
                float deg = 90f + 45f * i; // 90°..270°，避开东侧缺口
                float a = deg * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));

                var part = Part(root, $"Divider_{i:00}", PrimitiveType.Cube,
                    new Vector3(dir.x * 0.775f, 0.37f, dir.z * 0.775f),
                    new Vector3(0.04f, 0.55f, 1.05f), matWood, Vector3.zero);
                // 长边沿半径方向：让 +Z（厚度方向之后的长度轴）指向圆心外
                part.transform.localRotation = Quaternion.LookRotation(dir);
            }

            // 圆心的祖堂：土楼的心脏，一小间带瓦顶
            Part(root, "Ancestral", PrimitiveType.Cube,
                new Vector3(0f, 0.37f, 0f), new Vector3(0.5f, 0.55f, 0.44f), matWood, Vector3.zero);
            Part(root, "AncestralRoof", PrimitiveType.Cube,
                new Vector3(0f, 0.72f, 0f), new Vector3(0.64f, 0.09f, 0.56f), matBrass, Vector3.zero);

            // 瓦顶：灰瓦盘，微微出檐。上一版半径 1.5、厚 0.28，檐口太宽太沉，
            // 从斜上方看把三层楼板全盖住了，模型像个墩子；收到 1.42、抬到墙顶上方。
            Part(root, "Roof", PrimitiveType.Cylinder,
                new Vector3(0f, 1.93f, 0f), new Vector3(2.84f, 0.10f, 2.84f), matStone, Vector3.zero);

            // ---------- 12/14 细化：每层房间、内环回廊、楼梯、瓦垄 ----------
            // 原版从缺口看进去是三个空圆盘，读不出"一圈夯土墙里塞满房间"。
            // 这一层补三样：每层 8 道径向隔墙、内环回廊墙、两部楼梯；
            // 屋顶再加径向瓦垄与檐口，把"圆楼"从墩子变成楼。

            // 1) 每层 8 道径向隔墙（避开东侧缺口 ±40°）
            for (int f = 0; f < 3; f++)
            {
                float floorY = 0.62f + f * 0.52f;

                for (int k = 0; k < 8; k++)
                {
                    float deg = 55f + 35f * k;          // 55°…300°
                    float a = deg * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));

                    // 三层顶层的房间矮一截：楼板在 1.66，瓦顶压在 1.93，
                    // 墙做满 0.42 会从瓦顶里扎出来，屋顶上看着像撒了一地木条。
                    float h = f == 2 ? 0.20f : 0.42f;
                    var wall = Part(root, $"Room_{f}_{k}", PrimitiveType.Cube,
                        new Vector3(dir.x * 0.92f, floorY + h * 0.5f, dir.z * 0.92f),
                        new Vector3(0.035f, h, 0.74f), matWood, Vector3.zero);
                    wall.transform.localRotation = Quaternion.LookRotation(dir);
                }
            }

            // 2) 内环回廊墙：贴着祖堂那圈，开两个口子当走廊
            for (int i = 0; i < 24; i++)
            {
                float deg = 20f + 320f * i / 23f;
                if (deg > 150f && deg < 180f)
                {
                    continue;   // 留一个门洞
                }

                float a = deg * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Part(root, $"InnerWall_{i:00}", PrimitiveType.Cube,
                    new Vector3(dir.x * 0.60f, 0.95f, dir.z * 0.60f),
                    new Vector3(0.03f, 1.50f, 0.16f), matWood, Vector3.zero)
                    .transform.localRotation = Quaternion.LookRotation(dir);
            }

            // 3) 两部楼梯：从一层到二层、二层到三层，梯段沿半径方向
            for (int f = 0; f < 2; f++)
            {
                float baseY = 0.62f + f * 0.52f;
                float deg = 195f;
                float a = deg * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));

                for (int s = 0; s < 6; s++)
                {
                    float r = 0.70f + s * 0.095f;
                    Part(root, $"Stair_{f}_{s}", PrimitiveType.Cube,
                        new Vector3(dir.x * r, baseY + 0.04f + s * 0.075f, dir.z * r),
                        new Vector3(0.20f, 0.045f, 0.11f), matWood,
                        new Vector3(0f, -deg + 90f, 0f));
                }
            }

            // 4) 檐口：一整圈压边。
            // 第一版做的是 24 道径向瓦垄 + 一圈小瓦当，实机看像屋顶上撒了一把杂物，
            // 而且径向瓦会伸出瓦盘边缘。土楼瓦顶是缓坡、不是硬山，一圈压边足够。
            for (int i = 0; i < 36; i++)
            {
                float deg = i * 10f;
                float a = deg * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));

                Part(root, $"Eave_{i:00}", PrimitiveType.Cube,
                    new Vector3(dir.x * 1.395f, 1.955f, dir.z * 1.395f),
                    new Vector3(0.30f, 0.045f, 0.09f), matStone, Vector3.zero)
                    .transform.localRotation = Quaternion.LookRotation(dir);
            }

            // 6) 祖堂前的两根柱与香案
            for (int s = -1; s <= 1; s += 2)
            {
                Part(root, s < 0 ? "AncestralPost_L" : "AncestralPost_R", PrimitiveType.Cylinder,
                    new Vector3(s * 0.34f, 0.36f, 0.32f), new Vector3(0.05f, 0.30f, 0.05f), matBrass, Vector3.zero);
            }
            Part(root, "Altar", PrimitiveType.Cube,
                new Vector3(0f, 0.30f, 0.40f), new Vector3(0.52f, 0.08f, 0.18f), matBrass, Vector3.zero);

            FitCollider(root);
            var info = MakeInfo("Z1_06_Tulou", "土楼剖面模型", "清代形制", "闽西客家",
                "圆楼三四层，一圈夯土墙里几十间房，中央祖堂祭祖议事——你脚下的这座圆厅，就是照它做的。",
                "生土·杉木·青瓦", "夯土版筑，三四层环楼");
            // 12/13 实机反馈：土楼可以绕着走，单张卡片走到背面就没了。
            // 改环绕陈列：环墙外 4 张卡片（半径 2.05，避开正东剖面缺口），
            // 1.45 m 视线高度，走到哪一面哪一面亮。
            WireExhibit(root, info, 3.4f, 1.45f, -1.55f, 4, 2.05f);

            // 12/14 凌晨：这里原有一块「壹 土楼」立牌（Z1T），与门口 HallChapter 的
            // 单元牌「壹 山中的家」重复讲同一座圆楼，已合并进那一块（见 HallChapter.BuildAll）。
            // 土楼本身靠四张环绕卡片讲，不再单独立牌。
        }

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
        /// 包围盒必须换算进根节点的局部空间再赋给 BoxCollider：
        /// 直接把世界轴对齐包围盒的尺寸塞给一个转过 90° 的根（厝厅通柜横贴北墙），
        /// 局部长宽会跟世界长宽对调，碰撞体变成一根从墙里捅出来几米长的空气墙。
        static void FitCollider(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            // 世界包围盒的八个角逐个转到根的局部空间，在局部空间里重新取包围盒
            var worldBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                worldBounds.Encapsulate(renderers[i].bounds);
            }

            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(
                    (i & 1) == 0 ? worldBounds.min.x : worldBounds.max.x,
                    (i & 2) == 0 ? worldBounds.min.y : worldBounds.max.y,
                    (i & 4) == 0 ? worldBounds.min.z : worldBounds.max.z);
                var local = root.InverseTransformPoint(corner);
                min = Vector3.Min(min, local);
                max = Vector3.Max(max, local);
            }

            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = (min + max) * 0.5f;
            box.size = max - min;
        }

        /// <summary>
        /// 展点接线：接近触发 + 信息卡片 + 铭牌。
        /// 卡片默认摆在器物**前方** 0.9 m、台面上方 0.45 m 处——原来一律悬在
        /// 器物正上方，卡片下半截被玻璃罩和柜体挡住，只露出标题一行。
        /// 展台本身已整体转向厅心，局部 -Z 就是观众走来的方向，所以这里的
        /// 负 z 偏移跟着转向走，二十个台子自然都朝着中间通道。
        /// </summary>
        static void WireExhibit(Transform root, InspectableInfo info, float radius,
            float panelY = 0.72f, float panelZ = -0.85f, int surround = 0, float surroundR = 2.05f,
            bool withCard = true)
        {
            // 环绕陈列：土楼这类能绕着走一圈的大件，四面各挂一张卡片。
            // 每张卡片自带一个小半径触发器——走到哪一面，只有那一面亮，
            // 不会出现四张叠在一起的情况。共用同一份 info，改文字只改一处。
            if (surround > 0)
            {
                for (int i = 0; i < surround; i++)
                {
                    // 从 45° 起排：土楼剖面缺口朝正东（0°），卡片别挡在缺口上
                    float a = Mathf.PI * 2f * i / surround + Mathf.PI / surround;

                    var go = new GameObject($"InfoPanel_{i}");
                    go.transform.SetParent(root, false);
                    go.transform.localPosition = new Vector3(Mathf.Cos(a) * surroundR, panelY, Mathf.Sin(a) * surroundR);

                    // 环绕件改为只挂名称条：介绍卡改成「按 F 展开」后，
                    // 围着土楼的四张卡片没人触发，留着只是四块挡视线的暗板。
                    var ringTag = go.AddComponent<NameTag>();
                    var soRingTag = new SerializedObject(ringTag);
                    soRingTag.FindProperty("localAnchor").vector3Value = Vector3.zero;
                    soRingTag.ApplyModifiedPropertiesWithoutUndo();

                    var near = go.AddComponent<ProximityTrigger>();
                    var soNear = new SerializedObject(near);
                    soNear.FindProperty("radius").floatValue = 1.7f;
                    soNear.ApplyModifiedPropertiesWithoutUndo();

                    var point = go.AddComponent<ExhibitPoint>();
                    var soPoint = new SerializedObject(point);
                    soPoint.FindProperty("info").objectReferenceValue = info;
                    soPoint.FindProperty("nameTag").objectReferenceValue = ringTag;
                    soPoint.ApplyModifiedPropertiesWithoutUndo();
                }

                return; // 环绕件不挂铭牌、不再生成单张卡片
            }

            var trigger = root.gameObject.AddComponent<ProximityTrigger>();
            var soTrigger = new SerializedObject(trigger);
            // 卡片立在展台前 0.95 m，玩家离展台 2.2 m 时才刚好整张入画。
            // 半径 1.8~2.0 的老值会在卡片贴脸的位置才触发，一进范围就被 TooClose 收起。
            soTrigger.FindProperty("radius").floatValue = Mathf.Max(radius, 2.6f);
            soTrigger.ApplyModifiedPropertiesWithoutUndo();

            var panel = withCard ? root.gameObject.AddComponent<InfoPanel>() : null;
            var tag = withCard ? root.gameObject.AddComponent<NameTag>() : null;
            var soPanel = withCard ? new SerializedObject(panel) : null;
            // 12/13 实机反馈字太小：卡片 0.45×0.30 里 20px 正文在 2 m 外读不动。
            // 放大到 0.85×0.56，字号 44/26——站在 2 m 外的观展距离刚好舒适可读。
            // panelZ：大件（福船）卡片不能悬在器物中心正上方——玩家站在台边，
            // 水平隔着一个船身读不清；把卡片挪到朝观众一侧的台沿。
            soPanel?.ApplyModifiedPropertiesWithoutUndo();

            var exhibit = root.gameObject.AddComponent<ExhibitPoint>();
            var so = new SerializedObject(exhibit);
            so.FindProperty("info").objectReferenceValue = info;
            so.FindProperty("nameTag").objectReferenceValue = tag;
            so.FindProperty("cardless").boolValue = !withCard;
            so.ApplyModifiedPropertiesWithoutUndo();

            AddPlateLabel(root, info);
        }

        /// <summary>
        /// 把器物名印到展台正面的铭牌上。
        ///
        /// 挂在这里而不是每件器物的 Build 里：二十件都走 WireExhibit 这一条路，
        /// 改一处二十个台一起有字，不会出现「山厅有牌、海厅是白板」。
        /// </summary>
        static void AddPlateLabel(Transform root, InspectableInfo info)
        {
            var plinth = root.parent;
            if (plinth == null)
            {
                return;
            }

            var plate = plinth.Find("Plate");
            if (plate == null)
            {
                Debug.LogWarning($"[HallArtifacts] {plinth.name} 上没有 Plate，铭牌文字未生成");
                return;
            }

            var label = plinth.gameObject.GetComponent<PlateLabel>();
            if (label == null)
            {
                label = plinth.gameObject.AddComponent<PlateLabel>();
            }

            var so = new SerializedObject(label);
            so.FindProperty("info").objectReferenceValue = info;
            so.FindProperty("plate").objectReferenceValue = plate;
            so.ApplyModifiedPropertiesWithoutUndo();

            // 构建期就把画布生出来。只靠 Awake 的话，批处理截图与编辑器里看场景都是空白黑牌，
            // 因为这两个时候根本没有进入播放模式。
            label.EnsureBuilt();

            // 铭牌本身就是"看这里"的交互点：准星悬停出提示，按 F 出详情。
            // 挂在铭牌而不是器物上——观众走到台前先看牌，视线落在牌上最自然。
            WirePlateGaze(plate, info);
        }

        /// <summary>
        /// 给铭牌加注视交互：GazeInteractable 负责高亮与提示，
        /// PlateInspector 负责按下 F 后把资料交给右侧详情面板。
        /// </summary>
        static void WirePlateGaze(Transform plate, InspectableInfo info)
        {
            var gaze = plate.GetComponent<ShanhaiBamin.Interaction.GazeInteractable>();
            if (gaze == null)
            {
                gaze = plate.gameObject.AddComponent<ShanhaiBamin.Interaction.GazeInteractable>();
            }
            gaze.prompt = "按 [F] 看详情　·　按 [G] 收藏";
            gaze.promptHeight = 0.22f;

            var inspector = plate.GetComponent<ShanhaiBamin.UI.PlateInspector>();
            if (inspector == null)
            {
                inspector = plate.gameObject.AddComponent<ShanhaiBamin.UI.PlateInspector>();
            }
            inspector.info = info;

            var soGaze = new SerializedObject(gaze);
            soGaze.FindProperty("prompt").stringValue = gaze.prompt;
            soGaze.FindProperty("promptHeight").floatValue = gaze.promptHeight;
            soGaze.ApplyModifiedPropertiesWithoutUndo();

            // 用 UnityEventTools 连持久化监听器：手写 m_Mode / m_Arguments 的
            // SerializedProperty 在 2022 上少一个字段就抛空引用，很难查。
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(gaze.onActivate, inspector.ShowDetail);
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

        /// <summary>
        /// 走近才响的器物音效。ExhibitPoint 负责淡入淡出与进出判定，这里只给音源与音色。
        ///
        /// 全 3D（spatialBlend = 1）：展厅里五个展台围成一圈，如果按 2D 播，
        /// 站在擂茶钵前面听到的却是蓝衫的布料声，人会立刻觉得「声音是贴上去的」。
        ///
        /// 关多普勒：观众在馆里走得很慢，多普勒唯一的实际效果是转头时音高抖一下。
        /// </summary>
        static void AddProximityAudio(Transform root, string clipName, float targetVolume)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Resources/Audio/{clipName}.ogg");
            if (clip == null)
            {
                Debug.LogWarning($"[HallArtifacts] 缺少音效 {clipName}.ogg，{root.name} 走近时不会有声");
                return;
            }

            var src = root.gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.volume = 0f;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 0.4f;
            src.maxDistance = 3.2f;
            src.dopplerLevel = 0f;

            var exhibit = root.GetComponent<ExhibitPoint>();
            if (exhibit == null)
            {
                return;
            }

            var so = new SerializedObject(exhibit);
            so.FindProperty("ambientAudio").objectReferenceValue = src;
            so.FindProperty("targetVolume").floatValue = targetVolume;
            so.ApplyModifiedPropertiesWithoutUndo();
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
            matPaste = LoadOrCreate("M_ArtPaste", Palette.Hex("#6B5A34"));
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

        static InspectableInfo MakeInfo(string assetName, string display, string period, string region, string description,
            string material = "", string craft = "")
        {
            string path = $"{InfoDir}/{assetName}.asset";
            var info = AssetDatabase.LoadAssetAtPath<InspectableInfo>(path);
            bool fresh = info == null;
            if (fresh)
            {
                info = ScriptableObject.CreateInstance<InspectableInfo>();
                AssetDatabase.CreateAsset(info, path);
            }

            // 已有资产不再覆盖：文案自 12/14 起统一从 01_Docs/卡片文案_双语稿
            // 经 ExhibitCopyImport 写进 asset（中英一并），构建期若每次都把这里
            // 的中文旧稿赋一遍，重建场景等于把改好的文案推回原点。
            // 只有全新创建、或字段确实是空的，才用这里的默认值兜底。
            if (fresh || string.IsNullOrEmpty(info.displayName))
            {
                info.displayName = display;
                info.period = period;
                info.region = region;
                info.description = description;
                info.material = material;
                info.craft = craft;
                info.isReplica = false;
            }
            EditorUtility.SetDirty(info);
            return info;
        }
    }
}
