using UnityEngine;

namespace SunkenArchive.Environment
{
    /// <summary>
    /// 一块半透明平面，高度跟着 _Wetness 走。挂在任意一个 10×10 的 Plane 上即可。
    ///
    /// 只改 y 坐标和透明度，不碰 shader —— 水面用普通透明材质，
    /// 因为湿度 shader 是给实体展品用的，水面自己不需要"被弄湿"。
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class WaterPlane : MonoBehaviour
    {
        [Tooltip("水面材质的颜色属性名，标准材质是 _Color。")]
        [SerializeField] string colorProperty = "_Color";

        MeshRenderer rend;
        Material inst;
        int colorId;
        float baseX, baseZ;

        void Awake()
        {
            rend = GetComponent<MeshRenderer>();
            // .material 会自动给这个 renderer 生成独立实例，不会污染别的物体
            inst = rend.material;
            colorId = Shader.PropertyToID(colorProperty);
            baseX = transform.position.x;
            baseZ = transform.position.z;
        }

        void OnEnable()
        {
            if (EnvironmentStateController.Instance != null)
            {
                EnvironmentStateController.Instance.WetnessChanged += OnWetnessChanged;
                OnWetnessChanged(EnvironmentStateController.Instance.Wetness);
            }
        }

        void OnDisable()
        {
            if (EnvironmentStateController.Instance != null)
            {
                EnvironmentStateController.Instance.WetnessChanged -= OnWetnessChanged;
            }
        }

        void OnWetnessChanged(float wetness)
        {
            var ctrl = EnvironmentStateController.Instance;
            if (ctrl == null || ctrl.Profile == null)
            {
                return;
            }

            var stage = ctrl.Profile.Sample(wetness);

            // 高度：水面整体升降
            transform.position = new Vector3(baseX, stage.waterHeight, baseZ);

            // 透明度：湿度越低水面越淡，到出水档干脆隐藏
            if (inst != null && inst.HasProperty(colorId))
            {
                var c = inst.GetColor(colorId);
                c.a = stage.waterAlpha;
                inst.SetColor(colorId, c);
            }

            bool visible = stage.waterAlpha > 0.01f;
            if (rend.enabled != visible)
            {
                rend.enabled = visible;
            }
        }
    }
}
