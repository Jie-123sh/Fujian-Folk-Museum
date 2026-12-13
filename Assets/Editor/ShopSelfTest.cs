using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ShanhaiBamin.Shop;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 文创店的功能自检，不进播放模式。
    ///
    /// 为什么不在播放模式里测：批处理进不去 Play，而编辑期 Time.deltaTime 恒为 0，
    /// 任何依赖时间的逻辑都测不出。所以把「扫篮子」与「结账」做成可直接调用的纯逻辑，
    /// 这里摆位置、调方法、断言结果，每一步都确定。
    ///
    /// 失败直接抛异常：批处理的退出码会变成非 0，CI 与人工都看得见，
    /// 不会出现「日志里一行红字、退出码 0」这种假通过。
    /// </summary>
    public static class ShopSelfTest
    {
        public static void RunBatch()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main.unity");

            var basket = Object.FindObjectOfType<ShoppingBasket>(true);
            var counter = Object.FindObjectOfType<CheckoutCounter>(true);
            var items = Object.FindObjectsOfType<ShopItem>(true);

            Require(basket != null, "场景里找不到 ShoppingBasket");
            Require(counter != null, "场景里找不到 CheckoutCounter");
            Require(items.Length >= 5, $"商品只有 {items.Length} 件，少于 5 件");

            // 1) 空篮子：合计必须是 0，不能是 NaN 或脏值
            Require(basket.Count == 0, $"初始篮子应为空，实际 {basket.Count} 件");
            Assert(Mathf.Abs(basket.Total) < 0.001f, $"空篮子合计应为 0，实际 {basket.Total}");

            // 2) 把一件商品挪到篮口，扫一次：件数与合计都要跟着涨
            var sample = items[0];
            float price = sample.price;
            Vector3 original = sample.transform.position;
            sample.transform.position = basket.transform.position;
            int picked = basket.ScanNow();

            Require(picked >= 1, "商品放在篮口却没被收进篮子（距离判定失效）");
            Assert(basket.Count >= 1, $"收进后篮子件数应为 1 以上，实际 {basket.Count}");
            Assert(Mathf.Abs(basket.Total - price) < 0.001f,
                $"合计应为 {price}，实际 {basket.Total}");
            Require(sample.Collected, "商品已进篮，但 Collected 仍是 false");

            // 3) 再扫一次不能重复计数：同一件商品不能被收两次
            int before = basket.Count;
            basket.ScanNow();
            Assert(basket.Count == before, $"重复扫描把件数从 {before} 涨到 {basket.Count}");

            // 4) 结账：金额对上、篮子清空、商品回到货架原位
            float paid = basket.Checkout();
            Assert(Mathf.Abs(paid - price) < 0.001f, $"结账金额应为 {price}，实际 {paid}");
            Assert(basket.Count == 0, $"结账后篮子应为空，实际 {basket.Count} 件");
            Assert(!sample.Collected, "结账后商品仍标记为已收集，无法再次购买");
            Assert(Vector3.Distance(sample.transform.position, sample.home.position) < 0.01f,
                "结账后商品没回到货架原位");

            // 5) 还原现场：自检不能把场景改脏，否则下一次截图会少一件商品
            sample.transform.position = original;

            Debug.Log("[ShopSelfTest] 通过：进篮 / 合计 / 防重复 / 结账 / 归位 五项全对");
        }

        static void Require(bool condition, string message)
        {
            if (!condition)
            {
                Debug.LogError($"[ShopSelfTest] {message}");
                throw new System.Exception(message);
            }
        }

        static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                Debug.LogError($"[ShopSelfTest] {message}");
                throw new System.Exception(message);
            }
        }
    }
}
