using UnityEngine;
using QFramework;

namespace GameLogic.UI
{
    public class SetBattleSkillPanelCommand : AbstractCommand
    {
        private readonly bool _open;

        public SetBattleSkillPanelCommand(bool open)
        {
            _open = open;
        }

        protected override void OnExecute()
        {
            Logic.Interface.SendEvent(new SetBattleSkillPanelEvent { open = _open });
        }
    }

    public class SetBattleMainPanelCommand : AbstractCommand
    {
        private readonly bool _open;

        public SetBattleMainPanelCommand(bool open)
        {
            _open = open;
        }

        protected override void OnExecute()
        {
            Logic.Interface.SendEvent(new SetBattleMainPanelEvent { open = _open });
        }
    }
}
