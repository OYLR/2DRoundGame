using System.Collections.Generic;
using System.Linq;
using GameFramework.Config;
using GameLogic.Character;
using GameLogic.Item;
using GameLogic.Skill;
using QFramework;
using UnityEngine;
using GameFramework;
using System.Threading.Tasks;
using GameLogic.UI;
using GameLogic.Input;

namespace GameLogic.Battle
{
    /// <summary>
    /// 战斗系统接口
    /// </summary>
    public interface IBattleSystem : ISystem
    {
        public int? CurrentActCharacterId { get; }

        /// <summary>
        /// 开始战斗
        /// </summary>
        /// <param name="missionId">关卡ID</param>
        Task StartBattle(int missionId);
        /// <summary>
        /// 结束战斗
        /// </summary>
        void EndBattle(bool playerWin);
        /// <summary>
        /// 获取当前回合角色（需要行动的角色）
        /// </summary>
        /// <returns>角色实例ID，如果没有返回-1</returns>
        int GetCurrentTurnCharacter();

        /// <summary>
        /// 检查战斗是否结束
        /// </summary>
        bool IsBattleEnded();
        /// <summary>
        /// 跳过当前角色的行动
        /// </summary>
        void SkipAction(int characterInstanceId);

        public IReadOnlyList<int> GetPlayerCharacterIds();
        public IReadOnlyList<int> GetEnemyCharacterIds();
        public bool TryGetBattleCharacterData(int characterInstanceId, out IBattleCharacterData data);
    }

    public interface IBattleCharacterData
    {
        int CharacterInstanceId { get; }
        int Initiative { get; }
        int CurrentDelay { get; }
        int RemainingActionPoints { get; }
        int MovedDistance { get; }
        bool IsDead { get; }
    }

    /// <summary>
    /// 战斗系统实现
    /// </summary>
    public class BattleSystem : AbstractSystem, IBattleSystem
    {
        /// <summary>
        /// 战斗角色数据（运行时）
        /// </summary>
        private class BattleCharacterData : IBattleCharacterData
        {
            /// <summary>
            /// 角色实例ID
            /// </summary>
            public int CharacterInstanceId { get; set; }

            /// <summary>
            /// 先攻值（每回合计算，敏捷越高先攻值越高）
            /// </summary>
            public int Initiative { get; set; }

            /// <summary>
            /// 当前延迟值（行动后增加）
            /// </summary>
            public int CurrentDelay { get; set; }

            /// <summary>
            /// 剩余行动点数
            /// </summary>
            public int RemainingActionPoints { get; set; }

            /// <summary>
            /// 当前回合已移动距离
            /// </summary>
            public int MovedDistance { get; set; }

            /// <summary>
            /// 是否已阵亡
            /// </summary>
            public bool IsDead { get; set; }

            public BattleCharacterData(int characterInstanceId)
            {
                CharacterInstanceId = characterInstanceId;
                CurrentDelay = 0;
                RemainingActionPoints = 0;
                MovedDistance = 0;
                IsDead = false;
            }
        }

        public int? CurrentActCharacterId { get; private set; }
        private Dictionary<int, BattleCharacterData> _battleCharacters;
        private List<int> _playerCharacterIds;
        private List<int> _enemyCharacterIds;
        private int _currentRound;
        private int _currentDelay;
        private bool _isBattleActive;

        protected override void OnInit()
        {
            _battleCharacters = new Dictionary<int, BattleCharacterData>();
            _playerCharacterIds = new List<int>();
            _enemyCharacterIds = new List<int>();
            _currentRound = 0;
            _currentDelay = 0;
            CurrentActCharacterId = null;
            _isBattleActive = false;

            // 监听技能和道具使用事件
            this.RegisterEvent<SkillExecutedEvent>(_OnSkillExecuted);
            this.RegisterEvent<ItemUsedInBattleEvent>(_OnItemUsedInBattle);
            // 监听角色属性变化事件
            this.RegisterEvent<UpdateFinalStatsEndEvent>(_OnUpdateFinalStatsEnd);
            // 监听角色死亡事件
            this.RegisterEvent<CharacterDeadEvent>(_OnCharacterDead);
            this.RegisterEvent<CharacterMovedEvent>(_OnCharacterMoved);
        }

        protected override void OnDeinit()
        {
            // 取消注册事件
            this.UnRegisterEvent<SkillExecutedEvent>(_OnSkillExecuted);
            this.UnRegisterEvent<ItemUsedInBattleEvent>(_OnItemUsedInBattle);
            this.UnRegisterEvent<UpdateFinalStatsEndEvent>(_OnUpdateFinalStatsEnd);
            this.UnRegisterEvent<CharacterDeadEvent>(_OnCharacterDead);
            this.UnRegisterEvent<CharacterMovedEvent>(_OnCharacterMoved);

            _battleCharacters?.Clear();
            _battleCharacters = null;
            _playerCharacterIds?.Clear();
            _playerCharacterIds = null;
            _enemyCharacterIds?.Clear();
            _enemyCharacterIds = null;

            this.GetUtility<ILogicUtility>().Log("BattleSystem", "BattleSystem", "已卸载。");
        }

