using UnityEngine;

namespace GameLogic.Item
{
    /// <summary>
    /// 战斗内道具使用事件
    /// </summary>
    public struct ItemUsedInBattleEvent
    {
        /// <summary>
        /// 使用者实例ID
        /// </summary>
        public int userInstanceId;

        /// <summary>
        /// 道具ID
        /// </summary>
        public int itemId;

        /// <summary>
        /// 使用位置
        /// </summary>
        public Vector2Int targetPosition;

        /// <summary>
        /// 延迟
        /// </summary>
        public int delay;
    }
}
