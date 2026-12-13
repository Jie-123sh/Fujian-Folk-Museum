using UnityEngine;
using UnityEngine.InputSystem;

namespace ShanhaiBamin.Environment
{
    /// <summary>
    /// 全院氛围切换：按 N 在「日 / 夜」之间切。
    ///
    /// 为什么不自己写 RenderSettings：
    /// LightingDirector 是全院唯一允许改 RenderSettings 的脚本（它按厅做插值），
    /// 这里再写一份就会出现两套值互相覆盖，表现为换厅时灯光"跳"一下。
    /// 所以只改它的静态倍率，然后让它自己重算一次。
    ///
    /// 夜间同时把顶部吊灯调暗——白天灯只是补光，夜里要压过环境光才有夜馆的感觉。
    /// 灯闸关掉时（LightSwitch 把 intensity 置 0）这里不会把它们又点亮：
    /// 基准值在 Awake 记，乘以倍率还是 0。
    /// </summary>
    public class AmbienceSwitcher : MonoBehaviour
    {
        [Header("倍率")]
        [Tooltip("白天：环境光与雾的倍率。")]
        [SerializeField] float dayScale = 1f;

        [Tooltip("夜间：0.35 左右，环境光压到三成，雾变浓偏蓝。")]
        [SerializeField] float nightScale = 0.22f;

        [Header("吊灯")]
        [Tooltip("受日夜影响的吊灯。留空则自动从场景里找 CeilingLamps 下的灯。")]
        [SerializeField] Light[] lamps;

        [SerializeField] float dayLampScale = 1f;
        [SerializeField] float nightLampScale = 0.55f;

        [Header("过渡")]
        [SerializeField] float fadeSeconds = 0.8f;

        [Header("按键")]
        [SerializeField] KeyCode toggleKey = KeyCode.N;

        bool isNight;
        float currentScale;
        float targetScale;
        float currentLampScale;
        float targetLampScale;
        float[] lampBaseline;

        public bool IsNight => isNight;

        void Awake()
        {
            if (lamps == null || lamps.Length == 0)
            {
                var root = GameObject.Find("CeilingLamps");
                if (root != null)
                {
                    lamps = root.GetComponentsInChildren<Light>(true);
                }
            }

            lampBaseline = new float[lamps != null ? lamps.Length : 0];
            for (int i = 0; i < lampBaseline.Length; i++)
            {
                lampBaseline[i] = lamps[i] != null ? lamps[i].intensity : 0f;
            }

            currentScale = LightingDirector.AmbienceScale;
            targetScale = currentScale;
            currentLampScale = 1f;
            targetLampScale = 1f;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (toggleKey == KeyCode.N && keyboard.nKey.wasPressedThisFrame) Toggle();
                else if (toggleKey == KeyCode.L && keyboard.lKey.wasPressedThisFrame) Toggle();
            }

            if (Mathf.Abs(currentScale - targetScale) < 0.001f &&
                Mathf.Abs(currentLampScale - targetLampScale) < 0.001f)
            {
                return;
            }

            float step = Time.deltaTime / Mathf.Max(0.05f, fadeSeconds);
            currentScale = Mathf.MoveTowards(currentScale, targetScale, step * 0.65f);
            currentLampScale = Mathf.MoveTowards(currentLampScale, targetLampScale, step);
            ApplyScales();
        }

        public void Toggle()
        {
            isNight = !isNight;
            targetScale = isNight ? nightScale : dayScale;
            targetLampScale = isNight ? nightLampScale : dayLampScale;
        }

        void ApplyScales()
        {
            LightingDirector.AmbienceScale = currentScale;

            var director = LightingDirector.Instance;
            if (director != null)
            {
                director.RefreshAmbience();
            }

            for (int i = 0; i < lampBaseline.Length; i++)
            {
                var lamp = lamps[i];
                if (lamp == null)
                {
                    continue;
                }

                // 灯闸关掉时基准是 0，乘完仍是 0，不会被日夜逻辑重新点亮
                lamp.intensity = lampBaseline[i] * currentLampScale;
            }
        }
    }
}
