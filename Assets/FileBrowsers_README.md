# 集成 StandaloneFileBrowser (SFB) 与 SimpleFileBrowser 说明

下面给出将 StandaloneFileBrowser（SFB）或 SimpleFileBrowser 导入到 Unity 项目、以及在本仓库中开启直接调用（无需反射）或回调式支持的具体步骤和示例文件路径。

注意：本仓库已在代码中准备好条件编译位点：
- SFB_AVAILABLE — 如果定义则代码会直接调用 `SFB.StandaloneFileBrowser.SaveFilePanel(...)`（同步 API）
- SIMPLE_FILEBROWSER_AVAILABLE — 如果定义则代码会尝试调用 `SimpleFileBrowser.FileBrowser.ShowSaveDialog(...)`（回调式 API）

你可以通过菜单 `TD_RTS/Defines/...` 来快速开启/关闭这些定义（编辑器会自动更新编译符号）。

---

## StandaloneFileBrowser (SFB) 集成步骤（直接调用）
1. 获取 SFB 源码（或 Unity package）：
   - 推荐仓库： https://github.com/gkngkc/UnityStandaloneFileBrowser 或其他可靠来源。
2. 将 SFB 的运行时代码放入项目：
   - 推荐路径（示例）：
     - `Assets/Plugins/SFB/StandaloneFileBrowser.cs`
     - 以及该包中任何依赖（例如 `Assets/Plugins/SFB/StandaloneFileBrowser.Windows.cs` / macOS / Linux 平台文件，或 dlls）
   - 简单示例：把 SFB 仓库中的 `StandaloneFileBrowser.cs`（与其平台实现文件）复制到 `Assets/Plugins/SFB/`。
3. 在 Unity Editor 中启用编译符号：
   - 菜单：`TD_RTS/Defines/Enable SFB (StandaloneFileBrowser)`
   - 或手动：Project Settings -> Player -> Other Settings -> Scripting Define Symbols，添加 `SFB_AVAILABLE` 到你当前的 Build Target Group。
4. 重新编译（Unity 会自动编译）。此后本项目的 `StartSaveFileDialog` 会走 SFB 的直接调用分支，不再使用反射。

典型放置文件（示例）
- `Assets/Plugins/SFB/StandaloneFileBrowser.cs`
- 如果有平台特定实现：
  - `Assets/Plugins/SFB/StandaloneFileBrowser.Windows.cs`
  - `Assets/Plugins/SFB/StandaloneFileBrowser.Mac.cs`
  - `Assets/Plugins/SFB/StandaloneFileBrowser.Linux.cs`
- 如果 SFB 提供 dll（例如某些发行版），放在 `Assets/Plugins/` 下并保持平台设置正确。

注意事项
- 不同版本的 SFB API 名称或方法签名有细微差别。我们在代码中调用的是常见签名：
  SFB.StandaloneFileBrowser.SaveFilePanel(string title, string directory, string defaultName, string extension)
  如果你的 SFB 版本签名不同，请告知具体方法签名以便我调整封装。

---

## SimpleFileBrowser 集成步骤（回调式）
1. 获取 SimpleFileBrowser 源码（通常来自 https://github.com/yasirkula/UnitySimpleFileBrowser 或 Unity Asset Store）。
2. 将运行时代码与示例 UI 复制到项目：
   - 推荐路径（示例）：
     - `Assets/SimpleFileBrowser/Scripts/FileBrowser.cs`
     - `Assets/SimpleFileBrowser/Scripts/SimpleFileBrowser.cs`（或包内实际脚本）
     - `Assets/SimpleFileBrowser/Prefabs/`（如提供 UI prefab）
3. 在 Unity Editor 中启用编译符号：
   - 菜单：`TD_RTS/Defines/Enable SimpleFileBrowser`
   - 或手动添加 `SIMPLE_FILEBROWSER_AVAILABLE` 到 Scripting Define Symbols。
4. 重新编译（Unity 会自动应用）。代码会尝试调用 `SimpleFileBrowser.FileBrowser.ShowSaveDialog(...)` 的回调式接口（如存在）。

典型放置文件（示例）
- `Assets/SimpleFileBrowser/Scripts/FileBrowser.cs`
- `Assets/SimpleFileBrowser/Scripts/SimpleFileBrowser.cs`
- `Assets/SimpleFileBrowser/Prefabs/FileBrowserCanvas.prefab`（如果提供）
- `Assets/SimpleFileBrowser/Plugins/...`（如有）

注意事项
- SimpleFileBrowser 的 ShowSaveDialog 签名在不同版本中可能不同；本仓库中封装假设存在类似的签名：
  SimpleFileBrowser.FileBrowser.ShowSaveDialog(Action<string> onSuccess, Action onCancel, string initialPath = null, string title = null, string defaultName = null)
  如果你的版本签名不同，请把实际方法签名或脚本路径贴给我，我会更新 `StartSaveFileDialog` 的调用以匹配它。

---

## 常见问题与调试
- 如果导出按钮在运行时仍旧使用 Application.persistentDataPath（回退路径），请确认你已：
  1) 正确把插件文件复制到 `Assets/Plugins/` 或 `Assets/SimpleFileBrowser/`；
  2) 在 Player Settings 中为当前 Build Target Group 添加了对应的 define（或使用菜单启用）；
  3) Unity 重新编译后，再尝试导出。
- 如果控制台报错找不到类型（TypeLoadException），请确认脚本命名空间与类名（例如 `SFB.StandaloneFileBrowser` 或 `SimpleFileBrowser.FileBrowser`）与插件实际导入的脚本匹配。

---

## 我可以为你做的后续工作（选项）
- 我可以把插件样例文件直接放到 repo（如果你提供插件文件或允许我下载并添加）。
- 我可以把 `StartSaveFileDialog` 的调用精确地适配你手上 SFB 或 SimpleFileBrowser 的 API（如果你把对应脚本的完整方法签名或文件发给我）。
- 我可以把 HUD 的图标自动替换成你指定的 Sprite（如果你给我 Sprite 的 Asset 路径或文件名），并保存 prefab。

---

文件结束。

