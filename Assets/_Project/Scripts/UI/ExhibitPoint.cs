using UnityEngine;
using ShanhaiBamin.Interaction;
using ShanhaiBamin.UI;

namespace ShanhaiBamin.Exhibits
{
    /// <summary>
    /// 一个展位的总装：把"走近触发 → 出卡片 → 起声音"串起来。
    /// 20 个展台各挂一份，只改 info 与音频，逻辑共用。
    ///
    /// 重要约定：检视与摇转不能同时挂在同一件器物上。
    /// Inspectable 会把器物吸附到相机前的锚点上，HandCrank 则原地转 transform，
    /// 两者同时生效会互相覆盖姿态，表现是器物在手里乱跳。
    /// 所以每件器物只选一种：要么「拿起来看」，要么「抓住转」。
    /// </summary>
    [RequireComponent(typeof(ProximityTrigger))]
    public class ExhibitPoint : MonoBehaviour
    {
        [Header("内容")]
        [SerializeField] InspectableInfo info;

        [Header("接线")]
        [Tooltip("留空时自动在本物体或子物体里找 NameTag。介绍卡由铭牌按 F 触发，不在这里管。")]
        [SerializeField] NameTag nameTag;

        [Tooltip("留空时自动取本物体上的 AudioSource。")]
        [SerializeField] AudioSource ambientAudio;

        [Header("声音")]
        [Tooltip("走进范围后的目标音量。四五个展台同时在响会糊成一片，所以不要给太高。")]
        [SerializeField, Range(0f, 1f)] float targetVolume = 0.55f;

        [Tooltip("音量淡入淡出时长，避免走近时突然炸响。")]
        [SerializeField, Range(0.05f, 2f)] float fadeSeconds = 0.5f;

        [Header("调试")]
        [SerializeField] bool logProximity = false;

        ProximityTrigger trigger;
        float currentVolume;
        bool active;

        void Awake()
        {
            trigger = GetComponent<ProximityTrigger>();

            if (nameTag == null)
            {
                nameTag = GetComponentInChildren<NameTag>(true);
            }
            if (ambientAudio == null)
            {
                ambientAudio = GetComponent<AudioSource>();
            }

            if (ambientAudio != null)
            {
                ambientAudio.loop = true;
                ambientAudio.playOnAwake = false;
                ambientAudio.volume = 0f;
            }
        }

        void OnEnable()
        {
            trigger.ProximityChanged += OnProximityChanged;
        }

        void OnDisable()
        {
            trigger.ProximityChanged -= OnProximityChanged;
        }

        void OnProximityChanged(bool inside)
        {
            active = inside;

            if (logProximity)
            {
                Debug.Log($"[Exhibit] {(inside ? "进入" : "离开")} {(info != null ? info.displayName : name)}", this);
            }

            // 走近只浮一行名称，不弹介绍卡。介绍卡由铭牌「按 F」触发，
            // 一进范围就弹满屏会把人挡在器物外面（教程 A6 / A7 就是分成两步的）。
            if (nameTag != null)
            {
                if (inside && info != null)
                {
                    var meta = info.isReplica
                        ? info.period + "\u3000·\u3000" + info.region + "\u3000·\u3000复制件"
                        : info.period + "\u3000·\u3000" + info.region;
                    nameTag.Show(info.displayName, meta);
                }
                else
                {
                    nameTag.Hide();
                }
            }

            if (inside && ambientAudio != null && !ambientAudio.isPlaying)
            {
                ambientAudio.Play();
            }
        }

        void Update()
        {
            if (ambientAudio == null)
            {
                return;
            }

            float target = active ? targetVolume : 0f;
            if (Mathf.Approximately(currentVolume, target))
            {
                return;
            }

            currentVolume = Mathf.MoveTowards(currentVolume, target, Time.deltaTime / Mathf.Max(0.05f, fadeSeconds));
            ambientAudio.volume = currentVolume;

            // 声音完全淡出后停掉，省一点解码开销（Quest 上 20 路同时播是很贵的）
            if (!active && currentVolume <= 0.001f && ambientAudio.isPlaying)
            {
                ambientAudio.Stop();
            }
        }
    }
}
