using UnityEngine;
using QFramework;
using GameCreator.Runtime.Common;

namespace GameLogic.Battle
{
    public interface IBattleTileMoveHighlight : IController
    {
        GameObject gameObject { get; }
    }
    
    public class BattleTileMoveHighlight : MonoBehaviour, IBattleTileMoveHighlight
    {
        private Vector2Int _position;

        private void Awake()
        {
            var tile = GetComponentInParent<IBattleTile>();
            if (tile == null)
            {
                this.GetUtility<ILogicUtility>().LogError("BattleTileMoveHighlight", "Awake", "未能在父对象中找到 IBattleTile 组件。");
                return;
            }
            _position = tile.Position;
        }

        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }

        private void OnMouseDown()
        {
            this.SendCommand(new PlayerSelectMoveGridCommand(_position));
        }
    }
}
