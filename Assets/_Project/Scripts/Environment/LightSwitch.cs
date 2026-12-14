using System.Collections;
using UnityEngine;

namespace ShanhaiBamin.Environment
{
    /// <summary>
    /// 门口的灯光总开关：受控灯具一起亮/灭，拨杆跟着转。
    ///
    /// 为什么不在 Toggle 里直接把 intensity 置 0：
    /// 灯是"啪"一下全灭还是缓缓暗下去，观感差很多；这里用 0.55 秒的淡出，
    /// 也顺便让展厅里二十盏灯具（含柜内补光）同时变化时不那么刺眼。
    ///
    /// 受控灯列表在构建期由 SceneBuilder 填好（顶部灯具 + 各厅展位射灯），
    /// 运行时玩家用准星看着开关按 F 触发。
    /// </summary>
    public class LightSwitch : MonoBehaviour
    {
        [Header("受控灯具")]
        public Light[] controlled = new Light[0];

        [Tooltip("是否把灯光初始强度记下来作为「开」的亮度。关灯后回到这个值。")]
        public bool rememberInitialIntensity = true;

        [Header("拨杆")]
        [Tooltip("可选的拨杆。开关触发时绕本地 X 轴翻转。")]
        public Transform lever;

        [SerializeField] float leverOnAngle = -28f;
        [SerializeField] float leverOffAngle = 28f;

        [Header("过渡")]
        [SerializeField] float fadeSeconds = 0.35f;

        [Tooltip("关灯后每盏灯保留的一点点亮度（占初始强度的比例）。全关到底会剩一片纯黑，" +
                 "观感上像程序卡死；留 4% 的余光，既看得出灯确实关了，也还看得见路。")]
        [SerializeField, Range(0f, 0.15f)] float keepLit = 0.04f;

        [Header("状态")]
        [SerializeField] bool isOn = true;

        float[] baseline;
        Coroutine fade;

        public bool IsOn => isOn;

        void Awake()
        {
            CaptureBaseline();
            ApplyImmediate(isOn);
        }

        void CaptureBaseline()
        {
            if (baseline != null && baseline.Length == controlled.Length)
            {
                return;
            }

            baseline = new float[controlled.Length];
            for (int i = 0; i < controlled.Length; i++)
            {
                baseline[i] = controlled[i] != null ? controlled[i].intensity : 0f;
            }
        }

        /// <summary>接在 GazeInteractable 的 onActivate 上。</summary>
        public void Toggle()
        {
            // 12/14 实机：按一下开关整个画面卡住。先把耗时打出来，
            // 下次卡的时候能分清是这一次调用慢、还是后续每帧都慢。
            float t0 = Time.realtimeSinceStartup;
            int lamps = 0;
            for (int i = 0; i < controlled.Length; i++)
            {
                if (controlled[i] != null)
                {
                    lamps++;
                }
            }

            Set(!isOn);
            float ms = (Time.realtimeSinceStartup - t0) * 1000f;
            Debug.Log($"[LightSwitch] {(isOn ? "开" : "关")}灯 · {lamps} 盏 · 调用耗时 {ms:F1} ms");
        }

        public void Set(bool value)
        {
            isOn = value;
            if (lever != null)
            {
                lever.localRotation = Quaternion.Euler(0f, 0f, isOn ? leverOnAngle : leverOffAngle);
            }

            if (fade != null)
            {
                StopCoroutine(fade);
            }
            fade = StartCoroutine(FadeTo(isOn ? 1f : 0f));
        }

        void ApplyImmediate(bool on)
        {
            CaptureBaseline();
            for (int i = 0; i < controlled.Length; i++)
            {
                if (controlled[i] == null)
                {
                    continue;
                }

                // 12/14：不再把灯具 enabled 置 false。灯一灭，渲染器要从"逐像素光照"
                // 退回"逐顶点光照"，编辑器里首次切换得现场编译变体，按一下要顿好几秒。
                // 只把强度压到 keepLit 的余光，灯位不变，渲染路径也不变。
                controlled[i].intensity = on ? baseline[i] : baseline[i] * keepLit;
                controlled[i].enabled = true;
            }
        }

        IEnumerator FadeTo(float target)
        {
            CaptureBaseline();

            float[] from = new float[controlled.Length];
            for (int i = 0; i < controlled.Length; i++)
            {
                from[i] = controlled[i] != null ? controlled[i].intensity : 0f;
            }

            float t = 0f;
            while (t < fadeSeconds)
            {
                t += Mathf.Max(Time.deltaTime, 1e-4f);   // 暂停时 deltaTime 为 0，别原地空转
                float k = Mathf.Clamp01(t / fadeSeconds);
                k = k * k * (3f - 2f * k);   // smoothstep，起止都不生硬

                for (int i = 0; i < controlled.Length; i++)
                {
                    if (controlled[i] == null)
                    {
                        continue;
                    }
                    float to = Mathf.Lerp(baseline[i] * keepLit, baseline[i], target);
                    controlled[i].intensity = Mathf.Lerp(from[i], to, k);
                }
                yield return null;
            }

            fade = null;
        }
    }
}
