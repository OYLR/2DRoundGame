using System;
using System.Collections.Generic;
using GameFramework;
using GameFramework.Config;
using GameLogic.Battle;
using GameLogic.Character;
using QFramework;
using UnityEngine;

namespace GameLogic.Skill
{
    /// <summary>
    /// 技能系统接口
    /// </summary>
    public interface ISkillSystem : ISystem
    {
        /// <summary>
        /// 使用技能
        /// </summary>
        /// <param name="casterInstanceId">释放者实例ID</param>
        /// <param name="skillId">技能ID</param>
        /// <param name="direction">释放方向</param>
        /// <param name="position">释放位置</param>
        /// <returns>是否成功使用技能</returns>
        bool UseSkill(int casterInstanceId, int skillId, EDirection direction, Vector2Int position);

        /// <summary>
        /// 是否可以使用技能
        /// </summary>
        /// <param name="casterInstanceId">释放者实例ID</param>
        /// <param name="skillId">技能ID</param>
        /// <returns>是否可以使用技能</returns>
        bool CanUseSkill(int casterInstanceId, int skillId);

        /// <summary>
        /// 模拟技能使用，计算预计伤害（用于AI决策）
        /// </summary>
        /// <param name="casterInstanceId">释放者实例ID</param>
        /// <param name="skillId">技能ID</param>
        /// <param name="direction">释放方向</param>
        /// <param name="position">释放位置</param>
        /// <returns>预计总伤害值</returns>
        int SimulateSkillDamage(int casterInstanceId, int skillId, EDirection direction, Vector2Int position);

        /// <summary>
        /// 模拟技能使用，计算分数（用于AI决策）
        /// </summary>
        /// <param name="casterInstanceId">释放者实例ID</param>
        /// <param name="skillId">技能ID</param>
        /// <param name="direction">释放方向</param>
        /// <param name="position">释放位置</param>
        /// <returns>预计总分数值</returns>
        float SimulateSkillScore(int casterInstanceId, int skillId, EDirection direction, Vector2Int position, SkillScoreWeights weights);
    }

    /// <summary>
    /// 技能系统实现
    /// </summary>
    public class SkillSystem : AbstractSystem, ISkillSystem
    {
        // 技能行为实例缓存：SkillType -> Behavior 实例
        private Dictionary<int, ISkillBehavior> _behaviorCache;

        protected override void OnInit()
        {
            _behaviorCache = new Dictionary<int, ISkillBehavior>();
            _RegisterSkillBehaviors();

            this.RegisterEvent<BattleEndedEvent>(_OnBattleEnded);
        }

        protected override void OnDeinit()
        {
            this.UnRegisterEvent<BattleEndedEvent>(_OnBattleEnded);

            _behaviorCache?.Clear();
            _behaviorCache = null;
            SkillBehaviorFactory.Clear();
            this.GetUtility<ILogicUtility>().Log("SkillSystem", "System", "已卸载。");
        }

        private void _RegisterSkillBehaviors()
        {
            // 按约定：SkillType 枚举中的每个值都应有一个继承 SkillBehaviorBase 的类，命名为 {TypeName}SkillBehavior
            // 例如：NormalDamage -> GameLogic.Skill.Behaviors.NormalDamageSkillBehavior
            SkillBehaviorFactory.Clear();

            var skillTypeEnum = typeof(cfg.skill.SkillType);
            int registeredCount = 0;
            foreach (cfg.skill.SkillType skillType in Enum.GetValues(skillTypeEnum))
            {
                var typeName = Enum.GetName(skillTypeEnum, skillType);
                if (string.IsNullOrWhiteSpace(typeName) || typeName == "Null")
                {
                    continue;
                }

                var behaviorClassName = $"{typeName}SkillBehavior";
                var fullName = $"GameLogic.Skill.{behaviorClassName}";
                var behaviorType = this.GetUtility<ILogicUtility>().FindType(fullName);
                if (behaviorType == null)
                {
                    this.GetUtility<ILogicUtility>().LogWarning("SkillSystem", "SkillBehavior", $"未找到技能行为类。SkillType={skillType}({(int)skillType}), ExpectedType={fullName}");
                    continue;
                }

                if (!typeof(SkillBehaviorBase).IsAssignableFrom(behaviorType))
                {
                    this.GetUtility<ILogicUtility>().LogError("SkillSystem", "SkillBehavior", $"技能行为类未继承 SkillBehaviorBase。SkillType={skillType}({(int)skillType}), Type={behaviorType.FullName}");
                    continue;
                }

                SkillBehaviorFactory.Register((int)skillType, behaviorType);
                registeredCount++;
            }

            this.GetUtility<ILogicUtility>().Log("SkillSystem", "SkillBehavior", $"已自动注册技能行为。count={registeredCount}");
        }

