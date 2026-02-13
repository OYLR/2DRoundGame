using GameLogic.Character;

namespace GameLogic.Character
{
    /// <summary>
    /// 攻击信息，封装计算伤害所需的所有参数
    /// </summary>
    public class AttackInfo
    {
        /// <summary>
        /// 攻击者运行时数据
        /// </summary>
        public ICharacterRuntimeData AttackerData { get; private set; }

        /// <summary>
        /// 目标运行时数据
        /// </summary>
        public ICharacterRuntimeData TargetData { get; private set; }

        /// <summary>
        /// 伤害类型
        /// </summary>
        public cfg.AttackType DamageType { get; private set; }

        /// <summary>
        /// 基础伤害值
        /// </summary>
        public int BaseDamage { get; private set; }

        public AttackInfo(ICharacterRuntimeData attackerData, ICharacterRuntimeData targetData, cfg.AttackType damageType, int baseDamage)
        {
            AttackerData = attackerData;
            TargetData = targetData;
            DamageType = damageType;
            BaseDamage = baseDamage;
        }
    }
}
