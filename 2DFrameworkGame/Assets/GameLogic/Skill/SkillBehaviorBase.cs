using UnityEngine;
using GameLogic.Character;
using System.Collections.Generic;
using GameLogic.Battle;

namespace GameLogic.Skill
{
    public class SkillScoreWeights
    {
        public float attack;
        public float defense;
        public float control;
    }

    /// <summary>
    /// 技能行为抽象基类，提供默认实现和通用方法
    /// </summary>
    public abstract class SkillBehaviorBase : ISkillBehavior
    {
        public abstract void Execute(SkillContext context);

        public virtual int SimulateDamage(SkillContext context)
        {
            return _SimulateDamage(context);
        }

        public virtual float SimulateScore(SkillContext context, SkillScoreWeights weights)
        {
            int attackScore = _SimulateAttackScore(context);
            int defendScore = _SimulateDefendScore(context);
            int controlScore = _SimulateControlScore(context);

            float totalScore = attackScore * weights.attack +
                               defendScore * weights.defense +
                               controlScore * weights.control;

            return totalScore;
        }

        protected virtual int _SimulateAttackScore(SkillContext context)
        {
            return context.SkillConfig.AiAttackScore;
        }

        protected virtual int _SimulateDefendScore(SkillContext context)
        {
            return context.SkillConfig.AiDefendScore;
        }

        protected virtual int _SimulateControlScore(SkillContext context)
        {
            return context.SkillConfig.AiControlScore;
        }

        /// <summary>
        /// 默认模拟伤害计算：计算敌人数量 * 技能威力
        /// </summary>
        protected int _SimulateDamage(SkillContext context)
        {
            var targetIds = GetInRangeEnemiesIDs(context);
            if (targetIds.Count == 0)
            {
                return 0;
            }

            int totalDamage = 0;
            var characterSystem = Logic.Interface.GetSystem<ICharacterSystem>();
            var characterUtility = Logic.Interface.GetUtility<ICharacterUtility>();
            var battleSystem = Logic.Interface.GetSystem<IBattleSystem>();

            foreach (var targetId in targetIds)
            {
                if (!characterSystem.TryGetCharacter(targetId, out var targetData))
                    continue;

                // 跳过已死亡的目标
                if (targetData.IsDead)
                    continue;

                if (!battleSystem.TryGetBattleCharacterData(targetId, out var targetBattleData))
                {
                    continue; ;
                }

                // 使用CharacterUtility计算伤害（考虑攻击力、防御力等）
                var attackInfo = new AttackInfo(
                    attackerData: context.CasterData,
                    targetData: targetData,
                    damageType: context.SkillConfig.AttackType,
                    baseDamage: context.SkillConfig.Power
                );

                int damage = characterUtility.CalculateDamage(attackInfo);
                totalDamage += damage;
            }

            return totalDamage;
        }

        /// <summary>
        /// 默认模拟评分计算：计算敌人数量 * 评分
        /// </summary>
        protected int _SimulateSimpleAttackScore(SkillContext context)
        {
            var targetIds = GetInRangeEnemiesIDs(context);
            if (targetIds.Count == 0)
            {
                return 0;
            }

            int score = 0;
            var characterSystem = Logic.Interface.GetSystem<ICharacterSystem>();
            var battleSystem = Logic.Interface.GetSystem<IBattleSystem>();

            foreach (var targetId in targetIds)
            {
                if (!characterSystem.TryGetCharacter(targetId, out var targetData))
                    continue;

                // 跳过已死亡的目标
                if (targetData.IsDead)
                    continue;

                if (!battleSystem.TryGetBattleCharacterData(targetId, out var targetBattleData))
                {
                    continue; ;
                }

                score += context.SkillConfig.AiAttackScore;
            }

            return score;
        }

        public List<int> GetInRangeCharacterIDs(SkillContext context)
        {
            return Logic.Interface.GetSystem<IBattleGridSystem>()
                .GetInRangeCharacterIDs(context.Position, context.Direction, context.SkillConfig.RangeType, context.SkillConfig.RangeParams);
        }

        public List<int> GetInRangeTeammatesIDs(SkillContext context)
        {
            var allIds = GetInRangeCharacterIDs(context);
            var teammateIds = new List<int>();
            foreach (var id in allIds)
            {
                if (Logic.Interface.GetSystem<ICharacterSystem>().TryGetCharacter(id, out var characterData))
                {
                    if (characterData.IsTeammate == context.CasterData.IsTeammate)
                    {
                        teammateIds.Add(id);
                    }
                }
            }
            return teammateIds;
        }

        public List<int> GetInRangeEnemiesIDs(SkillContext context)
        {
            var allIds = GetInRangeCharacterIDs(context);
            var enemyIds = new List<int>();
            foreach (var id in allIds)
            {
                if (Logic.Interface.GetSystem<ICharacterSystem>().TryGetCharacter(id, out var characterData))
                {
                    if (characterData.IsTeammate != context.CasterData.IsTeammate)
                    {
                        enemyIds.Add(id);
                    }
                }
            }
            return enemyIds;
        }
    }
}
