using UnityEngine;
using System;
using cfg.buff;
using GameLogic.Character;

namespace GameLogic.Buff
{
    public interface IBuffInstance
    {
        /// <summary>
        /// Buff 对象的角色运行时数据
        /// </summary>
        public ICharacterRuntimeData CharacterData { get; }
        /// <summary>
        /// Buff 配置
        /// </summary>
        public cfg.buff.Buff BuffConfig { get; }
        /// <summary>
        /// 剩余持续时间（根据 DurationType 解释）
        /// </summary>
        public int RemainingDuration { get; }
    }

    /// <summary>
    /// Buff 运行时实例，管理持续时间和叠加逻辑
    /// </summary>
    public class BuffInstance : IBuffInstance
    {
        /// <summary>
        /// Buff 对象的角色运行时数据
        /// </summary>
        public ICharacterRuntimeData CharacterData { get; }
        /// <summary>
        /// Buff 来源角色的运行时数据，可为空
        /// </summary>
        public ICharacterRuntimeData SourceCharacterData { get; private set; }
        /// <summary>
        /// Buff 配置
        /// </summary>
        public cfg.buff.Buff BuffConfig { get; }
        /// <summary>
        /// 剩余持续时间（根据 DurationType 解释）
        /// </summary>
        public int RemainingDuration { get; private set; }
        /// <summary>
        /// Buff 行为实例（实现具体逻辑）
        /// </summary>
        public IBuffBehavior Behavior { get; }
        /// <summary>
        /// Buff 相关的属性提供者
        /// </summary>
        public LubanBuffStatsProvider BuffStatsProvider { get; set; }
        /// <summary>
        /// 是否已过期
        /// </summary>
        public bool IsExpired => (BuffConfig.DurationType != DurationType.Infinite && BuffConfig.DurationType != DurationType.InfiniteInBattle) && RemainingDuration <= 0;
        public BuffInstance(ICharacterRuntimeData characterData, ICharacterRuntimeData sourceCharacterData, cfg.buff.Buff buffConfig, int duration, IBuffBehavior behavior)
        {
            CharacterData = characterData;
            SourceCharacterData = sourceCharacterData;
            BuffConfig = buffConfig;
            RemainingDuration = duration;
            Behavior = behavior;
        }
        /// <summary>
        /// 处理 Buff 叠加逻辑
        /// 注意：Standalone 类型的 Buff 不会调用此方法（在 BuffSystem 层已处理）
        /// </summary>
        /// <param name="newDuration">新 Buff 的持续时间</param>
        /// <param name="sourceCharacterData">新 Buff 的来源角色数据</param>
        public void Stack(int newDuration, ICharacterRuntimeData sourceCharacterData)
        {
            switch (BuffConfig.StackType)
            {
                case StackType.AddDuration:
                    RemainingDuration += newDuration;
                    break;
                case StackType.CoverDuration:
                    RemainingDuration = newDuration;
                    break;
                case StackType.MaxDuration:
                    RemainingDuration = Math.Max(RemainingDuration, newDuration);
                    break;
                case StackType.Standalone:
                    // Standalone 类型应该在 BuffSystem 层已处理，不会走到这里
                    // 如果走到这里说明逻辑有误
                    Logic.Interface.GetUtility<ILogicUtility>().LogError("BuffInstance", "BuffSystem", $"Standalone 类型的 Buff 不应该调用 Stack 方法！BuffId={BuffConfig.Id}");
                    break;
            }
            SourceCharacterData = sourceCharacterData;
        }
        /// <summary>
        /// 减少持续时间（按行动数）
        /// </summary>
        public void ReduceByAction(int amount = 1)
        {
            if (BuffConfig.DurationType == DurationType.Action)
            {
                RemainingDuration -= amount;
            }
        }
        /// <summary>
        /// 减少持续时间（按回合数）
        /// </summary>
        public void ReduceByRound(int amount = 1)
        {
            if (BuffConfig.DurationType == DurationType.Round)
            {
                RemainingDuration -= amount;
            }
        }
    }
}
