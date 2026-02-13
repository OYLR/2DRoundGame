using UnityEngine;
using BehaviorDesigner.Runtime;

namespace GameLogic.AI
{
    /// <summary>
    /// Behavior Designer的Vector2Int共享变量
    /// </summary>
    [System.Serializable]
    public class SharedVector2Int : SharedVariable<Vector2Int>
    {
        public static implicit operator SharedVector2Int(Vector2Int value)
        {
            return new SharedVector2Int { Value = value };
        }
    }

    /// <summary>
    /// Behavior Designer的Int列表共享变量
    /// </summary>
    [System.Serializable]
    public class SharedIntList : SharedVariable<System.Collections.Generic.List<int>>
    {
        public static implicit operator SharedIntList(System.Collections.Generic.List<int> value)
        {
            return new SharedIntList { Value = value };
        }

        public override void InitializePropertyMapping(BehaviorDesigner.Runtime.BehaviorSource behaviorSource)
        {
            if (Value == null)
            {
                Value = new System.Collections.Generic.List<int>();
            }
            base.InitializePropertyMapping(behaviorSource);
        }
    }
}
