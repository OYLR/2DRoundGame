# Copilot 指令（2DFrameworkGame / Unity）

## QFramework 架构设计原则

### 四层架构
1. **表现层（IController）** - ViewController 层
   - 职责：接收输入和状态变化时的表现，一般情况下 MonoBehaviour 均为表现层
   - 权限：
     - ✅ 可以获取 System
     - ✅ 可以获取 Model
     - ✅ 可以发送 Command
     - ✅ 可以监听 Event

2. **系统层（ISystem）** - System 层
   - 职责：帮助 IController 承担一部分逻辑，在多个表现层共享的逻辑（如计时系统、商城系统、成就系统等）
   - 权限：
     - ✅ 可以获取 System
     - ✅ 可以获取 Model
     - ✅ 可以监听 Event
     - ✅ 可以发送 Event

3. **数据层（IModel）** - Model 层
   - 职责：负责数据的定义、数据的增删查改方法的提供
   - 权限：
     - ✅ 可以获取 Utility
     - ✅ 可以发送 Event

4. **工具层（IUtility）** - Utility 层
   - 职责：提供基础设施（存储、序列化、网络连接、蓝牙、SDK、框架集成等）
   - 权限：
     - ❌ 啥都干不了，可以集成第三方库或封装 API

5. **Command（核心概念）**
   - 职责：封装业务逻辑，协调多个 System/Model 的状态变更
   - 权限：
     - ✅ 可以获取 System
     - ✅ 可以获取 Model
     - ✅ 可以发送 Event
     - ✅ 可以发送 Command

### 层级规则（必须严格遵守）
- **IController 更改 ISystem、IModel 的状态必须用 Command**（不能直接调用修改方法）
- **ISystem、IModel 状态变更后通知 IController 必须用 Event 或 BindableProperty**
- **IController 可以获取 ISystem、IModel 对象来进行数据查询**（只读操作）
- **ICommand 不能有状态**（必须是无状态的）
- **上层可以直接获取下层，下层不能获取上层对象**
- **下层向上层通信用 Event**
- **上层向下层通信用方法调用**（仅限查询，状态变更用 Command）
- **IController 的交互逻辑为特殊情况，只能用 Command**

### 最佳实践（Event 发送时机）
- **Event 必须在 System/Model 层发送，不要在 Command 层发送**
  - ✅ 正确：`BuffSystem.AddBuff()` 方法内部在状态变更后发送 `BuffAddedEvent`
  - ❌ 错误：`AddBuffCommand.OnExecute()` 调用 `buffSystem.AddBuff()` 后再发送事件
  - 原因：保证状态变更和事件通知的一致性，无论通过何种方式调用 System 方法都会发送事件
- **Command 层只负责协调和调用，不负责事件通知**
  - Command 的职责是封装业务逻辑、协调多个 System/Model
  - Event 是 System/Model 的职责，属于"状态变更后的通知"
- **示例**：
  ```csharp
  // Command 层（简洁，只调用）
  public class AddBuffCommand : AbstractCommand {
      protected override void OnExecute() {
          this.GetSystem<IBuffSystem>().AddBuff(characterId, buffId);
      }
  }
  
  // System 层（负责状态变更和事件发送）
  public bool AddBuff(int characterInstanceId, int buffId) {
      // ... 状态变更逻辑 ...
      buffList.Add(newBuff);
      
      // 状态变更后立即发送事件
      this.SendEvent(new BuffAddedEvent {
          CharacterInstanceId = characterInstanceId,
          BuffId = buffId
      });
      return true;
  }
  ```

### Event System vs UniRX 响应式变量使用原则
- **System/Model 层必须使用 QFramework Event System**
  - ✅ 符合架构原则：下层向上层通信用 Event
  - ✅ 状态变更和事件通知一致性保证
  - ✅ 调试友好，易于追踪数据流
  - ✅ 适合跨系统通信和复杂业务逻辑
  - 示例：`BuffSystem.AddBuff()` 完成后发送 `BuffAddedEvent`

