using UnityEngine;

namespace GameLogic.Battle
{
    /// <summary>
    /// 方案B：挂在 Animator 的“技能施放”状态上，在状态退出时通知 BattleCharacter 结束表演。
    /// </summary>
    public class BattleSkillPerformStateBehaviour : StateMachineBehaviour
    {
        [SerializeField]
        private bool _finishOnStateExit = true;

        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (!_finishOnStateExit)
            {
                return;
            }

            var battleCharacter = animator.GetComponentInParent<IBattleCharacter>();
            if (battleCharacter == null)
            {
                return;
            }

            battleCharacter.NotifyPerformFinished();
        }
    }
}
