namespace GameLogic.Character
{
    /// <summary>
    /// 属性修饰符类型
    /// </summary>
    public enum StatsModifierType
    {
        Base,       // 基础属性
        Equipment,  // 装备属性
        Buff,       // Buff属性
    }

    /// <summary>
    /// 统一的属性修饰符提供者接口
    /// </summary>
    public interface IStatsModifierProvider
    {
        StatsModifierType ModifierType { get; }

        CharacterStats StatsModifier { get; }
    }

    public abstract class StatsModifierProviderBase : IStatsModifierProvider
    {
        public abstract StatsModifierType ModifierType { get; }

        public CharacterStats StatsModifier { get; protected set; }

        protected ICharacterRuntimeData _characterData;

        public StatsModifierProviderBase(ICharacterRuntimeData characterData)
        {
            _characterData = characterData;
            StatsModifier = CharacterStats.Zero;
        }

        public void UpdateModifierAndSendEvent()
        {
            UpdateModifier();
            Logic.Interface.SendEvent(new NotifyUpdateFinalStatsEvent { characterData = _characterData });
        }

        public abstract void UpdateModifier();
    }
}
