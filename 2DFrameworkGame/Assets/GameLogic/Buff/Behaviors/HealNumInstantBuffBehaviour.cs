using GameLogic.Character;
using UnityEngine;

namespace GameLogic.Buff
{
    public class HealNumInstantBuffBehaviour : BuffBehaviorBase
    {
        public override void OnInstantDo(BuffInstance context)
        {
            if (context.BuffConfig.BuffParams.Length < 1)
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("HealNumInstantBuffBehaviour", "BuffSystem", $"BuffParams 长度不足，无法执行治疗效果。buffId={context.BuffConfig.Id}。");
                return;
            }
            Logic.Interface.SendCommand(new AddHpCommand(
                characterInstanceId: context.CharacterData.InstanceId,
                deltaHp: context.BuffConfig.BuffParams[0]
            ));
        }
    }   
}