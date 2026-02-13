using System.Collections.Generic;
using GameFramework;
using GameFramework.Config;
using QFramework;
using UnityEngine;
using System.Reflection;
using System;
using GameLogic.Character;
using MoonSharp.VsCodeDebugger.SDK;

namespace GameLogic.Buff
{
    /// <summary>
    /// Buff 系统接口
    /// </summary>
    public interface IBuffSystem : ISystem
    {
        /// <summary>
        /// 为角色添加 Buff
        /// </summary>
        /// <param name="characterInstanceId">角色实例 ID</param>
        /// <param name="buffId">Buff 配置 ID</param>
        /// <param name="sourceCharacterInstanceId">添加 Buff 的来源角色实例 ID（-1 表示无来源或系统添加）</param>
        /// <returns>是否成功添加（可能因为叠加而返回 true）</returns>
        bool AddBuff(int characterInstanceId, int buffId, int sourceCharacterInstanceId);

        /// <summary>
        /// 移除角色的 Buff
        /// </summary>
        bool RemoveBuff(int characterInstanceId, int buffId);

        /// <summary>
        /// 获取角色的所有 Buff 实例
        /// </summary>
        IReadOnlyList<IBuffInstance> GetBuffs(int characterInstanceId);
    }

    /// <summary>
    /// Buff 系统实现
    /// </summary>
    public partial class BuffSystem : AbstractSystem, IBuffSystem
    {
        // 角色 instanceId -> Buff 实例列表
        private Dictionary<int, List<BuffInstance>> _characterBuffs;
        // BuffType -> BuffBehavior 缓存
        private Dictionary<int, IBuffBehavior> _behaviorCache;

        protected override void OnInit()
        {
            _RegisterBuffBehaviors();
            _characterBuffs = new Dictionary<int, List<BuffInstance>>();
            _behaviorCache = new Dictionary<int, IBuffBehavior>();

            // 监听战斗回合事件
            this.RegisterEvent<Battle.RoundStartedEvent>(_OnBattleRoundStarted);
            this.RegisterEvent<Battle.RoundEndedEvent>(_OnBattleRoundEnded);
            this.RegisterEvent<Battle.ActionStartedEvent>(_OnBattleActionStarted);
            this.RegisterEvent<Battle.ActionEndedEvent>(_OnBattleActionEnded);
            this.RegisterEvent<CharacterDeadEvent>(_OnCharacterDead);
            this.RegisterEvent<Battle.BattleEndedEvent>(_OnBattleEnded);
        }

        protected override void OnDeinit()
        {
            // 取消注册事件
            this.UnRegisterEvent<Battle.RoundStartedEvent>(_OnBattleRoundStarted);
            this.UnRegisterEvent<Battle.RoundEndedEvent>(_OnBattleRoundEnded);
            this.UnRegisterEvent<Battle.ActionStartedEvent>(_OnBattleActionStarted);
            this.UnRegisterEvent<Battle.ActionEndedEvent>(_OnBattleActionEnded);
            this.UnRegisterEvent<CharacterDeadEvent>(_OnCharacterDead);
            this.UnRegisterEvent<Battle.BattleEndedEvent>(_OnBattleEnded);

            // 清理所有 Buff 实例数据以及注册的行为工厂
            _characterBuffs?.Clear();
            _characterBuffs = null;
            _behaviorCache?.Clear();
            _behaviorCache = null;
            BuffBehaviorFactory.Clear();

            this.GetUtility<ILogicUtility>().Log("BuffSystem", "BuffSystem", "已卸载。");
        }

