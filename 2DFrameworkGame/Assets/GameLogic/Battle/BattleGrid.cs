using System.Collections.Generic;
using UnityEngine;

namespace GameLogic.Battle
{
    /// <summary>
    /// 运行时战场格子（包含动态状态）
    /// </summary>
    public class BattleTileData
    {
        /// <summary>
        /// 占据此格子的角色实例ID（null表示无人占据）
        /// </summary>
        public int? OccupiedCharacterId { get; set; }
        public IBattleTile Tile { get; private set; }
        /// <summary>
        /// 格子是否可行走（无障碍且无人占据）
        /// </summary>
        public bool IsWalkable => !OccupiedCharacterId.HasValue;
        public Vector3 GetWorldPosition()
        {
            return Tile.WorldPosition;
        }

        public BattleTileData(IBattleTile tile)
        {
            Tile = tile;
            OccupiedCharacterId = null;
        }
    }

    /// <summary>
    /// 运行时战场网格（从BattleMapData初始化）
    /// </summary>
    public class BattleGrid
    {
        /// <summary>
        /// 所有格子（使用字典提高查询效率）
        /// </summary>
        private Dictionary<Vector2Int, BattleTileData> _tileDataList;

        public BattleGrid(List<IBattleTile> tiles)
        {
            _tileDataList = new Dictionary<Vector2Int, BattleTileData>();
            // 从地图数据初始化格子
            foreach (var tile in tiles)
            {
                var tileData = new BattleTileData(tile);
                _tileDataList[tile.Position] = tileData;
            }
        }

        /// <summary>
        /// 获取格子
        /// </summary>
        public BattleTileData GetTileData(Vector2Int position)
        {
            return _tileDataList.TryGetValue(position, out var tileData) ? tileData : null;
        }

        /// <summary>
        /// 检查格子是否可行走
        /// </summary>
        public bool IsWalkable(Vector2Int position)
        {
            var tileData = GetTileData(position);
            return tileData != null && tileData.IsWalkable;
        }

        /// <summary>
        /// 获取格子上的角色ID
        /// </summary>
        public int? GetCharacterAt(Vector2Int position)
        {
            var tileData = GetTileData(position);
            return tileData?.OccupiedCharacterId;
        }

        /// <summary>
        /// 设置角色位置（更新格子占用状态）
        /// </summary>
        public bool SetCharacterPosition(int characterId, Vector2Int newPosition)
        {
            // 检查新位置是否可行走
            if (!IsWalkable(newPosition))
            {
                return false;
            }

            // 清除旧位置的占用
            foreach (var tileData in _tileDataList.Values)
            {
                if (tileData.OccupiedCharacterId == characterId)
                {
                    tileData.OccupiedCharacterId = null;
                }
            }

            // 设置新位置的占用
            var newTileData = GetTileData(newPosition);
            if (newTileData != null)
            {
                newTileData.OccupiedCharacterId = characterId;
                return true;
            }

            return false;
        }

        /// <summary>
        /// 清除角色占用（角色死亡或离开地图时调用）
        /// </summary>
        public void ClearCharacterPosition(int characterId)
        {
            foreach (var tileData in _tileDataList.Values)
            {
                if (tileData.OccupiedCharacterId == characterId)
                {
                    tileData.OccupiedCharacterId = null;
                }
            }
        }

