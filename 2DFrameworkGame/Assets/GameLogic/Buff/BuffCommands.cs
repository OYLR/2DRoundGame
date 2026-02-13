using QFramework;

namespace GameLogic.Buff
{
    /// <summary>
    /// 添加 Buff 命令
    /// </summary>
    public class AddBuffCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _buffId;
        private readonly int _sourceCharacterInstanceId;

        public AddBuffCommand(int characterInstanceId, int buffId, int sourceCharacterInstanceId = -1)
        {
            _characterInstanceId = characterInstanceId;
            _buffId = buffId;
            _sourceCharacterInstanceId = sourceCharacterInstanceId;
        }

        protected override void OnExecute()
        {
            var buffSystem = this.GetSystem<IBuffSystem>();
            // BuffSystem 会在状态变更后自动发送 BuffAddedEvent
            buffSystem.AddBuff(_characterInstanceId, _buffId, _sourceCharacterInstanceId);
        }
    }

    /// <summary>
    /// 移除 Buff 命令
    /// </summary>
    public class RemoveBuffCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _buffId;

        public RemoveBuffCommand(int characterInstanceId, int buffId)
        {
            _characterInstanceId = characterInstanceId;
            _buffId = buffId;
        }

        protected override void OnExecute()
        {
            var buffSystem = this.GetSystem<IBuffSystem>();
            // BuffSystem 会在状态变更后自动发送 BuffRemovedEvent
            buffSystem.RemoveBuff(_characterInstanceId, _buffId);
        }
    }
}