        private void _RegisterBuffBehaviors()
        {
            // 按约定：BuffType 枚举中的每个值都应有一个继承 BuffBehaviorBase 的类，命名为 {TypeName}BuffBehaviour
            // 例如：StrValue -> GameLogic.Buff.Behaviors.StrValueBuffBehaviour
            BuffBehaviorFactory.Clear();

            var buffTypeEnum = typeof(cfg.buff.BuffType);
            int registeredCount = 0;
            foreach (cfg.buff.BuffType buffType in Enum.GetValues(buffTypeEnum))
            {
                var typeName = Enum.GetName(buffTypeEnum, buffType);
                if (string.IsNullOrWhiteSpace(typeName) || typeName == "Null")
                {
                    continue;
                }

                var behaviorClassName = $"{typeName}BuffBehaviour";
                var fullName = $"GameLogic.Buff.{behaviorClassName}";
                var behaviorType = this.GetUtility<ILogicUtility>().FindType(fullName);
                if (behaviorType == null)
                {
                    this.GetUtility<ILogicUtility>().LogError("BuffSystem", "BuffBehavior", $"未找到 Buff 行为类。BuffType={buffType}({(int)buffType}), ExpectedType={fullName}");
                    continue;
                }

                if (!typeof(BuffBehaviorBase).IsAssignableFrom(behaviorType))
                {
                    this.GetUtility<ILogicUtility>().LogError("BuffSystem", "BuffBehavior", $"Buff 行为类未继承 BuffBehaviorBase。BuffType={buffType}({(int)buffType}), Type={behaviorType.FullName}");
                    continue;
                }

                BuffBehaviorFactory.Register((int)buffType, behaviorType);
                registeredCount++;
            }

            this.GetUtility<ILogicUtility>().Log("BuffSystem", "BuffBehavior", $"已自动注册 Buff 行为。count={registeredCount}");
        }

        /// <summary>
        /// 获取或创建 Buff 行为实例（带缓存）
        /// </summary>
        private IBuffBehavior _GetOrCreateBehavior(int buffType)
        {
            if (_behaviorCache.TryGetValue(buffType, out var cachedBehavior))
            {
                return cachedBehavior;
            }

            var behavior = BuffBehaviorFactory.Create(buffType);
            _behaviorCache[buffType] = behavior;
            return behavior;
        }

        public bool AddBuff(int characterInstanceId, int buffId, int sourceCharacterInstanceId)
        {
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            var buffConfig = tables.TbBuff.GetOrDefault(buffId);

            if (buffConfig == null)
            {
                this.GetUtility<ILogicUtility>().LogError("BuffSystem", "ConfigSystem", $"找不到 Buff 配置。buffId={buffId}");
                return false;
            }

            if (buffConfig.DurationType == cfg.buff.DurationType.Null)
            {
                this.GetUtility<ILogicUtility>().LogError("BuffSystem", "ConfigSystem", $"无效的 Buff 持续类型配置。buffId={buffId}, durationType={buffConfig.DurationType}, duration={buffConfig.Duration}");
                return false;
            }

            if (!_characterBuffs.TryGetValue(characterInstanceId, out var buffList))
            {
                buffList = new List<BuffInstance>();
                _characterBuffs[characterInstanceId] = buffList;
            }

            var characterSystem = this.GetSystem<ICharacterSystem>();
            ICharacterRuntimeData characterData = null;
            characterSystem.TryGetCharacter(characterInstanceId, out characterData);
            ICharacterRuntimeData sourceCharacterData = null;
            characterSystem.TryGetCharacter(sourceCharacterInstanceId, out sourceCharacterData);

            if (buffConfig.DurationType == cfg.buff.DurationType.Instant)
            {
                return _DoBuffInstanceInstant(characterData, buffConfig, sourceCharacterData);
            }
            
            if (buffConfig.Duration <= 0)
            {
                this.GetUtility<ILogicUtility>().LogError("BuffSystem", "ConfigSystem", $"无效的 Buff 持续时间配置。buffId={buffId}, durationType={buffConfig.DurationType}, duration={buffConfig.Duration}");
                return false;
            }

            if (buffConfig.StackType == cfg.buff.StackType.Standalone)
            {
                return _AddNewBuffInstance(characterData, buffConfig, sourceCharacterData);
            }
            else
            {
                if (_StackBuffInstance(characterData, buffConfig, sourceCharacterData))
                {
                    return true;
                }
                return _AddNewBuffInstance(characterData, buffConfig, sourceCharacterData);
            }
        }

        private bool _DoBuffInstanceInstant(ICharacterRuntimeData characterData, cfg.buff.Buff buffConfig, ICharacterRuntimeData sourceCharacterData)
        {
            var behavior = _GetOrCreateBehavior((int)buffConfig.BuffType);
            var newBuff = new BuffInstance(
                characterData,
                sourceCharacterData,
                buffConfig,
                buffConfig.Duration,
                behavior);
            behavior.OnInstantDo(newBuff);
            return true;
        }

