using System.Collections.Generic;

namespace ShanhaiBamin.Interaction
{
    /// <summary>
    /// 收藏夹：玩家在展厅里标记"想再看/记下来"的展品。
    ///
    /// 为什么用静态类而不是 MonoBehaviour 单例：
    /// 收藏是纯数据，不挂在场景里任何物体上；静态类不需要在场景里放一个宿主，
    /// 重建场景也不会丢，手机界面、地图高亮、将来的报告导出都能直接读。
    ///
    /// 事件是给 UI 用的：手机面板订阅 Changed，收藏变化时刷新，
    /// 不需要每帧轮询列表。
    /// </summary>
    public static class Favorites
    {
        static readonly List<InspectableInfo> items = new List<InspectableInfo>();

        public static IReadOnlyList<InspectableInfo> Items => items;

        public static int Count => items.Count;

        public static event System.Action Changed;

        public static bool Contains(InspectableInfo info)
        {
            return info != null && items.Contains(info);
        }

        /// <summary>收藏/取消收藏，返回操作后是否处于收藏状态。</summary>
        public static bool Toggle(InspectableInfo info)
        {
            if (info == null)
            {
                return false;
            }

            bool added;
            if (items.Contains(info))
            {
                items.Remove(info);
                added = false;
            }
            else
            {
                items.Add(info);
                added = true;
            }

            Changed?.Invoke();
            return added;
        }

        public static void Clear()
        {
            if (items.Count == 0)
            {
                return;
            }
            items.Clear();
            Changed?.Invoke();
        }
    }
}
