using UnityEngine;
using QFramework;
using GameFramework;
using GameFramework.UI;
using UnityEngine.UI;
using GameLogic.Battle;
using GameFramework.Util;
using GameLogic.Character;

namespace GameLogic.UI
{
    public class UIBattleActionWindowController : UIWindowController
    {
        [SerializeField]
        private UIBattleActionMainPanel _mainPanel;
        [SerializeField]
        private UIBattleActionSkillPanel _skillPanel;

        private void Awake()
        {
            this.RegisterEvent<ActionStartedPerformEvent>(_OnActionStartedPerform);
        }

        private void OnDestroy()
        {
            this.UnRegisterEvent<ActionStartedPerformEvent>(_OnActionStartedPerform);
        }

        private void OnEnable()
        {
            int characterId = this.GetSystem<IBattleSystem>().GetCurrentTurnCharacter();
            _mainPanel.SetCharacterId(characterId);
            _skillPanel.SetCharacterId(characterId);
            _mainPanel.gameObject.SetActive(true);
            _skillPanel.gameObject.SetActive(false);
            this.RegisterEvent<ActionEndedEvent>(_OnActionEnded);
            this.RegisterEvent<SetBattleMainPanelEvent>(_OnSetBattleMainPanel);
            this.RegisterEvent<SetBattleSkillPanelEvent>(_OnSetBattleSkillPanel);
            this.RegisterEvent<BattleEndedPerformEvent>(_OnBattleEndedPerform);
        }

        private void OnDisable()
        {
            _mainPanel.gameObject.SetActive(false);
            _skillPanel.gameObject.SetActive(false);
            this.UnRegisterEvent<ActionEndedEvent>(_OnActionEnded);
            this.UnRegisterEvent<SetBattleMainPanelEvent>(_OnSetBattleMainPanel);
            this.UnRegisterEvent<SetBattleSkillPanelEvent>(_OnSetBattleSkillPanel);
            this.UnRegisterEvent<BattleEndedPerformEvent>(_OnBattleEndedPerform);
        }

        private void _OnActionEnded(ActionEndedEvent e)
        {
            UIBattleActionWindowWrapper.GetInstance().Hide();
        }

        private void _OnActionStartedPerform(ActionStartedPerformEvent e)
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            if (!characterSystem.TryGetCharacter(e.characterInstanceId, out var character))
            {
                return;
            }
            if (!character.IsTeammate)
            {
                return;
            }
            UIBattleActionWindowWrapper.GetInstance().Show();
        }

        private void _OnSetBattleMainPanel(SetBattleMainPanelEvent e)
        {
            if (_mainPanel == null)
            {
                return;
            }
            if (e.open)
            {
                _mainPanel.gameObject.SetActive(true);
            }
            else
            {
                _mainPanel.gameObject.SetActive(false);
            }
        }

        private void _OnSetBattleSkillPanel(SetBattleSkillPanelEvent e)
        {
            if (_skillPanel == null)
            {
                return;
            }
            if (e.open)
            {
                _skillPanel.gameObject.SetActive(true);
            }
            else
            {
                _skillPanel.gameObject.SetActive(false);
            }
        }

        private void _OnBattleEndedPerform(BattleEndedPerformEvent e)
        {
            UIBattleActionWindowWrapper.GetInstance().Hide();
        }
    }
}