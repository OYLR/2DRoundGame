using System;
using System.Collections.Generic;

namespace GameLogic.Item
{
    /// <summary>
    /// 道具行为工厂，根据 ItemType 创建对应的 IItemBehavior 实例
    /// </summary>
    public static class ItemBehaviorFactory
    {
        // ItemType -> Behavior 类型映射表
        private static readonly Dictionary<int, Type> _behaviorTypeMap = new Dictionary<int, Type>();

        /// <summary>
        /// 注册道具行为类型
        /// </summary>
        public static void Register(int itemType, Type behaviorType)
        {
            if (!typeof(IItemBehavior).IsAssignableFrom(behaviorType))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("ItemBehaviorFactory", "ItemBehavior", $"{behaviorType.Name} 未实现 IItemBehavior 接口！");
                return;
            }

            if (_behaviorTypeMap.ContainsKey(itemType))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogWarning("ItemBehaviorFactory", "ItemBehavior", $"ItemType={itemType} 已注册行为类型 {_behaviorTypeMap[itemType].Name}，将被覆盖为 {behaviorType.Name}。");
            }

            _behaviorTypeMap[itemType] = behaviorType;
        }

        /// <summary>
        /// 创建道具行为实例
        /// </summary>
        public static IItemBehavior Create(int itemType)
        {
            if (!_behaviorTypeMap.TryGetValue(itemType, out var behaviorType))
            {
                return null;
            }

            try
            {
                return (IItemBehavior)Activator.CreateInstance(behaviorType);
            }
            catch (Exception e)
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("ItemBehaviorFactory", "ItemBehavior", $"创建道具行为实例失败。ItemType={itemType}, Type={behaviorType.Name}, Error={e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 清空所有注册的行为
        /// </summary>
        public static void Clear()
        {
            _behaviorTypeMap.Clear();
        }
    }
}