- **Controller 层可以使用 UniRX（但仅限内部）**
  - ⚠️ 仅用于 UI 数据绑定和本地显示逻辑
  - ⚠️ 不能在 System/Model 层暴露 `BindableProperty`
  - ⚠️ Controller 不能通过 UniRX 直接修改 System 状态
  - 示例：UI 组件内部使用 `ReactiveProperty` 绑定文本显示

- **禁止的做法**
  ```csharp
  // ❌ 错误：在 System 层暴露 BindableProperty
  public class CharacterSystem : AbstractSystem {
      public BindableProperty<int> Hp;  // 违反架构
  }
  
  // ❌ 错误：Controller 直接修改响应式变量
  characterSystem.Hp.Value = 100;  // 应该通过 Command
  ```

- **正确的做法**
  ```csharp
  // ✅ 正确：System 层用 Event 通知
  public class CharacterSystem : AbstractSystem {
      public void SetHp(int hp) {
          _hp = hp;
          this.SendEvent(new HpChangedEvent { NewHp = hp });
      }
  }
  
  // ✅ 正确：Controller 监听事件
  Logic.Interface.RegisterEvent<HpChangedEvent>(e => {
      hpText.text = e.NewHp.ToString();
  }).UnRegisterWhenGameObjectDestroyed(gameObject);
  ```

### System 之间的调用规则
根据调用场景选择合适的通信方式：

#### 1. 只读查询（直接调用）
- **推荐方式**：直接通过 `this.GetSystem<>()` 调用
- **适用场景**：查询数据、获取状态，不涉及状态修改
- **示例**：
  ```csharp
  // BuffSystem 查询 CharacterSystem
  var characterSystem = this.GetSystem<ICharacterSystem>();
  if (characterSystem.TryGetCharacter(characterInstanceId, out var character))
  {
      // 使用查询到的角色数据
  }
  ```

#### 2. 状态修改 - 单向通知（Event）
- **推荐方式**：修改方法内部发送 Event
- **适用场景**：一个 System 状态变更后，需要通知其他 System（可能多个）
- **优点**：解耦、多个 System 可选择性监听、易于扩展
- **示例**：
  ```csharp
  // EquipmentSystem 装备变更后通知
  public bool EquipEquipment(int characterInstanceId, int equipmentId)
  {
      // ... 状态变更逻辑 ...
      equippedList.Add(equipmentId);
      
      // 发送事件通知其他系统
      this.SendEvent(new UpdateStatsModifierEvent { 
          CharacterInstanceId = characterInstanceId 
      });
      return true;
  }
  
  // CharacterSystem 监听并响应
  protected override void OnInit()
  {
      this.RegisterEvent<UpdateStatsModifierEvent>(_OnUpdateStatsModifier);
  }
  
  private void _OnUpdateStatsModifier(UpdateStatsModifierEvent e)
  {
      if (TryGetCharacter(e.CharacterInstanceId, out var character))
      {
          character.RecalculateFinalStats();
      }
  }
  ```

#### 3. 状态修改 - 多系统协调（Command）
- **推荐方式**：封装成 Command 集中管理
- **适用场景**：
  - 需要协调多个 System 的状态变更
  - 复杂业务逻辑需要集中管理
  - 需要事务性保证（要么全成功，要么全失败）
- **优点**：业务逻辑集中、易于测试和维护、支持撤销/重做
- **示例**：
  ```csharp
  // 角色死亡需要协调多个 System
  public class CharacterDeathCommand : AbstractCommand
  {
      private readonly int _characterId;
      
      public CharacterDeathCommand(int characterId)
      {
          _characterId = characterId;
      }
      
      protected override void OnExecute()
      {
          var buffSystem = this.GetSystem<IBuffSystem>();
          var equipmentSystem = this.GetSystem<IEquipmentSystem>();
          var characterSystem = this.GetSystem<ICharacterSystem>();
          
          // 协调多个 System 的状态变更
          buffSystem.RemoveAllBuffs(_characterId);
          equipmentSystem.UnequipAll(_characterId);
          characterSystem.MarkAsDead(_characterId);
      }
  }
  ```