        /// <summary>
        /// 监听战斗结束事件，清除技能行为缓存
        /// </summary>
        private void _OnBattleEnded(BattleEndedEvent e)
        {
            if (_behaviorCache != null && _behaviorCache.Count > 0)
            {
                this.GetUtility<ILogicUtility>().Log("SkillSystem", "System",
                    $"战斗结束，清除技能行为缓存。count={_behaviorCache.Count}");
                _behaviorCache.Clear();
            }
        }

        /// <summary>
        /// 获取或创建技能行为实例（使用缓存）
        /// </summary>
        private ISkillBehavior _GetOrCreateBehavior(int skillType)
        {
            // 尝试从缓存获取
            if (_behaviorCache.TryGetValue(skillType, out var cachedBehavior))
            {
                return cachedBehavior;
            }

            // 缓存中没有，创建新实例
            var behavior = SkillBehaviorFactory.Create(skillType);
            if (behavior != null)
            {
                _behaviorCache[skillType] = behavior;
                this.GetUtility<ILogicUtility>().Log("SkillSystem", "SkillBehavior",
                    $"创建并缓存技能行为实例。skillType={skillType}");
            }

            return behavior;
        }

        public bool UseSkill(int casterInstanceId, int skillId, EDirection direction, Vector2Int position)
        {
            // 获取技能配置
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            var skillConfig = tables.TbSkill.GetOrDefault(skillId);
            if (skillConfig == null)
            {
                this.GetUtility<ILogicUtility>().LogError("SkillSystem", "ConfigSystem", $"找不到技能配置。skillId={skillId}");
                return false;
            }

            // 获取角色数据
            var characterSystem = this.GetSystem<Character.ICharacterSystem>();
            if (!characterSystem.TryGetCharacter(casterInstanceId, out var casterData))
            {
                this.GetUtility<ILogicUtility>().LogError("SkillSystem", "CharacterSystem", $"找不到释放者角色数据。casterInstanceId={casterInstanceId}");
                return false;
            }

            // 检查是否可以使用技能
            if (!CanUseSkill(casterInstanceId, skillId))
            {
                this.GetUtility<ILogicUtility>().LogWarning("SkillSystem", "Skill", $"无法使用技能，资源不足。caster={casterInstanceId}, skill={skillId}");
                return false;
            }

            // 创建技能行为（使用缓存）
            var behavior = _GetOrCreateBehavior((int)skillConfig.SkillType);
            if (behavior == null)
            {
                this.GetUtility<ILogicUtility>().LogError("SkillSystem", "SkillBehavior", $"未注册的技能类型。skillType={skillConfig.SkillType}");
                return false;
            }

            // 消耗 MP
            if (skillConfig.CostMp > 0)
            {
                characterSystem.DecMp(casterInstanceId, skillConfig.CostMp);
            }

            // 消耗体力
            if (skillConfig.CostStamina > 0)
            {
                characterSystem.DecStamina(casterInstanceId, skillConfig.CostStamina);
            }

            // 构建技能上下文
            var context = new SkillContext
            {
                SkillConfig = skillConfig,
                CasterData = casterData,
                Direction = direction,
                Position = position
            };

            this.GetUtility<ILogicUtility>().Log("SkillSystem", "Skill",
                $"使用技能。caster={casterInstanceId}, skill={skillId}, CostMp={skillConfig.CostMp}, CostStamina={skillConfig.CostStamina}");

            // 发送技能使用事件
            this.SendEvent(new SkillUsedEvent
            {
                casterInstanceId = casterInstanceId,
                config = skillConfig,
                position = position,
                direction = direction
            });

            // 执行技能
            behavior.Execute(context);

            this.SendEvent(new SkillExecutedEvent
            {
                casterInstanceId = casterInstanceId,
                config = skillConfig
            });

            return true;
        }

