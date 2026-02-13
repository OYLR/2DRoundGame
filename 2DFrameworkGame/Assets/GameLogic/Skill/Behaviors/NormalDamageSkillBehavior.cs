using GameLogic.Character;
using System.Collections.Generic;

namespace GameLogic.Skill
{
    /// <summary>
    /// 普通魔法攻击技能行为
    /// </summary>
    public class NormalDamageSkillBehavior : SkillBehaviorBase
    {
        public override void Execute(SkillContext context)
        {
            List<int> targetIds = GetInRangeEnemiesIDs(context);
            if (targetIds.Count == 0)
            {
                return;
            }
            foreach (var targetId in targetIds)
            {
                if (!Logic.Interface.GetSystem<ICharacterSystem>().TryGetCharacter(targetId, out var targetData))
                {
                    continue;
                }

                Logic.Interface.SendCommand(new AttackCharacterCommand(
                    attackerId: context.CasterData.InstanceId,
                    targetId: targetId,
                    damageType: context.SkillConfig.AttackType,
                    baseDamage: context.SkillConfig.Power
                ));
            }
        }

        protected override int _SimulateAttackScore(SkillContext context)
        {
            return _SimulateSimpleAttackScore(context);
        }
    }
}
