using System;
using System.Collections.Generic;

namespace GameLogic.Buff
{
    /// <summary>
    /// Buff 行为工厂，根据 BuffType 创建对应的 IBuffBehavior 实例
    /// </summary>
    public static class BuffBehaviorFactory
    {
        // BuffType -> Behavior 类型映射表
        private static readonly Dictionary<int, Type> _behaviorTypeMap = new Dictionary<int, Type>();

        /// <summary>
        /// 注册 Buff 行为类型
        /// </summary>
        /// <param name="buffType">Buff 类型（配置表中的 BuffType）</param>
        /// <param name="behaviorType">Buff 行为类型（必须实现 IBuffBehavior）</param>
        public static void Register(int buffType, Type behaviorType)
        {
            if (!typeof(IBuffBehavior).IsAssignableFrom(behaviorType))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("BuffBehaviorFactory", "BuffBehavior", $"{behaviorType.Name} 未实现 IBuffBehavior 接口！");
                return;
            }

            if (_behaviorTypeMap.ContainsKey(buffType))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogWarning("BuffBehaviorFactory", "BuffBehavior", $"BuffType={buffType} 已注册行为类型 {_behaviorTypeMap[buffType].Name}，将被覆盖为 {behaviorType.Name}。");
            }

            _behaviorTypeMap[buffType] = behaviorType;
        }

        /// <summary>
        /// 创建 Buff 行为实例
        /// </summary>
        /// <param name="buffType">Buff 类型（配置表中的 BuffType）</param>
        /// <returns>行为实例，如果未注册则返回 null</returns>
        public static IBuffBehavior Create(int buffType)
        {
            if (!_behaviorTypeMap.TryGetValue(buffType, out var behaviorType))
            {
                return null;
            }

            try
            {
                return (IBuffBehavior)Activator.CreateInstance(behaviorType);
            }
            catch (Exception e)
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("BuffBehaviorFactory", "BuffBehavior", $"创建 Buff 行为实例失败。BuffType={buffType}, Type={behaviorType.Name}, Error={e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 清空所有注册（用于测试或重新初始化）
        /// </summary>
        public static void Clear()
        {
            _behaviorTypeMap.Clear();
        }
    }
}
