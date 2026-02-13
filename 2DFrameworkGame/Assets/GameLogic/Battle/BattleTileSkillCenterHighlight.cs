using UnityEngine;
using QFramework;
using GameCreator.Runtime.Common;

namespace GameLogic.Battle
{
    public interface IBattleTileSkillCenterHighlight : IController
    {
        GameObject gameObject { get; }
    }
    
    public class BattleTileSkillCenterHighlight : MonoBehaviour, IBattleTileSkillCenterHighlight
    {
        private Vector2Int _position;

        private void Awake()
        {
            var tile = GetComponentInParent<IBattleTile>();
            if (tile == null)
            {
                this.GetUtility<ILogicUtility>().LogError("BattleTileSkillCenterHighlight", "Awake", "未能在父对象中找到 IBattleTile 组件。");
                return;
            }
            _position = tile.Position;
        }

        private void OnMouseEnter()
        {
            // 发送鼠标进入命令
            this.SendCommand(new PlayerHoverSkillCenterGridCommand(_position));
        }

        private void OnMouseExit()
        {
            // 发送鼠标离开命令
            this.SendCommand(new PlayerHoverSkillCenterGridCommand(null));
        }

        private void OnMouseDown()
        {
            this.SendCommand(new PlayerSelectSkillCenterGridCommand(_position));
        }

        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }
    }
}