        public bool CanUseSkill(int casterInstanceId, int skillId)
        {
            // 获取技能配置
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            var skillConfig = tables.TbSkill.GetOrDefault(skillId);
            if (skillConfig == null)
            {
                this.GetUtility<ILogicUtility>().LogError("SkillSystem", "ConfigSystem", $"找不到技能配置。skillId={skillId}");
                return false;
            }

            // 获取角色数据
            var characterSystem = this.GetSystem<Character.ICharacterSystem>();
            if (!characterSystem.TryGetCharacter(casterInstanceId, out var casterData))
            {
                this.GetUtility<ILogicUtility>().LogError("SkillSystem", "CharacterSystem", $"找不到释放者角色数据。casterInstanceId={casterInstanceId}");
                return false;
            }

            // 校验 MP 消耗
            if (skillConfig.CostMp > 0)
            {
                if (casterData.Mp < skillConfig.CostMp)
                {
                    return false;
                }
            }

            // 校验体力消耗
            if (skillConfig.CostStamina > 0)
            {
                if (casterData.Stamina < skillConfig.CostStamina)
                {
                    return false;
                }
            }

            return true;
        }

        public int SimulateSkillDamage(int casterInstanceId, int skillId, EDirection direction, Vector2Int position)
        {
            // 获取技能配置
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            var skillConfig = tables.TbSkill.GetOrDefault(skillId);
            if (skillConfig == null)
            {
                this.GetUtility<ILogicUtility>().LogError("SkillSystem", "ConfigSystem", $"找不到技能配置。skillId={skillId}");
                return 0;
            }

            // 获取角色数据
            var characterSystem = this.GetSystem<Character.ICharacterSystem>();
            if (!characterSystem.TryGetCharacter(casterInstanceId, out var casterData))
            {
                this.GetUtility<ILogicUtility>().LogError("SkillSystem", "CharacterSystem", $"找不到释放者角色数据。casterInstanceId={casterInstanceId}");
                return 0;
            }

            // 创建技能行为（使用缓存）
            var behavior = _GetOrCreateBehavior((int)skillConfig.SkillType);
            if (behavior == null)
            {
                this.GetUtility<ILogicUtility>().LogError("SkillSystem", "SkillBehavior", $"未注册的技能类型。skillType={skillConfig.SkillType}");
                return 0;
            }

            // 构建技能上下文
            var context = new SkillContext
            {
                SkillConfig = skillConfig,
                CasterData = casterData,
                Direction = direction,
                Position = position
            };

            // 调用模拟伤害方法
            return behavior.SimulateDamage(context);
        }

        public float SimulateSkillScore(int casterInstanceId, int skillId, EDirection direction, Vector2Int position, SkillScoreWeights weights)
        {
            // 获取技能配置
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            var skillConfig = tables.TbSkill.GetOrDefault(skillId);
            if (skillConfig == null)
            {
                this.GetUtility<ILogicUtility>().LogError("SkillSystem", "ConfigSystem", $"找不到技能配置。skillId={skillId}");
                return 0;
            }

            // 获取角色数据
            var characterSystem = this.GetSystem<Character.ICharacterSystem>();
            if (!characterSystem.TryGetCharacter(casterInstanceId, out var casterData))
            {
                this.GetUtility<ILogicUtility>().LogError("SkillSystem", "CharacterSystem", $"找不到释放者角色数据。casterInstanceId={casterInstanceId}");
                return 0;
            }

            // 创建技能行为（使用缓存）
            var behavior = _GetOrCreateBehavior((int)skillConfig.SkillType);
            if (behavior == null)
            {
                this.GetUtility<ILogicUtility>().LogError("SkillSystem", "SkillBehavior", $"未注册的技能类型。skillType={skillConfig.SkillType}");
                return 0;
            }

            // 构建技能上下文
            var context = new SkillContext
            {
                SkillConfig = skillConfig,
                CasterData = casterData,
                Direction = direction,
                Position = position
            };

            // 调用模拟分数方法
            return behavior.SimulateScore(context, weights);
        }
    }
}
