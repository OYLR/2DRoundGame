using GameFramework;
using GameFramework.Config;
using UnityEngine;
using GameLogic.Character;
using QFramework;
namespace GameLogic.Buff
{
    /// <summary>
    /// 从 Luban 配置读取 Buff 的属性加成
    /// 注意：这个类只负责从配置计算单个 Buff 的属性加成，
    /// 实际的 Buff 持续时间和叠加逻辑由 BuffSystem 管理
    /// </summary>
    public class LubanBuffStatsProvider : StatsModifierProviderBase
    {
        public override StatsModifierType ModifierType => StatsModifierType.Buff;

        private cfg.buff.Buff _buffConfig;

        public LubanBuffStatsProvider(ICharacterRuntimeData characterData, cfg.buff.Buff buffConfig) : base(characterData)
        {
            _buffConfig = buffConfig;
        }

        public override void UpdateModifier()
        {
            if (_buffConfig == null)
            {
                return;
            }
            StatsModifier = CharacterStats.Zero;
            if (_buffConfig.BuffParams.Length < 2)
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("LubanBuffStatsProvider", "ConfigSystem", $"BuffParams 长度不足。buffId={_buffConfig.Id}。");
                return;
            }
            switch (_buffConfig.BuffType)
            {
                case cfg.buff.BuffType.CharacterStatNum:
                    _SetCharacterStatsValueByType((cfg.buff.CharacterStatType)_buffConfig.BuffParams[0], _buffConfig.BuffParams[1]);
                    break;
                case cfg.buff.BuffType.CharacterStatPermyriad:
                    var statType = (cfg.buff.CharacterStatType)_buffConfig.BuffParams[0];
                    int currentValue = _GetCharacterStatsValueByType(statType);
                    long delta = (long)currentValue * _buffConfig.BuffParams[1] / 10000;
                    _SetCharacterStatsValueByType(statType, (int)delta);
                    break;
                default:
                    Logic.Interface.GetUtility<ILogicUtility>().LogWarning("LubanBuffStatsProvider", "LubanBuffStatsProvider", $"未处理的 BuffType={_buffConfig.BuffType}（buffId={_buffConfig.Id}）");
                    StatsModifier = CharacterStats.Zero;
                    break;
            }
        }

        private void _SetCharacterStatsValueByType(cfg.buff.CharacterStatType statType, int value)
        {
            var result = CharacterStats.Zero;
            switch (statType)
            {
                case cfg.buff.CharacterStatType.MaxHp:
                    result.HpMax = value;
                    break;
                case cfg.buff.CharacterStatType.MaxMp:
                    result.MpMax = value;
                    break;
                case cfg.buff.CharacterStatType.MaxStamina:
                    result.StaminaMax = value;
                    break;
                case cfg.buff.CharacterStatType.MaxActionPoints:
                    result.ActionPoints = value;
                    break;
                case cfg.buff.CharacterStatType.PhysicalAttack:
                    result.PhysicalAttack = value;
                    break;
                case cfg.buff.CharacterStatType.MagicAttack:
                    result.MagicAttack = value;
                    break;
                case cfg.buff.CharacterStatType.PhysicalDefense:
                    result.PhysicalDefense = value;
                    break;
                case cfg.buff.CharacterStatType.MagicDefense:
                    result.MagicDefense = value;
                    break;
                case cfg.buff.CharacterStatType.Move:
                    result.Move = value;
                    break;
                case cfg.buff.CharacterStatType.Dexterity:
                    result.Dexterity = value;
                    break;
                default:
                    Logic.Interface.GetUtility<ILogicUtility>().LogWarning("LubanBuffStatsProvider", "LubanBuffStatsProvider", $"未处理的 CharacterStatType={statType}（buffId={_buffConfig.Id}）");
                    break;
            }
            StatsModifier = result;
        }

        private int _GetCharacterStatsValueByType(cfg.buff.CharacterStatType statType)
        {
            switch (statType)
            {
                case cfg.buff.CharacterStatType.MaxHp:
                    return StatsModifier.HpMax;
                case cfg.buff.CharacterStatType.MaxMp:
                    return StatsModifier.MpMax;
                case cfg.buff.CharacterStatType.MaxStamina:
                    return StatsModifier.StaminaMax;
                case cfg.buff.CharacterStatType.MaxActionPoints:
                    return StatsModifier.ActionPoints;
                case cfg.buff.CharacterStatType.PhysicalAttack:
                    return StatsModifier.PhysicalAttack;
                case cfg.buff.CharacterStatType.MagicAttack:
                    return StatsModifier.MagicAttack;
                case cfg.buff.CharacterStatType.PhysicalDefense:
                    return StatsModifier.PhysicalDefense;
                case cfg.buff.CharacterStatType.MagicDefense:
                    return StatsModifier.MagicDefense;
                case cfg.buff.CharacterStatType.Move:
                    return StatsModifier.Move;
                case cfg.buff.CharacterStatType.Dexterity:
                    return StatsModifier.Dexterity;
                default:
                    Logic.Interface.GetUtility<ILogicUtility>().LogWarning("LubanBuffStatsProvider", "LubanBuffStatsProvider", $"未处理的 CharacterStatType={statType}（buffId={_buffConfig.Id}）");
                    return 0;
            }
        }
    }
}