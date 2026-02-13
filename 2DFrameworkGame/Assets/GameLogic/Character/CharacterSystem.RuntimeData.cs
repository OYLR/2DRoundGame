using System;
using System.Collections.Generic;
using GameFramework;
using GameFramework.Config;
using GameLogic.Equipment;

namespace GameLogic.Character
{
    public interface ICharacterRuntimeData
    {
        int InstanceId { get; }
        int TemplateId { get; }

        int Exp { get; }
        int Level { get; }

        int Hp { get; }
        int Mp { get; }
        int Stamina { get; }

        CharacterStats FinalStats { get; }
        bool IsTeammate { get; }
        bool IsDead { get; }
    }

    public partial class CharacterSystem
    {
        private class RuntimeData : ICharacterRuntimeData
        {
            public int InstanceId { get; }
            public int TemplateId { get; }

            public int Exp { get; private set; }
            public int Level { get; private set; }

            public int Hp { get; private set; }
            public int Mp { get; private set; }
            public int Stamina { get; private set; }

            public CharacterStats FinalStats { get; private set; }

            private List<StatsModifierProviderBase> _statsModifierProviders = new List<StatsModifierProviderBase>();
            private int _maxLevel;
            public LubanCharacterBaseStatsProvider BaseStatsProvider { get; private set; }
            public LubanEquipmentStatsProvider EquipmentStatsProvider { get; private set; }

            public bool IsTeammate { get; private set; }
            public bool IsDead => Hp <= 0;

            public RuntimeData(
                int instanceId,
                int templateId,
                int level,
                int exp,
                bool isTeammate)
            {
                InstanceId = instanceId;
                TemplateId = templateId;
                IsTeammate = isTeammate;
                _maxLevel = Logic.Interface.GetUtility<ICharacterUtility>().GetCharacterMaxLevel(TemplateId);
                Level = Math.Clamp(level, 1, _maxLevel);
                Exp = Math.Clamp(exp, 0, _GetNextExp());
                BaseStatsProvider = new LubanCharacterBaseStatsProvider(this);
                RegisterStatsModifierProvider(BaseStatsProvider);
                EquipmentStatsProvider = new LubanEquipmentStatsProvider(this);
                RegisterStatsModifierProvider(EquipmentStatsProvider);
                Hp = FinalStats.HpMax;
                Mp = FinalStats.MpMax;
                Stamina = FinalStats.StaminaMax;
            }

            public void AddExp(int deltaExp)
            {
                if (Level >= _maxLevel)
                {
                    return;
                }
                Exp += deltaExp;
                while (true)
                {
                    int nextExp = _GetNextExp();
                    if (nextExp == 0)
                    {
                        // 已经升级到最高级
                        Exp = 0;
                        break;
                    }
                    if (Exp >= nextExp)
                    {
                        Exp -= nextExp;
                        Level = Math.Clamp(Level + 1, 1, _maxLevel);
                    }
                    else
                    {
                        break;
                    }
                }
            }

            private int _GetNextExp()
            {
                var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
                var tbCharacterLevelStats = tables.TbCharacterLevelStats;
                var characterLevelData = tbCharacterLevelStats.Get(TemplateId, Level);
                if (characterLevelData == null)
                {
                    throw new Exception($"CharacterRuntimeData.GetMaxExp: Character level data not found for TemplateId {TemplateId}, Level {Level}");
                }
                return characterLevelData.NextExp;
            }

            public void SetHp(int value)
            {
                Hp = Math.Clamp(value, 0, FinalStats.HpMax);
            }

            public void SetMp(int value)
            {
                Mp = Math.Clamp(value, 0, FinalStats.MpMax);
            }

            public void SetStamina(int value)
            {
                Stamina = Math.Clamp(value, 0, FinalStats.StaminaMax);
            }

            public void RecalculateFinalStats()
            {
                var prevStats = FinalStats;
                FinalStats = CharacterStats.Zero;

                // 遍历所有 Provider，根据类型分配属性
                for (int i = 0; i < _statsModifierProviders.Count; i++)
                {
                    var provider = _statsModifierProviders[i];
                    var modifier = provider.StatsModifier;
                    FinalStats += modifier;
                }

                Hp = Math.Clamp(Hp, 0, FinalStats.HpMax);
                Mp = Math.Clamp(Mp, 0, FinalStats.MpMax);
                Stamina = Math.Clamp(Stamina, 0, FinalStats.StaminaMax);
                Logic.Interface.SendEvent(new UpdateFinalStatsEndEvent
                {
                    characterInstanceId = InstanceId,
                    prevStats = prevStats,
                    curStats = FinalStats,
                });
            }

            public void RegisterStatsModifierProvider(StatsModifierProviderBase provider)
            {
                if (provider == null)
                {
                    return;
                }
                _statsModifierProviders.Add(provider);
                provider.UpdateModifierAndSendEvent();
            }

            public void UnregisterStatsModifierProvider(StatsModifierProviderBase provider)
            {
                if (provider == null)
                {
                    return;
                }
                _statsModifierProviders.Remove(provider);
                RecalculateFinalStats();
            }
        }
    }
}