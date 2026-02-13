using System.Collections.Generic;
using GameFramework;
using GameFramework.Config;
using QFramework;
using UnityEngine;
using GameLogic.Character;
using BehaviorDesigner.Runtime.Tasks;

namespace GameLogic.Equipment
{
    /// <summary>
    /// 装备系统接口
    /// </summary>
    public interface IEquipmentSystem : ISystem
    {
        // ===== 拥有的装备（背包）=====

        /// <summary>
        /// 获取角色拥有的所有装备 ID（背包）
        /// </summary>
        IReadOnlyList<int> GetOwnedEquipments(int characterInstanceId);

        /// <summary>
        /// 设置角色拥有的所有装备（覆盖背包）
        /// </summary>
        void SetOwnedEquipments(int characterInstanceId, IReadOnlyList<int> equipmentIds);

        /// <summary>
        /// 角色获得新装备（加入背包）
        /// </summary>
        bool GainEquipment(int characterInstanceId, int equipmentId);

        /// <summary>
        /// 角色失去某装备（从背包移除）
        /// </summary>
        bool LoseEquipment(int characterInstanceId, int equipmentId);

        // ===== 装备的装备（穿戴）=====

        /// <summary>
        /// 获取角色当前装备的所有装备 ID（穿戴中）
        /// </summary>
        IReadOnlyList<int> GetEquippedEquipments(int characterInstanceId);

        /// <summary>
        /// 角色装上某装备（从背包装备到身上）
        /// </summary>
        bool EquipEquipment(int characterInstanceId, int equipmentId);

        /// <summary>
        /// 角色卸下某装备（从身上卸下到背包）
        /// </summary>
        bool UnequipEquipment(int characterInstanceId, int equipmentId);
    }

    /// <summary>
    /// 装备系统实现
    /// </summary>
    public class EquipmentSystem : AbstractSystem, IEquipmentSystem
    {
        // 角色 instanceId -> 拥有的装备 ID 列表（背包）
        private Dictionary<int, List<int>> _characterOwnedEquipments;

        // 角色 instanceId -> 装备的装备 ID 列表（穿戴中）
        private Dictionary<int, List<int>> _characterEquippedEquipments;

        protected override void OnInit()
        {
            _characterOwnedEquipments = new Dictionary<int, List<int>>();
            _characterEquippedEquipments = new Dictionary<int, List<int>>();
        }

        protected override void OnDeinit()
        {
            // 清理所有装备数据
            _characterOwnedEquipments?.Clear();
            _characterOwnedEquipments = null;

            _characterEquippedEquipments?.Clear();
            _characterEquippedEquipments = null;

            this.GetUtility<ILogicUtility>().Log("EquipmentSystem", "EquipmentSystem", "已卸载。");
        }

        // ===== 拥有的装备（背包）=====

        public IReadOnlyList<int> GetOwnedEquipments(int characterInstanceId)
        {
            if (_characterOwnedEquipments.TryGetValue(characterInstanceId, out var ownedList))
            {
                return ownedList.AsReadOnly();
            }
            return System.Array.Empty<int>();
        }

        public void SetOwnedEquipments(int characterInstanceId, IReadOnlyList<int> equipmentIds)
        {
            if (!_characterOwnedEquipments.TryGetValue(characterInstanceId, out var ownedList))
            {
                ownedList = new List<int>();
                _characterOwnedEquipments[characterInstanceId] = ownedList;
            }

            ownedList.Clear();
            if (equipmentIds != null)
            {
                for (int i = 0; i < equipmentIds.Count; i++)
                {
                    ownedList.Add(equipmentIds[i]);
                }
            }

            this.GetUtility<ILogicUtility>().Log("EquipmentSystem", "Equipment", $"设置拥有的装备。characterInstanceId={characterInstanceId}, count={ownedList.Count}");
        }

