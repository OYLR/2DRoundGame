using UnityEngine;
using QFramework;
using GameFramework;
using GameFramework.Resource;
using GameLogic.Character;
using System.Collections.Generic;
using GameLogic.AI;
using GameLogic.Skill;
using GameLogic.Input;

namespace GameLogic.Battle
{
    public interface IBattlePlayerGridSystem : ISystem
    {
        public bool IsMoveMode { get; }
        public bool IsSkillCastMode { get; }
        void SetMoveMode(bool enabled, int characterInstanceId);
        void SetSkillCastMode(bool enabled, int characterInstanceId, int skillId);
    }

    public class BattlePlayerGridSystem : AbstractSystem, IBattlePlayerGridSystem
    {
        public bool IsMoveMode { get; private set; }
        public bool IsSkillCastMode { get; private set; }
        private int _movingCharacterId;
        private List<Vector2Int> _highlightedMoveTiles;
        
        private int _skillCastCharacterId;
        private int _skillCastSkillId;
        private List<Vector2Int> _skillCenterPositions;  // 技能中心候选位置
        private List<Vector2Int> _skillRangePositions;  // 技能覆盖范围

        protected override void OnInit()
        {
            IsMoveMode = false;
            _movingCharacterId = -1;
            _highlightedMoveTiles = new List<Vector2Int>();
            
            IsSkillCastMode = false;
            _skillCastCharacterId = -1;
            _skillCastSkillId = -1;
            _skillCenterPositions = new List<Vector2Int>();
            _skillRangePositions = new List<Vector2Int>();

            this.RegisterEvent<InitCharacterOnGridEvent>(_OnInitCharacterOnGrid);
            this.RegisterEvent<PlayerSelectMoveGridEvent>(_OnPlayerSelectMoveGrid);
            this.RegisterEvent<PlayerHoverSkillCenterGridEvent>(_OnPlayerHoverSkillCenterGrid);
            this.RegisterEvent<PlayerSelectSkillCenterGridEvent>(_OnPlayerSelectSkillCenterGrid);
            this.GetSystem<IInputSystem>().BattleBack.performed += _OnBattleBackPerformed;
        }

        protected override void OnDeinit()
        {
            this.UnRegisterEvent<InitCharacterOnGridEvent>(_OnInitCharacterOnGrid);
            this.UnRegisterEvent<PlayerSelectMoveGridEvent>(_OnPlayerSelectMoveGrid);
            this.UnRegisterEvent<PlayerHoverSkillCenterGridEvent>(_OnPlayerHoverSkillCenterGrid);
            this.UnRegisterEvent<PlayerSelectSkillCenterGridEvent>(_OnPlayerSelectSkillCenterGrid);
            var inputSystem = this.GetSystem<IInputSystem>();
            if (inputSystem != null)
            {
                inputSystem.BattleBack.performed -= _OnBattleBackPerformed;
            }

            _highlightedMoveTiles?.Clear();
            _highlightedMoveTiles = null;
            
            _skillCenterPositions?.Clear();
            _skillCenterPositions = null;
            _skillRangePositions?.Clear();
            _skillRangePositions = null;

            this.GetUtility<ILogicUtility>().Log("BattlePlayerGridSystem", "BattlePlayerGridSystem", "已卸载。");
        }

