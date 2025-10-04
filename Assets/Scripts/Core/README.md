核心脚本概述

我新增/更新的内容：
- EventBus.cs：一个集中式、类型安全的事件总线以及许多事件结构体（资源变更、实体生成/销毁、生产事件）。
- GameEntity.cs：单位/建筑的基类（包含生命值、所有者、生成/销毁事件）。
- Building.cs：与管理器包装器注册的建筑组件。
- BuildingManager.cs：建筑的静态注册表。
- BuildingManagerBehaviour.cs：MonoBehaviour包装器，暴露实例、事件以及供GameManager/UIManager使用的辅助查询方法。
- Unit.cs：与UnitManager兼容的轻量级单位实现。
- UnitManager.cs：完整的UnitManager MonoBehaviour（包含生产队列、配置、查询功能）。
- AIManager.cs：简单的AI决策循环（在AI建筑上使用SimpleProducer）。
- UIManager.cs：HUD管理器，现在可监听生产队列/进度事件。
- ResourceManager.cs：资源系统，发布事件并供生产者使用。
- SimpleProducer.cs：生产队列 + 冷却机制 + 发布进度和队列事件；支持取消并退款。
- ObjectPool.cs：用于预制件/效果的简单单例对象池。
- EntityStatsSO.cs / LocalizationSO.cs：用于存储统计数据和本地化信息的ScriptableObject容器。
- GameManager.cs已更新为使用BuildingManagerBehaviour。

如何在场景中快速连接：
1. 创建一个空的游戏对象“Core”并附加以下组件：
   - GameManager
   - ResourceManager
   - UnitManager
   - AIManager
   - BuildingManagerBehaviour
   - ObjectPool
2. 添加一个带有`UIManager`的UI游戏对象，并在检视面板中分配文本字段
3. 创建EntityStats SO资源（资源 -> 创建 -> TD_RTS -> EntityStats）并设置预制件
4. 创建包含GameEntity + Building + SimpleProducer的建筑预制件，在SimpleProducer上设置原型

开发引导程序：新增的`DevBootstrap.cs`会在运行时创建管理器，并创建一个带有生产者的测试建筑，该生产者会将一个虚拟的EntityStatsSO（无预制件）加入队列，以在日志中演示队列和进度事件。

接下来的建议（低风险、高价值）：
- 创建简单的单位预制件用于测试，并将它们与`EntityStatsSO`关联。
- 在测试场景中，将`UIManager`与实际的UI文本元素挂钩。
- 实现寻路和更好的AI行为（攻击/撤退），目前这些还是占位符。
- 若有需要，可扩展EventBus，增加优先级/按订阅者取消所有订阅的功能。
- 为`EventBus`、`SimpleProducer`和`ObjectPool`添加单元测试。

如果您需要，我可以：
- 添加测试场景和示例预制件。
- 实现一个小型编辑器脚本，用于创建默认的`EntityStatsSO`资源。
- 添加可在EditMode下运行的单元测试（NUnit）。

这些新增和更新的脚本构建了一个相对完整的游戏核心框架，涵盖了实体管理、资源系统、生产机制、AI决策以及UI交互等关键模块。通过事件总线实现了各模块间的低耦合通信，便于后续功能扩展和维护。按照场景连接步骤进行配置后，结合开发引导程序，可快速搭建起一个基础的游戏运行环境，为后续的功能迭代和测试奠定了良好基础。