#### 4. 决策流程图
```
System A 需要调用 System B
         |
         v
    是否修改状态？
    /            \
  否              是
  |               |
直接调用        单系统还是多系统？
查询方法        /              \
            单系统            多系统
              |                 |
          简单修改？          Command
          /      \           协调多个
        是        否          System
        |         |
    直接调用    Event
    修改方法    通知变更
```

#### 5. 总结表格

| 场景 | 推荐方式 | 示例 | 原因 |
|-----|---------|------|------|
| System → System 查询 | **直接调用** | `characterSystem.TryGetCharacter(id, out var char)` | 简单高效，符合同层调用原则 |
| System → System 单向通知 | **Event** | `this.SendEvent(new UpdateStatsModifierEvent())` | 解耦，多个 System 可选择性监听 |
| 跨多个 System 的业务逻辑 | **Command** | `this.SendCommand(new CharacterDeathCommand(id))` | 集中管理复杂流程，易于测试和维护 |
| Controller → System 修改 | **Command（必须）** | `Logic.Interface.SendCommand(new AddBuffCommand())` | 架构强制要求，保证单向数据流 |
| 简单的单 System 状态修改 | **直接调用 + Event** | `buffSystem.AddBuff()` 内部发送 Event | 代码简洁，事件通知由被调用方负责 |

**关键判断标准**：
- 只查询数据 → 直接调用
- 单系统修改 → 直接调用修改方法（方法内部发送 Event）
- 多系统协调 → Command
- Controller 发起 → 必须 Command

## 快速上手（入口与分层）
- QFramework `Architecture<>`：框架侧入口 `Assets/GameFramework/Framework.cs` 注册 Resource/UI/Audio/Config/Pool；逻辑侧入口 `Assets/GameLogic/Logic.cs` 注册 `IInputSystem`。
- 引导场景必须包含 `Assets/GameFramework/FrameworkMain.cs`：Awake 创建 `GlobalObject`(DontDestroyOnLoad) / `SceneObject`，所有 `GlobalSingleton<>`/`SceneSingleton<>` 都依赖它。

## 场景硬约定（UI）
- `UISystem` 通过 `GameObject.Find` 查找 `UIRoot` 与 `UICamera`（`Assets/GameFramework/UI/UISystem.cs`）；缺失会导致空引用。

## 单例/生命周期
- 单例基类：`Assets/GameFramework/Util/Singleton.cs`。
- 新单例优先继承 `GlobalSingleton<T>` 或 `SceneSingleton<T>`，不要手动在场景里拖拽实例（除 `FrameworkMain`/`UIRoot`/`UICamera` 等硬约定对象）。

## 资源系统（Resources.txt + 引用计数）
- `ResourceSystem` 启动时读取 `Assets/Resources/Resources.txt`（通过 `Resources.Load<TextAsset>("Resources")`）。
- key = `fileName + ext`（例如 `UIMainWindow.prefab`、`FMODEventMapper.txt`）。不要手改 `Resources.txt`：用菜单生成。
- 新增/移动 `Assets/Resources/**` 资源后执行 Unity 菜单 `Resources/Collect All Resources`（脚本：`Assets/GameFramework/Resource/Editor/CollectResources.cs`，会先生成 FMOD mapper 再写 `Resources.txt`）。
- 优先用 `IResourceUtility`（`Assets/GameFramework/Resource/ResourceUtility.cs`）：
  - 实例化/回收：`Instantiate(key, parent, isFromPool)` / `InstantiateAsync(...)` / `DestroyGameObject(go)`（走对象池+释放引用）。
  - Sprite/Texture：用 `script.GetSprite(key)`/`GetTexture(key)` 扩展（会自动挂 `ResourceLoader`，并在 `OnDestroy` 统一 `Release`）。
- 若直接调用 `IResourceSystem.Load/LoadAsync`，需要手动 `Release(key)`，否则引用计数不会下降。

## GameObject 对象池（LRU=100）
- `Assets/GameFramework/Resource/GameObjectPoolSystem.cs`：仅当 `isFromPool=true` 才复用；容量 `MAX_POOL_SIZE=100`，按 key 做 LRU 淘汰。
- Pool 物体会挂 `LoadedPrefabController(Key, IsFromPool)`；建议自定义组件实现 `IPoolableGameObject.Reset()` 做状态复位（否则只会挂空实现 `BasicPoolableGameObject`）。

