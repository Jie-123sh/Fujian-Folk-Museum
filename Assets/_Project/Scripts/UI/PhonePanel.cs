using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using ShanhaiBamin.Interaction;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 收藏手机：按 P 从视野下方滑出一台手机，屏幕上翻看已收藏的展品。
    ///
    /// 为什么做成"手机"而不是普通面板：
    /// 展厅是福建民俗馆，手机是观众本来就带的东西，凭空一块 UI 出戏；
    /// 手机模型本身也是评分表里"自建模型"的一部分（机身、屏幕、听筒、按键都是 Primitive 拼的）。
    ///
    /// 翻页两种方式：滚轮上下、或者直接点屏幕。点屏幕用鼠标射线打手机的碰撞体，
    /// 不走 EventSystem —— 世界空间画布在 VR 里点不中，而射线打碰撞体两头都能用。
    /// </summary>
    public class PhonePanel : MonoBehaviour
    {
        [Header("位置")]
        [Tooltip("收起时在相机下方（米），打开时移到 rest 位置。")]
        [SerializeField] Vector3 restLocal = new Vector3(0.12f, -0.065f, 0.36f);

        [SerializeField] Vector3 hiddenLocal = new Vector3(0.115f, -0.42f, 0.34f);

        [SerializeField] Vector3 restEuler = new Vector3(6f, -16f, 4f);

        [Header("尺寸（米）")]
        [SerializeField] float bodyWidth = 0.090f;
        [SerializeField] float bodyHeight = 0.176f;
        [SerializeField] float bodyThickness = 0.011f;

        [Header("动效")]
        [SerializeField] float slideSeconds = 0.28f;

        [Header("VR 输入")]
        [Tooltip("头显里没有键盘：左手 X 开合，左手 Y 上一件，右手 B 下一件。")]
        [SerializeField] bool useControllerButtons = true;

        // 1 单位 = 0.1 毫米：手机屏幕只有 7 厘米宽，用毫米做单位的话
        // 字号只能取 3~4，动态字体在那个尺寸下会糊成一团。
        const float UnitToMeter = 0.0001f;

        GameObject phoneRoot;
        Canvas screen;
        Text headerText;
        Text bodyText;
        Text footerText;

        bool open;
        float slide;              // 0 = 收起，1 = 打开
        int page;
        bool dirty = true;
        bool phoneToggleWasDown;
        bool phonePrevWasDown;
        bool phoneNextWasDown;

        void Awake()
        {
            BuildPhone();
            Favorites.Changed += MarkDirty;
            ApplySlide(0f);
        }

        void OnDestroy()
        {
            Favorites.Changed -= MarkDirty;
        }

        void MarkDirty()
        {
            dirty = true;
        }

        void BuildPhone()
        {
            phoneRoot = new GameObject("Phone");
            phoneRoot.transform.SetParent(transform, false);
            phoneRoot.transform.localPosition = hiddenLocal;
            phoneRoot.transform.localRotation = Quaternion.Euler(restEuler);

            var bodyMat = MakeMat("M_PhoneBody", new Color(0.09f, 0.09f, 0.10f), 0.55f);
            var screenMat = MakeMat("M_PhoneScreen", new Color(0.05f, 0.06f, 0.08f), 0.2f);

            // 机身
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(phoneRoot.transform, false);
            body.transform.localScale = new Vector3(bodyWidth, bodyHeight, bodyThickness);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;

            // 屏幕底板：比机身边缘内缩 6 mm
            var glass = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glass.name = "ScreenGlass";
            glass.transform.SetParent(phoneRoot.transform, false);
            glass.transform.localPosition = new Vector3(0f, 0.004f, -bodyThickness * 0.5f - 0.0005f);
            glass.transform.localScale = new Vector3(bodyWidth - 0.012f, bodyHeight - 0.026f, 0.001f);
            glass.GetComponent<Renderer>().sharedMaterial = screenMat;
            Object.DestroyImmediate(glass.GetComponent<Collider>());

            // 听筒与 Home 键，让"手机"可读
            var speaker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            speaker.name = "Speaker";
            speaker.transform.SetParent(phoneRoot.transform, false);
            speaker.transform.localPosition = new Vector3(0f, bodyHeight * 0.5f - 0.012f, -bodyThickness * 0.5f - 0.001f);
            speaker.transform.localScale = new Vector3(0.022f, 0.003f, 0.001f);
            speaker.GetComponent<Renderer>().sharedMaterial = bodyMat;
            Object.DestroyImmediate(speaker.GetComponent<Collider>());

            var home = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            home.name = "HomeButton";
            home.transform.SetParent(phoneRoot.transform, false);
            home.transform.localPosition = new Vector3(0f, -bodyHeight * 0.5f + 0.011f, -bodyThickness * 0.5f - 0.001f);
            home.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            home.transform.localScale = new Vector3(0.012f, 0.0005f, 0.012f);
            home.GetComponent<Renderer>().sharedMaterial = bodyMat;
            Object.DestroyImmediate(home.GetComponent<Collider>());

            BuildScreen();
            phoneRoot.SetActive(false);
        }

        void BuildScreen()
        {
            var canvasGo = new GameObject("Screen", typeof(RectTransform));
            canvasGo.transform.SetParent(phoneRoot.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0.004f, -bodyThickness * 0.5f - 0.0015f);
            // 画布的可读面朝 -Z，手机屏幕也朝 -Z（对着玩家）
            canvasGo.transform.localRotation = Quaternion.identity;

            screen = canvasGo.AddComponent<Canvas>();
            screen.renderMode = RenderMode.WorldSpace;
            screen.overrideSorting = true;
            screen.sortingOrder = 40;

            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2((bodyWidth - 0.012f) / UnitToMeter, (bodyHeight - 0.026f) / UnitToMeter);
            rect.localScale = Vector3.one * UnitToMeter;

            var bg = canvasGo.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.07f, 0.09f, 1f);
            bg.raycastTarget = false;

            headerText = MakeText(canvasGo.transform, "Header", 42, new Color(0.95f, 0.78f, 0.45f), TextAnchor.UpperCenter);
            var headerRect = headerText.rectTransform;
            headerRect.anchorMin = new Vector2(0f, 0.86f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.offsetMin = new Vector2(60f, 0f);
            headerRect.offsetMax = new Vector2(-60f, -60f);

            bodyText = MakeText(canvasGo.transform, "Body", 36, new Color(0.90f, 0.90f, 0.88f), TextAnchor.UpperLeft);
            var bodyRect = bodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0.12f);
            bodyRect.anchorMax = new Vector2(1f, 0.86f);
            bodyRect.offsetMin = new Vector2(70f, 40f);
            bodyRect.offsetMax = new Vector2(-70f, -40f);

            footerText = MakeText(canvasGo.transform, "Footer", 28, new Color(0.62f, 0.66f, 0.72f), TextAnchor.LowerCenter);
            var footerRect = footerText.rectTransform;
            footerRect.anchorMin = new Vector2(0f, 0f);
            footerRect.anchorMax = new Vector2(1f, 0.12f);
            footerRect.offsetMin = new Vector2(60f, 40f);
            footerRect.offsetMax = new Vector2(-60f, 0f);
        }

        Text MakeText(Transform parent, string name, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = UiFont.Resolve(size);
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }

        static Material MakeMat(string name, Color color, float gloss)
        {
            var shader = Shader.Find("ShanhaiBamin/Gallery");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }
            var mat = new Material(shader) { name = name, color = color };
            if (mat.HasProperty("_Glossiness"))
            {
                mat.SetFloat("_Glossiness", gloss);
            }
            return mat;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            bool keyboardToggle = keyboard != null && keyboard.pKey.wasPressedThisFrame;
            bool controllerToggle = useControllerButtons && ControllerPanelInput.PhoneTogglePressed(ref phoneToggleWasDown);
            if (keyboardToggle || controllerToggle)
            {
                Toggle();
            }

            // 打开时才吃滚轮/点击/按键，避免走动时误翻页
            if (open)
            {
                HandleScroll();
                HandleClick();

                // 头显里没有滚轮和方向键：左右方向键翻页是桌面用的，
                // 头显靠手柄面键（左手 Y / 右手 B），不然拿到 VR 里这叠收藏翻不动
                bool keyboardNext = keyboard != null && keyboard.rightArrowKey.wasPressedThisFrame;
                bool keyboardPrev = keyboard != null && keyboard.leftArrowKey.wasPressedThisFrame;
                bool controllerNext = useControllerButtons
                    && ControllerPanelInput.PhoneNextPressed(ref phoneNextWasDown);
                bool controllerPrev = useControllerButtons
                    && ControllerPanelInput.PhonePrevPressed(ref phonePrevWasDown);

                if (keyboardNext || controllerNext)
                {
                    Step(1);
                }
                else if (keyboardPrev || controllerPrev)
                {
                    Step(-1);
                }
            }

            float target = open ? 1f : 0f;
            if (!Mathf.Approximately(slide, target))
            {
                slide = Mathf.MoveTowards(slide, target, Time.deltaTime / Mathf.Max(0.05f, slideSeconds));
                ApplySlide(slide);
            }

            if (open && dirty)
            {
                Refresh();
            }
        }

        public void Toggle()
        {
            // 组件躺在未激活的物体上时 Awake 不会跑（场景里两套 rig 各有一个手机），
            // 手机界面这时还不存在，直接 SetActive 会 NRE。这里兜一次。
            if (phoneRoot == null)
            {
                BuildPhone();
                ApplySlide(0f);
            }

            open = !open;
            if (open)
            {
                page = 0;
                dirty = true;
                phoneRoot.SetActive(true);
            }
            else
            {
                phoneRoot.SetActive(false);
            }
        }

        /// <summary>
        /// 翻页（+1 下一件 / -1 上一件）。方向键与分镜录制都走这里：
        /// 之前只有滚轮和鼠标点击两条路，头显里两样都没有，收藏多了就翻不动。
        /// </summary>
        public void Step(int delta)
        {
            int count = Favorites.Count;
            if (count <= 0)
            {
                dirty = true;
                return;
            }

            page = (page + delta + count) % count;
            dirty = true;
        }

        void ApplySlide(float t)
        {
            if (phoneRoot == null)
            {
                return;
            }
            phoneRoot.transform.localPosition = Vector3.Lerp(hiddenLocal, restLocal, t);
        }

        void HandleScroll()
        {
            var mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            float y = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(y) < 0.01f)
            {
                return;
            }

            int count = Favorites.Count;
            if (count <= 1)
            {
                return;
            }

            page = (page + (y > 0 ? 1 : -1) + count) % count;
            dirty = true;
        }

        void HandleClick()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
            {
                return;
            }

            var cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            // 鼠标射线打手机：手机离相机 0.4 米，点哪都算翻页
            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                return;
            }
            if (hit.collider.GetComponentInParent<PhonePanel>() != this)
            {
                return;
            }

            int count = Favorites.Count;
            if (count <= 1)
            {
                return;
            }
            page = (page + 1) % count;
            dirty = true;
        }

        void Refresh()
        {
            dirty = false;

            bool en = ShanhaiBamin.UI.LanguageDirector.NeedsEnglish;
            bool vr = XRSettings.isDeviceActive;
            var items = Favorites.Items;
            headerText.text = en ? $"Collected　{items.Count}" : $"我的收藏　{items.Count} 件";

            string emptyEn = "Nothing collected yet.\n\nLook at a name plate,\npress [G] to collect,\n[F] for details.";
            string emptyZh = "还没有收藏。\n\n看向展台前的铭牌，\n按 [G] 收藏，\n按 [F] 看详情。";
            if (items.Count == 0)
            {
                string body = en ? emptyEn : emptyZh;
                if (vr)
                {
                    body = body.Replace("[G]", en ? "[L-stick press]" : "[左摇杆按]")
                               .Replace("[F]", en ? "[Trigger]" : "[扳机]");
                }
                bodyText.text = body;
                footerText.text = vr
                    ? (en ? "X to close" : "按 X 收起")
                    : (en ? "P to close" : "按 P 收起");
                return;
            }

            page = Mathf.Clamp(page, 0, items.Count - 1);
            var info = items[page];

            var sb = new System.Text.StringBuilder();
            sb.AppendLine(info.displayName);
            sb.AppendLine($"{info.period}　·　{info.region}");
            var craft = info.BuildCraftLine();
            if (!string.IsNullOrEmpty(craft))
            {
                sb.AppendLine(craft);
            }
            sb.AppendLine();
            sb.Append(info.description);

            bodyText.text = sb.ToString();
            footerText.text = vr
                ? $"{page + 1} / {items.Count}　·　B / Y 翻页　·　X 收起"
                : $"{page + 1} / {items.Count}　·　滚轮或点击翻页　·　P 收起";
        }
    }
}
