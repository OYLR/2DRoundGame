using UnityEngine;
using BehaviorDesigner.Runtime;
using QFramework;

namespace GameLogic.AI
{
    public interface IAICharacterBrain : IController
    {
        void Initialize(int characterInstanceId);

        void Think();
    }

    /// <summary>
    /// AI角色大脑（封装BehaviorTree组件）
    /// 挂载在AI角色的GameObject上
    /// </summary>
    [RequireComponent(typeof(BehaviorTree))]
    public class AICharacterBrain : MonoBehaviour, IAICharacterBrain
    {
        /// <summary>
        /// 角色实例ID
        /// </summary>
        public int CharacterInstanceId { get; private set; }

        private BehaviorTree _behaviorTree;

        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }

        /// <summary>
        /// 初始化AI大脑
        /// </summary>
        public void Initialize(int characterInstanceId)
        {
            CharacterInstanceId = characterInstanceId;
            _behaviorTree = GetComponent<BehaviorTree>();

            if (_behaviorTree == null)
            {
                Debug.LogError($"AICharacterBrain: 未找到BehaviorTree组件，characterInstanceId={characterInstanceId}");
                return;
            }

            // 设置行为树的共享变量
            _behaviorTree.SetVariableValue("CharacterInstanceId", characterInstanceId);

            Debug.Log($"AICharacterBrain: 已初始化，characterInstanceId={characterInstanceId}");
        }

        /// <summary>
        /// 触发AI思考（执行行为树）
        /// </summary>
        public void Think()
        {
            if (_behaviorTree == null)
            {
                Debug.LogWarning($"AICharacterBrain: BehaviorTree为null，无法执行，characterInstanceId={CharacterInstanceId}");
                return;
            }

            // 启用行为树（如果未启用）
            if (!_behaviorTree.enabled)
            {
                _behaviorTree.enabled = true;
            }

            // 发送外部事件触发行为树执行
            //_behaviorTree.SendEvent("OnTurnStart");
            _behaviorTree.EnableBehavior();

            Debug.Log($"AICharacterBrain: 触发AI思考，characterInstanceId={CharacterInstanceId}");
        }
    }
}
