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

            // 底座：站得住、挡住玩家走进去穿模。
            // 12/14 反馈「模型太简陋」不光是轮子——底座原来就是一个大空箱子。
            // 加地栿、压顶、两道铁箍，箱子才像一件木作。
            Box(root, "Pedestal", new Vector3(0f, 0.48f, 0f), new Vector3(0.60f, 0.86f, 0.48f), wood);
            Box(root, "PlinthBottom", new Vector3(0f, 0.04f, 0f), new Vector3(0.80f, 0.08f, 0.66f), wood);
            Box(root, "PlinthTop", new Vector3(0f, 0.94f, 0f), new Vector3(0.72f, 0.06f, 0.60f), wood);
            Box(root, "StrapLow", new Vector3(0f, 0.30f, 0f), new Vector3(0.63f, 0.055f, 0.51f), iron);
            Box(root, "StrapHigh", new Vector3(0f, 0.74f, 0f), new Vector3(0.63f, 0.055f, 0.51f), iron);

            // 两根立柱托住轮轴。轮心抬到 1.40：原来 1.34 时轮缘压进底座顶面，
            // 侧面看像轮子从木头里长出来。
            Box(root, "PostL", new Vector3(-0.5f, 1.10f, 0f), new Vector3(0.09f, 0.62f, 0.09f), wood);
            Box(root, "PostR", new Vector3(0.5f, 1.10f, 0f), new Vector3(0.09f, 0.62f, 0.09f), wood);

            // 轴瓦：立柱顶上一块铁座，轮轴从中间穿过
            Box(root, "BearingL", new Vector3(-0.5f, 1.40f, 0f), new Vector3(0.16f, 0.10f, 0.16f), iron);
            Box(root, "BearingR", new Vector3(0.5f, 1.40f, 0f), new Vector3(0.16f, 0.10f, 0.16f), iron);

            // 轮体：12/14 实机反馈「模型太简陋」——原来是压扁的实心圆柱，
            // 八根辐条全埋在盘体里，看到的就是一块深褐色圆板（截图里像个大球）。
            // 重做成舵轮：外圈 32 段拼环、八根辐条、轮毂、八根把手，盘心是空的，
            // 转动时从缝里看得见后面的海，才读得出"这是个轮子"。
            var wheelGo = new GameObject("Wheel");
            wheelGo.transform.SetParent(root, false);
            wheelGo.transform.localPosition = new Vector3(0f, 1.40f, 0f);
            var wheel = wheelGo.transform;

            var mesh = new GameObject("WheelMesh").transform;
            mesh.SetParent(wheel, false);

            const int segments = 32;
            const float rimR = 0.435f;
            for (int i = 0; i < segments; i++)
            {
                float deg = i * (360f / segments);
                float a = deg * Mathf.Deg2Rad;
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seg.name = $"Rim{i:00}";
                seg.transform.SetParent(mesh, false);
                seg.transform.localPosition = new Vector3(Mathf.Cos(a) * rimR, Mathf.Sin(a) * rimR, 0f);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, deg + 90f);
                seg.transform.localScale = new Vector3(0.095f, 0.056f, 0.082f);
                Object.DestroyImmediate(seg.GetComponent<Collider>());
                Paint(seg, wood);
            }

            // 轮轴：一根穿过轮心的铁轴，两端落在轴瓦上
            var axle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            axle.name = "Axle";
            axle.transform.SetParent(mesh, false);
            axle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            axle.transform.localScale = new Vector3(0.045f, 0.56f, 0.045f);
            Object.DestroyImmediate(axle.GetComponent<Collider>());
            Paint(axle, iron);

            // 八根辐条
            for (int i = 0; i < 8; i++)
            {
                float deg = i * 45f;
                float a = deg * Mathf.Deg2Rad;
                var spoke = GameObject.CreatePrimitive(PrimitiveType.Cube);
                spoke.name = $"Spoke{i}";
                spoke.transform.SetParent(mesh, false);
                spoke.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.235f, Mathf.Sin(a) * 0.235f, 0f);
                spoke.transform.localRotation = Quaternion.Euler(0f, 0f, deg);
                spoke.transform.localScale = new Vector3(0.40f, 0.050f, 0.052f);
                Object.DestroyImmediate(spoke.GetComponent<Collider>());
                Paint(spoke, wood);
            }

            // 轮毂：中心一块铁盘
            var hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "Hub";
            hub.transform.SetParent(mesh, false);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hub.transform.localScale = new Vector3(0.115f, 0.085f, 0.115f);
            Object.DestroyImmediate(hub.GetComponent<Collider>());
            Paint(hub, iron);

            // 把手：八根从轮缘往观众（+Z）伸出的木桩，抓着转的时候有东西可握。
            // 错开辐条 22.5°：正对辐条时八根桩会缩成四条，转起来看不出是一圈。
            for (int i = 0; i < 8; i++)
            {
                float deg = i * 45f + 22.5f;
                float a = deg * Mathf.Deg2Rad;
                var grip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                grip.name = $"Grip{i}";
                grip.transform.SetParent(mesh, false);
                grip.transform.localPosition = new Vector3(Mathf.Cos(a) * rimR, Mathf.Sin(a) * rimR, 0.130f);
                grip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                grip.transform.localScale = new Vector3(0.032f, 0.095f, 0.032f);
                Object.DestroyImmediate(grip.GetComponent<Collider>());
                Paint(grip, wood);

                // 桩头包一圈铁箍
                var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                band.name = $"GripBand{i}";
                band.transform.SetParent(mesh, false);
                band.transform.localPosition = new Vector3(Mathf.Cos(a) * rimR, Mathf.Sin(a) * rimR, 0.232f);
                band.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                band.transform.localScale = new Vector3(0.036f, 0.012f, 0.036f);
                Object.DestroyImmediate(band.GetComponent<Collider>());
                Paint(band, iron);
            }

            // 抓取与旋转判定挂在空的 Wheel 上：几何体在子节点，非等比缩放不参与判定
            var box = wheelGo.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0f, 0.08f);
            box.size = new Vector3(0.98f, 0.98f, 0.34f);

            var rb = wheelGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var grab = wheelGo.AddComponent<XRGrabInteractable>();
            grab.trackPosition = false;   // 只转不挪，防止把手轮从架子上拽下来
            grab.trackRotation = false;
            grab.throwOnDetach = false;

            var crank = wheelGo.AddComponent<HandCrank>();
            var soCrank = new SerializedObject(crank);
            soCrank.FindProperty("axis").vector3Value = Vector3.forward;
            soCrank.FindProperty("maxAngle").floatValue = 720f;
            soCrank.FindProperty("sensitivity").floatValue = 1f;
            soCrank.FindProperty("springBack").boolValue = false;
            soCrank.ApplyModifiedPropertiesWithoutUndo();

            // 视线也操作：手柄没配对时，扳机或注视停留每触发一次转 60°。
            // promptHeight 现在按"离物件外接盒顶多高"折算（0.9 → 约 27 cm），
            // 原来写的 1.75 是按绝对高度用的，会让提示条挂在轮子正中间被挡住。
            var gaze = root.gameObject.AddComponent<GazeInteractable>();
            gaze.prompt = "抓住绞盘转　·　按扳机退一步潮";
            gaze.promptHeight = 0.9f;

            var soGaze = new SerializedObject(gaze);
            soGaze.FindProperty("prompt").stringValue = gaze.prompt;
            gaze.promptEn = "Grab the crank and turn　·　trigger steps the tide";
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
