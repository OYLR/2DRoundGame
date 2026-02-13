using QFramework;
using GameLogic.Battle;

namespace GameLogic.Character
{
    /// <summary>
    /// 注册角色属性修改器提供者命令
    /// </summary>
    public class RegisterStatsModifierProviderCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly StatsModifierProviderBase _statsModifierProvider;

        public RegisterStatsModifierProviderCommand(int characterInstanceId, StatsModifierProviderBase statsModifierProvider)
        {
            _characterInstanceId = characterInstanceId;
            _statsModifierProvider = statsModifierProvider;
        }

        protected override void OnExecute()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            characterSystem.RegisterStatsModifierProvider(_characterInstanceId, _statsModifierProvider);
        }
    }

    /// <summary>
    /// 注销角色属性修改器提供者命令
    /// </summary>
    public class UnregisterStatsModifierProviderCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly StatsModifierProviderBase _statsModifierProvider;

        public UnregisterStatsModifierProviderCommand(int characterInstanceId, StatsModifierProviderBase statsModifierProvider)
        {
            _characterInstanceId = characterInstanceId;
            _statsModifierProvider = statsModifierProvider;
        }

        protected override void OnExecute()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            characterSystem.UnregisterStatsModifierProvider(_characterInstanceId, _statsModifierProvider);
        }
    }

    /// <summary>
    /// 设置角色生命值命令（支持直接设置或增减）
    /// </summary>
    public class SetHpCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _value;
        private readonly bool _isDelta; // true=增减，false=直接设置

        public SetHpCommand(int characterInstanceId, int value, bool isDelta = false)
        {
            _characterInstanceId = characterInstanceId;
            _value = value;
            _isDelta = isDelta;
        }

        protected override void OnExecute()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();

            if (_isDelta)
            {
                // 增减模式：获取当前值后加减
                if (characterSystem.TryGetCharacter(_characterInstanceId, out var character))
                {
                    int newHp = character.Hp + _value;
                    characterSystem.SetHp(_characterInstanceId, newHp);
                }
            }
            else
            {
                // 直接设置模式
                characterSystem.SetHp(_characterInstanceId, _value);
            }
        }
    }

    /// <summary>
    /// 设置角色魔法值命令
    /// </summary>
    public class SetMpCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _mp;

        public SetMpCommand(int characterInstanceId, int mp)
        {
            _characterInstanceId = characterInstanceId;
            _mp = mp;
        }

        protected override void OnExecute()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            characterSystem.SetMp(_characterInstanceId, _mp);
        }
    }

    /// <summary>
    /// 设置角色体力值命令
    /// </summary>
    public class SetStaminaCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _stamina;

        public SetStaminaCommand(int characterInstanceId, int stamina)
        {
            _characterInstanceId = characterInstanceId;
            _stamina = stamina;
        }

        protected override void OnExecute()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            characterSystem.SetStamina(_characterInstanceId, _stamina);
        }
    }

    /// <summary>
    /// 增加角色生命值命令
    /// </summary>
    public class AddHpCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _deltaHp;

        public AddHpCommand(int characterInstanceId, int deltaHp)
        {
            _characterInstanceId = characterInstanceId;
            _deltaHp = deltaHp;
        }

        protected override void OnExecute()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            characterSystem.AddHp(_characterInstanceId, _deltaHp);
        }
    }

    /// <summary>
    /// 减少角色生命值命令
    /// </summary>
    public class DecHpCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _deltaHp;

        public DecHpCommand(int characterInstanceId, int deltaHp)
        {
            _characterInstanceId = characterInstanceId;
            _deltaHp = deltaHp;
        }

        protected override void OnExecute()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            characterSystem.DecHp(_characterInstanceId, _deltaHp);
        }
    }

    /// <summary>
    /// 增加角色魔法值命令
    /// </summary>
    public class AddMpCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _deltaMp;

        public AddMpCommand(int characterInstanceId, int deltaMp)
        {
            _characterInstanceId = characterInstanceId;
            _deltaMp = deltaMp;
        }

        protected override void OnExecute()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            characterSystem.AddMp(_characterInstanceId, _deltaMp);
        }
    }

    /// <summary>
    /// 减少角色魔法值命令
    /// </summary>
    public class DecMpCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _deltaMp;

        public DecMpCommand(int characterInstanceId, int deltaMp)
        {
            _characterInstanceId = characterInstanceId;
            _deltaMp = deltaMp;
        }

        protected override void OnExecute()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            characterSystem.DecMp(_characterInstanceId, _deltaMp);
        }
    }

    /// <summary>
    /// 增加角色体力值命令
    /// </summary>
    public class AddStaminaCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _deltaStamina;

        public AddStaminaCommand(int characterInstanceId, int deltaStamina)
        {
            _characterInstanceId = characterInstanceId;
            _deltaStamina = deltaStamina;
        }

        protected override void OnExecute()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            characterSystem.AddStamina(_characterInstanceId, _deltaStamina);
        }
    }

    /// <summary>
    /// 减少角色体力值命令
    /// </summary>
    public class DecStaminaCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _deltaStamina;

        public DecStaminaCommand(int characterInstanceId, int deltaStamina)
        {
            _characterInstanceId = characterInstanceId;
            _deltaStamina = deltaStamina;
        }

        protected override void OnExecute()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            characterSystem.DecStamina(_characterInstanceId, _deltaStamina);
        }
    }

    public class AttackCharacterCommand : AbstractCommand
    {
        private readonly int _attackerId;
        private readonly int _targetId;
        private readonly cfg.AttackType _damageType;
        private readonly int _baseDamage;

        public AttackCharacterCommand(int attackerId, int targetId, cfg.AttackType damageType, int baseDamage)
        {
            _attackerId = attackerId;
            _targetId = targetId;
            _damageType = damageType;
            _baseDamage = baseDamage;
        }

        protected override void OnExecute()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            var battleSystem = this.GetSystem<IBattleSystem>();
            
            if (!characterSystem.TryGetCharacter(_attackerId, out var attackerData))
            {
                this.GetUtility<ILogicUtility>().LogError("AttackCharacterCommand", "OnExecute", $"找不到攻击者角色实例ID={_attackerId} 的角色数据。");
                return;
            }
            
            if (!characterSystem.TryGetCharacter(_targetId, out var targetData))
            {
                this.GetUtility<ILogicUtility>().LogError("AttackCharacterCommand", "OnExecute", $"找不到目标角色实例ID={_targetId} 的角色数据。");
                return;
            }
            
            if (!battleSystem.TryGetBattleCharacterData(_targetId, out var targetBattleData))
            {
                this.GetUtility<ILogicUtility>().LogError("AttackCharacterCommand", "OnExecute", $"找不到目标角色实例ID={_targetId} 的战斗数据。");
                return;
            }

            var attackInfo = new AttackInfo(
                attackerData: attackerData,
                targetData: targetData,
                damageType: _damageType,
                baseDamage: _baseDamage
            );
            
            var damageVal = Logic.Interface.GetUtility<ICharacterUtility>().CalculateDamage(attackInfo);
            characterSystem.DecHp(targetData.InstanceId, damageVal);
        }
    }
}
