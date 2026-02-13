using System;
using System.Collections.Generic;
using GameLogic.Character;
using GameLogic.Skill;
using QFramework;

namespace GameLogic.Battle
{
    public interface IBattlePerformSystem : ISystem
    {
        void FinishPerform(int performId);
    }

    public class BattlePerformSystem : AbstractSystem, IBattlePerformSystem
    {
        private struct PerformRequest
        {
            public int PerformId;
            public Action SendPerformEvent;
            public Action OnPerformFinished;
        }

        private Queue<PerformRequest> _performQueue;
        private bool _isPerforming;
        private int _currentPerformId;
        private int _nextPerformId;
        private PerformRequest? _currentRequest;

        protected override void OnInit()
        {
            _performQueue = new Queue<PerformRequest>();
            _isPerforming = false;
            _currentPerformId = -1;
            _nextPerformId = 1;
            _currentRequest = null;

            this.RegisterEvent<CharacterMovedEvent>(_OnCharacterMoved);
            this.RegisterEvent<SkillUsedEvent>(_OnSkillUsed);
            this.RegisterEvent<CharacterDecHpEvent>(_OnCharacterDecHp);
            this.RegisterEvent<CharacterDeadEvent>(_OnCharacterDead);
            this.RegisterEvent<ActionStartedEvent>(_OnActionStarted);
            this.RegisterEvent<BattleEndedEvent>(_OnBattleEnded);
        }

        protected override void OnDeinit()
        {
            this.UnRegisterEvent<CharacterMovedEvent>(_OnCharacterMoved);
            this.UnRegisterEvent<SkillUsedEvent>(_OnSkillUsed);
            this.UnRegisterEvent<CharacterDecHpEvent>(_OnCharacterDecHp);
            this.UnRegisterEvent<CharacterDeadEvent>(_OnCharacterDead);
            this.UnRegisterEvent<ActionStartedEvent>(_OnActionStarted);
            this.UnRegisterEvent<BattleEndedEvent>(_OnBattleEnded);

            _performQueue?.Clear();
            _performQueue = null;
            _isPerforming = false;
            _currentPerformId = -1;
            _nextPerformId = 0;
            _currentRequest = null;

            this.GetUtility<ILogicUtility>().Log("BattlePerformSystem", "BattlePerformSystem", "已卸载。");
        }

        private void _OnCharacterMoved(CharacterMovedEvent e)
        {
            int performId = _nextPerformId++;
            _performQueue.Enqueue(new PerformRequest
            {
                PerformId = performId,
                SendPerformEvent = () =>
                {
                    this.SendEvent(new CharacterMovedPerformEvent
                    {
                        performId = performId,
                        characterInstanceId = e.characterInstanceId,
                        from = e.from,
                        to = e.to,
                        distance = e.distance,
                        path = e.path
                    });
                },
                OnPerformFinished = () =>
                {
                    this.SendEvent(new CharacterMovedPerformEndEvent());
                }
            });

            _TryStartNextPerform();
        }

        private void _OnSkillUsed(SkillUsedEvent e)
        {
            int performId = _nextPerformId++;
            _performQueue.Enqueue(new PerformRequest
            {
                PerformId = performId,
                SendPerformEvent = () =>
                {
                    this.SendEvent(new SkillUsedPerformEvent
                    {
                        performId = performId,
                        casterInstanceId = e.casterInstanceId,
                        config = e.config,
                        position = e.position,
                        direction = e.direction
                    });
                }
            });

            _TryStartNextPerform();
        }

        private void _OnCharacterDecHp(CharacterDecHpEvent e)
        {
            int performId = _nextPerformId++;
            _performQueue.Enqueue(new PerformRequest
            {
                PerformId = performId,
                SendPerformEvent = () =>
                {
                    this.SendEvent(new CharacterDecHpPerformEvent
                    {
                        performId = performId,
                        characterInstanceId = e.characterInstanceId,
                        prevHp = e.prevHp,
                        curHp = e.curHp
                    });
                }
            });

            _TryStartNextPerform();
        }

        private void _OnCharacterDead(CharacterDeadEvent e)
        {
            int performId = _nextPerformId++;
            _performQueue.Enqueue(new PerformRequest
            {
                PerformId = performId,
                SendPerformEvent = () =>
                {
                    this.SendEvent(new CharacterDeadPerformEvent
                    {
                        performId = performId,
                        characterInstanceId = e.characterInstanceId
                    });
                }
            });

            _TryStartNextPerform();
        }

        private void _OnActionStarted(ActionStartedEvent e)
        {
            int performId = _nextPerformId++;
            _performQueue.Enqueue(new PerformRequest
            {
                PerformId = performId,
                SendPerformEvent = () =>
                {
                    this.SendEvent(new ActionStartedPerformEvent
                    {
                        performId = performId,
                        characterInstanceId = e.characterInstanceId
                    });
                    FinishPerform(performId);
                }
            });

            _TryStartNextPerform();
        }

        private void _OnBattleEnded(BattleEndedEvent e)
        {
            int performId = _nextPerformId++;
            _performQueue.Enqueue(new PerformRequest
            {
                PerformId = performId,
                SendPerformEvent = () =>
                {
                    this.SendEvent(new BattleEndedPerformEvent
                    {
                        performId = performId,
                        playerWin = e.playerWin
                    });
                    FinishPerform(performId);
                }
            });

            _TryStartNextPerform();
        }

        public void FinishPerform(int performId)
        {
            if (!_isPerforming)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattlePerformSystem", "FinishPerform",
                    $"收到结束通知但当前没有表演在进行中。performId={performId}");
                return;
            }

            if (performId != _currentPerformId)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattlePerformSystem", "FinishPerform",
                    $"结束通知的performId不匹配当前表演。current={_currentPerformId}, received={performId}");
                return;
            }

            _isPerforming = false;
            _currentPerformId = -1;

            // 调用表演结束回调（在下一个表演开始前）
            _currentRequest?.OnPerformFinished?.Invoke();
            _currentRequest = null;

            _TryStartNextPerform();
        }

        private void _TryStartNextPerform()
        {
            if (_isPerforming)
            {
                return;
            }

            if (_performQueue.Count <= 0)
            {
                return;
            }

            var request = _performQueue.Dequeue();
            _isPerforming = true;
            _currentPerformId = request.PerformId;
            _currentRequest = request;
            request.SendPerformEvent?.Invoke();
        }
    }
}
