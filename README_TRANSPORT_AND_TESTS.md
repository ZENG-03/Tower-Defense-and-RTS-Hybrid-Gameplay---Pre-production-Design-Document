Transport & Smoke Test README

概述
====
本说明覆盖仓库中与运输/空投相关的实现和测试流程，包含：

- `FleetTransportSystem`：运输发射、按格防空拦截、payload 散开投放、预占位（reservation）、投放延迟与投放动画。
- `TransportInterceptConfig`：可编辑的 ScriptableObject，用于把 tileRisk (0..1) 映射为拦截概率曲线。
- 编辑器工具：`Tools/Create CapturePanel Prefab`、`Tools/Create Default Transport Assets`、`Tools/Run Transport Smoke Test`。
- 运行时 UI：`CapturePanelController`（优先使用 TextMeshPro，若不可用回退为 Unity UI）。
- PlayMode 测试：`Assets/Tests/PlayMode/TransportPlayModeTest.cs`（NUnit + Unity Test Runner）。
- 运行时 smoke runner：`SmokeTestRunner`（用于菜单触发的临时 smoke 测试）。

主要文件一览
===============
- Assets/Scripts/FleetTransportSystem.cs
- Assets/Scripts/Config/TransportInterceptConfig.cs
- Assets/Scripts/UI/CapturePanelController.cs
- Assets/Editor/CreateCapturePanelPrefab.cs
- Assets/Editor/CreateDefaultAssets.cs
- Assets/Editor/SetupTransportSmokeTest.cs
- Assets/Scripts/Tests/SmokeTestRunner.cs
- Assets/Tests/PlayMode/TransportPlayModeTest.cs

如何快速验证（手动 smoke test）
================================
1) 在 Unity 中打开项目并等待导入完成。
2) 在菜单运行（先创建默认 asset，推荐）：
   - Tools -> Create Default Transport Assets
     该命令会在 `Assets/Resources/DefaultTransportInterceptConfig.asset` 创建一个默认 `TransportInterceptConfig`。
3) 将 `Assets/Prefabs/CapturePanel.prefab`（若已生成）拖到场景，或在场景中新建一个空 GameObject 并挂上 `CapturePanelController`。
   - `CapturePanelController` 会在运行时自动创建 Canvas/Panel（若场景里没有）。
4) 运行编辑器菜单 smoke test：
   - Tools -> Run Transport Smoke Test
     - 编辑器会进入 Play 模式（若未在 Play 中），并自动在 Play 中 spawn `SmokeTestRunner`。
     - `SmokeTestRunner` 会创建一个临时 transport 并发射一条示例路径，Console 会打印到达/摧毁信息。
5) 或者直接运行 PlayMode Test：
   - Window -> Test Runner -> PlayMode -> 运行 `TransportPlayModeTest`。该测试使用 zero-intercept 配置验证运输能到达。

在 CI 中运行 PlayMode Tests（示例）
=================================
- 使用 Unity 的命令行测试：

```bash
# 在 CI 中使用 Unity Test Runner 运行 PlayMode tests 的命令示例（示意）
/Applications/Unity/Hub/Editor/<VERSION>/Unity.app/Contents/MacOS/Unity \
  -projectPath <path_to_project> \
  -runTests \
  -testPlatform PlayMode \
  -testResults <path>/PlayMode-test-results.xml \
  -batchmode -nographics -quit
```

注意替换 `<VERSION>` 和 `<path_to_project>`。CI 环境的具体命令根据平台（Windows/Mac/Linux）调整。

如何调试与常见问题
===================
- 若 `CapturePanelController` 未显示文字：
  - 如果项目安装了 TextMeshPro，UI 会使用 TMP；否则回退为 Unity UI Text。若要强制使用 TMP，请在 Package Manager 中安装 `TextMeshPro`。
- 若 smoke test 未触发任何日志：
  - 确保在场景中存在 `MapCaptureSystem` 或让 `SmokeTestRunner` 找到/创建它。
- 若看到过多拦截：
  - 打开 `Assets/Resources/DefaultTransportInterceptConfig.asset` 或自定义 `TransportInterceptConfig`，调整 `probabilityCurve` 或 `multiplier`。

后续建议
=========
- 可把 `CapturePanelController` 改为完全基于 TextMeshPro 并制作一个带样式的 prefab（我可以代劳）。
- 可把 smoke test 转为更严格的 PlayMode Tests（断言更多行为，例如 payload 正确投放、tile 占用状态等），并纳入 CI 流程。

附录：编辑器菜单说明
====================
- Tools -> Create CapturePanel Prefab : 在 `Assets/Prefabs` 生成 `CapturePanel.prefab`（使用 TMP 或回退到 UI Text）。
- Tools -> Create Default Transport Assets : 在 `Assets/Resources` 生成 `DefaultTransportInterceptConfig.asset` 模板。
- Tools -> Run Transport Smoke Test : 启动 Play 模式并运行 `SmokeTestRunner`（用于快速本地验证）。

结束
=====
如需，我可以：
- 把 `CapturePanel.prefab` 直接包含 `CapturePanelController` 并自动挂载（减少手动操作）；
- 将 PlayMode 测试扩展为一组断言更全面的测试并集成至 CI；
- 强制将 UI 切换到 TextMeshPro 并添加样式表/字体资源。

告诉我接下来你希望我优先做哪一项（A/B/C/D 的其中一个或多个），我会马上执行并做完整验证。
