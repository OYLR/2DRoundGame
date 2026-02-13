using QFramework;

namespace GameLogic.Item
{
    /// <summary>
    /// 获得道具命令
    /// </summary>
    public class GainItemCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _itemId;
        private readonly int _count;

        public GainItemCommand(int characterInstanceId, int itemId, int count = 1)
        {
            _characterInstanceId = characterInstanceId;
            _itemId = itemId;
            _count = count;
        }

        protected override void OnExecute()
        {
            this.GetSystem<IItemSystem>().GainItem(_characterInstanceId, _itemId, _count);
        }
    }

    /// <summary>
    /// 失去道具命令
    /// </summary>
    public class LoseItemCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _itemId;
        private readonly int _count;

        public LoseItemCommand(int characterInstanceId, int itemId, int count = 1)
        {
            _characterInstanceId = characterInstanceId;
            _itemId = itemId;
            _count = count;
        }

        protected override void OnExecute()
        {
            this.GetSystem<IItemSystem>().LoseItem(_characterInstanceId, _itemId, _count);
        }
    }

    /// <summary>
    /// 使用道具命令
    /// </summary>
    public class UseItemCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _itemId;
        private readonly int _targetCharacterInstanceId;

        public UseItemCommand(int characterInstanceId, int itemId, int targetCharacterInstanceId = -1)
        {
            _characterInstanceId = characterInstanceId;
            _itemId = itemId;
            _targetCharacterInstanceId = targetCharacterInstanceId;
        }

        protected override void OnExecute()
        {
            this.GetSystem<IItemSystem>().UseItem(_characterInstanceId, _itemId, _targetCharacterInstanceId);
        }
    }
}
