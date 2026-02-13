using GameFramework;
using GameFramework.Config;
using GameLogic.Character;
using UnityEngine;

namespace GameLogic.Equipment
{
    /// <summary>
    /// 基于 Luban 配置的装备属性提供者
    /// </summary>
    public class LubanEquipmentStatsProvider : StatsModifierProviderBase
    {
        public override StatsModifierType ModifierType => StatsModifierType.Equipment;

        public LubanEquipmentStatsProvider(ICharacterRuntimeData characterData) : base(characterData)
        {

        }

        public override void UpdateModifier()
        {
            var stats = CharacterStats.Zero;
            var equipmentSystem = Logic.Interface.GetSystem<IEquipmentSystem>();
            var equippedIds = equipmentSystem.GetEquippedEquipments(_characterData.InstanceId);
            for (int i = 0; i < equippedIds.Count; i++)
            {
                stats += _GetEquipmentModifier(equippedIds[i]);
            }
            StatsModifier = stats;
        }

        private CharacterStats _GetEquipmentModifier(int equipmentId)
        {
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            var tb = tables.TbEquipment;

            var row = tb.GetOrDefault(equipmentId);
            if (row == null)
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("LubanEquipmentStatsProvider", "ConfigSystem", $"找不到装备属性。equipmentId={equipmentId}。" +
                               $" 请检查是否已生成 bytes 到 Resources/Config/equipment_tbequipment.bytes，以及表内是否存在该 Id。");
                return CharacterStats.Zero;
            }

            return new CharacterStats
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
