using System.Collections.Generic;
using QFramework;

namespace GameLogic.Equipment
{
    // ===== 命令 =====

    /// <summary>
    /// 设置拥有的装备命令（覆盖背包）
    /// </summary>
    public class SetOwnedEquipmentsCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly IReadOnlyList<int> _equipmentIds;

        public SetOwnedEquipmentsCommand(int characterInstanceId, IReadOnlyList<int> equipmentIds)
        {
            _characterInstanceId = characterInstanceId;
            _equipmentIds = equipmentIds;
        }

        protected override void OnExecute()
        {
            this.GetSystem<IEquipmentSystem>().SetOwnedEquipments(_characterInstanceId, _equipmentIds);
        }
    }

    /// <summary>
    /// 获得装备命令（加入背包）
    /// </summary>
    public class GainEquipmentCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _equipmentId;

        public GainEquipmentCommand(int characterInstanceId, int equipmentId)
        {
            _characterInstanceId = characterInstanceId;
            _equipmentId = equipmentId;
        }

        protected override void OnExecute()
        {
            this.GetSystem<IEquipmentSystem>().GainEquipment(_characterInstanceId, _equipmentId);
        }
    }

    /// <summary>
    /// 失去装备命令（从背包移除）
    /// </summary>
    public class LoseEquipmentCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _equipmentId;

        public LoseEquipmentCommand(int characterInstanceId, int equipmentId)
        {
            _characterInstanceId = characterInstanceId;
            _equipmentId = equipmentId;
        }

        protected override void OnExecute()
        {
            this.GetSystem<IEquipmentSystem>().LoseEquipment(_characterInstanceId, _equipmentId);
        }
    }

    /// <summary>
    /// 装备装备命令（穿戴）
    /// </summary>
    public class EquipEquipmentCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _equipmentId;

        public EquipEquipmentCommand(int characterInstanceId, int equipmentId)
        {
            _characterInstanceId = characterInstanceId;
            _equipmentId = equipmentId;
        }

        protected override void OnExecute()
        {
            this.GetSystem<IEquipmentSystem>().EquipEquipment(_characterInstanceId, _equipmentId);
        }
    }

    /// <summary>
    /// 卸下装备命令
    /// </summary>
    public class UnequipEquipmentCommand : AbstractCommand
    {
        private readonly int _characterInstanceId;
        private readonly int _equipmentId;

        public UnequipEquipmentCommand(int characterInstanceId, int equipmentId)
        {
            _characterInstanceId = characterInstanceId;
            _equipmentId = equipmentId;
        }

        protected override void OnExecute()
        {
            this.GetSystem<IEquipmentSystem>().UnequipEquipment(_characterInstanceId, _equipmentId);
        }
    }
}
