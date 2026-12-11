using UnityEngine;

namespace ShanhaiBamin.Environment
{
    /// <summary>
    /// 一个展厅的可视范围定义。挂在每个厅的根节点上，用 BoxCollider 的包围盒
    /// 表示"这块地面属于几号厅"。
    ///
    /// 设计上故意不做触发器：OnTriggerEnter 需要玩家身上有 Rigidbody，
    /// XR Origin 默认的 CharacterController 不会触发它，容易调半天不生效。
    /// 用包围盒 + 每帧坐标判定，没有配置门槛。
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class GalleryZone : MonoBehaviour
    {
        [Tooltip("0 门厅 / 1 山厅 / 2 茶厅 / 3 厝厅 / 4 海厅。必须与 LightingProfile 的顺序一致。")]
        [SerializeField, Range(0, 4)] int zoneIndex;

        [Tooltip("留空时自动取本物体的 BoxCollider。")]
        [SerializeField] BoxCollider volume;

        [Tooltip("本厅的反射探针。换厅完成时刷一次，让器物反射的光跟当前厅一致。")]
        [SerializeField] ReflectionProbe probe;

        public int ZoneIndex => zoneIndex;

        void Reset()
        {
            volume = GetComponent<BoxCollider>();
            var box = GetComponent<BoxCollider>();
            if (box != null)
            {
                box.isTrigger = true;
            }
        }

        void Awake()
        {
            if (volume == null)
            {
                volume = GetComponent<BoxCollider>();
            }
            if (probe == null)
            {
                probe = GetComponentInChildren<ReflectionProbe>(true);
            }
        }

        /// <summary>
        /// 重渲本厅的反射贴图。探针设成 ViaScripting，不会自己刷新，
        /// 只在玩家真正站进这个厅时渲一次——五个厅全部实时刷新的话，
        /// 每帧要多画三十个面（5 探针 × 6 面），Quest 上撑不住。
        /// </summary>
        public void RefreshReflection()
        {
            if (probe != null && probe.isActiveAndEnabled)
            {
                probe.RenderProbe();
            }
        }

        public bool Contains(Vector3 worldPosition)
        {
            if (volume == null)
            {
                return false;
            }
            return volume.bounds.Contains(worldPosition);
        }

        void OnDrawGizmos()
        {
            if (volume == null)
            {
                volume = GetComponent<BoxCollider>();
            }
            if (volume == null)
            {
                return;
            }

            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.25f);
            Gizmos.DrawCube(volume.bounds.center, volume.bounds.size);
        }
    }
}
