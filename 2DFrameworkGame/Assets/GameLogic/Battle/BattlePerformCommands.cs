using QFramework;

namespace GameLogic.Battle
{
    /// <summary>
    /// 表现层通知：当前表演事件已结束（用于驱动 BattlePerformSystem 播放下一个）。
    /// </summary>
    public class FinishBattlePerformCommand : AbstractCommand
    {
        private readonly int _performId;

        public FinishBattlePerformCommand(int performId)
        {
            _performId = performId;
        }

        protected override void OnExecute()
        {
            this.GetSystem<IBattlePerformSystem>().FinishPerform(_performId);
        }
    }
}
