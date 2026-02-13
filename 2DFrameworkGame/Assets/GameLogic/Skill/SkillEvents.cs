using cfg;
using GameLogic.Battle;

namespace GameLogic.Skill
{
    /// <summary>
    /// 技能使用事件
    /// </summary>
    public struct SkillUsedEvent
    {
        /// <summary>
        /// 释放者实例ID
        /// </summary>
        public int casterInstanceId;

        /// <summary>
        /// 技能配置
        /// </summary>
        public cfg.skill.Skill config;

        /// <summary>
        /// 释放位置
        /// </summary>
        public UnityEngine.Vector2Int position;

        /// <summary>
        /// 释放方向
        /// </summary>
        public EDirection direction;
    }

    public struct SkillExecutedEvent
    {
        public int casterInstanceId;
        public cfg.skill.Skill config;
    }
}