        public bool TryGetBattleCharacterData(int characterInstanceId, out IBattleCharacterData data)
        {
            _battleCharacters.TryGetValue(characterInstanceId, out var runtimeData);
            data = runtimeData;
            return runtimeData != null;
        }

        public async Task StartBattle(int missionId)
        {
            if (_isBattleActive)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleSystem", "Battle", "战斗已在进行中，无法开始新战斗。");
                return;
            }

            var configSystem = Framework.Interface.GetSystem<IConfigSystem>();
            var missionConfig = configSystem.GetTables().TbMission.GetOrDefault(missionId);
            if (missionConfig == null)
            {
                this.GetUtility<ILogicUtility>().LogError("BattleSystem", "Battle", $"无法找到关卡配置，missionId={missionId}");
                return;
            }

            // 添加角色
            Dictionary<int, Vector2Int> characterPositions = new Dictionary<int, Vector2Int>();
            _battleCharacters.Clear();
            _playerCharacterIds.Clear();
            _enemyCharacterIds.Clear();
            var characterSystem = this.GetSystem<ICharacterSystem>();
            for (int i = 0; i < missionConfig.Teammates.Length; i++)
            {
                var characterId = missionConfig.Teammates[i];
                if (characterSystem.TryGetTeammateByCharacterId(characterId, out var character))
                {
                    _playerCharacterIds.Add(character.InstanceId);
                    _battleCharacters[character.InstanceId] = new BattleCharacterData(character.InstanceId)
                    {
                        RemainingActionPoints = character.FinalStats.ActionPoints
                    };
                    Vector2Int pos = Vector2Int.zero;
                    pos.x = missionConfig.TeammateSpawnPosition[i].X;
                    pos.y = missionConfig.TeammateSpawnPosition[i].Y;
                    characterPositions[character.InstanceId] = pos;
                }
                else
                {
                    this.GetUtility<ILogicUtility>().LogError("BattleSystem", "Battle", $"找不到队友角色，characterId={characterId}");
                    continue;
                }
            }
            for (int i = 0; i < missionConfig.Enemies.Length; i++)
            {
                var characterId = missionConfig.Enemies[i];
                var characterLevel = missionConfig.EnemyLevel[i];
                int instanceId = characterSystem.CreateCharacter(characterId, characterLevel, 0, false);
                if (characterSystem.TryGetCharacter(instanceId, out var character))
                {
                    _battleCharacters[instanceId] = new BattleCharacterData(instanceId)
                    {
                        RemainingActionPoints = character.FinalStats.ActionPoints
                    };
                    Vector2Int pos = Vector2Int.zero;
                    pos.x = missionConfig.EnemySpawnPosition[i].X;
                    pos.y = missionConfig.EnemySpawnPosition[i].Y;
                    characterPositions[character.InstanceId] = pos;
                }
                else
                {
                    this.GetUtility<ILogicUtility>().LogError("BattleSystem", "Battle", $"创建敌人角色失败，characterId={characterId}, level={characterLevel}");
                    continue;
                }
                _enemyCharacterIds.Add(instanceId);
            }

            // 加载地图
            await this.GetSystem<IBattleGridSystem>().LoadBattleGrid(missionConfig.MapName, characterPositions);
            // 加载UI
            await UIBattleActionWindowWrapper.GetInstance().LoadAsync();
            // 设置操作
            this.GetSystem<IInputSystem>().SetBattleState(true);
            _currentRound = 0;
            _currentDelay = 0;
            _isBattleActive = true;
            CurrentActCharacterId = null;

            this.GetUtility<ILogicUtility>().Log("BattleSystem", "Battle",
                $"战斗开始。玩家角色数={_playerCharacterIds.Count}, 敌人角色数={_enemyCharacterIds.Count}");

            // 开始第一回合
            _StartNewRound();
        }

        public void EndBattle(bool playerWin)
        {
            if (!_isBattleActive)
            {
                return;
            }

            _isBattleActive = false;

            this.GetUtility<ILogicUtility>().Log("BattleSystem", "Battle",
                $"战斗结束。玩家{(playerWin ? "胜利" : "失败")}");

            _battleCharacters.Clear();
            _playerCharacterIds.Clear();
            _enemyCharacterIds.Clear();
            CurrentActCharacterId = null;

            this.SendEvent(new BattleEndedEvent
            {
                playerWin = playerWin
            });
        }

