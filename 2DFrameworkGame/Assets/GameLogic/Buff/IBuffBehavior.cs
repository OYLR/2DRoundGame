namespace GameLogic.Buff
{
    /// <summary>
    /// Buff 行为接口，定义 Buff 的生命周期钩子方法
    /// 每个具体的 Buff 类型应实现此接口
    /// </summary>
    public interface IBuffBehavior
    {
        /// <summary>
        /// Buff 添加时调用
        /// </summary>
        /// <param name="context">Buff 上下文信息</param>
        void OnAdded(BuffInstance context);

        /// <summary>
        /// Buff 叠加时调用
        /// </summary>
        /// <param name="context">Buff 上下文信息</param>
        void OnStacked(BuffInstance context);

        /// <summary>
        /// Buff 移除时调用
        /// </summary>
        /// <param name="context">Buff 上下文信息</param>
        void OnRemoved(BuffInstance context);

        /// <summary>
        /// Buff 过期时调用
        /// </summary>
        /// <param name="context">Buff 上下文信息</param>
        void OnExpired(BuffInstance context);

        /// <summary>
        /// 回合开始时调用
        /// </summary>
        /// <param name="context">Buff 上下文信息</param>
        void OnRoundStart(BuffInstance context);

        /// <summary>
        /// 回合结束时调用
        /// </summary>
        /// <param name="context">Buff 上下文信息</param>
        void OnRoundEnd(BuffInstance context);

        /// <summary>
        /// 角色行动开始时调用
        /// </summary>
        /// <param name="context">Buff 上下文信息</param>
        void OnActionStart(BuffInstance context);

        /// <summary>
        /// 角色行动结束时调用
        /// </summary>
        /// <param name="context">Buff 上下文信息</param>
        void OnActionEnd(BuffInstance context);

        /// <summary>
        /// 即时效果触发时调用
        /// </summary>
        /// <param name="context">Buff 上下文信息</param>
        void OnInstantDo(BuffInstance context);
    }
}
