using System.Collections.Generic;
using System.Linq;
using QFramework;
using UnityEngine;
using GameFramework;
using GameFramework.Resource;
using System.Threading.Tasks;
using GameLogic.Character;
using System.Numerics;

namespace GameLogic.Battle
{
    public enum EDirection
    {
        Null = 0,
        Up = 1,
        Down = 2,
        Left = 3,
        Right = 4,
    }

    /// <summary>
    /// 战场网格系统接口
    /// </summary>
    public interface IBattleGridSystem : ISystem
    {
        Task LoadBattleGrid(string mapName, Dictionary<int, Vector2Int> characterPositions);
        void ClearBattleGrid();
        bool CharacterMove(int characterId, List<Vector2Int> turningPoints);
        List<Vector2Int> GetInRangePositions(Vector2Int centerPosition, EDirection direction, cfg.battle.RangeType rangeType, int[] parameters);
        List<int> GetInRangeCharacterIDs(Vector2Int centerPosition, EDirection direction, cfg.battle.RangeType rangeType, int[] parameters);
        List<Vector2Int> GetMovablePositions(Vector2Int startPosition, int range);
        UnityEngine.Vector3 GetTileWorldPosition(Vector2Int position);
        IBattleTile GetTile(Vector2Int position);
        Vector2Int? GetCharacterPosition(int characterInstanceId);
        
        /// <summary>
        /// 计算两个格子之间的路径距离（考虑障碍物，使用BFS）
        /// </summary>
        /// <returns>路径距离，如果无法到达则返回-1</returns>
        int GetPathDistance(Vector2Int from, Vector2Int to);

        /// <summary>
        /// 计算从起点到终点路径上的所有拐点坐标（包括起点和终点）
        /// </summary>
        /// <returns>拐点列表，如果无法到达则返回空列表</returns>
        List<Vector2Int> GetPathTurningPoints(Vector2Int from, Vector2Int to);
    }

    /// <summary>
    /// 战场网格系统实现
    /// </summary>
    public class BattleGridSystem : AbstractSystem, IBattleGridSystem
    {
        private BattleGrid _currentGrid;
        private GameObject _mapObj;
        private Dictionary<int, Vector2Int> _characterPositions;

        protected override void OnInit()
        {
            _currentGrid = null;
            _characterPositions = new Dictionary<int, Vector2Int>();
        }

        protected override void OnDeinit()
        {
            _currentGrid = null;
            _characterPositions?.Clear();
            _characterPositions = null;
            this.GetUtility<ILogicUtility>().Log("BattleGridSystem", "System", "已卸载。");
        }

        public async Task LoadBattleGrid(string mapName, Dictionary<int, Vector2Int> characterPositions)
        {
            // 已有地图则先清除
            if (_currentGrid != null || _mapObj != null)
            {
                ClearBattleGrid();
            }

            // 加载地图预制件
            _mapObj = await Framework.Interface.GetUtility<IResourceUtility>().InstantiateAsync(mapName + ".prefab");
            if (_mapObj == null)
            {
                this.GetUtility<ILogicUtility>().LogError("BattleGridSystem", "System", $"无法实例化地图预制件：{mapName}");
                return;
            }
            List<IBattleTile> tiles = new List<IBattleTile>();
            _mapObj.GetComponentsInChildren<IBattleTile>(tiles);
            // 初始化战场网格
            _currentGrid = new BattleGrid(tiles);
            this.GetUtility<ILogicUtility>().Log("BattleGridSystem", "System", $"已加载战场网格：{mapName}");
            // 初始化角色位置
            _InitCharacterPosition(characterPositions);
        }

        public void ClearBattleGrid()
        {
            _currentGrid = null;
            if (_mapObj != null)
            {
                Framework.Interface.GetUtility<IResourceUtility>().DestroyGameObject(_mapObj);
                _mapObj = null;
            }
            this.GetUtility<ILogicUtility>().Log("BattleGridSystem", "System", "已清除战场网格。");
        }

        private void _InitCharacterPosition(Dictionary<int, Vector2Int> characterPositions)
        {
            if (_currentGrid == null)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleGridSystem", "System", "当前没有加载战场网格，无法初始化角色位置。");
                return;
            }

            foreach (var kvp in characterPositions)
            {
                int characterId = kvp.Key;
                Vector2Int position = kvp.Value;

                var tileData = _currentGrid.GetTileData(position);
                if (tileData != null && tileData.IsWalkable)
                {
                    tileData.OccupiedCharacterId = characterId;
                    _characterPositions[characterId] = position;
                    this.SendEvent(new InitCharacterOnGridEvent
                    {
                        characterId = characterId,
                        position = position
                    });
                }
                else
                {
                    this.GetUtility<ILogicUtility>().LogWarning("BattleGridSystem", "System", $"无法在位置 {position} 初始化角色 {characterId}，该格子不可行走或不存在。");
                }
            }
        }

