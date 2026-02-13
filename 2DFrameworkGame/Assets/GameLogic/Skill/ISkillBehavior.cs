using GameLogic.Battle;
using UnityEngine;

namespace GameLogic.Skill
{
    /// <summary>
    /// 技能行为接口
    /// </summary>
    public interface ISkillBehavior
    {
        /// <summary>
        /// 执行技能
        /// </summary>
        /// <param name="context">技能上下文</param>
        void Execute(SkillContext context);

        int SimulateDamage(SkillContext context);
        float SimulateScore(SkillContext context, SkillScoreWeights weights);
    }

    /// <summary>
    /// 技能上下文（包含技能释放时的所有信息）
    /// </summary>
    public class SkillContext
    {
        /// <summary>
        /// 技能配置
        /// </summary>
        public cfg.skill.Skill SkillConfig { get; set; }

        /// <summary>
        /// 释放者数据
        /// </summary>
        public Character.ICharacterRuntimeData CasterData { get; set; }

        /// <summary>
        /// 释放方向
        /// </summary>
        public EDirection Direction { get; set; }

        /// <summary>
        /// 释放位置
        /// </summary>

        public Vector2Int Position { get; set; }
    }
}
