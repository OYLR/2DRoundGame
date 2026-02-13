using System;
using System.Collections.Generic;

namespace GameLogic.Skill
{
    /// <summary>
    /// 技能行为工厂，根据 SkillType 创建对应的 ISkillBehavior 实例
    /// </summary>
    public static class SkillBehaviorFactory
    {
        // SkillType -> Behavior 类型映射表
        private static readonly Dictionary<int, Type> _behaviorTypeMap = new Dictionary<int, Type>();

        /// <summary>
        /// 注册技能行为类型
        /// </summary>
        public static void Register(int skillType, Type behaviorType)
        {
            if (!typeof(ISkillBehavior).IsAssignableFrom(behaviorType))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("SkillBehaviorFactory", "SkillBehavior", $"{behaviorType.Name} 未实现 ISkillBehavior 接口！");
                return;
            }

            if (_behaviorTypeMap.ContainsKey(skillType))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogWarning("SkillBehaviorFactory", "SkillBehavior", $"SkillType={skillType} 已注册行为类型 {_behaviorTypeMap[skillType].Name}，将被覆盖为 {behaviorType.Name}。");
            }

            _behaviorTypeMap[skillType] = behaviorType;
        }

        /// <summary>
        /// 创建技能行为实例
        /// </summary>
        public static ISkillBehavior Create(int skillType)
        {
            if (!_behaviorTypeMap.TryGetValue(skillType, out var behaviorType))
            {
                return null;
            }

            try
            {
                return (ISkillBehavior)Activator.CreateInstance(behaviorType);
            }
            catch (Exception e)
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("SkillBehaviorFactory", "SkillBehavior", $"创建技能行为实例失败。SkillType={skillType}, Type={behaviorType.Name}, Error={e.Message}");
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
