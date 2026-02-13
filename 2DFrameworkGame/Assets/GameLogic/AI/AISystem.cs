using System.Collections.Generic;
using QFramework;
using GameFramework;
using GameLogic.Character;

namespace GameLogic.AI
{
    /// <summary>
    /// AI系统接口
    /// </summary>
    public interface IAISystem : ISystem
    {
        /// <summary>
        /// 注册AI角色
        /// </summary>
        void RegisterAI(int characterInstanceId, IAICharacterBrain brain);
    }

    /// <summary>
    /// AI系统实现
    /// </summary>
    public class AISystem : AbstractSystem, IAISystem
    {
        private Dictionary<int, IAICharacterBrain> _aiBrains;

        protected override void OnInit()
        {
            _aiBrains = new Dictionary<int, IAICharacterBrain>();

            // 监听角色回合开始事件
            this.RegisterEvent<Battle.ActionStartedEvent>(_OnActionStarted);
            this.RegisterEvent<Battle.BattleEndedEvent>(_OnBattleEnded);
        }

        protected override void OnDeinit()
        {
            this.UnRegisterEvent<Battle.ActionStartedEvent>(_OnActionStarted);
            this.UnRegisterEvent<Battle.BattleEndedEvent>(_OnBattleEnded);

            _aiBrains?.Clear();
            _aiBrains = null;

            this.GetUtility<ILogicUtility>().Log("AISystem", "System", "已卸载。");
        }

        public void RegisterAI(int characterInstanceId, IAICharacterBrain brain)
        {
            if (brain == null)
            {
                this.GetUtility<ILogicUtility>().LogWarning("AISystem", "RegisterAI", 
                    $"尝试注册null的AI，characterInstanceId={characterInstanceId}");
                return;
            }

            _aiBrains[characterInstanceId] = brain;
            brain.Initialize(characterInstanceId);
            this.GetUtility<ILogicUtility>().Log("AISystem", "RegisterAI", 
                $"已注册AI角色，characterInstanceId={characterInstanceId}");
        }

        private void _OnActionStarted(Battle.ActionStartedEvent e)
        {
            // 检查是否有对应的AI
            if (!_aiBrains.TryGetValue(e.characterInstanceId, out var brain))
            {
                // 不是AI角色，忽略
                return;
            }

            // 检查AI角色是否存在
            var characterSystem = this.GetSystem<ICharacterSystem>();
            if (!characterSystem.TryGetCharacter(e.characterInstanceId, out var character))
            {
                this.GetUtility<ILogicUtility>().LogWarning("AISystem", "OnActionStarted",
                    $"AI角色不存在，characterInstanceId={e.characterInstanceId}");
                return;
            }

            this.GetUtility<ILogicUtility>().Log("AISystem", "OnActionStarted",
                $"触发AI决策，characterInstanceId={e.characterInstanceId}");

            // 触发AI决策
            brain.Think();
        }

        private void _OnBattleEnded(Battle.BattleEndedEvent e)
        {
            _aiBrains.Clear();
            this.GetUtility<ILogicUtility>().Log("AISystem", "ClearAllAI", "已清空所有AI角色。");
        }
    }
}
