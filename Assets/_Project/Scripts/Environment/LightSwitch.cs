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
        [SerializeField] float fadeSeconds = 0.55f;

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
            Set(!isOn);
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
                controlled[i].intensity = on ? baseline[i] : 0f;
                controlled[i].enabled = on ? true : controlled[i].intensity > 0.001f;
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
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / fadeSeconds);
                k = k * k * (3f - 2f * k);   // smoothstep，起止都不生硬

                for (int i = 0; i < controlled.Length; i++)
                {
                    if (controlled[i] == null)
                    {
                        continue;
                    }
                    float to = baseline[i] * target;
                    controlled[i].intensity = Mathf.Lerp(from[i], to, k);

                    // 全灭时把灯关掉，省掉渲染里的灯位计算
                    if (target <= 0f && k >= 1f)
                    {
                        controlled[i].enabled = false;
                    }
                    else
                    {
                        controlled[i].enabled = true;
                    }
                }
                yield return null;
            }

            fade = null;
        }
    }
}