        private void _OnBattleBackPerformed(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
        {
            if (IsMoveMode)
            {
                SetMoveMode(false, -1);
            }
            if (IsSkillCastMode)
            {
                SetSkillCastMode(false, -1, -1);
            }
        }

        private async void _OnInitCharacterOnGrid(InitCharacterOnGridEvent e)
        {
            this.GetSystem<ICharacterSystem>().TryGetCharacter(e.characterId, out var character);
            if (character == null)
            {
                this.GetUtility<ILogicUtility>().LogError("BattlePlayerGridSystem", "InitCharacterOnGridEvent", $"初始化格子上的角色失败，找不到角色实例ID：{e.characterId} 的角色实例。");
                return;
            }
            var characterObj = await Framework.Interface.GetUtility<IResourceUtility>().InstantiateAsync($"Character{character.TemplateId}.prefab");
            characterObj.transform.position = this.GetSystem<IBattleGridSystem>().GetTileWorldPosition(e.position);
            if (characterObj.TryGetComponent<IBattleCharacter>(out var battleCharacter))
            {
                battleCharacter.InitBattleCharacter(e.characterId);
            }
            else
            {
                this.GetUtility<ILogicUtility>().LogError("BattlePlayerGridSystem", "InitCharacterOnGridEvent", $"初始化格子上的角色失败，角色实例ID：{e.characterId} 的角色预制体缺少 IBattleCharacter 组件。");
            }
            if (!character.IsTeammate)
            {
                var aiSystem = this.GetSystem<IAISystem>();
                if (characterObj.TryGetComponent<IAICharacterBrain>(out var brain))
                {
                    aiSystem.RegisterAI(e.characterId, brain);
                }
                else
                {
                    this.GetUtility<ILogicUtility>().LogError("BattlePlayerGridSystem", "InitCharacterOnGridEvent", $"角色实例ID：{e.characterId} 的角色预制体缺少 IAICharacterBrain 组件，无法注册AI。");
                }   
            }
        }

        public void SetMoveMode(bool enabled, int characterInstanceId)
        {
            var gridSystem = this.GetSystem<IBattleGridSystem>();

            IsMoveMode = enabled;
            _movingCharacterId = enabled ? characterInstanceId : -1;

            if (enabled)
            {
                // 获取角色当前位置
                var characterPos = gridSystem.GetCharacterPosition(characterInstanceId);
                if (characterPos.HasValue)
                {
                    // 获取角色移动力和已移动距离
                    var characterSystem = this.GetSystem<ICharacterSystem>();
                    var battleSystem = this.GetSystem<IBattleSystem>();
                    
                    if (characterSystem.TryGetCharacter(characterInstanceId, out var character) &&
                        battleSystem.TryGetBattleCharacterData(characterInstanceId, out var battleData))
                    {
                        int totalMoveRange = character.FinalStats.Move;
                        int remainingMove = totalMoveRange - battleData.MovedDistance;

                        if (remainingMove <= 0)
                        {
                            this.GetUtility<ILogicUtility>().LogWarning("BattlePerformSystem", "System",
                                $"角色本回合已无剩余移动力。character={characterInstanceId}, totalMove={totalMoveRange}, moved={battleData.MovedDistance}");
                            IsMoveMode = false;
                            _movingCharacterId = -1;
                            return;
                        }

                        // 获取可移动的格子（使用剩余移动力）
                        _highlightedMoveTiles = gridSystem.GetMovablePositions(characterPos.Value, remainingMove);

                        // 高亮显示这些格子
                        _HighlightMoveTiles(_highlightedMoveTiles, true);

                        this.SendEvent(new PlayerChangeMoveModeEvent
                        {
                            isMoveMode = true
                        });

                        this.GetUtility<ILogicUtility>().Log("BattlePerformSystem", "System",
                            $"进入移动模式。character={characterInstanceId}, 剩余移动力={remainingMove}, 可移动格子数={_highlightedMoveTiles.Count}");
                    }
                }
            }
            else
            {
                // 清除高亮
                if (_highlightedMoveTiles.Count > 0)
                {
                    _HighlightMoveTiles(_highlightedMoveTiles, false);
                    _highlightedMoveTiles.Clear();
                }

                this.SendEvent(new PlayerChangeMoveModeEvent
                {
                    isMoveMode = false
                });

                this.GetUtility<ILogicUtility>().Log("BattlePerformSystem", "System", "退出移动模式。");
            }
        }

        private void _OnPlayerSelectMoveGrid(PlayerSelectMoveGridEvent e)
        {
            if (!IsMoveMode || _movingCharacterId == -1)
            {
                return;
            }

            // 检查选择的格子是否在高亮列表中
            if (!_highlightedMoveTiles.Contains(e.position))
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattlePerformSystem", "System",
                    $"选择的格子不可移动。position={e.position}");
                return;
            }

            // 获取当前角色位置和目标位置，计算路径拐点
            var gridSystem = this.GetSystem<IBattleGridSystem>();
            var currentPos = gridSystem.GetCharacterPosition(_movingCharacterId);
            if (!currentPos.HasValue)
            {
                this.GetUtility<ILogicUtility>().LogError("BattlePerformSystem", "System",
                    $"无法获取角色位置。character={_movingCharacterId}");
                return;
            }

            if (currentPos.Value == e.position)
            {
                this.GetUtility<ILogicUtility>().Log("BattlePerformSystem", "System",
                    $"选择的格子与当前格子相同，无需移动。position={e.position}");
                return;
            }

