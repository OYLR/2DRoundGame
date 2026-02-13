using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;
using GameLogic.Character;

namespace GameLogic.AI.Conditionals
{
    /// <summary>
    /// 检查血量是否低于阈值
    /// </summary>
    [TaskCategory("GameLogic/Condition")]
    [TaskDescription("检查AI角色的血量百分比是否低于指定阈值")]
    public class IsHealthLowConditional : QFrameworkConditional
    {
        [BehaviorDesigner.Runtime.Tasks.Tooltip("血量百分比阈值（0-1）")]
        public SharedFloat healthThreshold = 0.3f;

        public override TaskStatus OnUpdate()
        {
            if (CharacterInstanceId == -1)
            {
                return TaskStatus.Failure;
            }

            var characterSystem = GetSystem<ICharacterSystem>();
            if (characterSystem == null)
            {
                return TaskStatus.Failure;
            }

            if (!characterSystem.TryGetCharacter(CharacterInstanceId, out var character))
            {
                return TaskStatus.Failure;
            }

            // 计算当前血量百分比
            float hpPercent = (float)character.Hp / character.FinalStats.HpMax;

            // 判断是否低于阈值
            return hpPercent <= healthThreshold.Value ? TaskStatus.Success : TaskStatus.Failure;
        }
    }

    /// <summary>
    /// 检查是否有敌人在攻击范围内
    /// </summary>
    [TaskCategory("GameLogic/Condition")]
    [TaskDescription("检查是否有敌人在指定范围内")]
    public class IsEnemyInRangeConditional : QFrameworkConditional
    {
        [BehaviorDesigner.Runtime.Tasks.Tooltip("检测范围（格子数）")]
        public SharedInt range = 2;

        [BehaviorDesigner.Runtime.Tasks.Tooltip("输出：范围内的敌人ID列表")]
        public SharedIntList enemiesInRange;

        public override TaskStatus OnUpdate()
        {
            if (CharacterInstanceId == -1)
            {
                return TaskStatus.Failure;
            }

            var characterSystem = GetSystem<ICharacterSystem>();
            var gridSystem = GetSystem<Battle.IBattleGridSystem>();

            if (characterSystem == null || gridSystem == null)
            {
                return TaskStatus.Failure;
            }

            // 获取AI角色信息
            if (!characterSystem.TryGetCharacter(CharacterInstanceId, out var aiCharacter))
            {
                return TaskStatus.Failure;
            }

            // 获取AI角色位置
            var aiPos = gridSystem.GetCharacterPosition(CharacterInstanceId);
            if (!aiPos.HasValue)
            {
                return TaskStatus.Failure;
            }

            // 获取所有角色
            var allCharacters = characterSystem.GetAllCharacters();
            if (allCharacters == null || allCharacters.Count == 0)
            {
                return TaskStatus.Failure;
            }

            // 查找范围内的敌人
            var enemies = new System.Collections.Generic.List<int>();

            foreach (var character in allCharacters)
            {
                // 跳过自己
                if (character.InstanceId == CharacterInstanceId)
                    continue;

                // 跳过已死亡的角色
                if (character.IsDead)
                    continue;

                // 跳过同阵营的角色
                if (character.IsTeammate == aiCharacter.IsTeammate)
                    continue;

                // 获取角色位置
                var charPos = gridSystem.GetCharacterPosition(character.InstanceId);
                if (!charPos.HasValue)
                    continue;

                // 计算曼哈顿距离
                int distance = Mathf.Abs(aiPos.Value.x - charPos.Value.x) + 
                               Mathf.Abs(aiPos.Value.y - charPos.Value.y);

                if (distance <= range.Value)
                {
                    enemies.Add(character.InstanceId);
                }
            }

            // 输出敌人列表
            if (enemiesInRange != null)
            {
                enemiesInRange.Value = enemies;
            }

            return enemies.Count > 0 ? TaskStatus.Success : TaskStatus.Failure;
        }
    }

    /// <summary>
    /// 检查角色是否可以移动
    /// </summary>
    [TaskCategory("GameLogic/Condition")]
    [TaskDescription("检查AI角色是否还有移动点数")]
    public class CanMoveConditional : QFrameworkConditional
    {
        public override TaskStatus OnUpdate()
        {
            if (CharacterInstanceId == -1)
            {
                return TaskStatus.Failure;
            }

            var characterSystem = GetSystem<ICharacterSystem>();
            if (characterSystem == null)
            {
                return TaskStatus.Failure;
            }

            if (!characterSystem.TryGetCharacter(CharacterInstanceId, out var character))
            {
                return TaskStatus.Failure;
            }

            // 检查是否有移动力
            return character.FinalStats.Move > 0 ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
