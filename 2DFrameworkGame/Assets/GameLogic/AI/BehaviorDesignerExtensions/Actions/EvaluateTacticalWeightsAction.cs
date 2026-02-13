using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;
using GameLogic.Battle;
using GameLogic.Character;
using GameLogic.Skill;
using System.Linq;

namespace GameLogic.AI.Actions
{
    /// <summary>
    /// 评估战场态势并设定战术权重（攻击、防御、控制）
    /// </summary>
    [TaskCategory("GameLogic/Tactical")]
    [TaskDescription("分析当前战场态势，为攻击、防御、控制三个维度计算权重值，并存储到共享变量中")]
    public class EvaluateTacticalWeightsAction : QFrameworkAction
    {
        [BehaviorDesigner.Runtime.Tasks.Tooltip("输出：攻击维度权重（0-10）")]
        public SharedFloat attackWeight;

        [BehaviorDesigner.Runtime.Tasks.Tooltip("输出：防御维度权重（0-10）")]
        public SharedFloat defenseWeight;

        [BehaviorDesigner.Runtime.Tasks.Tooltip("输出：控制维度权重（0-10）")]
        public SharedFloat controlWeight;

        [BehaviorDesigner.Runtime.Tasks.Tooltip("血量阈值：低于此值时提高防御权重（默认0.3）")]
        public SharedFloat lowHealthThreshold = 0.3f;

        [BehaviorDesigner.Runtime.Tasks.Tooltip("血量阈值：高于此值时提高攻击权重（默认0.7）")]
        public SharedFloat highHealthThreshold = 0.7f;

        [BehaviorDesigner.Runtime.Tasks.Tooltip("优势判定：我方人数优势时提高攻击权重")]
        public SharedBool considerNumberAdvantage = true;

        public override TaskStatus OnUpdate()
        {
            if (CharacterInstanceId == -1)
            {
                Debug.LogError("EvaluateTacticalWeightsAction: CharacterInstanceId无效");
                return TaskStatus.Failure;
            }

            var characterSystem = GetSystem<ICharacterSystem>();
            var battleSystem = GetSystem<IBattleSystem>();
            var gridSystem = GetSystem<IBattleGridSystem>();

            if (characterSystem == null || battleSystem == null || gridSystem == null)
            {
                Debug.LogError("EvaluateTacticalWeightsAction: 无法获取必要的System");
                return TaskStatus.Failure;
            }

            // 获取AI角色数据
            if (!characterSystem.TryGetCharacter(CharacterInstanceId, out var aiCharacter))
            {
                Debug.LogError($"EvaluateTacticalWeightsAction: 找不到AI角色，id={CharacterInstanceId}");
                return TaskStatus.Failure;
            }

            // 分析战场态势
            var situation = _AnalyzeBattleSituation(aiCharacter, battleSystem, characterSystem);

            // 根据态势计算权重
            var weights = _CalculateWeights(situation);

            // 赋值到共享变量
            attackWeight.Value = weights.attack;
            defenseWeight.Value = weights.defense;
            controlWeight.Value = weights.control;

            GetUtility<ILogicUtility>().Log(
                "AI", 
                "TacticalWeights", 
                $"角色{CharacterInstanceId}战术权重：攻击={weights.attack:F2}, 防御={weights.defense:F2}, 控制={weights.control:F2} " +
                $"(血量={situation.selfHealthRatio:F2}, 我方人数={situation.allyAliveCount}, 敌方人数={situation.enemyAliveCount})"
            );

            return TaskStatus.Success;
        }

        /// <summary>
        /// 分析战场态势
        /// </summary>
        private BattleSituation _AnalyzeBattleSituation(
            ICharacterRuntimeData aiCharacter,
            IBattleSystem battleSystem,
            ICharacterSystem characterSystem)
        {
            var situation = new BattleSituation();

            // 1. 自身血量状态
            situation.selfHealthRatio = (float)aiCharacter.Hp / aiCharacter.FinalStats.HpMax;

            // 2. 我方存活人数与平均血量
            var allyIds = aiCharacter.IsTeammate 
                ? battleSystem.GetPlayerCharacterIds() 
                : battleSystem.GetEnemyCharacterIds();
            
            int allyAliveCount = 0;
            float allyTotalHealthRatio = 0f;
            int allyLowHealthCount = 0;

            foreach (var allyId in allyIds)
            {
                if (battleSystem.TryGetBattleCharacterData(allyId, out var allyBattleData) && !allyBattleData.IsDead)
                {
                    if (characterSystem.TryGetCharacter(allyId, out var allyCharacter))
                    {
                        allyAliveCount++;
                        float healthRatio = (float)allyCharacter.Hp / allyCharacter.FinalStats.HpMax;
                        allyTotalHealthRatio += healthRatio;
                        
                        if (healthRatio < lowHealthThreshold.Value)
                        {
                            allyLowHealthCount++;
                        }
                    }
                }
            }

            situation.allyAliveCount = allyAliveCount;
            situation.allyAverageHealthRatio = allyAliveCount > 0 ? allyTotalHealthRatio / allyAliveCount : 0f;
            situation.allyLowHealthCount = allyLowHealthCount;

            // 3. 敌方存活人数与平均血量
            var enemyIds = aiCharacter.IsTeammate 
                ? battleSystem.GetEnemyCharacterIds() 
                : battleSystem.GetPlayerCharacterIds();

            int enemyAliveCount = 0;
            float enemyTotalHealthRatio = 0f;
            int enemyLowHealthCount = 0;

            foreach (var enemyId in enemyIds)
            {
                if (battleSystem.TryGetBattleCharacterData(enemyId, out var enemyBattleData) && !enemyBattleData.IsDead)
                {
                    if (characterSystem.TryGetCharacter(enemyId, out var enemyCharacter))
                    {
                        enemyAliveCount++;
                        float healthRatio = (float)enemyCharacter.Hp / enemyCharacter.FinalStats.HpMax;
                        enemyTotalHealthRatio += healthRatio;
                        
                        if (healthRatio < lowHealthThreshold.Value)
                        {
                            enemyLowHealthCount++;
                        }
                    }
                }
            }

            situation.enemyAliveCount = enemyAliveCount;
            situation.enemyAverageHealthRatio = enemyAliveCount > 0 ? enemyTotalHealthRatio / enemyAliveCount : 0f;
            situation.enemyLowHealthCount = enemyLowHealthCount;

            return situation;
        }

