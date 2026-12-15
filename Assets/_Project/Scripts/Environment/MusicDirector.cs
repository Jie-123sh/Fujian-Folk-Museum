using UnityEngine;
using UnityEngine.InputSystem;

namespace ShanhaiBamin.Environment
{
    /// <summary>
    /// 全馆配乐总控：一条床垫式 BGM 从进门放到出门，换厅**不打断、不重头**。
    ///
    /// 为什么不做「一厅一曲」：观众在门洞之间来回走，一曲一换就会在两厅交界处
    /// 反复横跳——刚淡进来又淡出去，听起来像卡带。展厅 BGM 的作用是压住空间感，
    /// 不是提示「你换房间了」，所以这里只维护一条连续音轨，换厅靠环境声与灯光交代。
    ///
    /// 换曲是观众自己的一次动作（桌面 1/2/3，或门厅配乐牌），不是被动触发的：
    /// 两个 AudioSource 交替，1.4 s 等功率交叉淡化，切的时候不会有一声空。
    /// 曲目都在 150 s 左右，首尾做过交叉缝合，loop 起来接缝听不出来。
    /// </summary>
    [DisallowMultipleComponent]
    public class MusicDirector : MonoBehaviour
    {
        [Header("曲目")]
        [Tooltip("按顺序对应桌面键盘 1 / 2 / 3。构建期由 SceneBuilder 填。")]
        [SerializeField] AudioClip[] tracks;

        [Tooltip("开场放的曲目下标。")]
        [SerializeField] int startIndex;

        [Header("音量")]
        [Tooltip("参考值 0.18：空馆里只有它一层连续声音，0.3 会显得压场，0.18 刚好托住空间。")]
        [SerializeField] float volume = 0.18f;

        [Header("切换")]
        [Tooltip("交叉淡化时长。短于 0.8 s 会听出一声窗纸被撕的抽气，长于 2 s 又像两台音源抢麦。")]
        [SerializeField] float fadeSeconds = 1.4f;

        [Header("按键")]
        [SerializeField] KeyCode muteKey = KeyCode.M;

        static MusicDirector instance;

        AudioSource[] sources = new AudioSource[2];
        int active;          // 当前出声的那一路
        int index;           // 当前曲目下标
        float fade = 1f;     // 1 = 淡化完成
        float outFrom;       // 换曲时旧音轨的起始音量
        bool muted;

        public static MusicDirector Instance => instance;

        public int TrackCount => tracks != null ? tracks.Length : 0;

        public int CurrentIndex => index;

        public bool IsMuted => muted;

        public string CurrentTrackName =>
            tracks != null && index >= 0 && index < tracks.Length && tracks[index] != null
                ? tracks[index].name
                : "—";

        void Awake()
        {
            instance = this;

            for (int i = 0; i < sources.Length; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = true;
                // 全 2D：配乐不随位置衰减。做成 3D 的话观众在厅角听不见，
                // 走两步又突然变响，比不放还出戏。
                src.spatialBlend = 0f;
                src.volume = 0f;
                src.priority = 64;
                sources[i] = src;
            }

            if (TrackCount == 0)
            {
                Debug.LogWarning("[MusicDirector] 没有配乐，静默运行");
                return;
            }

            index = Mathf.Clamp(startIndex, 0, TrackCount - 1);
            var clip = tracks[index];
            if (clip == null)
            {
                Debug.LogWarning($"[MusicDirector] 第 {index} 首是空的，静默运行");
                return;
            }

            sources[active].clip = clip;
            sources[active].volume = volume;
            sources[active].Play();
            fade = 1f;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) SelectTrack(0);
                else if (keyboard.digit2Key.wasPressedThisFrame) SelectTrack(1);
                else if (keyboard.digit3Key.wasPressedThisFrame) SelectTrack(2);
                else if (muteKey == KeyCode.M && keyboard.mKey.wasPressedThisFrame) ToggleMute();
            }

            if (fade >= 1f)
            {
                return;
            }

            fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / Mathf.Max(0.1f, fadeSeconds));

            // 等功率而不是线性：两条音轨同时存在的那一秒，线性相加会在中点鼓一个包，
            // 换曲时听起来像整体音量顶了一下。开方 / 平方正好互补。
            float t = fade;
            sources[active].volume = volume * Mathf.Sqrt(t);
            sources[1 - active].volume = volume * outFrom * Mathf.Pow(1f - t, 2f);

            if (fade >= 1f)
            {
                sources[1 - active].Stop();
                sources[1 - active].volume = 0f;
            }
        }

        /// <summary>换到第 index 首。已经在放同一首时什么也不做，避免自己和自己交叉淡化。</summary>
        public void SelectTrack(int target)
        {
            if (tracks == null || tracks.Length == 0)
            {
                return;
            }

            target = Mathf.Clamp(target, 0, tracks.Length - 1);
            if (target == index && sources[active].isPlaying)
            {
                return;
            }

            var clip = tracks[target];
            if (clip == null)
            {
                Debug.LogWarning($"[MusicDirector] 第 {target} 首是空的，忽略");
                return;
            }

            outFrom = volume > 0.001f ? sources[active].volume / volume : 0f;
            active = 1 - active;
            index = target;

            sources[active].clip = clip;
            sources[active].volume = 0f;
            sources[active].Play();
            fade = 0f;
        }

        /// <summary>顺序下一首，到末尾回到第一首。</summary>
        public void NextTrack()
        {
            if (TrackCount == 0)
            {
                return;
            }

            SelectTrack((index + 1) % TrackCount);
        }

        public void ToggleMute()
        {
            muted = !muted;
            if (muted)
            {
                sources[active].volume = 0f;
            }
            else if (fade >= 1f)
            {
                sources[active].volume = volume;
            }
        }

        /// <summary>调试与自动录制用：不放声音也不留实例，下一帧重建。</summary>
        void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
    }
}