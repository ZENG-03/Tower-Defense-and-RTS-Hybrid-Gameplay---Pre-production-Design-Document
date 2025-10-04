# New Gameplay & Systems Additions (Batch Production, Vision, Stealth, Dynamic AI, Roles)

This document summarizes the newly implemented A–H feature set.

## A. Batch Production System (BatchProductionSystem)
Location: `Assets/Scripts/Core/BatchProductionSystem.cs`

Purpose: Side-channel accelerated unit spawning for Barracks / Factory without touching existing queue logic.

Key Settings (on component):
- enableBarracksBatches / enableFactoryBatches
- barracksInterval / factoryInterval (seconds)
- scoutsPerBatch / tanksPerBatch / factoryBatchType
- qualityScale (e.g. 0.85 => -15% stats)
- stopBatchOnFirstInsufficient (early stop if a single unit is unaffordable)
- Logs each execution + publishes `BatchProductionExecuted { source, unitType, count, quality }`.

Integration:
- Uses `UnitManager.ImmediateProduce` per unit.
- Applies stat reduction via `Unit.ApplyQualityScale`.
- Independent of existing queue & `SimpleProducer`.

## B. Vision / Fog Minimal System (VisionSystem)
Location: `Assets/Scripts/Core/VisionSystem.cs`

Features:
- Lightweight periodic (interval configurable) rebuild of visibility per owner.
- Tracks which units are visible to each side; event `VisionUpdated { owner, visibleUnitCount }`.
- Static API: `VisionSystem.CanSee(owner, Unit target)`.
- Debug gizmos show visible units for each side (small colored spheres) when `drawGizmos` enabled.

Performance Notes:
- Current naive O(n^2) approach acceptable for prototype; can later spatially index or partition by grid chunks.

## C. Stealth While Moving (Scouts)
- Inside VisionSystem: detection range against a moving Scout is reduced by `movingStealthFactor` (default 0.3 => 30% reduction).
- Field lives in `Unit` (`movingStealthFactor`).

## D. Dynamic AI Production Adjustments (AIManager)
Enhancements in `AIManager`:
- Added dynamic armored ratio logic: desired ratio vs actual `(heavyWeighted + light)/total`.
- Heavy resource thresholds `lowGoldThreshold` & `highGoldThreshold` adjust desired heavy vs light targets.
- Queue rebalancing: calls `UnitManager.RebalanceFactoryQueues` + selective `ReplaceNextInQueue` when low gold.
- New config fields: `desiredArmoredRatio`, `heavyWeight`, thresholds, and `maxHeavyQueueSwapPerEval`.
- Extended logging for evaluation phase.

## E. Unit Role Data & Panel UI
Files:
- `UnitRoleInfo` (ScriptableObject) under `Assets/Scripts/Core/UnitRoleInfo.cs` (place assets in `Resources/UnitRoles`)
- `UnitRolePanel` MonoBehaviour: loads the matching `UnitRoleInfo` and displays formatted text (supports TMP / UGUI optionally via preprocessor symbols `TMP_PRESENT`, `UNITY_UI`).

Usage:
1. Create ScriptableObject via: Create > Config > Unit Role Info
2. Place created asset inside `Resources/UnitRoles/`.
3. Add `UnitRolePanel` to a GameObject; set `targetType`; press Play (auto refresh) or context menu `Refresh Now`.

## F. Complete Removal of `Unit.UnitType.Infantry`
- Core enum `TD_RTS.Core.Unit.UnitType` no longer has `Infantry`.
- Legacy adapter `Assets/Scripts/Unit.cs` enum also cleaned.
- StartupValidation updated to state Infantry removed (no scanning needed).
- All references replaced by Scout or removed. Grep confirms no `Unit.UnitType.Infantry` tokens remain.

