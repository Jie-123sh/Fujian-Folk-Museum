using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace ShanhaiBamin.Shop
{
    /// <summary>
    /// 一件可售的文创。价格与名称挂在组件上，结算台只认这两个字段，
    /// 不读 UI 文本——文案改了价钱不会跟着错。
    ///
    /// 抓起来松手后，如果没落进篮子，它会自己飘回货架原位。为什么不做重力：
    /// 商品全是基本几何体拼的小件，开重力会滚到货架后面、掉进墙缝，
    /// 观众拿完东西架上就空一格，演示时补不回来。原位回弹等于永远有货。
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class ShopItem : MonoBehaviour
    {
        [Tooltip("商品名，显示在篮子清单与结算台上。")]
        public string displayName = "文创";

        [Tooltip("英文名。结算面板的清单在英文态用它。")]
        public string displayNameEn = "";

        [Tooltip("单价（元）。全部商品都用整数价，结算不出现小数。")]
        public float price = 10f;

        [Tooltip("货架原位。松手没进篮子就退回这里。")]
        public Transform home;

        /// <summary>已进篮子：此时不再响应抓取，避免在篮子里被拽出来。</summary>
        public bool Collected { get; set; }

        XRGrabInteractable grab;
        Collider[] colliders;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            colliders = GetComponentsInChildren<Collider>(true);
            if (grab != null)
            {
                grab.selectExited.AddListener(OnReleased);
            }
        }

        void OnDestroy()
        {
            if (grab != null)
            {
                grab.selectExited.RemoveListener(OnReleased);
            }
        }

        void OnReleased(SelectExitEventArgs args)
        {
            if (Collected)
            {
                return;
            }
            StartCoroutine(GoHome());
        }

        IEnumerator GoHome()
        {
            // 松手后先等一帧再看：落进篮子的判定发生在篮子的 Update 里，
            // 这一帧还没跑到，立刻回弹会把刚放进去的东西又拽回货架。
            yield return null;
            if (Collected || home == null)
            {
                yield break;
            }

            SetGrabbable(false);
            Vector3 from = transform.position;
            Quaternion rotFrom = transform.rotation;
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float k = t / 0.35f;
                transform.position = Vector3.Lerp(from, home.position, k);
                transform.rotation = Quaternion.Slerp(rotFrom, home.rotation, k);
                yield return null;
            }
            transform.position = home.position;
            transform.rotation = home.rotation;
            SetGrabbable(true);
        }

        /// <summary>进篮子后锁住抓取：篮子里再被拽出来，件数与总价就会和实际不符。</summary>
        public void SetGrabbable(bool value)
        {
            // 懒取一次：批处理与编辑器里 Awake 不跑，只靠 Awake 赋值的字段是 null，
            // 这时调用会抛空引用，而这个方法恰恰是「放进篮子」的必经之路。
            if (grab == null)
            {
                grab = GetComponent<XRGrabInteractable>();
            }
            if (colliders == null)
            {
                colliders = GetComponentsInChildren<Collider>(true);
            }

            if (grab != null)
            {
                grab.enabled = value;
            }
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                {
                    colliders[i].enabled = value;
                }
            }
        }

        /// <summary>被收进篮子：贴到篮子给的落位上。</summary>
        public void PlaceInBasket(Transform slot)
        {
            Collected = true;
            SetGrabbable(false);
            transform.SetParent(slot, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        /// <summary>回到货架：结算后归位，等于货架补了一件。</summary>
        public void ReturnHome()
        {
            Collected = false;
            transform.SetParent(home, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            SetGrabbable(true);
        }
    }
}
