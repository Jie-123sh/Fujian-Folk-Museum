using System;
using UnityEngine;

namespace ShanhaiBamin.Interaction
{
    /// <summary>
    /// 接近检测：玩家走进展台一定半径就触发，走出去就停。
    ///
    /// 不用 OnTriggerEnter 的原因和 GalleryZone 一样——XR Origin 的 CharacterController
    /// 不会触发物理回调，得额外挂 Rigidbody 才生效，配置麻烦且容易漏。
    /// 距离判定每帧算一次，20 个展台的开销可以忽略。
    ///
    /// 声音的淡入淡出交给调用的地方做，这里只报"进/出"两件事，
    /// 避免把音频策略写死在这个组件里。
    /// </summary>
    public class ProximityTrigger : MonoBehaviour
    {
        [Header("范围")]
        [Tooltip("以本物体为球心的触发半径（米）。展台 1.5 米大约是一步半的距离。")]
        [SerializeField, Range(0.3f, 6f)] float radius = 1.5f;

        [Tooltip("留空时自动用 Camera.main（VR 里就是头显的位置）。")]
        [SerializeField] Transform player;

        [Header("调试")]
        [SerializeField] bool drawGizmo = true;

        /// <summary>true = 走进范围，false = 离开。</summary>
        public event Action<bool> ProximityChanged;

        public bool IsInside { get; private set; }
        public float Radius => radius;

        void Start()
        {
            ResolvePlayer();
        }

        void Update()
        {
            if (player == null)
            {
                // 不能只在 Start 找一次。头显相机要等 XR 子系统起来才启用，
                // 那时 Camera.main 还是 null；之后它才变出来。
                // 每半秒补找一次，二十个展台的开销可以忽略。
                retryTimer += Time.deltaTime;
                if (retryTimer < 0.5f)
                {
                    return;
                }
                retryTimer = 0f;
                if (!ResolvePlayer())
                {
                    return;
                }
            }

            bool inside = (player.position - transform.position).sqrMagnitude <= radius * radius;
            if (inside == IsInside)
            {
                return;
            }

            IsInside = inside;
            ProximityChanged?.Invoke(inside);
        }

        float retryTimer;

        bool ResolvePlayer()
        {
            if (player != null)
            {
                return true;
            }
            var cam = Camera.main;
            if (cam == null)
            {
                return false;
            }
            player = cam.transform;
            return true;
        }

        void OnDrawGizmosSelected()
        {
            if (!drawGizmo)
            {
                return;
            }
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
