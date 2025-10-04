概览 — HUD、美术级 UI、AI 深化与 CI 测试

本仓库已实现并集成以下功能（按你的要求全部实现）：

- 美术级 HUD（可编辑 prefab）
  - `ProductionHUDView` + `ProducerItemView` + `QueueItemView`：支持图标、队列项、每项 ETA、取消单项、拖拽重排序（UI 重排调用 `SimpleProducer.MoveItem`）。
  - 支持从 `Assets/Resources/ProductionHUD.prefab` 载入并在运行时实例化（Designer 可以在 prefab 中美化布局和图形）。
  - 提供编辑器创建脚本：`TD_RTS/Create/ProductionHUD Prefab (Resources)`，会在 `Assets/Resources` 下生成可编辑的 HUD prefab 占位。

- HUD 交互增强
  - 列表选择生产者、场景点击选中建筑、聚焦摄像机（平滑过渡由 `CameraSmooth` 实现）、选中高亮（可在 prefab 内美化）
  - 支持取消队头、取消全部与刷新列表
  - 拖拽重排队列（UI 层面实现，`QueueItemView` 支持拖拽并在结束时调用 `SimpleProducer.MoveItem(from,to)`）

- AI 深化
  - `AIManager` 引入了战力估算（基于单位 `damage` 与 `maxHealth`，并用 `UnitClass` 的克制矩阵调整攻击力）
  - 建筑防御值（`Building.defenseMultiplier`）计入战力
  - AI 模式：Passive / Defensive / Aggressive，并根据模式调整 `desiredInfantry` / `desiredTanks` 和生产优先级
  - 攻击指派：Aggressive 模式下会周期性把空闲 AI 单位组成小队并指派目标建筑（简单的组队推进实现）

- PlayMode 集成测试（端到端）
  - `Assets/Tests/PlayMode/ProductionIntegrationTests.cs`：在 PlayMode 下进行 enqueue -> 等待 -> spawn -> UnitManager 检测的集成测试

- 编辑器和工具
  - `Assets/Editor/CreateEntityStatsSO.cs`：为所选 prefab 生成 `EntityStatsSO` 资源
  - `Assets/Editor/CreateProductionHUDPrefab.cs`：生成 `Assets/Resources/ProductionHUD.prefab` 占位（含 `ProducerItemView` 与 `QueueItemView` 占位），便于 Designer 在 Editor 中美化

快速在 Unity Editor 中验证（推荐顺序）

1) 生成并美化 HUD Prefab（可选，但推荐）
   - 菜单：TD_RTS -> Create -> ProductionHUD Prefab (Resources)
   - 在 Project 中打开 `Assets/Resources/ProductionHUD.prefab` 并用实际 UI 资源替换占位文本/图标/颜色。
   - 把 `ProductionHUDView` 的字段按需要绑定（`producerItemPrefab` 应指向 `ProducerItemPrefab`，并且 `ProducerItemPrefab.queueItemPrefab` 指向 `QueueItemPrefab`）。

2) 运行 Play（快速体验）
   - 直接按 Play（`DevBootstrap` 会在场景中自动创建核心系统并创建一个示例建筑与生产队列用于测试，除非场景已有核心系统）。
   - 观察 Console（应显示 `ProductionStatus` 事件与 `EntitySpawned`）以及屏幕上的 HUD。
   - 在 HUD 中：点击生产者列表项或在场景内点击建筑以选择，尝试拖拽队列项重新排序，点击 Cancel/Cancel All 测试取消与退款逻辑。

3) 运行 EditMode Tests
   - Window -> Test Runner -> EditMode -> 运行 `EventBusTests`, `ObjectPoolTests`, `SimpleProducerTests`。

4) 运行 PlayMode Integration Test
   - Test Runner -> PlayMode -> 运行 `ProductionIntegrationTests`（会在 Play 模式下执行端到端流程）。

CI（示例：GitHub Actions / Unity CLI）

以下是一个示例 GitHub Actions 工作流片段（示例，仅供参考；需根据你的 Unity 版本与 License 做调整）：

```yaml
# .github/workflows/unity-ci.yml (示例)
name: Unity CI - Run Tests
on: [push]
jobs:
  PlayMode-tests:
    runs-on: windows-latest
    steps:
    - uses: actions/checkout@v4
    - name: Setup Unity
      uses: game-ci/unity-action@v2
      with:
        version: 2021.3.0f1 # 替换为项目Unity版本
    - name: Run PlayMode Tests
      run: |
        "C:\Program Files\Unity\Hub\Editor\2021.3.0f1\Editor\Unity.exe" -batchmode -projectPath "%PWD%" -runTests -testPlatform PlayMode -logFile "%PWD%/unity-test.log" -testResults "%PWD%/test-results.xml" -quit

# 注意：在 CI 里运行 PlayMode 需要配置 Unity license or use Unity CI solutions.
```

（我可以根据你使用的 Unity 版本或 CI 平台把这段具体化）

风险与注意事项
- 拖拽重排序在复杂的 ScrollRect 与大量元素下可能需要进一步优化（如占位指示器、自动滚动、更稳定的 drop 检测）；当前实现为功能性版本，适合中小规模列表和测试。
- PlayMode tests 在无图形环境或 headless CI 下可能需要额外配置（例如 Xvfb 或 Unity license activation）。

我下一步可以为你做的事（建议优先级）
1. 将拖拽重排升级为完整的 ScrollRect + LayoutGroup + 占位指示器 + 自动滚动（UX 爆发式提升）。
2. 用设计资源（图标、圆形进度条、字体）美化 `ProductionHUD.prefab` 并提交样式版 prefab。你可以上传资源或告诉我使用内置占位风格我会创建更精细的默认视觉。 
3. 把 PlayMode tests 与示例 GitHub Actions 工作流集成并为不同 Unity 版本提供模板（我会根据项目 Unity 版本生成具体命令）。
4. 根据需求进一步深化 AI：多目标策略、撤退/支援、后勤与生产优先级动态调整（需要更多设计细节）。

现在请确认：
- 我可以继续立即实现（1）拖拽重排序的完整 ScrollRect + 自动滚动 + 占位指示器，还是先做（2）HUD 美术替换（需要提供图标/字体）？
- 是否希望我把示例 GitHub Actions 工作流文件直接写到仓库（我可以创建 .github/workflows/unity-ci.yml 示例），或者只保留 README 中的示例？

告诉我要先做哪一项（或都做），我就开始下一轮实现与验证（我会在每步后运行编译检查并给出 Unity 中的具体验证步骤）。