## G. High Value Target Spotting
- Implemented inside VisionSystem: Scouts spotting enemy Factory / Headquarters / CannonTower trigger `HighValueTargetSpotted { scout, target }` with per (scout, building) cooldown (`highValueSpotCooldown`).

## H. Queue Disruption / Replacement
- `UnitManager.ReplaceNextInQueue(building, fromType, toType)` added.
- AI evaluation may swap upcoming heavy tank entries to light tanks under resource pressure.

## Supporting Changes
- `Unit.ApplyQualityScale(float)` scales core stats (health, damage / attack, capture speed) on batch spawn.
- `Unit.IsMoving` property introduced for stealth logic.
- `BatchProductionExecuted`, `HighValueTargetSpotted`, `VisionUpdated` events defined in `EventBus` (already extended earlier).
- `BuildingManagerBehaviour.GetBuildingsByOwnerAndType` added for batch system convenience.

## How to Enable / Test Quickly
1. Attach `BatchProductionSystem` & `VisionSystem` to a bootstrap GameObject (e.g. `_Systems`).
2. Ensure Barracks / Factory exist for Player to see batch spawns; adjust intervals low (e.g. 5s) for testing.
3. Add some Scouts and move them near enemy high value buildings to observe `HighValueTargetSpotted` logs.
4. Create a few `UnitRoleInfo` assets and attach a `UnitRolePanel` to a canvas object to visualize output.

## Extensibility & Next Steps (Suggestions)
- Vision performance: Replace nested loops with spatial hashing / grid buckets.
- True Fog of War: Maintain a revealed mask & integrate with rendering (shader or overlay mesh).
- Batch production balance: Add per-building multipliers / diminishing returns.
- AI: Persist historical performance metrics (win rate of engagements) to bias production.
- Stealth: Introduce terrain or time-since-last-shot modifiers.
- Role Info: Add synergy tags or counter tags for future AI decision scoring.

## Known Limitations / Caution
- Vision currently ignores obstacles & terrain occlusion.
- Batch production does minimal collision avoidance; spawn clustering may occur.
- No serialization of dynamic armored ratio adjustments (resets on restart).
- HighValueTargetSpotted event could still spam if many scouts simultaneously; per-scout-building cooldown mitigates but global throttle could be added.

## Verification Summary
- Compilation: No errors (checked via internal error scan tool).
- Grep: No residual `Unit.UnitType.Infantry` references in code.
- New events integrated without breaking existing production tests.

---

# （中文版）新增玩法与系统增强说明

本节为上述特性及新增扩展（含后续优化）提供中文说明，覆盖：
1. 批量生产（含效率递减机制）
2. 视野系统（空间分区 + 移动隐蔽 + 高价值事件多级节流）
3. Fog of War（探索/可见网格 + 贴图输出）
4. AI 动态生产 & 战术事件响应（高价值目标触发增援 / 防守）
5. 单位角色数据扩展（counterTags / synergyTags）与批量生成工具
6. 示例：FOW 贴图绑定脚本

## 1. 批量生产与效率递减
文件：`Assets/Scripts/Core/BatchProductionSystem.cs`

新增字段：
- enableEfficiencyDiminish：是否启用效率递减。
- efficiencyDecayPerBatch：每次批量后效率 *= 该系数。
- minEfficiency：效率下限（防止无限衰减）。
- efficiencyRecoverPerSecond：效率随时间向 1 恢复速度。
- efficiencyAffectsCount：效率是否同时影响批次数量（否则只影响单位品质缩放）。
- useGlobalEfficiency：全局一套效率（true） / 每建筑独立（false）。

生效流程：
1. 取当前效率 eff。
2. 计算最终品质倍率 = qualityScale * eff。
3. （可选）数量 = 原始数量 * eff（取整>=1）。
4. 每单位调用 `Unit.ApplyQualityScale`。
5. 批次结束调用 ApplyPostBatchEfficiency 递减效率。
6. Update 中按效率恢复速度回升。