## UI（窗口 + Wrapper + VisualScripting）
- `UIWindow.Show/Hide/Destroy` 通过 QFramework `Command -> Event` 驱动 `UISystem` 维护激活窗口与深度（每层 +1000）；`Hide()` 后 5 秒用 `IResourceUtility.DestroyGameObject` 回收。
- Wrapper 必须在命名空间 `GameLogic.UI`，通常继承 `UIWindowWrapper<T> : SceneSingleton<T>`；用 `[UIWindowResourceInfo("SomeWindow.prefab")]` 绑定资源 key。
- 生成 wrapper/窗口脚本：Unity 菜单 `Assets/Create/Framework/Create UIWindow Script`（`Assets/GameFramework/UI/Editor/CreateUIWindow.cs`）。
- VisualScripting 节点会通过 `IUISystem.GetWindowWrapperInstance(name)` 反射创建 wrapper，并用 `JsonUtility` 反序列化 `IUIWindowWrapperParam`（见 `Assets/GameLogic/PuginsExtend/VisualScripting/Node/OpenUIWindowNode.cs`）。

## 音频（FMOD 映射）
- `AudioSystem` 从 `FMODEventMapper.txt` 读取 `audioName -> eventPath`（audioName = FMOD event 路径最后一段）。
- 变更 FMOD Events 后运行 Unity 菜单 `Resources/Generate FMOD Events Mapper`，或直接跑 `Resources/Collect All Resources`。

## 配置（Luban bytes in Resources）
- `ConfigSystem` 通过 `Resources.Load<TextAsset>($"Config/{file}")` 加载；确保生成文件位于 `Assets/Resources/Config/{file}.bytes`。
- 常用生成流程：运行 `LubanConfig/gen.bat`（`dotnet Tools/Luban/Luban.dll ...`），输出代码到 `Assets/Luban/Code`，输出 bytes 到 `Assets/Resources/Config`。

## System 生命周期管理（OnInit / OnDeinit）

### OnInit 最佳实践
1. **所有成员变量必须在 OnInit 中初始化，不要在声明时初始化**
   - ✅ 正确：`private Dictionary<int, Data> _data;` → `OnInit() { _data = new(); }`
   - ❌ 错误：`private Dictionary<int, Data> _data = new();`
   - 原因：
     - 保证 OnInit/OnDeinit 的对称性，方便 Architecture 重新初始化
     - 声明时初始化的对象在 Deinit 后仍然存在（无法被 GC），会导致内存泄漏
     - OnInit 是 System 的"构造函数"，应该集中管理所有初始化逻辑

2. **OnInit 执行顺序**（按依赖关系从下到上）
   ```csharp
   protected override void OnInit()
   {
       // 1. 初始化基础数据结构（集合、字典等）
       _characters = new Dictionary<int, CharacterRuntimeData>();
       _nextInstanceId = 1;
       
       // 2. 初始化依赖的 Provider/Helper（如果有）
       _baseStatsProvider = new LubanCharacterBaseStatsProvider();
       
       // 3. 注册事件监听（最后注册，确保数据结构已准备好）
       this.RegisterEvent<BuffAddedEvent>(_OnBuffAdded);
   }
   ```

3. **不要使用 readonly 修饰符**
   - 在 OnInit 中赋值的成员变量不能使用 `readonly`
   - `readonly` 只能在声明时或构造函数中初始化

### OnDeinit 最佳实践
1. **必须与 OnInit 对称，清理所有资源**
   ```csharp
   protected override void OnDeinit()
   {
       // 1. 取消注册事件监听（与 OnInit 顺序相反）
       this.UnRegisterEvent<BuffAddedEvent>(_OnBuffAdded);
       
       // 2. 释放 Provider/Helper 引用
       _baseStatsProvider = null;
       
       // 3. 清理数据结构（调用 Clear() 并置为 null）
       _characters?.Clear();
       _characters = null;
       
       // 4. 重置计数器/标志位
       _nextInstanceId = 0;
       
       // 5. 可选：输出日志确认卸载
       Debug.Log("CharacterSystem: 已卸载。");
   }
   ```

