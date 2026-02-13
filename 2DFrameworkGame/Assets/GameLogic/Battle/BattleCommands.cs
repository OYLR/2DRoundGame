using QFramework;
using UnityEngine;

namespace GameLogic.Battle
{
    /// <summary>
    /// 玩家选择移动格子命令
    /// </summary>
    public class PlayerSelectMoveGridCommand : AbstractCommand
    {
        private readonly Vector2Int _position;

        public PlayerSelectMoveGridCommand(Vector2Int position)
        {
            _position = position;
        }

        protected override void OnExecute()
        {
            // 发送格子选择事件
            this.SendEvent(new PlayerSelectMoveGridEvent
            {
                position = _position
            });
        }
    }

    /// <summary>
    /// 玩家鼠标悬停技能中心格子命令
    /// </summary>
    public class PlayerHoverSkillCenterGridCommand : AbstractCommand
    {
        private readonly Vector2Int? _position;

        public PlayerHoverSkillCenterGridCommand(Vector2Int? position)
        {
            _position = position;
        }

        protected override void OnExecute()
        {
            // 发送鼠标悬停事件
            this.SendEvent(new PlayerHoverSkillCenterGridEvent
            {
                position = _position
            });
        }
    }

    public class PlayerSelectSkillCenterGridCommand : AbstractCommand
    {
        private readonly Vector2Int _position;

        public PlayerSelectSkillCenterGridCommand(Vector2Int position)
        {
            _position = position;
        }

        protected override void OnExecute()
        {
            this.SendEvent(new PlayerSelectSkillCenterGridEvent
            {
                position = _position
            });
        }
    }

    public class SkipActionCommand : AbstractCommand
    {
        private readonly int _characterId;

        public SkipActionCommand(int characterId)
        {
            _characterId = characterId;
        }
        protected override void OnExecute()
        {
            this.GetSystem<IBattleSystem>().SkipAction(_characterId);
        }
    }

    public class SetMoveModeCommand : AbstractCommand
    {
        private readonly bool _isMoveMode;
        private readonly int _characterId;

        public SetMoveModeCommand(bool isMoveMode, int characterId)
        {
            _isMoveMode = isMoveMode;
            _characterId = characterId;
        }

        protected override void OnExecute()
        {
            this.GetSystem<IBattlePlayerGridSystem>().SetMoveMode(_isMoveMode, _characterId);
        }
    }
    
    public class SetSkillCastModeCommand : AbstractCommand
    {
        private readonly bool _isSkillMode;
        private readonly int _characterId;
        private readonly int _skillId;

        public SetSkillCastModeCommand(bool isSkillMode, int characterId, int skillId = 0)
        {
            _isSkillMode = isSkillMode;
            _characterId = characterId;
            _skillId = skillId;
        }

        protected override void OnExecute()
        {
            this.GetSystem<IBattlePlayerGridSystem>().SetSkillCastMode(_isSkillMode, _characterId, _skillId);
        }
    }
}
