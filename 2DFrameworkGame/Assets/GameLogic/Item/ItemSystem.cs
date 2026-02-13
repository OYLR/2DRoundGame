using System.Collections.Generic;
using GameFramework;
using GameFramework.Config;
using GameLogic.Battle;
using GameLogic.Buff;
using QFramework;
using UnityEngine;

namespace GameLogic.Item
{
    /// <summary>
    /// 道具系统接口
    /// </summary>
    public interface IItemSystem : ISystem
    {
        /// <summary>
        /// 获取角色拥有的道具列表（itemId -> count）
        /// </summary>
        IReadOnlyDictionary<int, int> GetOwnedItems(int characterInstanceId);

        /// <summary>
        /// 获取角色指定道具的数量
        /// </summary>
        int GetItemCount(int characterInstanceId, int itemId);

        /// <summary>
        /// 角色获得道具
        /// </summary>
        bool GainItem(int characterInstanceId, int itemId, int count);

        /// <summary>
        /// 角色失去道具
        /// </summary>
        bool LoseItem(int characterInstanceId, int itemId, int count);

        /// <summary>
        /// 战斗内使用道具（会触发道具效果并减少数量）
        /// </summary>
        bool UseItemInBattle(int characterInstanceId, int itemId, EDirection direction, Vector2Int position);

        /// <summary>
        /// 使用道具（会触发道具效果并减少数量）
        /// </summary>

        bool UseItem(int characterInstanceId, int itemId, int targetInstanceId);
    }

    /// <summary>
    /// 道具系统实现
    /// </summary>
    public class ItemSystem : AbstractSystem, IItemSystem
    {
        // 角色 instanceId -> (道具 itemId -> 数量)
        private Dictionary<int, Dictionary<int, int>> _characterItems;
        // 道具行为实例缓存：ItemType -> Behavior 实例
        private Dictionary<int, IItemBehavior> _behaviorCache;

        protected override void OnInit()
        {
            _characterItems = new Dictionary<int, Dictionary<int, int>>();
            _behaviorCache = new Dictionary<int, IItemBehavior>();
            _RegisterItemBehaviors();
        }

        protected override void OnDeinit()
        {
            _characterItems?.Clear();
            _characterItems = null;

            _behaviorCache?.Clear();
            _behaviorCache = null;

            ItemBehaviorFactory.Clear();

            this.GetUtility<ILogicUtility>().Log("ItemSystem", "System", "已卸载。");
        }

        private void _RegisterItemBehaviors()
        {
            // 按约定：ItemType 枚举中的每个值都应有一个继承 ItemBehaviorBase 的类，命名为 {TypeName}ItemBehavior
            // 例如：HealNum -> GameLogic.Item.HealNumItemBehavior
            ItemBehaviorFactory.Clear();

            var itemTypeEnum = typeof(cfg.item.ItemType);
            int registeredCount = 0;
            foreach (cfg.item.ItemType itemType in System.Enum.GetValues(itemTypeEnum))
            {
                var typeName = System.Enum.GetName(itemTypeEnum, itemType);
                if (string.IsNullOrWhiteSpace(typeName) || typeName == "Null")
                {
                    continue;
                }

                var behaviorClassName = $"{typeName}ItemBehavior";
                var fullName = $"GameLogic.Item.{behaviorClassName}";
                var behaviorType = this.GetUtility<ILogicUtility>().FindType(fullName);
                if (behaviorType == null)
                {
                    this.GetUtility<ILogicUtility>().LogWarning("ItemSystem", "ItemBehavior", $"未找到道具行为类。ItemType={itemType}({(int)itemType}), ExpectedType={fullName}");
                    continue;
                }

                if (!typeof(ItemBehaviorBase).IsAssignableFrom(behaviorType))
                {
                    this.GetUtility<ILogicUtility>().LogError("ItemSystem", "ItemBehavior", $"道具行为类未继承 ItemBehaviorBase。ItemType={itemType}({(int)itemType}), Type={behaviorType.FullName}");
                    continue;
                }

                ItemBehaviorFactory.Register((int)itemType, behaviorType);
                registeredCount++;
            }

            this.GetUtility<ILogicUtility>().Log("ItemSystem", "ItemBehavior", $"已自动注册道具行为。count={registeredCount}");
        }

