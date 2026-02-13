using GameLogic.Battle;
using UnityEngine;

namespace GameLogic.Item
{
    /// <summary>
    /// 道具行为接口
    /// </summary>
    public interface IItemBehavior
    {
        /// <summary>
        /// 执行道具效果
        /// </summary>
        /// <param name="context">道具上下文</param>
        void Execute(ItemContext context);

        /// <summary>
        /// 在战斗中执行道具效果
        /// </summary>
        /// <param name="context">道具上下文</param>
        void ExecuteInBattle(ItemContextInBattle context);
    }

    /// <summary>
    /// 道具上下文（包含道具使用时的所有信息）
    /// </summary>
    public class ItemContext
    {
        /// <summary>
        /// 道具配置
        /// </summary>
        public cfg.item.Item ItemConfig { get; set; }

        /// <summary>
        /// 使用者数据
        /// </summary>
        public Character.ICharacterRuntimeData UserData { get; set; }

        /// <summary>
        /// 目标数据（可为空）
        /// </summary>
        public Character.ICharacterRuntimeData TargetData { get; set; }
    }

    public class ItemContextInBattle
    {
        /// <summary>
        /// 道具配置
        /// </summary>
        public cfg.item.Item ItemConfig { get; set; }

        /// <summary>
        /// 使用者数据
        /// </summary>
        public Character.ICharacterRuntimeData UserData { get; set; }

        /// <summary>
        /// 使用方向
        /// </summary>
        public EDirection Direction { get; set; }

        /// <summary>
        /// 使用位置
        /// </summary>
        public Vector2Int Position { get; set; }
    }
}
