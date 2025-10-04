AIDemo 场景说明

本文件为 AI 演示场景的说明文档，包含如何在 Unity 编辑器中快速创建并运行示例对象以验证空军/防空评估与占领决策逻辑。

场景布局
- CombatDetectionSystem（GameObject）
  - 组件：`CombatDetectionSystem`
  - 说明：负责场景中单位的检测与索引（包含空间哈希用于加速范围查询）。优先使用 `combatConfig`（`CombatSystemConfig` ScriptableObject）来读取参数；若无则回退读取 `Assets/Configs/DefaultCombatSystemConfig.json`。
  - 重要（中文注释）：请在 Inspector 中为 `CombatDetectionSystem.combatConfig` 指定 `CombatSystemConfig` 资产以便在编辑器内直接调参；若未指派，系统会在运行时从 `Assets/Configs/` 下的 JSON 文件创建临时配置（仅用于运行时，不会持久化）。

- AIStrategyDirector（GameObject）
  - 组件：`AIStrategyDirector`（同时包含 `AIStrategyManager`）
  - 说明：定期扫描场景内所有 `CapturePointComponent`，调用 `AIStrategyManager` 评估每个点的占领策略（空投/地面夺取/不行动），并在 Console 中输出日志。
  - 重要（中文注释）：在 Inspector 上有按钮 “Evaluate All Now (Editor)” 用于在编辑器内立即触发评估（无需进入 Play 模式），该按钮由自定义 Inspector 提供；但在真实运行时评估需在 Play 模式下观察周期性行为。

- CapturePoint_CP1（GameObject）
  - 组件：`CapturePointComponent`
  - 默认：`tilePosition = (2,2)`；位置会按 `gridCellSize` 转换为世界坐标放置在场景中。
  - 重要（中文注释）：此组件为场景中立点的简单承载结构。若设计中需要更复杂的点位属性（占领时间、被占领后收益曲线等），请将逻辑扩展到 `CapturePointComponent` 或使用专门的数据表驱动。

- Enemy_AA1（GameObject）
  - 组件：`Unit`
  - 默认：`teamId = "Enemy"`、`canAttackAir = true`、`antiAirPower = 200`，并且放置在 `CapturePoint_CP1` 的世界位置。
  - 重要（中文注释）：`antiAirPower` 用于表示防空单位的相对拦截/压制能力，AI 会基于周边防空能力做空投/轰炸/侦察等决策。

如何运行（快速指南）
1. 在 Unity 编辑器中：
   - 先执行：菜单 Tools → Create Default CombatSystemConfig（会在 `Assets/Configs/` 下创建 `DefaultCombatSystemConfig.asset`），或者手动创建并配置一个 `CombatSystemConfig`。
   - 然后执行：菜单 Tools → Setup AI Demo Scene (Create Objects) —— 该命令会在当前打开的场景中创建或复用 `CombatDetectionSystem`、`AIStrategyDirector`、`CapturePoint_CP1` 与 `Enemy_AA1` 等对象，并自动为 `CombatDetectionSystem` 指派配置（若找得到）。
2. 打开 `Assets/Scenes/AIDemo.unity` 场景并按 Play，观察 Console 日志（AI 评估输出）。
3. 在 Inspector 中选中 `AIStrategyDirector`，可直接点击 “Evaluate All Now (Editor)” 以立即评估并在 Console 查看结果（无需 Play 模式）。

在命令行（批处理/自动化）中运行示例命令（在 Windows cmd.exe 中执行，替换 <VERSION> 和项目路径）：

```cmd
"C:\Program Files\Unity\Hub\Editor\<VERSION>\Editor\Unity.exe" -projectPath "C:\Users\12632\塔防与RTS融合玩法前期设计文档（未开发）" -quit -batchmode -executeMethod AISetupTool.CreateDefaultCombatSystemConfig -logFile -
"C:\Program Files\Unity\Hub\Editor\<VERSION>\Editor\Unity.exe" -projectPath "C:\Users\12632\塔防与RTS融合玩法前期设计文档（未开发）" -quit -batchmode -executeMethod AISetupTool.CreateAIDemoObjects -logFile -
```

运行测试（编辑器模式）
- 在 Unity 中：Window → Test Runner → EditMode → Run All
- 或使用命令行运行 Unity 的测试 runner（替换 <VERSION>）：

```cmd
"C:\Program Files\Unity\Hub\Editor\<VERSION>\Editor\Unity.exe" -projectPath "C:\Users\12632\塔防与RTS融合玩法前期设计文档（未开发）" -runTests -testPlatform EditMode -logFile - -quit
```

额外说明（中文）
- 配置优先级：`CombatDetectionSystem.combatConfig`（ScriptableObject） > `Resources/DefaultCombatSystemConfig` > `Assets/Configs/DefaultCombatSystemConfig.json`（fallback）。建议在项目中使用 ScriptableObject 管理并通过版本控制保存该 asset。
- 性能提示：示例实现包含一个轻量空间哈希（spatial-bucket）用于减少全场扫描的开销。若单位数非常多或地图非常大，建议进一步优化（例如四叉树或基于网格的分区索引并定期批处理更新）。
