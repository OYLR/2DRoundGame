using cfg;
using QFramework;
using GameLogic.Battle;
using UnityEngine;

namespace GameLogic.Skill
{
    /// <summary>
    /// 使用技能命令
    /// </summary>
    public class UseSkillCommand : AbstractCommand
    {
        private readonly int _casterInstanceId;
        private readonly int _skillId;
        private readonly EDirection _direction;
        private readonly UnityEngine.Vector2Int _position;

        public UseSkillCommand(int casterInstanceId, int skillId, EDirection direction, UnityEngine.Vector2Int position)
        {
            _casterInstanceId = casterInstanceId;
            _skillId = skillId;
            _direction = direction;
            _position = position;
        }

        protected override void OnExecute()
        {
            this.GetSystem<ISkillSystem>().UseSkill(_casterInstanceId, _skillId, _direction, _position);
        }
    }
}