        /// <summary>
        /// 根据战场态势计算权重
        /// </summary>
        private SkillScoreWeights _CalculateWeights(BattleSituation situation)
        {
            // 基础权重（均衡状态）
            float attack = 5.0f;
            float defense = 5.0f;
            float control = 5.0f;

            // === 根据自身血量调整 ===
            if (situation.selfHealthRatio < lowHealthThreshold.Value)
            {
                // 自身血量低：大幅提高防御，降低攻击和控制
                defense += 3.0f;
                attack -= 1.5f;
                control -= 1.0f;
            }
            else if (situation.selfHealthRatio > highHealthThreshold.Value)
            {
                // 自身血量健康：提高攻击和控制
                attack += 1.5f;
                control += 1.0f;
                defense -= 1.0f;
            }

            // === 根据人数优势调整 ===
            if (considerNumberAdvantage.Value)
            {
                int numberDifference = situation.allyAliveCount - situation.enemyAliveCount;
                
                if (numberDifference > 0)
                {
                    // 我方人数优势：提高攻击，降低防御
                    attack += numberDifference * 1.0f;
                    defense -= numberDifference * 0.5f;
                }
                else if (numberDifference < 0)
                {
                    // 敌方人数优势：提高防御和控制，降低攻击
                    defense += Mathf.Abs(numberDifference) * 1.0f;
                    control += Mathf.Abs(numberDifference) * 0.5f;
                    attack -= Mathf.Abs(numberDifference) * 0.5f;
                }
            }

            // === 根据友军血量调整 ===
            if (situation.allyLowHealthCount > 0)
            {
                // 有友军残血：提高防御权重（可能需要保护或治疗）
                defense += situation.allyLowHealthCount * 0.8f;
                attack -= situation.allyLowHealthCount * 0.3f;
            }

            // === 根据敌军血量调整 ===
            if (situation.enemyLowHealthCount > 0)
            {
                // 有敌军残血：提高攻击权重（斩杀机会）
                attack += situation.enemyLowHealthCount * 1.5f;
                control -= situation.enemyLowHealthCount * 0.5f;
            }

            // === 根据平均血量对比调整 ===
            float healthDifference = situation.allyAverageHealthRatio - situation.enemyAverageHealthRatio;
            if (healthDifference > 0.2f)
            {
                // 我方平均血量明显优势：激进进攻
                attack += 1.5f;
                defense -= 0.8f;
            }
            else if (healthDifference < -0.2f)
            {
                // 敌方平均血量明显优势：防守反击
                defense += 1.5f;
                control += 1.0f;
                attack -= 0.8f;
            }

            // === 特殊情况：绝境求生 ===
            if (situation.selfHealthRatio < 0.15f && situation.allyAliveCount <= situation.enemyAliveCount)
            {
                // 自身濒死且局势不利：极端防御
                defense = 10.0f;
                attack = 2.0f;
                control = 3.0f;
            }

            // === 特殊情况：碾压局 ===
            if (situation.allyAliveCount >= situation.enemyAliveCount * 2 && 
                situation.allyAverageHealthRatio > 0.6f)
            {
                // 我方人数和血量双优势：全力输出
                attack = 10.0f;
                defense = 2.0f;
                control = 5.0f;
            }

            // 限制权重范围在 0-10
            return new SkillScoreWeights
            {
                attack = Mathf.Clamp(attack, 0f, 10f),
                defense = Mathf.Clamp(defense, 0f, 10f),
                control = Mathf.Clamp(control, 0f, 10f)
            };
        }

        /// <summary>
        /// 战场态势数据
        /// </summary>
        private struct BattleSituation
        {
            public float selfHealthRatio;           // 自身血量比例
            public int allyAliveCount;              // 我方存活人数
            public float allyAverageHealthRatio;    // 我方平均血量比例
            public int allyLowHealthCount;          // 我方残血人数
            public int enemyAliveCount;             // 敌方存活人数
            public float enemyAverageHealthRatio;   // 敌方平均血量比例
            public int enemyLowHealthCount;         // 敌方残血人数
        }
    }
}
