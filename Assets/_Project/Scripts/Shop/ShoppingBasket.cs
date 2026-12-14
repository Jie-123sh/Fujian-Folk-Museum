using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShanhaiBamin.Shop
{
    /// <summary>
    /// 购物篮。判定不用物理触发器，改成低频的距离扫描：
    /// 商品是运动学刚体（kinematic），两个运动学物体之间是否触发 OnTriggerEnter
    /// 依赖引擎的接触对设置，换平台/换物理后端就可能静默不触发；
    /// 距离判定只看坐标，头显与桌面结果一致，也方便自检直接调。
    ///
    /// 篮子固定摆在柜台边而不是让观众拎着走：拎着的篮子里的商品要跟着动，
    /// 运动学刚体的父子变换一抖，商品会互相穿插。演示时最容易变成"看起来坏了"。
    /// </summary>
    public class ShoppingBasket : MonoBehaviour
    {
        [Header("篮子")]
        [Tooltip("篮口中心。距此 0.42 m 内的商品算进篮。")]
        [SerializeField] Transform mouth;

        [SerializeField] float reach = 0.42f;

        [Tooltip("篮内落位点，商品按顺序排开。")]
        [SerializeField] Transform[] slots;

        [Header("扫描")]
        [Tooltip("间隔越短越跟手，0.12 s 肉眼无感，且不用每帧遍历。")]
        [SerializeField] float scanInterval = 0.12f;

        readonly List<ShopItem> items = new List<ShopItem>();
        readonly List<ShopItem> candidates = new List<ShopItem>();

        float timer;
        bool seeded;

        /// <summary>篮内商品变化（进篮 / 结算清空）时广播，面板据此刷新。</summary>
        public event Action Changed;

        public IReadOnlyList<ShopItem> Items => items;

        public int Count => items.Count;

        public float Total
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < items.Count; i++)
                {
                    sum += items[i].price;
                }
                return sum;
            }
        }

        /// <summary>构建脚本把货架上的商品登记进来，篮子自己去捡。</summary>
        public void Register(ShopItem item)
        {
            if (item != null && !candidates.Contains(item))
            {
                candidates.Add(item);
            }
        }

        /// <summary>
        /// 演示驱动用：直接把一件商品收进篮子。
        ///
        /// 走的是同一个 Collect，不是另写一份——所以清单、件数、总价、格子排布
        /// 都和玩家真的放进去时一模一样。
        ///
        /// 不能用 ShopItem.PlaceInBasket 代替：那个只把 Collected 置 true 并把物体挪过去，
        /// 并不往 items 里加，而 ScanNow 又会跳过已 Collected 的件。
        /// 结果就是商品看着在篮子里、件数一直是 0、结算价一直是 ¥0。
        /// </summary>
        public bool CollectForDemo(ShopItem item)
        {
            if (item == null || item.Collected)
            {
                return false;
            }

            Collect(item);
            return true;
        }

        void Awake()
        {
            Seed();
        }

        /// <summary>
        /// 货架上的商品由这里统一登记：构建脚本只负责摆，不维护一张跨场景的名单。
        /// 名单是运行时数据，写进 SerializedField 会在重建场景后指向旧对象（引用的实例早被销毁）。
        ///
        /// 除了 Awake 还要在首次扫描时补一次：批处理与自检不跑 Awake，
        /// 只在 Awake 登记的话，自检看到的是空名单，判定「没被收进篮子」 —— 那是假阴性。
        /// </summary>
        void Seed()
        {
            foreach (var item in FindObjectsOfType<ShopItem>(true))
            {
                Register(item);
            }
            seeded = true;
        }

        void Update()
        {
            timer += Time.deltaTime;
            if (timer < scanInterval)
            {
                return;
            }
            timer = 0f;
            ScanNow();
        }

        /// <summary>
        /// 立刻扫一遍。Update 走定时器调它，批处理自检直接调它——
        /// 编辑期 Time.deltaTime 是 0，定时器永远不推进，只测 Update 等于没测。
        /// 返回这一轮收进篮子的件数。
        /// </summary>
        public int ScanNow()
        {
            if (!seeded)
            {
                Seed();
            }

            int picked = 0;
            var center = mouth != null ? mouth.position : transform.position;
            for (int i = candidates.Count - 1; i >= 0; i--)
            {
                var item = candidates[i];
                if (item == null)
                {
                    candidates.RemoveAt(i);
                    continue;
                }
                if (item.Collected)
                {
                    continue;
                }

                // 还抓在手上的不算：观众举着商品从篮口经过，不该被吞进去
                if (IsHeld(item))
                {
                    continue;
                }

                if ((item.transform.position - center).sqrMagnitude <= reach * reach)
                {
                    Collect(item);
                    picked++;
                }
            }

            return picked;
        }

        static bool IsHeld(ShopItem item)
        {
            var grab = item.GetComponent<UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable>();
            return grab != null && grab.isSelected;
        }

        void Collect(ShopItem item)
        {
            int index = items.Count;
            items.Add(item);

            Transform slot = slots != null && slots.Length > 0 ? slots[index % slots.Length] : transform;
            item.PlaceInBasket(slot);

            // 多个商品落同一格会叠在一起：按序号沿篮子纵深排开
            if (slots == null || slots.Length == 0)
            {
                item.transform.localPosition = new Vector3(0f, 0.05f + index * 0.09f, 0f);
            }

            Changed?.Invoke();
        }

        /// <summary>结算：商品全部归位，篮子清空。返回值是这一单的金额。</summary>
        public float Checkout()
        {
            float total = Total;
            foreach (var item in items)
            {
                if (item != null)
                {
                    item.ReturnHome();
                }
            }
            items.Clear();
            Changed?.Invoke();
            return total;
        }

        /// <summary>自检用：直接判定一个坐标算不算落在篮口内。</summary>
        public bool WithinReach(Vector3 worldPosition)
        {
            var center = mouth != null ? mouth.position : transform.position;
            return (worldPosition - center).sqrMagnitude <= reach * reach;
        }
    }
}
