using GameFramework.UI;
using UnityEngine;
using UnityEngine.UI;
using GameLogic.Character;
using QFramework;
using GameLogic.Skill;
using GameLogic.Battle;
using UnityEngine.UIElements;
using System.Collections.Generic;
using GameFramework;
using GameFramework.Config;
using GameFramework.Resource;
using GameLogic.Input;

namespace GameLogic.UI
{
    public interface IUIBattleActionMainPanel : IController
    {
        public void SetCharacterId(int characterId);
        public void OnClickMove();
        public void OnClickUseSkill();
        public void OnClickSkip();
    }

    public class UIBattleActionMainPanel : MonoBehaviour, IUIBattleActionMainPanel
    {
        private int _currentCharacterId;

        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }

        public void SetCharacterId(int characterId)
        {
            _currentCharacterId = characterId;
        }

        public void OnClickMove()
        {
            this.SendCommand(new SetMoveModeCommand(true, _currentCharacterId));
        }

        public void OnClickUseSkill()
        {
            this.SendCommand(new SetBattleMainPanelCommand(false));
            this.SendCommand(new SetBattleSkillPanelCommand(true));
        }

        public void OnClickSkip()
        {
            this.SendCommand(new SkipActionCommand(_currentCharacterId));
        }

        private void Awake()
        {
            this.RegisterEvent<PlayerChangeMoveModeEvent>(_OnPlayerChangeMoveMode);
        }

        private void OnDestroy()
        {
            this.UnRegisterEvent<PlayerChangeMoveModeEvent>(_OnPlayerChangeMoveMode);
        }

        private void _OnPlayerChangeMoveMode(PlayerChangeMoveModeEvent e)
        {
            if (e.isMoveMode)
            {
                gameObject.SetActive(false);
            }
            else
            {
                gameObject.SetActive(true);
            }
        }
    }
}