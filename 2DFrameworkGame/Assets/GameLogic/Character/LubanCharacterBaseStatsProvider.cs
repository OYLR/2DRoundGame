using System;
using GameFramework;
using GameFramework.Config;
using UnityEngine;

namespace GameLogic.Character
{
    public class LubanCharacterBaseStatsProvider : StatsModifierProviderBase
    {
        public override StatsModifierType ModifierType => StatsModifierType.Base;

        public LubanCharacterBaseStatsProvider(ICharacterRuntimeData characterData) : base(characterData)
        {

        }

        public override void UpdateModifier()
        {
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            var tb = tables.TbCharacterLevelStats;

            var row = tb.Get(_characterData.TemplateId, _characterData.Level);
            if (row == null)
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("LubanCharacterBaseStatsProvider", "ConfigSystem", $"找不到角色基础属性。templateId={_characterData.TemplateId}, level={_characterData.Level}。" +
                               $" 请检查是否已生成 bytes 到 Resources/Config/character_tbcharacterlevel.bytes，以及表内是否存在对应 (Id, Level) 组合。\n" +
                               $"注意：当前 TbCharacterLevel 采用联合主键 (Id, Level)。");
                StatsModifier = CharacterStats.Zero;
                return;
            }

            StatsModifier = new CharacterStats
            {
                HpMax = row.Hp,
                MpMax = row.Mp,
                StaminaMax = row.Stamina,
                Move = row.Move,
                ActionPoints = row.Ap,
                Dexterity = row.Dexterity,
                PhysicalAttack = row.PhysicalAttack,
                MagicAttack = row.MagicAttack,
                PhysicalDefense = row.PhysicalDefense,
                MagicDefense = row.MagicDefense,
            };
        }
    }
}
