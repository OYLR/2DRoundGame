namespace GameLogic.Character
{
    /// <summary>
    /// 更新角色属性事件
    /// </summary>
    public struct NotifyUpdateFinalStatsEvent
    {
        public ICharacterRuntimeData characterData;
    }

    public struct UpdateFinalStatsEndEvent
    {
        public int characterInstanceId;
        public CharacterStats prevStats;
        public CharacterStats curStats;
    }

    /// <summary>
    /// 更新角色装备属性加成事件
    /// </summary>
    public struct UpdateEquipmentStatsEvent
    {
        public int characterInstanceId;
    }

    public struct CharacterDecHpEvent
    {
        public int characterInstanceId;
        public int prevHp;
        public int curHp;
    }

    /// <summary>
    /// 角色死亡事件
    /// </summary>
    public struct CharacterDeadEvent
    {
        public int characterInstanceId;
    }
}
