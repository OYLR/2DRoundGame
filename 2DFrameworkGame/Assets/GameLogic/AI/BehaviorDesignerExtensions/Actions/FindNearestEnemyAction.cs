using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;
using GameLogic.Battle;
using GameLogic.Character;
using System.Collections.Generic;
using System.Linq;

namespace GameLogic.AI.Actions
{
    /// <summary>
    /// 查找最近的敌人
    /// </summary>
    [TaskCategory("GameLogic/Query")]
    [TaskDescription("查找距离AI角色最近的敌人，并返回其实例ID")]
    public class FindNearestEnemyAction : QFrameworkAction
    {
        [BehaviorDesigner.Runtime.Tasks.Tooltip("输出：最近敌人的角色实例ID")]
        public SharedInt nearestEnemyId;

        [BehaviorDesigner.Runtime.Tasks.Tooltip("输出：最近敌人的位置")]
        public SharedVector2Int nearestEnemyPosition;

        public override TaskStatus OnUpdate()
        {
            if (CharacterInstanceId == -1)
            {
                Debug.LogError("FindNearestEnemyAction: CharacterInstanceId无效");
                return TaskStatus.Failure;
            }

            var characterSystem = GetSystem<ICharacterSystem>();
            var gridSystem = GetSystem<IBattleGridSystem>();

            if (characterSystem == null || gridSystem == null)
            {
                Debug.LogError("FindNearestEnemyAction: 无法获取System");
                return TaskStatus.Failure;
            }

            // 获取AI角色信息
            if (!characterSystem.TryGetCharacter(CharacterInstanceId, out var aiCharacter))
            {
                Debug.LogError($"FindNearestEnemyAction: 找不到AI角色，id={CharacterInstanceId}");
                return TaskStatus.Failure;
            }

            // 获取AI角色位置
            var aiPos = gridSystem.GetCharacterPosition(CharacterInstanceId);
            if (!aiPos.HasValue)
            {
                Debug.LogError("FindNearestEnemyAction: AI角色位置未知");
                return TaskStatus.Failure;
            }

            IReadOnlyList<int> enemyIds;
            if (aiCharacter.IsTeammate)
            {
                enemyIds = this.GetSystem<Battle.IBattleSystem>().GetEnemyCharacterIds();
            }
            else
            {
                enemyIds = this.GetSystem<Battle.IBattleSystem>().GetPlayerCharacterIds();
            }

            // 查找最近的敌人
            int nearestId = -1;
            int minDistance = int.MaxValue;
            Vector2Int? nearestPos = null;

            foreach (var characterId in enemyIds)
            {
                if (!this.GetSystem<Battle.IBattleSystem>().TryGetBattleCharacterData(characterId, out var battleCharacterData))
                {
                    continue;
                }

                // 跳过已死亡的角色
                if (battleCharacterData.IsDead)
                    continue;

                // 获取角色位置
                var charPos = gridSystem.GetCharacterPosition(characterId);
                if (!charPos.HasValue)
                    continue;

                // 计算距离
                int distance = gridSystem.GetPathDistance(aiPos.Value, charPos.Value);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    nearestId = characterId;
                    nearestPos = charPos;
                }
            }

            if (nearestId == -1)
            {
                Debug.LogWarning("FindNearestEnemyAction: 没有找到敌人");
                return TaskStatus.Failure;
            }

            // 设置输出变量
            if (nearestEnemyId != null)
            {
                nearestEnemyId.Value = nearestId;
            }

            Debug.Log($"FindNearestEnemyAction: 找到最近敌人，id={nearestId}, pos={nearestPos}, distance={minDistance}");
            return TaskStatus.Success;
        }
    }
}
