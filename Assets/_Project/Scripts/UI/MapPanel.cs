using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShanhaiBamin.UI
{
    /// <summary>
    /// 俯视地图：按 M 在视野正前方展开一张平面图，五个展厅按真实相对位置画出来，
    /// 玩家所在位置用一个闪烁的红点标出来。
    ///
    /// 地图坐标直接用展厅的世界坐标线性映射，不做独立的手绘平面图：
    /// 将来改厅的尺寸或位置，地图自动跟着变，不会出现"图上是长廊、实际是方厅"。
    ///
    /// 红点闪烁而不是常亮：展厅背景是米色，纯红点在浅底上不显眼；
    /// 一明一暗的节奏比加粗更抓眼睛，也不会挡住底下的厅名。
    /// </summary>
    public class MapPanel : MonoBehaviour
    {
        [Header("位置")]
        [SerializeField] Vector3 localPosition = new Vector3(0f, -0.03f, 0.46f);
        [SerializeField] Vector3 localEuler = new Vector3(0f, 0f, 0f);

        [Header("尺寸（米）")]
        [SerializeField] float mapWidth = 0.20f;
        [SerializeField] float mapHeight = 0.30f;

        [Header("世界范围（与 SceneBuilder 的坐标表一致）")]
        [SerializeField] float worldMinX = -10f;
        [SerializeField] float worldMaxX = 10f;
        [SerializeField] float worldMinZ = -5f;
        [SerializeField] float worldMaxZ = 79f;

        [Header("红点")]
        [SerializeField] float blinkHz = 1.6f;
        [SerializeField] Color dotColor = new Color(0.95f, 0.15f, 0.12f, 1f);

        // 1 单位 = 0.1 毫米，和手机面板一致（毫米单位下字号只能取个位，会糊）
        const float UnitToMeter = 0.0001f;

        // 五个厅：名字、中心 z、宽、深（与 SceneBuilder.Rooms 对齐）
        static readonly string[] HallNames = { "门厅", "山厅", "茶厅", "厝厅", "海厅" };
        static readonly float[] HallZ = { 0f, 15f, 34f, 53f, 71f };
        static readonly float[] HallW = { 12f, 12f, 9f, 16f, 20f };
        static readonly float[] HallD = { 10f, 12f, 18f, 12f, 16f };

        Canvas canvas;
        CanvasGroup group;
        RectTransform dot;
        Image dotImage;
        Image[] hallImages;
        bool open;
        float alpha;

        void Awake()
        {
            Build();
            group.alpha = 0f;
            canvas.gameObject.SetActive(false);
        }

        void Build()
        {
            var root = new GameObject("MapCanvas", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            root.transform.localPosition = localPosition;
            root.transform.localRotation = Quaternion.Euler(localEuler);

            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 45;

            group = root.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(mapWidth / UnitToMeter, mapHeight / UnitToMeter);
            rect.localScale = Vector3.one * UnitToMeter;

            // 底板
            var bg = root.AddComponent<Image>();
            bg.color = new Color(0.93f, 0.89f, 0.79f, 0.97f);
            bg.raycastTarget = false;

            // 标题
            var title = MakeText(root.transform, "Title", 96, new Color(0.24f, 0.18f, 0.12f), TextAnchor.UpperCenter);
            title.text = "山海八闽　导览图";
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.88f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(40f, 0f);
            titleRect.offsetMax = new Vector2(-40f, -40f);

            // 展厅色块
            hallImages = new Image[HallNames.Length];
            for (int i = 0; i < HallNames.Length; i++)
            {
                var hall = new GameObject($"Hall_{i}", typeof(RectTransform));
                hall.transform.SetParent(root.transform, false);

                var img = hall.AddComponent<Image>();
                img.color = new Color(0.80f, 0.74f, 0.62f, 1f);
                img.raycastTarget = false;
                hallImages[i] = img;

                var hr = hall.GetComponent<RectTransform>();
                hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0.5f);
                hr.pivot = new Vector2(0.5f, 0.5f);
                hr.sizeDelta = new Vector2(HallW[i] / (worldMaxX - worldMinX) * (mapWidth / UnitToMeter) * 0.62f,
                                           HallD[i] / (worldMaxZ - worldMinZ) * (mapHeight / UnitToMeter) * 0.72f);
                hr.anchoredPosition = MapPos(0f, HallZ[i]);

                var label = MakeText(hall.transform, "Name", 72, new Color(0.26f, 0.20f, 0.13f), TextAnchor.MiddleCenter);
                label.text = HallNames[i];
                var lr = label.rectTransform;
                lr.anchorMin = Vector2.zero;
                lr.anchorMax = Vector2.one;
                lr.offsetMin = Vector2.zero;
                lr.offsetMax = Vector2.zero;
            }

            // 红点
            var dotGo = new GameObject("PlayerDot", typeof(RectTransform));
            dotGo.transform.SetParent(root.transform, false);
            dotImage = dotGo.AddComponent<Image>();
            dotImage.color = dotColor;
            dotImage.raycastTarget = false;
            dot = dotGo.GetComponent<RectTransform>();
            dot.anchorMin = dot.anchorMax = new Vector2(0.5f, 0.5f);
            dot.sizeDelta = new Vector2(150f, 150f);

            // 底部提示
            var hint = MakeText(root.transform, "Hint", 44, new Color(0.36f, 0.30f, 0.22f), TextAnchor.LowerCenter);
            hint.text = "红点为当前位置　·　按 M 收起";
            var hintRect = hint.rectTransform;
            hintRect.anchorMin = new Vector2(0f, 0.005f);
            hintRect.anchorMax = new Vector2(1f, 0.075f);
            hintRect.offsetMin = new Vector2(40f, 20f);
            hintRect.offsetMax = new Vector2(-40f, 0f);
        }

        /// <summary>把世界坐标 (x, z) 映射到地图画布上的局部坐标。</summary>
        Vector2 MapPos(float worldX, float worldZ)
        {
            float u = Mathf.InverseLerp(worldMinX, worldMaxX, worldX);
            float v = Mathf.InverseLerp(worldMinZ, worldMaxZ, worldZ);
            float w = mapWidth / UnitToMeter;
            float h = mapHeight / UnitToMeter;
            // 四周留 8% 边距，图和底板不贴边
            float pad = 0.08f;
            return new Vector2((u - 0.5f) * w * (1f - pad * 2f), (v - 0.5f) * h * (1f - pad * 2f));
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

        public void Toggle()
        {
            open = !open;
            if (open)
            {
                canvas.gameObject.SetActive(true);
            }
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
            {
                Toggle();
            }

            float target = open ? 1f : 0f;
            if (!Mathf.Approximately(alpha, target))
            {
                alpha = Mathf.MoveTowards(alpha, target, Time.deltaTime / 0.18f);
                group.alpha = alpha;
                if (!open && alpha <= 0.001f)
                {
                    canvas.gameObject.SetActive(false);
                }
            }

            if (!open)
            {
                return;
            }

            var cam = Camera.main;
            if (cam != null)
            {
                var p = cam.transform.position;
                dot.anchoredPosition = MapPos(p.x, p.z);
            }

            // 闪烁：0.35~1 之间呼吸
            float blink = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * blinkHz));
            var c = dotColor;
            c.a = blink;
            dotImage.color = c;

            // 当前所在厅高亮
            if (cam != null)
            {
                int zone = CurrentHall(cam.transform.position.z);
                for (int i = 0; i < hallImages.Length; i++)
                {
                    hallImages[i].color = i == zone
                        ? new Color(0.86f, 0.66f, 0.40f, 1f)
                        : new Color(0.80f, 0.74f, 0.62f, 1f);
                }
            }
        }

        static int CurrentHall(float z)
        {
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < HallZ.Length; i++)
            {
                float d = Mathf.Abs(z - HallZ[i]);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }
    }
}
