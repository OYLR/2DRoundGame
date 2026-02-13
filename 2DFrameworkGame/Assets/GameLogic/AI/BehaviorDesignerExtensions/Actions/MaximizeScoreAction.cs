using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;
using GameLogic.Battle;
using GameLogic.Character;
using GameLogic.Skill;
using System.Collections.Generic;
using System.Linq;

namespace GameLogic.AI.Actions
{
    /// <summary>
    /// 选择能获得最高综合得分的行动方案（包括移动位置、技能选择、释放方向和位置）并执行
    /// </summary>
    [TaskCategory("GameLogic/Combat")]
    [TaskDescription("AI选择最优技能、移动位置和释放方向，根据攻击/防御/控制权重计算综合得分并执行")]
    public class MaximizeScoreAction : QFrameworkAction
    {
        [BehaviorDesigner.Runtime.Tasks.Tooltip("输入：攻击维度权重（0-10）")]
        public SharedFloat attackWeight;

        [BehaviorDesigner.Runtime.Tasks.Tooltip("输入：防御维度权重（0-10）")]
        public SharedFloat defenseWeight;

        [BehaviorDesigner.Runtime.Tasks.Tooltip("输入：控制维度权重（0-10）")]
        public SharedFloat controlWeight;

        public override TaskStatus OnUpdate()
        {
            if (CharacterInstanceId == -1)
            {
                Debug.LogError("MaximizeScoreAction: CharacterInstanceId无效");
                return TaskStatus.Failure;
            }

            var characterSystem = GetSystem<ICharacterSystem>();
            var gridSystem = GetSystem<IBattleGridSystem>();
            var battleSystem = GetSystem<IBattleSystem>();
            var configSystem = GameFramework.Framework.Interface.GetSystem<GameFramework.Config.IConfigSystem>();

            if (characterSystem == null || gridSystem == null || battleSystem == null)
            {
                Debug.LogError("MaximizeScoreAction: 无法获取必要的System");
                return TaskStatus.Failure;
            }

            // 获取AI角色数据
            if (!characterSystem.TryGetCharacter(CharacterInstanceId, out var aiCharacter))
            {
                Debug.LogError($"MaximizeScoreAction: 找不到AI角色，id={CharacterInstanceId}");
                return TaskStatus.Failure;
            }

            // 获取AI当前位置
            var currentPos = gridSystem.GetCharacterPosition(CharacterInstanceId);
            if (!currentPos.HasValue)
            {
                Debug.LogError("MaximizeScoreAction: AI角色位置未知");
                return TaskStatus.Failure;
            }

            // 获取AI可用技能列表
            var tables = configSystem.GetTables();
            var availableSkills = _GetAvailableSkills(aiCharacter, tables);
            if (availableSkills.Count == 0)
            {
                Debug.LogWarning("MaximizeScoreAction: 没有可用技能");
                return TaskStatus.Failure;
            }

            // 获取可移动范围（考虑已移动距离）
            if (!battleSystem.TryGetBattleCharacterData(CharacterInstanceId, out var battleData))
            {
                Debug.LogError("MaximizeScoreAction: 无法获取战斗数据");
                return TaskStatus.Failure;
            }

            int remainingMove = aiCharacter.FinalStats.Move - battleData.MovedDistance;
            List<Vector2Int> movablePositions = remainingMove > 0 
                ? gridSystem.GetMovablePositions(currentPos.Value, remainingMove)
                : new List<Vector2Int> { currentPos.Value };

            // 构建权重参数
            var weights = new SkillScoreWeights
            {
                attack = attackWeight.Value,
                defense = defenseWeight.Value,
                control = controlWeight.Value
            };

            // 评估所有可能的行动方案
            var bestPlan = _EvaluateAllPlans(
                aiCharacter,
                availableSkills,
                movablePositions,
                weights
            );

            if (bestPlan == null)
            {
                Debug.LogWarning("MaximizeScoreAction: 未找到有效的行动方案");
                return TaskStatus.Failure;
            }

            // 执行最优方案
            var skillSystem = GetSystem<ISkillSystem>();

            // 1. 如果需要移动，先执行移动
            if (bestPlan.MovePosition != currentPos.Value)
            {
                // 计算移动路径的拐点
                var turningPoints = gridSystem.GetPathTurningPoints(currentPos.Value, bestPlan.MovePosition);

                if (turningPoints == null || turningPoints.Count == 0)
                {
                    Debug.LogError($"MaximizeScoreAction: 无法计算移动路径 从{currentPos.Value}到{bestPlan.MovePosition}");
                    return TaskStatus.Failure;
                }

                bool moveSuccess = gridSystem.CharacterMove(CharacterInstanceId, turningPoints);
                if (!moveSuccess)
                {
                    Debug.LogError("MaximizeScoreAction: 移动失败");
                    return TaskStatus.Failure;
                }

                Debug.Log($"MaximizeScoreAction: 移动成功 {currentPos.Value} -> {bestPlan.MovePosition}");
            }
            
            // 2. 使用技能
            Debug.Log($"MaximizeScoreAction: 执行完成 - Skill={bestPlan.SkillId}, " +
                $"Move={bestPlan.MovePosition}, Direction={bestPlan.Direction}, " +
                $"Center={bestPlan.SkillCenter}, Score={bestPlan.TotalScore:F2} " +
                $"(攻击权重={weights.attack:F1}, 防御权重={weights.defense:F1}, 控制权重={weights.control:F1})");

            bool skillSuccess = skillSystem.UseSkill(
                CharacterInstanceId,
                bestPlan.SkillId,
                bestPlan.Direction,
                bestPlan.SkillCenter
            );
            
            if (!skillSuccess)
            {
                Debug.LogError("MaximizeScoreAction: 使用技能失败");
                return TaskStatus.Failure;
            }

            return TaskStatus.Success;
        }

