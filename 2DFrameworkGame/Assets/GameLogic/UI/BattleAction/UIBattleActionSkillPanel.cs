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
    public interface IUIBattleActionSkillPanel : IController
    {
        public void SetCharacterId(int characterId);
    }

    public class UIBattleActionSkillPanel : MonoBehaviour, IUIBattleActionSkillPanel
    {
        [SerializeField]
        private ScrollRect _skillList;

        private int _characterId;

        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }

        public void SetCharacterId(int characterId)
        {
            _characterId = characterId;
        }

        private void Awake()
        {
            this.RegisterEvent<PlayerChangeSkillCastModeEvent>(_OnPlayerChangeSkillCastMode);
        }

        private void OnDestroy()
        {
            this.UnRegisterEvent<PlayerChangeSkillCastModeEvent>(_OnPlayerChangeSkillCastMode);
        }

        private void OnEnable()
        {
            this.GetSystem<IInputSystem>().BattleBack.performed += _OnBattleBackPerformed;
            _RefreshSkillList();
        }

        private void OnDisable()
        {
            this.GetSystem<IInputSystem>().BattleBack.performed -= _OnBattleBackPerformed;
        }

        private void _OnBattleBackPerformed(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            this.SendCommand(new SetBattleSkillPanelCommand(false));
            this.SendCommand(new SetBattleMainPanelCommand(true));
        }

        private void _OnPlayerChangeSkillCastMode(PlayerChangeSkillCastModeEvent e)
        {
            if (e.isSkillCastMode)
            {
                this.SendCommand(new SetBattleSkillPanelCommand(false));
            }
            else
            {
                this.SendCommand(new SetBattleSkillPanelCommand(true));
            }
        }

        private async void _RefreshSkillList()
        {
            var resourceUtility = Framework.Interface.GetUtility<IResourceUtility>();
            var uiSystem = Framework.Interface.GetSystem<IUISystem>();
            foreach (Transform child in _skillList.content)
            {
                resourceUtility.DestroyGameObject(child.gameObject);
            }
            if (!this.GetSystem<ICharacterSystem>().TryGetCharacter(_characterId, out var character))
            {
                this.GetUtility<ILogicUtility>().LogError("UIBattleActionSkillPanel", "_RefreshSkillList", $"无法获取角色数据，角色ID: {_characterId}");
                return;
            }
            List<int> skillIds = this.GetUtility<ICharacterUtility>().GetCharacterSkills(character.TemplateId, character.Level);
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            foreach (var skillId in skillIds)
            {
                var skillConfig = tables.TbSkill.GetOrDefault(skillId);
                if (skillConfig == null)
                {
                    this.GetUtility<ILogicUtility>().LogError("UIBattleActionSkillPanel", "_RefreshSkillList", $"无法获取技能配置，技能ID: {skillId}");
                    continue;
                }
                var skillWidgetGO = await uiSystem.LoadWidgetAsync("UIBattleActionSkillWidget.prefab", _skillList.content);
                if (skillWidgetGO == null || !skillWidgetGO.TryGetComponent<IUIBattleActionSkillWidget>(out var skillWidget))
                {
                    this.GetUtility<ILogicUtility>().LogError("UIBattleActionSkillPanel", "_RefreshSkillList", "实例化技能Widget失败");
                    continue;
                }
                skillWidget.SetSkillDisplay(skillConfig, _characterId);
            }
        }
    }
}