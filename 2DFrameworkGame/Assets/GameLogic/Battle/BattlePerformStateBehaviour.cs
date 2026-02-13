using UnityEngine;

namespace GameLogic.Battle
{
    /// <summary>
    /// 方案B：挂在 Animator 的“技能施放”状态上，在状态退出时通知 BattleCharacter 结束表演。
    /// </summary>
    public class BattlePerformStateBehaviour : StateMachineBehaviour
    {
        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            var battleCharacter = animator.GetComponentInParent<IBattleCharacter>();
            if (battleCharacter == null)
            {
                return;
            }

            battleCharacter.NotifyPerformFinished();
        }
    }
}