        public bool GainEquipment(int characterInstanceId, int equipmentId)
        {
            if (!_characterOwnedEquipments.TryGetValue(characterInstanceId, out var ownedList))
            {
                ownedList = new List<int>();
                _characterOwnedEquipments[characterInstanceId] = ownedList;
            }

            // 检查是否已拥有
            if (ownedList.Contains(equipmentId))
            {
                this.GetUtility<ILogicUtility>().LogWarning("EquipmentSystem", "Equipment", $"已拥有该装备。characterInstanceId={characterInstanceId}, equipmentId={equipmentId}");
                return false;
            }

            ownedList.Add(equipmentId);

            this.GetUtility<ILogicUtility>().Log("EquipmentSystem", "Equipment", $"获得装备。characterInstanceId={characterInstanceId}, equipmentId={equipmentId}");
            return true;
        }

        public bool LoseEquipment(int characterInstanceId, int equipmentId)
        {
            if (!_characterOwnedEquipments.TryGetValue(characterInstanceId, out var ownedList))
            {
                return false;
            }

            bool removed = ownedList.Remove(equipmentId);
            if (!removed)
            {
                return false;
            }

            // 如果装备中有该装备，也需要卸下
            if (_characterEquippedEquipments.TryGetValue(characterInstanceId, out var equippedList))
            {
                if (equippedList.Remove(equipmentId))
                {
                    this.SendEvent(new UpdateEquipmentStatsEvent { characterInstanceId = characterInstanceId });
                    this.GetUtility<ILogicUtility>().Log("EquipmentSystem", "Equipment", $"失去装备时自动卸下。characterInstanceId={characterInstanceId}, equipmentId={equipmentId}");
                }
            }

            this.GetUtility<ILogicUtility>().Log("EquipmentSystem", "Equipment", $"失去装备。characterInstanceId={characterInstanceId}, equipmentId={equipmentId}");
            return true;
        }

        // ===== 装备的装备（穿戴）=====

        public IReadOnlyList<int> GetEquippedEquipments(int characterInstanceId)
        {
            if (_characterEquippedEquipments.TryGetValue(characterInstanceId, out var equippedList))
            {
                return equippedList.AsReadOnly();
            }
            return System.Array.Empty<int>();
        }

        public bool EquipEquipment(int characterInstanceId, int equipmentId)
        {
            // 检查是否拥有该装备
            if (!_characterOwnedEquipments.TryGetValue(characterInstanceId, out var ownedList) ||
                !ownedList.Contains(equipmentId))
            {
                this.GetUtility<ILogicUtility>().LogWarning("EquipmentSystem", "Equipment", $"不拥有该装备，无法装备。characterInstanceId={characterInstanceId}, equipmentId={equipmentId}");
                return false;
            }

            if (!_characterEquippedEquipments.TryGetValue(characterInstanceId, out var equippedList))
            {
                equippedList = new List<int>();
                _characterEquippedEquipments[characterInstanceId] = equippedList;
            }

            // 检查是否已装备
            if (equippedList.Contains(equipmentId))
            {
                this.GetUtility<ILogicUtility>().LogWarning("EquipmentSystem", "Equipment", $"已装备该装备。characterInstanceId={characterInstanceId}, equipmentId={equipmentId}");
                return false;
            }

            equippedList.Add(equipmentId);

            this.SendEvent(new UpdateEquipmentStatsEvent { characterInstanceId = characterInstanceId });

            this.GetUtility<ILogicUtility>().Log("EquipmentSystem", "Equipment", $"装上装备。characterInstanceId={characterInstanceId}, equipmentId={equipmentId}");
            return true;
        }

        public bool UnequipEquipment(int characterInstanceId, int equipmentId)
        {
            if (!_characterEquippedEquipments.TryGetValue(characterInstanceId, out var equippedList))
            {
                return false;
            }

            bool removed = equippedList.Remove(equipmentId);
            if (!removed)
            {
                return false;
            }

            this.SendEvent(new UpdateEquipmentStatsEvent { characterInstanceId = characterInstanceId });

            this.GetUtility<ILogicUtility>().Log("EquipmentSystem", "Equipment", $"卸下装备。characterInstanceId={characterInstanceId}, equipmentId={equipmentId}");
            return true;
        }
    }
}
