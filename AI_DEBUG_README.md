AI 调试系统说明（中文）

概述
---
本说明文档介绍项目中为 AI 调试所新增的工具与工作流：

- 基于 Unity UI (Canvas + TextMeshPro) 的调试面板：`AIDebugHUDCanvas`（显示 AI 状态与事件日志，支持滚动与快捷键控制）。
- 旧版 OnGUI 调试面板：`AIDebugHUD`（保留为备份，可禁用）。
- 路径服务：`AIPathingService`（封装寻路、路径下发、阻塞检测与重算统计）。
- AI 行为控制器增强：`AIBehaviorController` 增加了事件日志、建造/占领评分采样、Gizmos 可视化与 HUD 访问器。
- 参数配置：`AIBehaviorTuning`（用于调优阈值、开关与可视化颜色）。
- 场景视图可视化（Gizmos）：建造候选点与占领阵型的即时可视化。

文件清单（本说明涵盖）
- Assets/Scripts/Core/AIBehaviorController.cs
- Assets/Scripts/Core/AIBehaviorTuning.cs
- Assets/Scripts/Core/AIPathingService.cs
- Assets/Scripts/Core/AIDebugHUDCanvas.cs
- Assets/Scripts/Core/AIDebugHUD.cs (旧版 OnGUI)
- Assets/Scripts/Core/AIDebugHUD.cs

快速开始（Unity 编辑器）
---
1. 确认 TextMeshPro 已安装：
   - Window -> Package Manager -> 搜索并安装 "TextMeshPro"（若尚未安装）。

2. 创建并配置 `AIBehaviorTuning` 资产：
   - 右键 Project 面板 -> Create -> TD_RTS -> AI -> BehaviorTuning（生成 `AIBehaviorTuning`）。
   - 在 Inspector 中根据需要调整参数：
     - `enableUIDebug`：是否启用 UI HUD（默认 true）。
     - `enableEventLog`：是否记录事件日志。
     - `enableGizmos`：是否在 Scene 视图绘制建造/占领点的 Gizmos。
     - 调整颜色 `buildScoreLow` / `buildScoreHigh` / `captureScoreColor` 与样本最大数量等。

3. 在场景中找到 `AIBehaviorController` 组件并将 `tuning` 字段指向上一步创建的 `AIBehaviorTuning` 资产。
   - 可选：若项目有 `MapGrid` 实例，也可把 `mapGrid` 字段赋值以启用路径化寻路（默认世界坐标 -> 网格坐标做了简单 RoundToInt 映射）。

4. 添加 Canvas HUD：在场景中创建一个空 GameObject，并把 `AIDebugHUDCanvas` 脚本挂到该对象（或把脚本放在任意常驻对象上）。
   - 脚本会在运行时自动创建 Canvas（若场景中不存在）；若想自定义位置、样式，可在脚本里或在生成后修改生成的 GameObject 布局。

5. 运行 Play，使用快捷键操作：
   - F9：总体显示/隐藏 HUD
   - F10：切换日志显示
   - L：清空日志
   - 页面向上 / 页面向下（PageUp / PageDown）：日志翻页
   - 鼠标滚轮：日志滚动

HUD 显示内容
---
- AI 状态（Development/Defensive/Aggressive/Expansion/Emergency）
- 攻击波状态：进行中 / 撤退中 / 恢复集结 / 空闲
- 当前攻击单位数（当前/初始）、进攻冷却剩余
- 当前目标（建筑类型或玩家单位）
- 路径服务统计：活动路径数、重算(repath)次数
- AIManager 编制（目标/期望）与推荐进攻规模
- 可滚动的事件日志（最近若干条）

事件日志示例条目
---
日志以时间戳记录 AI 的关键行为：例如
- "[12:34:56] 尝试建造前哨站"
- "[12:34:56] 前哨站建造成功 (score=12.3) @ (x, y, z)"
- "[12:35:10] 开始协同占领 Barracks (score=18.4) 组员=3"
- "[12:35:35] 发起进攻 -> Factory, 单位=8"
- "[12:35:50] 撤退触发 +10s 冷却"

Gizmos 可视化（Scene 视图）
---
- 在 Scene 视图中选择带 `AIBehaviorController` 的 GameObject 或使其处于选中状态：会显示
  - 建造候选点（按评分以颜色渐变显示，低分 -> 高分）
  - 占领阵型点（占位线框球）
- 控制项位于 `AIBehaviorTuning`：`enableGizmos`, `maxGizmoPoints`, `buildScoreLow`, `buildScoreHigh`, `captureScoreColor`。

事件日志滚动窗口与翻页
---
- 日志显示区会按 `maxLogLinesToShow`（HUD 脚本中的字段，可在 Inspector 中调整）展示最近若干条。
- 翻页会改变当前起始索引（PageUp/Down 或鼠标滚轮）。
- 若需要精确搜索/过滤功能，可进一步扩展 UI（例如按关键字过滤、按等级/类别筛选）。

注意事项与常见问题
---
- TextMeshPro 依赖：`AIDebugHUDCanvas` 使用 `TextMeshProUGUI`，若项目未安装 TMP 包会导致编译错误，请先通过 Package Manager 安装。
- MapGrid 映射：`AIPathingService` 当前使用 `Mathf.RoundToInt(world.x, world.z)` 的简化映射；若你的地图坐标与世界坐标有缩放或偏移，请在 `AIPathingService.IssuePath` 中修改坐标转换逻辑。
- 如果你看到 HUD 重复或想禁用 OnGUI 旧版 Hud：删除或禁用场景中挂有 `AIDebugHUD` 的组件。
- 若 Gizmos 未显示，请选中带 `AIBehaviorController` 的 GameObject 或在 Scene 视图的 Gizmos 菜单中确保对应脚本的 Gizmos 已启用。

扩展建议（可选）
---
- 日志过滤器与搜索面板（按时间/关键词/事件类型分组）。
- 将 HUD 样式替换为项目设计语言（icons, colors, layout）。
- 在 HUD 中添加实时数值曲线（例如攻击波幸存率历史）以便观察趋势。

文档与源码位置
---
- 主要脚本：
  - `Assets/Scripts/Core/AIBehaviorController.cs`
  - `Assets/Scripts/Core/AIBehaviorTuning.cs`
  - `Assets/Scripts/Core/AIPathingService.cs`
  - `Assets/Scripts/Core/AIDebugHUDCanvas.cs`
  - `Assets/Scripts/Core/AIDebugHUD.cs` (旧版 OnGUI)

变更与兼容性说明
---
- 新增或修改的脚本已在项目中静态检查（编译错误检查），当前没有发现语法错误；但运行时行为需要结合场景数据（MapGrid、UnitManager、BuildingManager 等）进行验证。
- 如果希望我把 HUD 做成可配置的 prefab（包含样式与 TMP 组件），我可以生成一个 `Assets/Resources/AI_DebugHUD.prefab` 供 Designer 美化。

如果需要我可以继续：
- 生成可美化的 HUD Prefab（把 TextMeshProUGUI 替换为可编辑的 prefab）
- 增加日志过滤 UI 与导出日志为文本文件的功能
- 将 HUD 翻译为多语言支持

---
如需我现在把 README 保存到仓库（我已创建此文件），或希望我额外生成 HUD prefab，请回复要继续的项。

