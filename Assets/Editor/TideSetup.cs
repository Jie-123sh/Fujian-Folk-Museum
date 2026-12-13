using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using ShanhaiBamin.Environment;
using ShanhaiBamin.Interaction;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 海厅观海处的潮汐绞盘：转它，海面退下去，雾散、浪声变远、器物由湿转干。
    ///
    /// 为什么放在观海石栏前面而不是厅中央：手轮的意义是「把海放走」，
    /// 观众站在最靠近海的地方转它，水面下降才看得见因果；摆在厅心，
    /// 视线要先越过半间厅才能看到海，动作和结果就对不上了。
    ///
    /// 位置 (32.8, 0, 59.6)：x 在石栏 11.8 m 宽的范围内，z 离地板边缘 60.9 还有 1.3 m，
    /// 站在手轮前不会踩到悬空处，也不会挡住进出海厅的通道。
    /// </summary>
    public static class TideSetup
    {
        const string MaterialDir = "Assets/_Project/Materials";
        const string ShaderName = "ShanhaiBamin/Gallery";

        public static void Build(Transform parent)
        {
            var root = new GameObject("TideWheel").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(32.8f, 0f, 59.6f);

            var wood = MakeMat("M_TideWood", new Color(0.30f, 0.19f, 0.11f), 0.18f);
            var iron = MakeMat("M_TideIron", new Color(0.19f, 0.19f, 0.20f), 0.55f);

            // 底座：站得住、挡住玩家走进去穿模
            Box(root, "Pedestal", new Vector3(0f, 0.46f, 0f), new Vector3(0.62f, 0.92f, 0.5f), wood);

            // 两根立柱托住轮轴
            Box(root, "PostL", new Vector3(-0.5f, 1.12f, 0f), new Vector3(0.09f, 0.5f, 0.09f), wood);
            Box(root, "PostR", new Vector3(0.5f, 1.12f, 0f), new Vector3(0.09f, 0.5f, 0.09f), wood);

            // 轮体：圆柱压扁当轮盘，轴朝 +Z（观众站在南侧，正对轮面）
            var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = "Wheel";
            wheel.transform.SetParent(root, false);
            wheel.transform.localPosition = new Vector3(0f, 1.34f, 0f);
            wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            wheel.transform.localScale = new Vector3(0.92f, 0.045f, 0.92f);
            Paint(wheel, wood);

            // 圆柱自带的胶囊碰撞体换成方盒：抓取判定要贴着轮面，胶囊会凸出一圈
            var oldCol = wheel.GetComponent<Collider>();
            if (oldCol != null)
            {
                Object.DestroyImmediate(oldCol);
            }
            var box = wheel.AddComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = new Vector3(0.95f, 0.12f, 0.95f);

            var rb = wheel.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var grab = wheel.AddComponent<XRGrabInteractable>();
            grab.trackPosition = false;   // 只转不挪，防止把手轮从架子上拽下来
            grab.trackRotation = false;
            grab.throwOnDetach = false;

            var crank = wheel.AddComponent<HandCrank>();
            var soCrank = new SerializedObject(crank);
            soCrank.FindProperty("axis").vector3Value = Vector3.forward;
            soCrank.FindProperty("maxAngle").floatValue = 720f;
            soCrank.FindProperty("sensitivity").floatValue = 1f;
            soCrank.FindProperty("springBack").boolValue = false;
            soCrank.ApplyModifiedPropertiesWithoutUndo();

            // 八根辐条 + 轮毂：轮盘本身是实心圆，没有辐条看着像块圆板
            for (int i = 0; i < 8; i++)
            {
                var spoke = GameObject.CreatePrimitive(PrimitiveType.Cube);
                spoke.name = $"Spoke{i}";
                spoke.transform.SetParent(wheel.transform, false);
                spoke.transform.localPosition = Vector3.zero;
                spoke.transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
                spoke.transform.localScale = new Vector3(0.86f, 0.055f, 0.10f);
                Object.DestroyImmediate(spoke.GetComponent<Collider>());
                Paint(spoke, iron);
            }

            var hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "Hub";
            hub.transform.SetParent(wheel.transform, false);
            hub.transform.localPosition = new Vector3(0f, 0f, 0.06f);
            hub.transform.localRotation = Quaternion.identity;
            hub.transform.localScale = new Vector3(0.16f, 0.05f, 0.16f);
            Object.DestroyImmediate(hub.GetComponent<Collider>());
            Paint(hub, iron);

            // 视线也操作：手柄没配对时，扳机或注视停留每触发一次转 60°
            var gaze = root.gameObject.AddComponent<GazeInteractable>();
            gaze.prompt = "抓住绞盘转 / 按扳机退一步潮";
            gaze.promptHeight = 1.75f;

            var soGaze = new SerializedObject(gaze);
            soGaze.FindProperty("prompt").stringValue = gaze.prompt;
            soGaze.FindProperty("promptHeight").floatValue = gaze.promptHeight;
            soGaze.ApplyModifiedPropertiesWithoutUndo();
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(gaze.onActivate, crank.TurnStepDefault);

            // 潮汐总控挂在根节点上，引用一并接好
            var tide = root.gameObject.AddComponent<TideDirector>();
            var seaPlane = GameObject.Find("SeaPlane");
            var soTide = new SerializedObject(tide);
            soTide.FindProperty("wheel").objectReferenceValue = crank;
            soTide.FindProperty("seaPlane").objectReferenceValue = seaPlane != null ? seaPlane.transform : null;
            soTide.FindProperty("seaRenderer").objectReferenceValue =
                seaPlane != null ? seaPlane.GetComponent<MeshRenderer>() : null;
            soTide.FindProperty("seaAudio").objectReferenceValue = FindSeaAudio();
            soTide.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log($"[TideSetup] 绞盘已建在 {root.position}，海面 {(seaPlane != null ? "已接" : "缺")}，"
                      + $"海浪声 {(FindSeaAudio() != null ? "已接" : "缺")}");
        }

        /// <summary>找海厅那只海浪环境声：clip 名里带 sea，别的厅的底噪不能用它调音量。</summary>
        static AudioSource FindSeaAudio()
        {
            foreach (var src in Object.FindObjectsOfType<AudioSource>(true))
            {
                if (src.clip != null && src.clip.name.ToLowerInvariant().Contains("sea"))
                {
                    return src;
                }
            }
            return null;
        }

        static GameObject Box(Transform parent, string name, Vector3 local, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            Paint(go, mat);
            return go;
        }

        static void Paint(GameObject go, Material mat)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
            }
        }

        static Material MakeMat(string name, Color color, float gloss)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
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
    }
}