        private bool _StackBuffInstance(ICharacterRuntimeData characterData, cfg.buff.Buff buffConfig, ICharacterRuntimeData sourceCharacterData)
        {
            if (!_characterBuffs.TryGetValue(characterData.InstanceId, out var buffList))
            {
                buffList = new List<BuffInstance>();
                _characterBuffs[characterData.InstanceId] = buffList;
            }

            var existingBuff = buffList.Find(b => b.BuffConfig.Id == buffConfig.Id);
            if (existingBuff != null)
            {
                // 处理叠加
                existingBuff.Stack(buffConfig.Duration, sourceCharacterData);
                this.GetUtility<ILogicUtility>().Log("BuffSystem", "Buff", $"Buff 叠加。characterInstanceId={characterData.InstanceId}, buffId={buffConfig.Id}, " +
                          $"stackType={buffConfig.StackType}, newDuration={existingBuff.RemainingDuration}, sourceCharacterInstanceId={(sourceCharacterData != null ? sourceCharacterData.InstanceId : 0)}");
                // 更新 CharacterRuntimeData
                var charSystem = this.GetSystem<ICharacterSystem>();
                if (charSystem.TryGetCharacter(characterData.InstanceId, out var charData))
                {
                    // 调用 Buff 叠加时的钩子
                    if (existingBuff.Behavior != null)
                    {
                        existingBuff.Behavior.OnStacked(existingBuff);
                    }
                }
                return true;
            }
            return false;
        }

        private bool _AddNewBuffInstance(ICharacterRuntimeData characterData, cfg.buff.Buff buffConfig, ICharacterRuntimeData sourceCharacterData)
        {
            if (!_characterBuffs.TryGetValue(characterData.InstanceId, out var buffList))
            {
                buffList = new List<BuffInstance>();
                _characterBuffs[characterData.InstanceId] = buffList;
            }

            var behavior = _GetOrCreateBehavior((int)buffConfig.BuffType);
            var newBuff = new BuffInstance(
                characterData,
                sourceCharacterData,
                buffConfig,
                buffConfig.Duration,
                behavior);

            buffList.Add(newBuff);

            this.GetUtility<ILogicUtility>().Log("BuffSystem", "Buff", $"添加 Buff。characterInstanceId={characterData.InstanceId}, buffId={buffConfig.Id}, " +
                      $"duration={buffConfig.Duration}, durationType={buffConfig.DurationType}, " +
                      $"stackType={buffConfig.StackType}, sourceCharacterInstanceId={(sourceCharacterData != null ? sourceCharacterData.InstanceId : 0)}");

            var characterSystem = this.GetSystem<ICharacterSystem>();
            if (characterSystem.TryGetCharacter(characterData.InstanceId, out var character))
            {
                if (behavior != null)
                {
                    behavior.OnAdded(newBuff);
                }
            }

            return true;
        }

        public bool RemoveBuff(int characterInstanceId, int buffId)
        {
            if (!_characterBuffs.TryGetValue(characterInstanceId, out var buffList))
            {
                return false;
            }

            // 先调用 OnRemoved 钩子，再移除
            var characterSystem = this.GetSystem<ICharacterSystem>();
            if (characterSystem.TryGetCharacter(characterInstanceId, out var character))
            {
                var buffsToRemove = buffList.FindAll(b => b.BuffConfig.Id == buffId);
                foreach (var buff in buffsToRemove)
                {
                    if (buff.Behavior != null)
                    {
                        buff.Behavior.OnRemoved(buff);
                    }
                }
            }

            var removed = buffList.RemoveAll(b => b.BuffConfig.Id == buffId) > 0;
            if (removed)
            {
                this.GetUtility<ILogicUtility>().Log("BuffSystem", "Buff", $"移除 Buff。characterInstanceId={characterInstanceId}, buffId={buffId}");
            }

            return removed;
        }
    