        /// <summary>
        /// 获取角色可用技能列表
        /// </summary>
        private List<cfg.skill.Skill> _GetAvailableSkills(ICharacterRuntimeData character, cfg.Tables tables)
        {
            var availableSkills = new List<cfg.skill.Skill>();
            var characterSkills = GetUtility<ICharacterUtility>().GetCharacterSkills(character.TemplateId, character.Level);

            foreach (var skillId in characterSkills)
            {
                if (this.GetSystem<ISkillSystem>().CanUseSkill(character.InstanceId, skillId) == false)
                {
                    continue;
                }
                var skillConfig = tables.TbSkill.GetOrDefault(skillId);
                if (skillConfig == null)
                {
                    continue;
                }
                availableSkills.Add(skillConfig);
            }

            return availableSkills;
        }

        /// <summary>
        /// 评估所有可能的行动方案
        /// </summary>
        private ActionPlan _EvaluateAllPlans(
            ICharacterRuntimeData aiCharacter,
            List<cfg.skill.Skill> skills,
            List<Vector2Int> movablePositions,
            SkillScoreWeights weights)
        {
            ActionPlan bestPlan = null;
            float maxScore = 0f;

            foreach (var skill in skills)
            {
                foreach (var movePos in movablePositions)
                {
                    // 评估从该位置释放技能的所有可能方案
                    var plan = _EvaluateSkillFromPosition(
                        aiCharacter,
                        skill,
                        movePos,
                        weights
                    );

                    if (plan != null && plan.TotalScore > maxScore)
                    {
                        maxScore = plan.TotalScore;
                        bestPlan = plan;
                    }
                }
            }

            return bestPlan;
        }

        /// <summary>
        /// 评估从指定位置释放技能的最优方案
        /// </summary>
        private ActionPlan _EvaluateSkillFromPosition(
            ICharacterRuntimeData aiCharacter,
            cfg.skill.Skill skill,
            Vector2Int fromPosition,
            SkillScoreWeights weights)
        {
            ActionPlan bestPlan = null;
            float maxScore = 0f;

            // 获取技能最大施放距离
            int castRange = skill.CastRange;

            // 定义4个方向及其对应的EDirection
            var directionData = new (Vector2Int vector, EDirection dir)[]
            {
                (new Vector2Int(0, 1), EDirection.Up),      // 上
                (new Vector2Int(0, -1), EDirection.Down),   // 下
                (new Vector2Int(-1, 0), EDirection.Left),   // 左
                (new Vector2Int(1, 0), EDirection.Right)    // 右
            };

            if (castRange > 0)
            {
                var battleGridSystem = this.GetSystem<IBattleGridSystem>();
                foreach (var (dirVector, direction) in directionData)
                {
                    // 遍历每个方向的不同距离（1 到 CastRange）
                    for (int distance = 1; distance <= castRange; distance++)
                    {
                        // 计算技能中心位置
                        Vector2Int center = fromPosition + dirVector * distance;
                        // 确保格子存在
                        if (battleGridSystem.GetTile(center) != null)
                        {
                            _CalculateMaxScore(center, aiCharacter, skill, direction, fromPosition, ref maxScore, ref bestPlan, weights);
                        }
                    }
                }
            }
            else
            {
                _CalculateMaxScore(fromPosition, aiCharacter, skill, EDirection.Null, fromPosition, ref maxScore, ref bestPlan, weights);
            }

            return bestPlan;
        }

        private void _CalculateMaxScore(Vector2Int center, ICharacterRuntimeData aiCharacter, cfg.skill.Skill skill, EDirection direction, Vector2Int fromPosition, ref float maxScore, ref ActionPlan bestPlan, SkillScoreWeights weights)
        {
            // 计算该方案的综合得分
            float score = GetSystem<ISkillSystem>().SimulateSkillScore(
                aiCharacter.InstanceId,
                skill.Id,
                direction,
                center,
                weights
            );
            if (score > maxScore)
            {
                maxScore = score;
                bestPlan = new ActionPlan
                {
                    SkillId = skill.Id,
                    MovePosition = fromPosition,
                    SkillCenter = center,
                    Direction = direction,
                    TotalScore = score
                };
            }
        }

        /// <summary>
        /// 行动方案数据
        /// </summary>
        private class ActionPlan
        {
            public int SkillId;
            public Vector2Int MovePosition;
            public Vector2Int SkillCenter;
            public EDirection Direction;
            public float TotalScore;
        }
    }
}