        /// <summary>
        /// 获取或创建道具行为实例（使用缓存）
        /// </summary>
        private IItemBehavior _GetOrCreateBehavior(int itemType)
        {
            // 尝试从缓存获取
            if (_behaviorCache.TryGetValue(itemType, out var cachedBehavior))
            {
                return cachedBehavior;
            }

            // 缓存中没有，创建新实例
            var behavior = ItemBehaviorFactory.Create(itemType);
            if (behavior != null)
            {
                _behaviorCache[itemType] = behavior;
                this.GetUtility<ILogicUtility>().Log("ItemSystem", "ItemBehavior", 
                    $"创建并缓存道具行为实例。itemType={itemType}");
            }

            return behavior;
        }

        public IReadOnlyDictionary<int, int> GetOwnedItems(int characterInstanceId)
        {
            if (_characterItems.TryGetValue(characterInstanceId, out var items))
            {
                return items;
            }
            return new Dictionary<int, int>();
        }

        public int GetItemCount(int characterInstanceId, int itemId)
        {
            if (_characterItems.TryGetValue(characterInstanceId, out var items))
            {
                if (items.TryGetValue(itemId, out var count))
                {
                    return count;
                }
            }
            return 0;
        }

        public bool GainItem(int characterInstanceId, int itemId, int count)
        {
            if (count <= 0)
            {
                this.GetUtility<ILogicUtility>().LogWarning("ItemSystem", "Item", $"获得道具数量无效。characterInstanceId={characterInstanceId}, itemId={itemId}, count={count}");
                return false;
            }

            // 检查道具配置是否存在
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            var itemConfig = tables.TbItem.GetOrDefault(itemId);
            if (itemConfig == null)
            {
                this.GetUtility<ILogicUtility>().LogError("ItemSystem", "ConfigSystem", $"找不到道具配置。itemId={itemId}");
                return false;
            }

            if (!_characterItems.TryGetValue(characterInstanceId, out var items))
            {
                items = new Dictionary<int, int>();
                _characterItems[characterInstanceId] = items;
            }

            if (!items.TryGetValue(itemId, out var currentCount))
            {
                currentCount = 0;
            }

            items[itemId] = currentCount + count;

            this.GetUtility<ILogicUtility>().Log("ItemSystem", "Item", $"获得道具。characterInstanceId={characterInstanceId}, itemId={itemId}, count={count}, newTotal={items[itemId]}");

            return true;
        }

        public bool LoseItem(int characterInstanceId, int itemId, int count)
        {
            if (count <= 0)
            {
                this.GetUtility<ILogicUtility>().LogWarning("ItemSystem", "Item", $"失去道具数量无效。characterInstanceId={characterInstanceId}, itemId={itemId}, count={count}");
                return false;
            }

            if (!_characterItems.TryGetValue(characterInstanceId, out var items))
            {
                this.GetUtility<ILogicUtility>().LogWarning("ItemSystem", "Item", $"角色没有任何道具。characterInstanceId={characterInstanceId}");
                return false;
            }

            if (!items.TryGetValue(itemId, out var currentCount))
            {
                this.GetUtility<ILogicUtility>().LogWarning("ItemSystem", "Item", $"角色没有该道具。characterInstanceId={characterInstanceId}, itemId={itemId}");
                return false;
            }

            if (currentCount < count)
            {
                this.GetUtility<ILogicUtility>().LogWarning("ItemSystem", "Item", $"道具数量不足。characterInstanceId={characterInstanceId}, itemId={itemId}, current={currentCount}, required={count}");
                return false;
            }

            items[itemId] = currentCount - count;
            if (items[itemId] <= 0)
            {
                items.Remove(itemId);
            }

            this.GetUtility<ILogicUtility>().Log("ItemSystem", "Item", $"失去道具。characterInstanceId={characterInstanceId}, itemId={itemId}, count={count}, remaining={items.GetValueOrDefault(itemId, 0)}");

            return true;
        }

