# Samples 说明（快速验证示例）

此目录包含便于快速在 Unity 中验证配置与攻击选择逻辑的最小示例与说明。仅用于开发/调试，请勿作为最终游戏逻辑依赖。

文件列表：
- `Assets/Scripts/Samples/UnifiedAttackSystem.cs`：极简的 `IUnifiedAttackSystem` 示例，展示基于距离的自动目标选择。
- `Assets/Scripts/Samples/ConfigLoader.cs`：读取 `Assets/Resources/Configs/AssaultConfig.json` 与 `DifficultyConfig.json` 的简单 Loader。
- `Assets/Scripts/Samples/RunConfigCheck.cs`：在 Play 模式下打印当前配置值，便于快速确认配置是否被正确加载。

快速上手：
1. 打开 Unity，载入工程。
2. 在任意场景中新建空 GameObject（命名示例：`Samples_Host`）。
3. 将 `RunConfigCheck` 脚本挂到该对象上，按 Play。控制台会打印 `AssaultConfig` 与 `DifficultyConfig` 的关键字段。
4. 如需演示自动目标选择：
   - 在场景里放置若干带 `"Unit"` tag 的 GameObject（代表单位），并挂上简单的可视化（如 Cube）。
   - 将 `SimpleUnifiedAttackSystem` 挂到另一个 GameObject，并通过临时脚本调用 `GetAttackTarget` 查看返回的目标。

注意：这套样例仅演示配置读取与简化目标选择逻辑；实际集成请通过 `ResourceManager`/`AIManager` 等模块完成。

