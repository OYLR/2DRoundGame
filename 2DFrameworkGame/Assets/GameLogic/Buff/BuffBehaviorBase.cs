using UnityEngine;

namespace GameLogic.Buff
{
    /// <summary>
    /// Buff 行为抽象基类，提供默认空实现
    /// 具体 Buff 可以继承此类，只重写需要的生命周期方法
    /// </summary>
    public abstract class BuffBehaviorBase : IBuffBehavior
    {
        public virtual void OnAdded(BuffInstance context)
        {
            // 默认空实现
        }

        public virtual void OnStacked(BuffInstance context)
        {
            // 默认空实现
        }

        public virtual void OnRemoved(BuffInstance context)
        {
            // 默认空实现
        }

        public virtual void OnExpired(BuffInstance context)
        {
            // 默认空实现
        }

        public virtual void OnRoundStart(BuffInstance context)
        {
            // 默认空实现
        }

        public virtual void OnRoundEnd(BuffInstance context)
        {
            // 默认空实现
        }

        public virtual void OnActionStart(BuffInstance context)
        {
            // 默认空实现
        }

        public virtual void OnActionEnd(BuffInstance context)
        {
            // 默认空实现
        }

        public virtual void OnInstantDo(BuffInstance context)
        {
            // 默认空实现
        }
    }
}
