using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiBamin.Shop
{
    /// <summary>
    /// 结算台：面板永远显示篮子里的实时件数与合计，按下就结账。
    ///
    /// 为什么结账不销毁商品：货架上一共五件，销毁了演示第二轮就没有东西可拿。
    /// 结账 = 全部回到原位，等于货架自动补货，一个人能在两分钟里反复演示。
    /// </summary>
    public class CheckoutCounter : MonoBehaviour
    {
        [SerializeField] ShoppingBasket basket;

        [Tooltip("第一行：篮子件数与合计。")]
        [SerializeField] Text line;

        [Tooltip("第二行：商品清单 / 结账结果。")]
        [SerializeField] Text detail;

        [Tooltip("结账结果停留多久（秒），之后回到实时清单。")]
        [SerializeField] float resultHoldSeconds = 5f;

        float resultUntil;

        void Awake()
        {
            if (basket != null)
            {
                basket.Changed += Refresh;
            }
            Refresh();
        }

        void OnDestroy()
        {
            if (basket != null)
            {
                basket.Changed -= Refresh;
            }
        }

        void Update()
        {
            if (resultUntil > 0f && Time.time >= resultUntil)
            {
                resultUntil = 0f;
                Refresh();
            }
        }

        /// <summary>接在结算台的 GazeInteractable.onActivate 上。</summary>
        public void Checkout()
        {
            if (basket == null)
            {
                return;
            }

            bool en = ShanhaiBamin.UI.LanguageDirector.NeedsEnglish;

            int count = basket.Count;
            if (count == 0)
            {
                if (line != null)
                {
                    line.text = en ? "Basket is empty" : "篮子还是空的";
                }
                if (detail != null)
                {
                    detail.text = en ? "Take a piece from the shelf first" : "从货架上拿一件放进来";
                }
                resultUntil = Time.time + 2.5f;
                return;
            }

            float total = basket.Checkout();
            if (line != null)
            {
                line.text = en ? $"Paid ¥{total:0}" : $"结账 ¥{total:0}";
            }
            if (detail != null)
            {
                detail.text = en
                    ? $"{count} item(s) · thank you · back on the shelf"
                    : $"{count} 件 · 谢谢惠顾 · 商品已归架";
            }
            resultUntil = Time.time + resultHoldSeconds;
        }

        /// <summary>面板刷新。没有篮子引用时也给出可读的提示，不留空白面板。</summary>
        public void Refresh()
        {
            if (basket == null)
            {
                if (line != null)
                {
                    line.text = "结算台";
                }
                if (detail != null)
                {
                    detail.text = "篮子未接线";
                }
                return;
            }

            bool en = ShanhaiBamin.UI.LanguageDirector.NeedsEnglish;
            if (line != null)
            {
                line.text = en
                    ? $"Basket: {basket.Count} · total ¥{basket.Total:0}"
                    : $"篮子 {basket.Count} 件 · 合计 ¥{basket.Total:0}";
            }

            if (detail == null)
            {
                return;
            }

            if (basket.Count == 0)
            {
                detail.text = en
                    ? "Drop your picks into the basket, then press to check out"
                    : "拿起的商品放进篮子，然后按下结账";
                return;
            }

            var sb = new StringBuilder();
            var items = basket.Items;
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append("　·　");
                }
                // 英文态用商品英文名；没写英文就退回中文，不出半句英文
                string n = en && !string.IsNullOrEmpty(items[i].displayNameEn)
                    ? items[i].displayNameEn
                    : items[i].displayName;
                sb.Append($"{n} ¥{items[i].price:0}");
            }
            detail.text = sb.ToString();
        }
    }
}