            // 计算路径拐点
            var turningPoints = gridSystem.GetPathTurningPoints(currentPos.Value, e.position);
            if (turningPoints.Count == 0)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattlePerformSystem", "System",
                    $"无法计算移动路径。from={currentPos.Value}, to={e.position}");
                return;
            }

            // 执行移动
            bool moveSuccess = gridSystem.CharacterMove(_movingCharacterId, turningPoints);

            if (moveSuccess)
            {
                int movedCharacterId = _movingCharacterId;
                
                this.GetUtility<ILogicUtility>().Log("BattlePerformSystem", "System",
                    $"角色移动成功。character={movedCharacterId}, to={e.position}");

                // 退出当前移动模式
                SetMoveMode(false, -1);
                
                // 重新进入移动模式（如果还有剩余移动力）
                SetMoveMode(true, movedCharacterId);
            }
            else
            {
                this.GetUtility<ILogicUtility>().LogError("BattlePerformSystem", "System",
                    $"角色移动失败。character={_movingCharacterId}, to={e.position}");
            }
        }

        private void _HighlightMoveTiles(List<Vector2Int> positions, bool highlight)
        {
            var gridSystem = this.GetSystem<IBattleGridSystem>();
            foreach (var pos in positions)
            {
                var tile = gridSystem.GetTile(pos);
                if (tile != null)
                {
                    tile.SetHighlight(highlight ? HighlightType.Move : HighlightType.None);
                }
            }
        }

        public void SetSkillCastMode(bool enabled, int characterInstanceId, int skillId)
        {
            var gridSystem = this.GetSystem<IBattleGridSystem>();
            var configSystem = Framework.Interface.GetSystem<GameFramework.Config.IConfigSystem>();

            IsSkillCastMode = enabled;
            _skillCastCharacterId = enabled ? characterInstanceId : -1;
            _skillCastSkillId = enabled ? skillId : -1;

            if (enabled)
            {
                // 获取技能配置
                var tables = configSystem.GetTables();
                var skillConfig = tables.TbSkill.GetOrDefault(skillId);
                if (skillConfig == null)
                {
                    this.GetUtility<ILogicUtility>().LogError("BattlePerformSystem", "System",
                        $"无法找到技能配置。skillId={skillId}");
                    IsSkillCastMode = false;
                    _skillCastCharacterId = -1;
                    _skillCastSkillId = -1;
                    return;
                }

                // 获取角色当前位置
                var characterPos = gridSystem.GetCharacterPosition(characterInstanceId);
                if (!characterPos.HasValue)
                {
                    this.GetUtility<ILogicUtility>().LogError("BattlePerformSystem", "System",
                        $"无法获取角色位置。character={characterInstanceId}");
                    IsSkillCastMode = false;
                    _skillCastCharacterId = -1;
                    _skillCastSkillId = -1;
                    return;
                }

                // 计算技能中心候选位置（根据CastRange）
                _skillCenterPositions = _CalculateSkillCenterPositions(characterPos.Value, skillConfig.CastRange);

                // 高亮技能中心候选位置
                _HighlightSkillCenters(_skillCenterPositions, true);

                this.SendEvent(new PlayerChangeSkillCastModeEvent
                {
                    isSkillCastMode = true
                });

                this.GetUtility<ILogicUtility>().Log("BattlePerformSystem", "System",
                    $"进入技能释放模式。character={characterInstanceId}, skill={skillId}, 可选中心位置数={_skillCenterPositions.Count}");
            }
            else
            {
                // 清除所有高亮
                if (_skillCenterPositions.Count > 0)
                {
                    _HighlightSkillCenters(_skillCenterPositions, false);
                    _skillCenterPositions.Clear();
                }
                if (_skillRangePositions.Count > 0)
                {
                    _HighlightSkillRange(_skillRangePositions, false);
                    _skillRangePositions.Clear();
                }

                this.SendEvent(new PlayerChangeSkillCastModeEvent
                {
                    isSkillCastMode = false
                });

                this.GetUtility<ILogicUtility>().Log("BattlePerformSystem", "System", "退出技能释放模式。");
            }
        }

        private void _OnPlayerHoverSkillCenterGrid(PlayerHoverSkillCenterGridEvent e)
        {
            if (!IsSkillCastMode || _skillCastSkillId == -1)
            {
                return;
            }

            var gridSystem = this.GetSystem<IBattleGridSystem>();
            var configSystem = Framework.Interface.GetSystem<GameFramework.Config.IConfigSystem>();

            // 清除之前的技能范围高亮（但保留技能中心高亮）
            if (_skillRangePositions.Count > 0)
            {
                _HighlightSkillRange(_skillRangePositions, false);
                _skillRangePositions.Clear();
            }

            // 如果鼠标离开了高亮区域
            if (!e.position.HasValue)
            {
                return;
            }

            // 检查是否为有效的技能中心位置
            if (!_skillCenterPositions.Contains(e.position.Value))
            {
                return;
            }

            // 获取技能配置
            var tables = configSystem.GetTables();
            var skillConfig = tables.TbSkill.GetOrDefault(_skillCastSkillId);
            if (skillConfig == null)
            {
                return;
            }

            // 获取角色当前位置，根据技能中心位置计算方向
            var characterPos = gridSystem.GetCharacterPosition(_skillCastCharacterId);
            if (!characterPos.HasValue)
            {
                return;
            }

            // 根据技能中心位置和角色位置计算方向
            EDirection skillDirection = _CalculateDirection(characterPos.Value, e.position.Value);

            // 计算并显示技能覆盖范围
            _skillRangePositions = gridSystem.GetInRangePositions(
                e.position.Value,
                skillDirection,
                skillConfig.RangeType,
                skillConfig.RangeParams
            );

            // 高亮技能范围
            _HighlightSkillRange(_skillRangePositions, true);
        }

        private void _OnPlayerSelectSkillCenterGrid(PlayerSelectSkillCenterGridEvent e)
        {
            if (!IsSkillCastMode || _skillCastSkillId == -1)
            {
                return;
            }

            // 检查是否为有效的技能中心位置
            if (!_skillCenterPositions.Contains(e.position))
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattlePerformSystem", "System",
                    $"选择的技能中心位置无效。position={e.position}");
                return;
            }

            // 获取角色当前位置，根据技能中心位置计算方向
            var gridSystem = this.GetSystem<IBattleGridSystem>();
            var characterPos = gridSystem.GetCharacterPosition(_skillCastCharacterId);
            if (!characterPos.HasValue)
            {
                this.GetUtility<ILogicUtility>().LogError("BattlePerformSystem", "System",
                    $"无法获取角色位置。character={_skillCastCharacterId}");
                return;
            }

            // 根据技能中心位置和角色位置计算方向
            EDirection skillDirection = _CalculateDirection(characterPos.Value, e.position);

            // 发送技能释放
            this.GetSystem<ISkillSystem>().UseSkill(_skillCastCharacterId, _skillCastSkillId, skillDirection, e.position);

            // 退出技能释放模式
            SetSkillCastMode(false, -1, -1);
        }


        private EDirection _CalculateDirection(Vector2Int from, Vector2Int to)
        {
            var delta = to - from;
            if (delta == Vector2Int.zero)
            {
                return EDirection.Null; // 默认方向
            }
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                return delta.x > 0 ? EDirection.Right : EDirection.Left;
            }
            else
            {
                return delta.y > 0 ? EDirection.Up : EDirection.Down;
            }
        }

        private List<Vector2Int> _CalculateSkillCenterPositions(Vector2Int fromPosition, int castRange)
        {
            var positions = new List<Vector2Int>();

            // 4个方向的偏移向量
            Vector2Int[] directions = new Vector2Int[]
            {
                new Vector2Int(0, 1),   // 上
                new Vector2Int(0, -1),  // 下
                new Vector2Int(-1, 0),  // 左
                new Vector2Int(1, 0)    // 右
            };

            if (castRange == 0)
            {
                // 技能中心范围为0的情况下才能以当前位置为中心
                positions.Add(fromPosition);
            }
            foreach (var dir in directions)
            {
                for (int distance = 1; distance <= castRange; distance++)
                {
                    positions.Add(fromPosition + dir * distance);
                }
            }

            return positions;
        }

        private void _HighlightSkillCenters(List<Vector2Int> positions, bool highlight)
        {
            // 使用技能中心高亮
            var gridSystem = this.GetSystem<IBattleGridSystem>();
            foreach (var pos in positions)
            {
                var tile = gridSystem.GetTile(pos);
                if (tile != null)
                {
                    tile.SetHighlight(highlight ? HighlightType.SkillCenter : HighlightType.None);
                }
            }
        }

        private void _HighlightSkillRange(List<Vector2Int> positions, bool highlight)
        {
            // 使用技能范围高亮（叠加模式）
            var gridSystem = this.GetSystem<IBattleGridSystem>();
            foreach (var pos in positions)
            {
                var tile = gridSystem.GetTile(pos);
                if (tile != null)
                {
                    if (highlight)
                    {
                        tile.AddHighlight(HighlightType.SkillRange);
                    }
                    else
                    {
                        tile.RemoveHighlight(HighlightType.SkillRange);
                    }
                }
            }
        }
    }
}