调参建议：
- 想“把滚雪球放缓但不砍产量”：efficiencyAffectsCount=false，只压缩品质。
- 想鼓励分散多建筑：useGlobalEfficiency=false + 较高 decay (0.85~0.9)。

## 2. 视野系统优化 (VisionSystem)
文件：`Assets/Scripts/Core/VisionSystem.cs`

新增：
- useSpatialHash / cellSize：使用简易网格桶降低纯 O(n^2)。
- 全局节流：globalSpotCooldown。
- 窗口节流：maxHighValueSpotsPerWindow + spotWindowDuration。
- GetVisibleUnits(owner) 供 FogOfWarSystem 读取。

移动隐蔽：
- 斥候移动时被探测半径 *= (1 - movingStealthFactor)。

高价值事件触发顺序：
1. 检查 (scout, building) 冷却。
2. 检查全局冷却。
3. 检查窗口计数（超过上限暂停，窗口重置恢复）。

## 3. Fog of War 系统 (FogOfWarSystem)
文件：`Assets/Scripts/Core/FogOfWarSystem.cs`

功能：
- 维护 visible / explored 布尔网格。
- 根据 VisionSystem 当前玩家可见单位做圆形刷（StampCircle）。
- 生成灰度贴图（R 通道）供材质使用：0 未探索 / 0.5 已探索不可见 / 1 可见。
- Gizmos Debug（drawGizmos）。

主要参数：
- width / height / cellSize：网格分辨率。
- worldOrigin：网格世界起点对齐地图左下角。
- updateInterval：刷新频率。

接口：
- IsVisibleWorld / IsExploredWorld / GetFOWTexture / ForceRebuild。

后续扩展建议：
- α 混合全屏顶层遮罩材质（片段按贴图值调节透明度）。
- 叠加“阴影渐变”或模糊边缘（Compute/后处理）。
- 分层 FOW（空军/地下/室内）。

## 4. AI 动态与战术响应 (AIManager)
文件：`Assets/Scripts/Core/AIManager.cs`

新增战术模式：
- HighValueTargetSpotted 事件触发：
  - 我方斥候发现敌方高价值 -> Offense（增加 heavy / light 目标需求）。
  - 敌方斥候发现我方高价值 -> Defense（提高 light / scout 需求用于巡逻与反制）。
- tacticDuration 到期恢复原基线 desiredXxx。

与动态装甲比结合：
- 原逻辑保持：动态评估装甲比例 & 资源阈值调节 heavy/light 期望。
- 战术模式在期望值层叠加（结束复原）。

## 5. 单位角色数据扩展 & 面板
`UnitRoleInfo` 扩展字段：
- counterTags: string[] （本单位克制标签）
- synergyTags: string[] （协同增益标签）

`UnitRolePanel` 输出格式新增展示：
```
Unit: Tank
Role: 主战
DPS: 12
Durability: 20
Counters: LightArmor, Structure
Synergy: ScoutVision
```

用途：
- 未来 AI 可将对方编成 -> 汇总 tags -> 与我方 UnitRoleInfo.counterTags 做匹配打分。
- synergyTags 可为编队优化或 BUFF 分配提供启发式权重。

## 6. 批量生成默认 UnitRoleInfo（Editor 菜单）
文件：`Assets/Editor/GenerateDefaultUnitRoleInfo.cs`（即将创建）
菜单路径：Tools/Unit Roles/生成默认角色数据

逻辑：
1. 确保 `Assets/Resources/UnitRoles` 目录存在。
2. 若某 UnitType 资产不存在则创建（初始评分占位）。
3. 自动填充示例 counter/synergy 标签（可在策划阶段再微调）。