        public bool UseItemInBattle(int characterInstanceId, int itemId, EDirection direction, UnityEngine.Vector2Int position)
        {
            // 检查是否拥有道具
            var currentCount = GetItemCount(characterInstanceId, itemId);
            if (currentCount <= 0)
            {
                this.GetUtility<ILogicUtility>().LogWarning("ItemSystem", "Item", $"没有该道具可使用。characterInstanceId={characterInstanceId}, itemId={itemId}");
                return false;
            }

            // 获取道具配置
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            var itemConfig = tables.TbItem.GetOrDefault(itemId);
            if (itemConfig == null)
            {
                this.GetUtility<ILogicUtility>().LogError("ItemSystem", "ConfigSystem", $"找不到道具配置。itemId={itemId}");
                return false;
            }

            // 获取使用者角色数据
            var characterSystem = this.GetSystem<Character.ICharacterSystem>();
            if (!characterSystem.TryGetCharacter(characterInstanceId, out var userData))
            {
                this.GetUtility<ILogicUtility>().LogError("ItemSystem", "CharacterSystem", $"找不到使用者角色数据。characterInstanceId={characterInstanceId}");
                return false;
            }

            // 创建道具行为（使用缓存）
            var behavior = _GetOrCreateBehavior((int)itemConfig.ItemType);
            if (behavior == null)
            {
                this.GetUtility<ILogicUtility>().LogError("ItemSystem", "ItemBehavior", $"未注册的道具类型。itemType={itemConfig.ItemType}");
                return false;
            }

            // 构建道具上下文
            var context = new ItemContextInBattle
            {
                ItemConfig = itemConfig,
                UserData = userData,
                Direction = direction,
                Position = position
            };

            // 执行道具效果
            behavior.ExecuteInBattle(context);

            // 消耗道具
            if (!LoseItem(characterInstanceId, itemId, 1))
            {
                this.GetUtility<ILogicUtility>().LogError("ItemSystem", "Item", $"使用道具后无法减少数量。characterInstanceId={characterInstanceId}, itemId={itemId}");
                return false;
            }

            // 发送道具使用事件
            this.SendEvent(new ItemUsedInBattleEvent
            {
                userInstanceId = characterInstanceId,
                itemId = itemId,
                targetPosition = position,
                delay = itemConfig.Delay
            });

            this.GetUtility<ILogicUtility>().Log("ItemSystem", "Item", $"战斗内使用道具。characterInstanceId={characterInstanceId}, itemId={itemId}, itemType={itemConfig.ItemType}, position={position}");

            return true;
        }

        public bool UseItem(int characterInstanceId, int itemId, int targetInstanceId = -1)
        {
            // 检查是否拥有道具
            var currentCount = GetItemCount(characterInstanceId, itemId);
            if (currentCount <= 0)
            {
                this.GetUtility<ILogicUtility>().LogWarning("ItemSystem", "Item", $"没有该道具可使用。characterInstanceId={characterInstanceId}, itemId={itemId}");
                return false;
            }

            // 获取道具配置
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            var itemConfig = tables.TbItem.GetOrDefault(itemId);
            if (itemConfig == null)
            {
                this.GetUtility<ILogicUtility>().LogError("ItemSystem", "ConfigSystem", $"找不到道具配置。itemId={itemId}");
                return false;
            }

            // 获取使用者角色数据
            var characterSystem = this.GetSystem<Character.ICharacterSystem>();
            if (!characterSystem.TryGetCharacter(characterInstanceId, out var userData))
            {
                this.GetUtility<ILogicUtility>().LogError("ItemSystem", "CharacterSystem", $"找不到使用者角色数据。characterInstanceId={characterInstanceId}");
                return false;
            }

            Character.ICharacterRuntimeData targetData = null;
            // 获取目标角色数据（如果有目标的话）
            if (targetInstanceId != -1)
            {
                if (!characterSystem.TryGetCharacter(targetInstanceId, out targetData))
                {
                    this.GetUtility<ILogicUtility>().LogError("ItemSystem", "CharacterSystem", $"找不到目标角色数据。targetInstanceId={targetInstanceId}");
                    return false;
                }
            }

            // 创建道具行为（使用缓存）
            var behavior = _GetOrCreateBehavior((int)itemConfig.ItemType);
            if (behavior == null)
            {
                this.GetUtility<ILogicUtility>().LogError("ItemSystem", "ItemBehavior", $"未注册的道具类型。itemType={itemConfig.ItemType}");
                return false;
            }

            // 构建道具上下文
            var context = new ItemContext
            {
                ItemConfig = itemConfig,
                UserData = userData,
                TargetData = targetData
            };

            // 执行道具效果
            behavior.Execute(context);

            // 消耗道具
            if (!LoseItem(characterInstanceId, itemId, 1))
            {
                this.GetUtility<ILogicUtility>().LogError("ItemSystem", "Item", $"使用道具后无法减少数量。characterInstanceId={characterInstanceId}, itemId={itemId}");
                return false;
            }

            this.GetUtility<ILogicUtility>().Log("ItemSystem", "Item", $"使用道具。characterInstanceId={characterInstanceId}, itemId={itemId}, itemType={itemConfig.ItemType}");

            return true;
        }
    }
}
