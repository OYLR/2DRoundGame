using GameLogic.Character;
using System.Collections.Generic;

namespace GameLogic.Item
{
    /// <summary>
    /// 治疗道具行为（恢复固定血量值）
    /// ItemParams[0] = 恢复的血量值
    /// </summary>
    public class HealNumSingleItemBehavior : ItemBehaviorBase
    {
        public override void Execute(ItemContext context)
        {
            if (context.TargetData == null)
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogWarning("HealNumItemBehavior", "Item", "没有指定治疗目标。");
                return;
            }

            if (context.UserData.IsTeammate != context.TargetData.IsTeammate)
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogWarning("HealNumItemBehavior", "Item", "只能对同队队友使用治疗道具。");
                return;
            }

            // 获取治疗数值
            int healAmount = 0;
            if (context.ItemConfig.ItemParams != null && context.ItemConfig.ItemParams.Length > 0)
            {
                healAmount = context.ItemConfig.ItemParams[0];
            }

            if (healAmount <= 0)
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogWarning("HealNumItemBehavior", "Item", $"治疗数值无效。healAmount={healAmount}");
                return;
            }

            // 对所有目标执行治疗
            Logic.Interface.SendCommand(new AddHpCommand(context.TargetData.InstanceId, healAmount));
            Logic.Interface.GetUtility<ILogicUtility>().Log("HealNumItemBehavior", "Item",
                $"道具治疗效果。target={context.TargetData.InstanceId}, healAmount={healAmount}, currentHp={context.TargetData.Hp}/{context.TargetData.FinalStats.HpMax}");
        }

        public override void ExecuteInBattle(ItemContextInBattle context)
        {
            // 获取范围内的目标
            List<int> targetIds = GetInRangeCharacterIDs(context);
            if (targetIds.Count == 0)
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogWarning("HealNumItemBehavior", "Item", "道具使用范围内没有目标。");
                return;
            }

            // 获取治疗数值
            int healAmount = 0;
            if (context.ItemConfig.ItemParams != null && context.ItemConfig.ItemParams.Length > 0)
            {
                healAmount = context.ItemConfig.ItemParams[0];
            }

            if (healAmount <= 0)
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogWarning("HealNumItemBehavior", "Item", $"治疗数值无效。healAmount={healAmount}");
                return;
            }

            var characterSystem = Logic.Interface.GetSystem<ICharacterSystem>();

            // 对所有目标执行治疗
            foreach (var targetId in targetIds)
            {
                if (!characterSystem.TryGetCharacter(targetId, out var targetData))
                {
                    continue;
                }

                // 只对同队队友生效
                if (targetData.IsTeammate != context.UserData.IsTeammate)
                {
                    continue;
                }

                // 执行治疗
                Logic.Interface.SendCommand(new AddHpCommand(targetId, healAmount));
                Logic.Interface.GetUtility<ILogicUtility>().Log("HealNumItemBehavior", "Item",
                    $"道具治疗效果。target={targetId}, healAmount={healAmount}, currentHp={targetData.Hp}/{targetData.FinalStats.HpMax}");
            }
        }
    }
}