默认策略样例：
- Scout: role=侦察, dps=2, dura=3, synergy=["Engineer","Tank"], counter=["FogProbe"]
- Engineer: role=支援, dps=1, dura=4, synergy=["Scout"], counter=["StructureWreck"]
- LightTank: role=机动主战, dps=8, dura=8, counter=["Scout"], synergy=["Tank"]
- Tank: role=重装主战, dps=10, dura=12, counter=["LightArmor"], synergy=["LightTank","Scout"]
- HeavyTank: role=攻坚, dps=14, dura=18, counter=["Structure"], synergy=["Engineer"]
- Fighter / Bomber 仅占位。

## 7. FOW 贴图绑定示例脚本 (FogOfWarDisplay)
文件：`Assets/Scripts/Core/FogOfWarDisplay.cs`（即将创建）
用法：
1. 创建一个 Quad（或 UI RawImage），加本脚本。
2. 分配 Renderer（或若使用 RawImage，脚本内可选另行扩展）。
3. 勾选 autoAssignMaterial 可自动创建一个 Unlit 材质并绑定贴图。
4. 运行后实时更新主纹理。

伪代码摘要：
```
if (FogOfWarSystem.Instance) tex = FogOfWarSystem.Instance.GetFOWTexture();
renderer.sharedMaterial.mainTexture = tex;
```

## 复杂度对比（核心循环与优化收益）
| 模块 | 原始策略复杂度 | 优化后复杂度 | 说明 |
| ---- | -------------- | ----------- | ---- |
| 视野重建 (无空间分区) | O(U^2) | — | U=全部单位，两层嵌套逐对检测 |
| 视野重建 (空间哈希) | — | O(U + B + Hn) | B=桶数近似 ~U/cellOccupancy；Hn=近邻桶内检测（平均远低于 U）|
| 高价值目标扫描 | O(U * Bg) | O(S * Bg) | 只对侦察单位集合 S 遍历（S << U），Bg=高价值建筑数 |
| FOW 刷新 | O(C) | O(C) | C=网格单元数；目前仍为全量迭代，可适度降采样/脏区优化 |
| 批量生产效率恢复 | O(P) | O(P) | P=参与效率递减的建筑数；线性遍历哈希字典 |

> 视野哈希解释：构建桶 O(U)；对每个观察者仅访问其覆盖半径相交的少量桶集合，若平均每单位命中 k 个候选，则检测 ~O(U * k)，k 远小于 U 时近似 O(U)。

## Shader (Custom/UnlitFOWAlpha) 使用说明
1. 创建或使用脚本菜单 Tools/FOW/创建示例FOW材质 生成 `Assets/Materials/FOWOverlay.mat`。
2. 赋值到一个覆盖平面（Quad）或 UI RawImage（RawImage 需自定义脚本扩展直接设置 texture）。
3. 运行时 FogOfWarDisplay 自动更新材质 `mainTexture`；或手动：`material.mainTexture = FogOfWarSystem.Instance.GetFOWTexture()`。
4. 主要可调属性：
   - Visible Alpha：当前可见区域透明度（建议 0 ~ 0.2）
   - Explored Alpha：已探索未可见区域透明度（建议 0.4 ~ 0.7）
   - Hidden Alpha：未探索区域不透明度（建议 0.85 ~ 1）
   - Edge Smooth：边缘平滑区间（渐变带宽）
5. 若需与世界结合，可将 Quad 放置在相机正交投影上层或使用全屏叠加 Canvas + 自定义 RawImage 着色器。
6. 性能注意：
   - R8 贴图 + Unlit，GPU 负担较轻。
   - 如果网格较大（>512^2），可考虑降低刷新频率或按脏区更新。

## 8. 性能与边界注意事项
- Fog 网格分辨率：大地图慎用超高 width/height（>512），可分块或降采样。
- 视野空间哈希：cellSize 不宜过小（导致桶数量指数增加），建议与平均单位视野半径同量级。
- 批量效率：当 efficiencyAffectsCount=true 低效率将显著减少产量，慎用于 PvP 平衡。
- 战术模式：若想防止高频切换，可增加冷却（后续可在 AIManager 添加 tacticCooldown）。

