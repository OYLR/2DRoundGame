using UnityEngine;
using QFramework;
using GameCreator.Runtime.Common;

namespace GameLogic.Battle
{
    public interface IBattleTileSkillRangeHighlight : IController
    {
        GameObject gameObject { get; }
    }
    
    public class BattleTileSkillRangeHighlight : MonoBehaviour, IBattleTileSkillRangeHighlight
    {
        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }
    }
}