        public List<Vector2Int> GetAllTilesCircle(Vector2Int center, int range)
        {
            var result = new List<Vector2Int>();

            for (int dx = -range; dx <= range; dx++)
            {
                int limit = range - Mathf.Abs(dx);
                for (int dy = -limit; dy <= limit; dy++)
                {
                    Vector2Int pos = new Vector2Int(center.x + dx, center.y + dy);
                    if (_tileDataList.ContainsKey(pos))
                    {
                        result.Add(pos);
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 获取从起始点在指定圆形范围内可到达的所有格子坐标（BFS 算法）
        /// </summary>
        /// <param name="startPosition">起始点坐标</param>
        /// <param name="range">移动范围（步数）</param>
        /// <returns>可到达的格子坐标列表</returns>
        public List<Vector2Int> GetReachableTilesCircle(Vector2Int startPosition, int range)
        {
            var result = new List<Vector2Int>();
            var visited = new HashSet<Vector2Int>();
            var queue = new Queue<(Vector2Int position, int distance)>();

            // 起始点必须存在
            if (!_tileDataList.ContainsKey(startPosition))
            {
                return result;
            }

            queue.Enqueue((startPosition, 0));
            visited.Add(startPosition);

            // 四个方向：上下左右
            Vector2Int[] directions = new Vector2Int[]
            {
                new Vector2Int(0, 1),   // 上
                new Vector2Int(0, -1),  // 下
                new Vector2Int(-1, 0),  // 左
                new Vector2Int(1, 0)    // 右
            };

            while (queue.Count > 0)
            {
                var (currentPos, currentDist) = queue.Dequeue();
                result.Add(currentPos);

                // 如果已达到最大范围，不再扩展
                if (currentDist >= range)
                {
                    continue;
                }

                // 尝试四个方向
                foreach (var dir in directions)
                {
                    Vector2Int nextPos = currentPos + dir;

                    // 跳过已访问的格子
                    if (visited.Contains(nextPos))
                    {
                        continue;
                    }

                    // 检查格子是否存在且可行走
                    var tileData = GetTileData(nextPos);
                    if (tileData != null && tileData.IsWalkable)
                    {
                        visited.Add(nextPos);
                        queue.Enqueue((nextPos, currentDist + 1));
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 计算从起点到终点路径上的所有拐点坐标（包括起点和终点）
        /// </summary>
        /// <returns>拐点列表，如果无法到达则返回空列表</returns>
        public List<Vector2Int> GetPathTurningPoints(Vector2Int from, Vector2Int to)
        {
            var result = new List<Vector2Int>();

            // 起点或终点不存在
            var fromTile = GetTileData(from);
            var toTile = GetTileData(to);
            if (fromTile == null || toTile == null)
            {
                return result;
            }

            // 终点不可行走
            if (!toTile.IsWalkable)
            {
                return result;
            }

            // 起点和终点相同
            if (from == to)
            {
                result.Add(from);
                return result;
            }

            // BFS搜索最短路径，记录前驱节点
            var visited = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            var parent = new Dictionary<Vector2Int, Vector2Int>();

            queue.Enqueue(from);
            visited.Add(from);
            parent[from] = from; // 起点的前驱是自己

            Vector2Int[] directions = new Vector2Int[]
            {
                new Vector2Int(0, 1),   // 上
                new Vector2Int(0, -1),  // 下
                new Vector2Int(-1, 0),  // 左
                new Vector2Int(1, 0)    // 右
            };

            bool foundPath = false;

            while (queue.Count > 0)
            {
                var currentPos = queue.Dequeue();

                // 尝试四个方向
                foreach (var dir in directions)
                {
                    Vector2Int nextPos = currentPos + dir;

                    // 找到目标
                    if (nextPos == to)
                    {
                        parent[to] = currentPos;
                        foundPath = true;
                        break;
                    }

                    // 跳过已访问的格子
                    if (visited.Contains(nextPos))
                    {
                        continue;
                    }

                    // 检查格子是否存在且可行走
                    var tileData = GetTileData(nextPos);
                    if (tileData != null && tileData.IsWalkable)
                    {
                        visited.Add(nextPos);
                        parent[nextPos] = currentPos;
                        queue.Enqueue(nextPos);
                    }
                }

                if (foundPath)
                {
                    break;
                }
            }

            // 无法到达
            if (!foundPath)
            {
                return result;
            }

            // 回溯路径
            var path = new List<Vector2Int>();
            var current = to;
            while (current != from)
            {
                path.Add(current);
                current = parent[current];
            }
            path.Add(from);
            path.Reverse();

            // 提取拐点（方向改变的点）
            result.Add(path[0]); // 始终包括起点

            for (int i = 1; i < path.Count - 1; i++)
            {
                Vector2Int prevDir = path[i] - path[i - 1];
                Vector2Int nextDir = path[i + 1] - path[i];

                // 方向改变，这是一个拐点
                if (prevDir != nextDir)
                {
                    result.Add(path[i]);
                }
            }

            result.Add(path[path.Count - 1]); // 始终包括终点

            return result;
        }
    }
}