        public int GetCurrentTurnCharacter()
        {
            if (!_isBattleActive)
            {
                return -1;
            }

            // 获取当前delay下先攻值最高且有剩余行动点数的角色
            var validCharacters = _battleCharacters.Values
                .Where(c => !c.IsDead && c.RemainingActionPoints > 0 && c.CurrentDelay == _currentDelay)
                .OrderByDescending(c => c.Initiative)
                .ToList();

            return validCharacters.Count > 0 ? validCharacters[0].CharacterInstanceId : -1;
        }

        public bool IsBattleEnded()
        {
            if (!_isBattleActive)
            {
                return true;
            }

            // 检查玩家方是否全灭
            bool allPlayersDead = _playerCharacterIds.All(id =>
                _battleCharacters.TryGetValue(id, out var data) && data.IsDead);

            // 检查敌人方是否全灭
            bool allEnemiesDead = _enemyCharacterIds.All(id =>
                _battleCharacters.TryGetValue(id, out var data) && data.IsDead);

            if (allPlayersDead)
            {
                EndBattle(false);
                return true;
            }

            if (allEnemiesDead)
            {
                EndBattle(true);
                return true;
            }

            return false;
        }

        public void SkipAction(int characterInstanceId)
        {
            if (!_isBattleActive)
            {
                return;
            }

            if (CurrentActCharacterId != characterInstanceId)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleSystem", "Battle",
                    $"只能跳过当前行动角色的动作。character={characterInstanceId}, currentAct={CurrentActCharacterId}");
                return;
            }

            this.GetUtility<ILogicUtility>().Log("BattleSystem", "Battle",
                $"角色跳过行动。character={characterInstanceId}");

            // 执行动作，延迟1点
            _PerformAction(characterInstanceId, 1);
        }

        public IReadOnlyList<int> GetPlayerCharacterIds()
        {
            return _playerCharacterIds.AsReadOnly();
        }

        public IReadOnlyList<int> GetEnemyCharacterIds()
        {
            return _enemyCharacterIds.AsReadOnly();
        }

        private void _OnSkillExecuted(SkillExecutedEvent e)
        {
            if (!_isBattleActive)
            {
                return;
            }

            _PerformAction(e.casterInstanceId, e.config.Delay);
        }

        private void _OnItemUsedInBattle(ItemUsedInBattleEvent e)
        {
            if (!_isBattleActive)
            {
                return;
            }

            _PerformAction(e.userInstanceId, e.delay);
        }

        private void _OnCharacterMoved(CharacterMovedEvent e)
        {
            if (!_isBattleActive)
            {
                return;
            }

            if (!_battleCharacters.TryGetValue(e.characterInstanceId, out var battleData))
            {
                return;
            }


            if (e.distance > 0)
            {
                battleData.MovedDistance += e.distance;
                this.GetUtility<ILogicUtility>().Log("BattleSystem", "Battle",
                    $"角色移动。character={e.characterInstanceId}, distance={e.distance}, totalMoved={battleData.MovedDistance}");
            }

            // 移动不增加delay，也不消耗行动点
        }

        private void _OnUpdateFinalStatsEnd(Character.UpdateFinalStatsEndEvent e)
        {
            if (!_isBattleActive)
            {
                return;
            }

            // 检查角色是否在战斗中
            if (!_battleCharacters.ContainsKey(e.characterInstanceId))
            {
                return;
            }

            // 检查敏捷是否有变化
            if (e.prevStats.Dexterity != e.curStats.Dexterity)
            {
                this.GetUtility<ILogicUtility>().Log("BattleSystem", "Battle",
                    $"角色敏捷值变化，重新计算先攻值。character={e.characterInstanceId}, " +
                    $"prevDexterity={e.prevStats.Dexterity}, curDexterity={e.curStats.Dexterity}");

                // 重新计算先攻值
                _CalculateInitiative();
            }
        }

        private void _OnCharacterDead(CharacterDeadEvent e)
        {
            if (!_isBattleActive)
            {
                return;
            }

            // 检查角色是否在战斗中
            if (_battleCharacters.TryGetValue(e.characterInstanceId, out var battleData))
            {
                battleData.IsDead = true;

                this.GetUtility<ILogicUtility>().Log("BattleSystem", "Battle",
                    $"角色死亡。character={e.characterInstanceId}");

                // 检查战斗是否结束
                IsBattleEnded();
            }
        }

        private bool _PerformAction(int characterInstanceId, int delay)
        {
            if (CurrentActCharacterId != characterInstanceId)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleSystem", "Battle",
                    $"只能执行当前行动角色的动作。character={characterInstanceId}, currentAct={CurrentActCharacterId}");
                return false;
            }

            var battleData = _battleCharacters[characterInstanceId];

            // 增加延迟值
            battleData.CurrentDelay += delay;

            // 消耗行动点数
            battleData.RemainingActionPoints--;

            if (battleData.RemainingActionPoints < 0)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleSystem", "Battle",
                    $"角色行动点数不足。character={characterInstanceId}");
                battleData.RemainingActionPoints = 0;
            }

            this.GetUtility<ILogicUtility>().Log("BattleSystem", "Battle",
                $"角色行动。character={characterInstanceId}, delay={delay}, " +
                $"remainingAP={battleData.RemainingActionPoints}");

            this.SendEvent(new ActionEndedEvent
            {
                characterInstanceId = characterInstanceId
            });

            // 检查是否需要进入下一个delay或下一回合
            _CheckAndAdvanceTurn();

            return true;
        }

        private void _CheckAndAdvanceTurn()
        {
            // 检查当前delay下是否还有角色可以行动
            var hasActionsAtCurrentDelay = _battleCharacters.Values
                .Any(c => !c.IsDead && c.RemainingActionPoints > 0 && c.CurrentDelay == _currentDelay);

            if (!hasActionsAtCurrentDelay)
            {
                // 查找下一个有角色可以行动的delay
                var nextDelay = _battleCharacters.Values
                    .Where(c => !c.IsDead && c.RemainingActionPoints > 0 && c.CurrentDelay > _currentDelay)
                    .Select(c => c.CurrentDelay)
                    .DefaultIfEmpty(-1)
                    .Min();

                if (nextDelay > 0)
                {
                    _currentDelay = nextDelay;
                    this.GetUtility<ILogicUtility>().Log("BattleSystem", "Battle", $"进入 delay={_currentDelay}");
                    _StartAction();
                }
                else
                {
                    // 没有更多delay，回合结束
                    _EndRound();
                }
            }
            else
            {
                _StartAction();
            }
        }

        private void _StartNewRound()
        {
            _currentRound++;
            _currentDelay = 0;

            this.GetUtility<ILogicUtility>().Log("BattleSystem", "Battle", $"回合 {_currentRound} 开始。");

            this.SendEvent(new RoundStartedEvent
            {
                roundNumber = _currentRound
            });

            // 计算先攻值
            _CalculateInitiative();

            // 重置所有角色的行动点数和延迟
            var characterSystem = this.GetSystem<ICharacterSystem>();
            foreach (var battleData in _battleCharacters.Values)
            {
                if (!battleData.IsDead)
                {
                    if (characterSystem.TryGetCharacter(battleData.CharacterInstanceId, out var character))
                    {
                        battleData.RemainingActionPoints = character.FinalStats.ActionPoints;
                    }
                    battleData.CurrentDelay = 0;
                    battleData.MovedDistance = 0;
                }
            }

            _StartAction();
        }

        private void _StartAction()
        {
            int nextCharacter = GetCurrentTurnCharacter();
            if (nextCharacter != -1)
            {
                CurrentActCharacterId = nextCharacter;
                var battleData = _battleCharacters[nextCharacter];
                this.GetUtility<ILogicUtility>().Log("BattleSystem", "Battle",
                    $"角色开始行动。character={nextCharacter}");
                this.SendEvent(new ActionStartedEvent
                {
                    characterInstanceId = nextCharacter
                });
            }
        }

        private void _EndRound()
        {
            this.GetUtility<ILogicUtility>().Log("BattleSystem", "Battle", $"回合 {_currentRound} 结束。");

            // 发送回合结束事件
            this.SendEvent(new RoundEndedEvent
            {
                roundNumber = _currentRound
            });

            // 检查战斗是否结束
            if (!IsBattleEnded())
            {
                // 开始新回合
                _StartNewRound();
            }
        }

        private void _CalculateInitiative()
        {
            var characterSystem = this.GetSystem<ICharacterSystem>();
            var initiativeList = new List<(int characterId, int agility, float randomValue)>();

            // 收集所有角色的敏捷值
            foreach (var battleData in _battleCharacters.Values)
            {
                if (!battleData.IsDead)
                {
                    if (characterSystem.TryGetCharacter(battleData.CharacterInstanceId, out var character))
                    {
                        initiativeList.Add((
                            battleData.CharacterInstanceId,
                            character.FinalStats.Dexterity,
                            Random.value
                        ));
                    }
                }
            }

            // 按敏捷值排序（敏捷相同时按随机值）
            var sorted = initiativeList
                .OrderByDescending(x => x.agility)
                .ThenByDescending(x => x.randomValue)
                .ToList();

            // 分配先攻值（从高到低）
            var initiativeMap = new Dictionary<int, int>();
            for (int i = 0; i < sorted.Count; i++)
            {
                int initiative = sorted.Count - i;
                _battleCharacters[sorted[i].characterId].Initiative = initiative;
                initiativeMap[sorted[i].characterId] = initiative;
            }

            this.GetUtility<ILogicUtility>().Log("BattleSystem", "Battle",
                $"先攻值计算完成。角色数={sorted.Count}");
        }
    }
}