## 9. 常见扩展切入点（快速二次开发）
| 模块 | 扩展点 | 建议 |
| ---- | ------ | ---- |
| FogOfWarSystem | StampCircle 改成 Bresenham 线阻挡 | 引入阻挡层后做 LOS 采样 |
| VisionSystem | 事件分派 & 分层视野 | 按单位类别拆分多个可见集 |
| BatchProductionSystem | Diminishing 多维度（资源/时间/战损） | 引入“热度”曲线 ScriptableObject |
| AIManager | 战术脚本表驱动 | 用 ScriptableObject 定义战术集 |
| UnitRoleInfo | 动态权重 | 运行时记录胜率回写加权 |

## 10. 集成步骤速查
1. 将 `_Systems` 物体上挂：VisionSystem、FogOfWarSystem、BatchProductionSystem、AIManager。
2. 打开 Scene 进入 Play -> 观察 Console 输出战术模式与批量生产日志。
3. (可选) 使用菜单 Tools/Unit Roles/生成默认角色数据 -> 查看 `Resources/UnitRoles`。
4. 添加一个 Quad + FogOfWarDisplay 观察贴图实时变化。
5. 调整 VisionSystem 的 maxHighValueSpotsPerWindow 触发节流测试。

## 11. 已知问题 / 待办
- FogOfWar 没有地形遮挡 / 真实 LOS。
- 未做多线程 / Job System 优化。
- 未序列化效率状态（重启回满）。
- 贴图未做 Gamma / sRGB 处理（使用 R8 简化）。

## 暴兵触发条件与权重 (Mass Production Mode)
触发来源：玩家对 AI 的高频侦察或重装压力。

触发判定（任一满足）：
- 玩家斥候数 > AI 斥候数 * 1.2
- 在侦察窗口 (scoutingWindow) 内，高价值侦察事件次数 >= scoutingThreshold

模式选择逻辑：
- HeavySpam：若玩家重坦数量 > AI 重坦 或 我方装甲比例 armoredRatio < desiredArmoredRatio * 0.9
- 否则 LightSpam

进入模式立即调整（对 desiredXxx 叠加）：
- LightSpam：desiredLightTanks += lightSpamBoost
- HeavySpam：desiredHeavyTanks += heavySpamBoost，且 desiredLightTanks += heavyModeExtraLightBoost（保持机动）

持续期 (massProductionDuration) 内动态保证 target* 至少达到：
- LightSpam：targetLightTanks >= desiredLightTanks + lightSpamBoost；targetScouts 保障反侦察（+1）
- HeavySpam：targetHeavyTanks >= desiredHeavyTanks + heavySpamBoost；并保持一定轻坦补足

结束条件：
- 计时满 massProductionDuration 秒后恢复进入前基线 desired* 数值

调参建议：
| 参数 | 作用 | 建议范围 | 说明 |
| ---- | ---- | -------- | ---- |
| scoutingWindow | 统计侦察压力窗口 | 20 ~ 40s | 数值越大越“记仇” |
| scoutingThreshold | 触发事件次数阈值 | 2 ~ 5 | 测试期可用 1 加速验证 |
| lightSpamBoost | 轻坦暴兵增量 | 4 ~ 8 | 过高会引发资源雪崩 |
| heavySpamBoost | 重坦暴兵增量 | 2 ~ 6 | 过高造价压力大建议递增式 |
| heavyModeExtraLightBoost | 重坦模式的轻坦补足 | 1 ~ 3 | 抑制重坦过慢问题 |
| massProductionDuration | 持续秒数 | 15 ~ 30 | 过长会削弱“节奏波动”感 |

运维提示：
- 若日志量过大，可关闭 AIManager.structuredEvalLog 或降低决策频率。
- 可结合资源曲线：在低资源且暴兵时，允许一次性扣减额外经济（未来扩展）。

