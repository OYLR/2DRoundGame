using UnityEngine;
using QFramework;
using System;

namespace GameLogic.Battle
{
    interface IBattleUtility : IUtility
    {
        public int GetManhattanDistance(Vector2Int from, Vector2Int to);

        public Vector2Int DirectionToVector2Int(EDirection direction);
    }

    public class BattleUtility : IBattleUtility
    {
        /// <summary>
        /// 计算曼哈顿距离
        /// </summary>
        /// <param name="from">起点</param>
        /// <param name="to">终点</param>
        /// <returns>曼哈顿距离</returns>
        public int GetManhattanDistance(Vector2Int from, Vector2Int to)
        {
            return Math.Abs(from.x - to.x) + Math.Abs(from.y - to.y);
        }

        public Vector2Int DirectionToVector2Int(EDirection direction)
        {
            switch (direction)
            {
                case EDirection.Up:
                    return new Vector2Int(0, 1);
                case EDirection.Down:
                    return new Vector2Int(0, -1);
                case EDirection.Left:
                    return new Vector2Int(-1, 0);
                case EDirection.Right:
                    return new Vector2Int(1, 0);
                default:
                    return Vector2Int.zero;
            }
        }
    }
}