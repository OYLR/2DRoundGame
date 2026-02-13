using GameFramework.UI;
using UnityEngine;
using UnityEngine.UI;
using GameLogic.Character;
using QFramework;
using GameLogic.Skill;
using GameLogic.Battle;

namespace GameLogic.UI
{
    public interface IUIBattleActionSkillWidget : IController
    {
        void SetSkillDisplay(cfg.skill.Skill config, int characterId);
        void OnClickUseSkill();
    }

    public class UIBattleActionSkillWidget : MonoBehaviour, IUIBattleActionSkillWidget
    {
        [SerializeField]
        private Text _skillName;
        [SerializeField]
        private Text _skillType;
        [SerializeField]
        private Text _skillDesc;
        [SerializeField]
        private Text _skillCost;
        [SerializeField]
        private Text _skillDelay;
        [SerializeField]
        private UIGrayscaleGroup _grayscaleGroup;
        [SerializeField]
        private Button _button;

        private int _characterId;
        private int _skillId;

        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }

        public void SetSkillDisplay(cfg.skill.Skill config, int characterId)
        {
            _characterId = characterId;
            _skillId = config.Id;
            _skillName.text = config.Name;
            _skillType.text = _GetSkillTypeName(config);
            _skillDesc.text = config.Desc;
            _skillCost.text = _GetSkillCostText(config);
            _skillDelay.text = $"延迟: {config.Delay}";
            bool canUseSkill = this.GetSystem<ISkillSystem>().CanUseSkill(characterId, config.Id);
            _grayscaleGroup.Apply(!canUseSkill);
            _button.enabled = canUseSkill;
        }

        public void OnClickUseSkill()
        {
            this.SendCommand(new SetSkillCastModeCommand(true, _characterId, _skillId));
        }

        private string _GetSkillTypeName(cfg.skill.Skill type)
        {
            switch (type.AttackType)
            {
                case cfg.AttackType.Physical:
                    return "物理技能";
                case cfg.AttackType.Magical:
                    return "魔法技能";
                default:
                    return "未知类型";
            }
        }

        private string _GetSkillCostText(cfg.skill.Skill config)
        {
            string costText = "";
            if (config.CostMp > 0)
            {
                costText += $"{config.CostMp}魔法";
            }
            if (config.CostStamina > 0)
            {
                if (costText.Length > 0)
                {
                    costText += "，";
                }
                costText += $"{config.CostStamina}体力";
            }
            return costText;
        }
    }
}