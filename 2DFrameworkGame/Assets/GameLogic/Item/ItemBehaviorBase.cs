using UnityEngine;
using GameLogic.Character;
using System.Collections.Generic;
using GameLogic.Battle;

namespace GameLogic.Item
{
    /// <summary>
    /// 道具行为抽象基类，提供默认实现和通用方法
    /// </summary>
    public abstract class ItemBehaviorBase : IItemBehavior
    {
        public abstract void Execute(ItemContext context);

        public abstract void ExecuteInBattle(ItemContextInBattle context);

        /// <summary>
        /// 获取道具使用范围内的所有角色ID
        /// </summary>
        protected List<int> GetInRangeCharacterIDs(ItemContextInBattle context)
        {
            return Logic.Interface.GetSystem<IBattleGridSystem>()
                .GetInRangeCharacterIDs(context.Position, context.Direction, context.ItemConfig.RangeType, context.ItemConfig.RangeParams);
        }
    }
}