2. **为什么需要 OnDeinit**
   - QFramework 的 `TypeEventSystem` 是实例化的，每个 Architecture 有自己的事件系统
   - 当 `Architecture.Deinit()` 后再 `Init()`，会创建新的 TypeEventSystem 实例
   - 旧 System 如果没有 UnRegister 事件，会继续监听旧的 TypeEventSystem（内存泄漏）
   - 旧 System 不会收到新 Architecture 的事件（因为事件系统是新实例）

3. **OnDeinit 清理检查清单**
   - ✅ UnRegisterEvent（所有在 OnInit 中注册的事件）
   - ✅ Clear 所有集合/字典（`List<>`, `Dictionary<>`, `Queue<>` 等）
   - ✅ 释放对象引用（置为 `null`）
   - ✅ Dispose 实现了 IDisposable 的对象（如 InputActions）
   - ✅ 重置计数器/标志位到初始状态
   - ✅ 销毁 GameObject（如对象池中的缓存对象）

### 示例对比

**错误示例**（声明时初始化）：
```csharp
public class BuffSystem : AbstractSystem, IBuffSystem
{
    private readonly Dictionary<int, List<BuffInstance>> _characterBuffs = new();
    
    protected override void OnInit()
    {
        // ❌ _characterBuffs 已经在声明时创建，无法在 OnDeinit 后重新初始化
    }
    
    protected override void OnDeinit()
    {
        _characterBuffs.Clear();
        // ❌ 无法将 _characterBuffs 置为 null（readonly），旧对象永远不会被 GC
    }
}
```

**正确示例**（OnInit 初始化）：
```csharp
public class BuffSystem : AbstractSystem, IBuffSystem
{
    private Dictionary<int, List<BuffInstance>> _characterBuffs;
    
    protected override void OnInit()
    {
        // ✅ 在 OnInit 中创建新实例
        _characterBuffs = new Dictionary<int, List<BuffInstance>>();
    }
    
    protected override void OnDeinit()
    {
        // ✅ 清理后置为 null，允许 GC 回收
        _characterBuffs?.Clear();
        _characterBuffs = null;
    }
}
```

### 特殊情况

1. **常量和静态字段**
   - 常量（`const`）和静态只读字段（`static readonly`）可以在声明时初始化
   - 它们不属于实例状态，不受 OnInit/OnDeinit 影响
   ```csharp
   private const int MAX_POOL_SIZE = 100;  // ✅ 常量可以
   private const string WRAPPER_NAMESPACE_SUFFIX = "GameLogic.UI.";  // ✅ 常量可以
   ```

2. **Unity 组件引用**
   - 通过 `GameObject.Find` 或属性访问的 Unity 组件不需要在 OnInit 中初始化
   - 但应该在 OnDeinit 中清理引用
   ```csharp
   private Camera _uiCamera;  // ✅ 延迟初始化（通过属性 get）
   
   public Camera UICamera
   {
       get
       {
           if (_uiCamera == null)
           {
               _uiCamera = GameObject.Find("UICamera").GetComponent<Camera>();
           }
           return _uiCamera;
       }
   }
   
   protected override void OnDeinit()
   {
       _uiCamera = null;  // ✅ 清理引用
   }
   ```

## 代码风格（按现有代码保持一致）
- 命名：
  - 接口：`I*`
  - 系统：`*System`
  - 工具：`*Utility`
  - 私有字段：`_camelCase`
  - 公共方法：`PascalCase`
  - **私有/保护方法：`_PascalCase`（必须以下划线开头）**
  - 常量：`MAX_*` 或 `CONSTANT_NAME`
  - 例外：Unity 生命周期方法（`Start`, `Update`, `OnEnable` 等）不需要下划线
- 交互：跨系统优先用 QFramework `Command -> Event`（例如 UI 的 `ShowUIWindowCommand/ShowUIWindowEvent`）。
