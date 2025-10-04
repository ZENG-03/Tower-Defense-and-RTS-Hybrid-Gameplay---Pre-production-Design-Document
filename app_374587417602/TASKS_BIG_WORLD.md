大世界实施 - 冲刺任务细分

目标：交付 A/B/C 套件 — (A) 大世界 前端原型（POI 渲染、探索、派遣远征），(B) OpenAPI 模拟服务器，(C) 任务细分为冲刺卡片。

冲刺 0 — 原型连接 (完成)
- 创建本地 `data/world_example_descriptor.json` (完成)
- 创建简单的 `services/expeditions.ts` (基于 AsyncStorage) (完成)
- 连接 `screens/p-world_map` POI 点击 -> 导航到 `p-explore_detail` / `p-npc_interact` (完成)
- 扩展 `screens/p-explore_detail` 通过 `nodeId` 加载节点并允许派遣带倒计时的远征 (完成)
- 创建带有 `openapi.yaml`、`server.js`、`package.json`、`README` 的 `mock_server` (完成)

冲刺 1 — 核心用户体验与集成 (1-2 周)
- 任务 1.1：集成来自远程端点的世界描述符加载
  - 输入：GET /worlds/{id}/regions
  - 输出：在 `p-world_map` 上渲染的区域和节点
  - 验收：点击远程节点的 POI 显示与本地 JSON 相同的流程
- 任务 1.2：将远征结果持久化到玩家的库存中
  - 验收：完成的远征将资源计入本地玩家商店
- 任务 1.3：NPC 查找与对话集成
  - 验收：`p-npc_interact` 通过 npcId 加载 npc 数据（对话树）

冲刺 2 — 事件与遭遇 (1-2 周)
- 任务 2.1：实现 WorldEvent 触发器和用户界面通知
- 任务 2.2：实现常见遭遇的简化遭遇模拟（快速解决）
- 任务 2.3：主要遭遇的完整 P-COMBAT 集成（链接到 `p-combat_prep`）

冲刺 3 — 性能与打磨 (1-2 周)
- 任务 3.1：地图 POI LOD 和视口剔除（确保中端设备上 30fps）
- 任务 3.2：战争迷雾和探索持久性
- 任务 3.3：用户界面/用户体验打磨：过渡、动画、用户体验文案

操作/后台任务
- API：根据 `mock_server/openapi.yaml` 实现端点（获取世界、获取节点、发布远征、发布 POI 交互）
- 数据：提供世界配置热更新管道（CDN + 版本文件）
- 一致性：确保服务器端结算和幂等性（写操作的 txID）

备注与优先级
- 最小可行流程：地图 -> POI -> 探索 -> 派遣 -> 完成 -> 奖励（在添加事件/遭遇之前应可完全游玩）
- 为了快速 QA：在开发过程中将远征持续时间设置为短秒（30s）

如何在本地测试（快速检查清单）
- 启动模拟服务器和 Expo 应用程序（请参阅 mock_server/README.md 和项目 README）
- 打开应用程序，转到 大世界地图，点击一个 POI，导航到探索，派遣远征
- 验证倒计时用户界面出现并完成；如果使用远程模式，验证模拟服务器 /expeditions 端点被调用

如果你愿意，我现在可以：
- 实现远程获取开关（客户端默认使用本地数据，带有使用 mock_server 端点的切换）
- 连接 `p-npc_interact` 从 `world_example_descriptor.json` 或新的 NPC JSON 加载 NPC 数据
- 将上述任务细分为 JIRA 准备好的卡片（估算 + 负责人）