        public bool CharacterMove(int characterId, List<Vector2Int> turningPoints)
        {
            if (this.GetSystem<IBattleSystem>().CurrentActCharacterId != characterId)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleGridSystem", "System", "只能移动当前行动角色。");
                return false;
            }
            if (_currentGrid == null)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleGridSystem", "System", "当前没有加载战场网格，无法移动角色。");
                return false;
            }

            if (turningPoints == null || turningPoints.Count == 0)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleGridSystem", "System", "移动路径为空。");
                return false;
            }

            if (!_characterPositions.TryGetValue(characterId, out var currentPosition))
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleGridSystem", "System", $"角色 {characterId} 位置未知，无法移动。");
                return false;
            }

            // 目标位置是路径的最后一个点
            Vector2Int newPosition = turningPoints[turningPoints.Count - 1];

            var targetTile = _currentGrid.GetTileData(newPosition);
            if (targetTile == null || !targetTile.IsWalkable)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleGridSystem", "System", $"角色 {characterId} 无法移动到位置 {newPosition}");
                return false;
            }

            // 计算移动距离
            int moveDistance = 0;
            for (int i = 1; i < turningPoints.Count; i++)
            {
                int segmentDistance = this.GetUtility<IBattleUtility>().GetManhattanDistance(turningPoints[i - 1], turningPoints[i]);
                moveDistance += segmentDistance;
            }

            // 更新格子占用状态
            var currentTile = _currentGrid.GetTileData(currentPosition);
            if (currentTile != null)
            {
                currentTile.OccupiedCharacterId = null;
            }
            targetTile.OccupiedCharacterId = characterId;
            _characterPositions[characterId] = newPosition;

            this.SendEvent(new CharacterMovedEvent
            {
                characterInstanceId = characterId,
                from = currentPosition,
                to = newPosition,
                distance = moveDistance,
                path = turningPoints
            });

            return true;
        }

        public List<int> GetInRangeCharacterIDs(Vector2Int centerPosition, EDirection direction, cfg.battle.RangeType rangeType, int[] parameters)
        {

            List<int> characterIds = new List<int>();
            List<Vector2Int> positions = GetInRangePositions(centerPosition, direction, rangeType, parameters);
            foreach (var pos in positions)
            {
                var characterId = _currentGrid.GetCharacterAt(pos);
                if (characterId.HasValue)
                {
                    characterIds.Add(characterId.Value);
                }
            }
            return characterIds;
        }

        public List<Vector2Int> GetInRangePositions(Vector2Int centerPosition, EDirection direction, cfg.battle.RangeType rangeType, int[] parameters)
        {
            if (_currentGrid == null)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleGridSystem", "System", "当前没有加载战场网格，无法获取范围内格子。");
                return new List<Vector2Int>();
            }
            List<Vector2Int> positions;
            switch (rangeType)
            {
                case cfg.battle.RangeType.Circle:
                    int radius = parameters.Length > 0 ? parameters[0] : 0;
                    positions = _currentGrid.GetAllTilesCircle(centerPosition, radius);
                    break;
                default:
                    positions = new List<Vector2Int>();
                    this.GetUtility<ILogicUtility>().LogError("BattleGridSystem", "System", $"不支持的范围类型：{rangeType}");
                    break;
            }
            return positions;
        }

        /// <summary>
        /// 获取从起始点在指定范围内可移动的所有格子坐标
        /// </summary>
        /// <param name="startPosition">起始点坐标</param>
        /// <param name="range">移动范围（步数）</param>
        /// <returns>可移动的格子坐标列表</returns>
        public List<Vector2Int> GetMovablePositions(Vector2Int startPosition, int range)
        {
            if (_currentGrid == null)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleGridSystem", "System", "当前没有加载战场网格。");
                return new List<Vector2Int>();
            }

            return _currentGrid.GetReachableTilesCircle(startPosition, range);
        }

        public UnityEngine.Vector3 GetTileWorldPosition(Vector2Int position)
        {
            var targetTile = _currentGrid.GetTileData(position);
            if (targetTile == null)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleGridSystem", "System", $"位置 {position} 上没有格子数据，无法获取世界坐标。");
                return UnityEngine.Vector3.zero;
            }
            return targetTile.GetWorldPosition();
        }

        public IBattleTile GetTile(Vector2Int position)
        {
            if (_currentGrid == null)
            {
                return null;
            }
            var tileData = _currentGrid.GetTileData(position);
            return tileData?.Tile;
        }

        public Vector2Int? GetCharacterPosition(int characterInstanceId)
        {
            if (_characterPositions.TryGetValue(characterInstanceId, out var position))
            {
                return position;
            }
            return null;
        }

        public int GetPathDistance(Vector2Int from, Vector2Int to)
        {
            if (_currentGrid == null)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleGridSystem", "System", "当前没有加载战场网格。");
                return -1;
            }

            // 使用 GetPathTurningPoints 获取路径拐点
            var turningPoints = _currentGrid.GetPathTurningPoints(from, to);
            if (turningPoints.Count == 0)
            {
                return -1; // 无法到达
            }

            // 计算路径总长度（各段曼哈顿距离之和）
            var battleUtility = this.GetUtility<IBattleUtility>();
            int totalDistance = 0;
            for (int i = 1; i < turningPoints.Count; i++)
            {
                int segmentDistance = battleUtility.GetManhattanDistance(turningPoints[i - 1], turningPoints[i]);
                totalDistance += segmentDistance;
            }

            return totalDistance;
        }

        public List<Vector2Int> GetPathTurningPoints(Vector2Int from, Vector2Int to)
        {
            if (_currentGrid == null)
            {
                this.GetUtility<ILogicUtility>().LogWarning("BattleGridSystem", "System", "当前没有加载战场网格。");
                return new List<Vector2Int>();
            }

            return _currentGrid.GetPathTurningPoints(from, to);
        }
    }
}
