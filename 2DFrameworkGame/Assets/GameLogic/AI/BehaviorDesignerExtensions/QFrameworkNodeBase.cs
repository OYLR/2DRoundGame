using BehaviorDesigner.Runtime.Tasks;
using QFramework;

namespace GameLogic.AI
{
    /// <summary>
    /// 集成QFramework的Behavior Designer Action基类
    /// 提供SendCommand、GetSystem等QFramework方法
    /// </summary>
    public abstract class QFrameworkAction : Action
    {
        /// <summary>
        /// 角色实例ID（从行为树共享变量获取）
        /// </summary>
        protected int CharacterInstanceId
        {
            get
            {
                var value = Owner.GetVariable("CharacterInstanceId");
                if (value != null && value.GetValue() is int id)
                {
                    return id;
                }
                return -1;
            }
        }

        /// <summary>
        /// 发送Command
        /// </summary>
        protected void SendCommand<T>(T command) where T : ICommand
        {
            Logic.Interface.SendCommand(command);
        }

        /// <summary>
        /// 获取System
        /// </summary>
        protected T GetSystem<T>() where T : class, ISystem
        {
            return Logic.Interface.GetSystem<T>();
        }

        /// <summary>
        /// 获取Model
        /// </summary>
        protected T GetModel<T>() where T : class, IModel
        {
            return Logic.Interface.GetModel<T>();
        }

        /// <summary>
        /// 获取Utility
        /// </summary>
        protected T GetUtility<T>() where T : class, IUtility
        {
            return Logic.Interface.GetUtility<T>();
        }
    }

    /// <summary>
    /// 集成QFramework的Behavior Designer Conditional基类
    /// </summary>
    public abstract class QFrameworkConditional : Conditional
    {
        /// <summary>
        /// 角色实例ID（从行为树共享变量获取）
        /// </summary>
        protected int CharacterInstanceId
        {
            get
            {
                var value = Owner.GetVariable("CharacterInstanceId");
                if (value != null && value.GetValue() is int id)
                {
                    return id;
                }
                return -1;
            }
        }

        /// <summary>
        /// 获取System
        /// </summary>
        protected T GetSystem<T>() where T : class, ISystem
        {
            return Logic.Interface.GetSystem<T>();
        }

        /// <summary>
        /// 获取Model
        /// </summary>
        protected T GetModel<T>() where T : class, IModel
        {
            return Logic.Interface.GetModel<T>();
        }

        /// <summary>
        /// 获取Utility
        /// </summary>
        protected T GetUtility<T>() where T : class, IUtility
        {
            return Logic.Interface.GetUtility<T>();
        }
    }
}