        public IReadOnlyList<IBuffInstance> GetBuffs(int characterInstanceId)
        {
            if (!_characterBuffs.TryGetValue(characterInstanceId, out var buffList))
            {
                return System.Array.Empty<BuffInstance>();
            }

            return buffList;
        }

        private void _OnBattleRoundStarted(Battle.RoundStartedEvent e)
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();

            foreach (var kvp in _characterBuffs)
            {
                var characterInstanceId = kvp.Key;
                var buffList = kvp.Value;

                if (!characterSystem.TryGetCharacter(characterInstanceId, out var character))
                {
                    continue;
                }

                // 调用回合开始钩子
                foreach (var buff in buffList)
                {
                    if (buff.Behavior != null)
                    {
                        buff.Behavior.OnRoundStart(buff);
                    }
                }
            }
        }

        private void _OnBattleRoundEnded(Battle.RoundEndedEvent e)
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();

            // 减少所有角色的回合计数类型 Buff 持续时间
            foreach (var kvp in _characterBuffs)
            {
                var characterInstanceId = kvp.Key;
                var buffList = kvp.Value;

                if (!characterSystem.TryGetCharacter(characterInstanceId, out var character))
                {
                    continue;
                }

                // 调用回合结束钩子
                foreach (var buff in buffList)
                {
                    if (buff.Behavior != null)
                    {
                        buff.Behavior.OnRoundEnd(buff);
                    }
                }

                // 减少回合计数
                foreach (var buff in buffList)
                {
                    buff.ReduceByRound();
                }

                _RemoveExpiredBuffs(characterInstanceId, buffList);
            }
        }

        private void _OnBattleActionStarted(Battle.ActionStartedEvent e)
        {
            if (!_characterBuffs.TryGetValue(e.characterInstanceId, out var buffList))
            {
                return;
            }

            // 调用行动开始钩子
            foreach (var buff in buffList)
            {
                if (buff.Behavior != null)
                {
                    buff.Behavior.OnActionStart(buff);
                }
            }
        }

        private void _OnBattleActionEnded(Battle.ActionEndedEvent e)
        {
            if (!_characterBuffs.TryGetValue(e.characterInstanceId, out var buffList))
            {
                return;
            }

            // 调用行动结束钩子
            foreach (var buff in buffList)
            {
                if (buff.Behavior != null)
                {
                    buff.Behavior.OnActionEnd(buff);
                }
            }

            // 减少行动计数类型的 Buff 持续时间
            foreach (var buff in buffList)
            {
                buff.ReduceByAction();
            }

            // 移除已过期的 Buff
            _RemoveExpiredBuffs(e.characterInstanceId, buffList);
        }

        private void _OnCharacterDead(CharacterDeadEvent e)
        {
            // 角色死亡，移除所有非战斗内永久Buff
            if (!_characterBuffs.TryGetValue(e.characterInstanceId, out var buffList))
            {
                return;
            }
            buffList.RemoveAll(b => b.BuffConfig.DurationType != cfg.buff.DurationType.Infinite && b.BuffConfig.DurationType != cfg.buff.DurationType.InfiniteInBattle);
        }

        private void _OnBattleEnded(Battle.BattleEndedEvent e)
        {
            // 战斗结束，删除所有非永久Buff
            foreach (var kvp in _characterBuffs)
            {
                kvp.Value.RemoveAll(b => b.BuffConfig.DurationType != cfg.buff.DurationType.Infinite);
            }
        }

        private void _RemoveExpiredBuffs(int characterInstanceId, List<BuffInstance> buffList)
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            if (characterSystem.TryGetCharacter(characterInstanceId, out var character))
            {
                // 先调用过期 Buff 的 OnExpired 钩子
                var expiredBuffs = buffList.FindAll(b => b.IsExpired);
                foreach (var buff in expiredBuffs)
                {
                    if (buff.Behavior != null)
                    {
                        buff.Behavior.OnExpired(buff);
                    }
                }
            }

            var expiredCount = buffList.RemoveAll(b => b.IsExpired);
            if (expiredCount > 0)
            {
                this.GetUtility<ILogicUtility>().Log("BuffSystem", "Buff", $"移除 {expiredCount} 个过期 Buff。characterInstanceId={characterInstanceId}");
            }
        }
    }
}
