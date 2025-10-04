简明快速上手说明（Windows cmd.exe）：

1) 准备环境
   - 安装 Node.js（建议 >=16）和 npm。
   - 安装 Yarn 或直接使用 npm（本仓库示例使用 npm）。

2) 启动项目（推荐使用仓库根目录提供的批处理脚本）
   - 打开 cmd.exe，进入仓库根目录：
     cd C:\Users\12632\塔防与RTS融合玩法前期设计文档（未开发）
   - 运行启动脚本（会进入 `app_374587417602` 并安装依赖然后启动 Expo）：
     run_app.bat
   - 或使用 npm 脚本（手动步骤）：
     cd app_374587417602
     npm install
     npm start

3) 生成/更新世界描述（可选，需 Node）
   - 示例：
     cd app_374587417602
     node scripts\gen_world.js --nodes 48 --regions 12 --seed 20250927
   - 说明：该脚本会更新或生成 `data/world_example_descriptor.json`，用于前端本地仿真数据。

4) 导出独立可移植应用（可选）
   - 使用仓库根目录的批处理：
     export_independent_app.bat C:\目标\路径\BlueDomainApp
   - 导出后在目标目录运行 `npm install` 与 `npm start` 即可。

5) 构建发行（EAS，可选）
   - 全量构建需配置 EAS 与平台凭据（详见 README 顶部的 EAS 注释）：
     npm install -g eas-cli
     eas login
     cd app_374587417602
     eas build --profile production --platform android

## 常见问题（FAQ）
Q1: 运行 `run_app.bat` 报错找不到命令或 npm 未安装，怎么办？
- 请先确认 Node.js 与 npm 已安装并正确加入系统 PATH。打开 cmd.exe，运行 `node -v` 和 `npm -v` 验证版本。

Q2: Expo 启动后在手机上无法连接调试（LAN / Tunnel 问题）。
- 尝试切换 Expo CLI 的连接模式为 Tunnel；或在同一局域网内验证防火墙设置允许 Metro 端口（默认19000/19001）。

Q3: 代码修改后前端不刷新或热重载无效。  
- 检查 Metro 是否报错；若遇到缓存问题，尝试清缓存重启：
  npx expo start -c

Q4: 我只想在本地做数据/关卡测试，如何快速 Mock 后端？
- 仓库内含 `mock_server` 的 package.json（示例），可在 `app_374587417602` 或单独目录运行简易 mock server（需安装依赖并运行 `node server.js`）。

Q5: 我修改了关卡 JSON / schema，如何验证格式正确？
- 使用仓库中 `02-技术实现文档/map_descriptor_schema.json` 与 `map_world_descriptor_schema.json` 做 JSON schema 校验，或用项目提供的验证脚本（若存在）进行本地校验。

Q6: 我在 Unity 编辑器中运行示例场景需要哪些步骤？
- 在 Unity 中打开本仓库的 Assets（或 Unity 项目），导入对应 ScriptableObject 或 JSON，并把 CombatSystemConfig 设为场景默认配置；详细步骤见 `01-核心设计文档/工程实现与接入说明.md`。

如果你希望我：
- 把 README 的中文部分翻译成更详细的安装脚本（PowerShell 或额外的 .bat），
- 或者生成 mock server 的启动脚本和示例数据文件，
请告诉我你优先希望我完成哪个，我会接着实施。

## HUD 工具 使用说明（自动追加）

下面是项目内编辑器 HUD 工具的快速使用说明，已同步到 `Assets/Editor/HUD_TOOLS_README.md`：

### 概述
- 本目录下的编辑器脚本为 HUD 资源快速创建与样式管理工具，包含：
  - `HUD Prefab Settings` 窗口（Tools -> HUD Prefab Settings）用于配置默认字体/图标/颜色/圆角/烘焙与 prefab 模板参数。
  - `CreateHUDAndPrefab`：基于 HUD 窗口配置生成一个示例 Canvas + Button prefab（保存到 `Assets/Editor/HUDGenerated`）。
  - `UIButtonStyle`：运行时/编辑器可用组件，用于把样式（颜色/圆角/图标/文字）应用到 UI 元件；支持生成运行时渐变贴图并导出为 Sprite。
  - `UIButtonStyleEditor`：自定义 Inspector，提供 Apply/Save/Clear 操作按钮。
  - `EnsureTMPDefine`：检测项目是否安装 TextMeshPro，并提供菜单帮助添加脚本定义符号 `TMP_PRESENT`（启用强类型 TMP 支持）。

### 快速上手（在 Unity 编辑器中）
1. 打开菜单 `Tools -> HUD Prefab Settings`。设置 Button Top/Bottom 颜色、圆角、Bake 尺寸以及 Prefab 模板参数（按钮大小、图标大小、文字、字号、icon 偏移、Sprite PPU 等）。
2. 点击 `Save Settings` 保存到 EditorPrefs；可点击 `Export Template` 导出当前配置为 JSON（保存到 `Assets/Editor/HUDGenerated`），便于团队共享。
3. 若需要生成纹理文件：点击 `Bake Button Background`（会在 `Assets/Editor/HUDGenerated` 下生成 PNG 并导入为 Sprite）。
4. 点击 `Create HUD Now`：会创建一个 Canvas + Button 的 prefab 并保存到 `Assets/Editor/HUDGenerated`（若已存在会询问覆盖/取消/另存为）。
5. 将 prefab 拖入场景或在场景中添加组件 `TD_RTS.UI.UIButtonStyle`，在 Inspector 中填入 `background` / `iconImage` / `label`（或 TMP 字段），使用 `Apply Style` 等按钮预览与保存。

### TextMeshPro 支持
- 如果项目安装了 TextMeshPro：
  - 打开 `Tools -> HUD -> Enable TMP Strong Typing` 手动添加 `TMP_PRESENT` define，或按提示在首次检测时按说明操作。
  - 添加后，`UIButtonStyle` 会在编译期以强类型 `TextMeshProUGUI` 字段显示并使用该类型（更安全、Inspector 更友好）。

### EditorPrefs 键（重要）
- HUD_FontPath (string)
- HUD_ButtonIconPath (string)
- HUD_ButtonTopColor (string, #RRGGBBAA)
- HUD_ButtonBottomColor (string)
- HUD_ButtonCorner (int)
- HUD_BakeWidth / HUD_BakeHeight (int)
- HUD_ButtonWidth / HUD_ButtonHeight (int)
- HUD_ButtonFontSize (int)
- HUD_ButtonLabelText (string)
- HUD_ButtonIconOffsetX (int)
- HUD_ButtonIconSize (int)
- HUD_ButtonLabelAlignment (int) (TextAnchor enum value)
- HUD_SpritePpu (int)
- HUD_ButtonBackgroundPath (string)
- HUD_SpriteCacheLimit (int)

### 运行时/编辑器行为说明
- `UIButtonStyle.ApplyStyle()`：会优先使用已存在的 Sliced Sprite；否则动态生成渐变贴图并创建可 9-sliced 的 Sprite（缓存以避免重复生成）。
- `UIButtonStyle.SaveGeneratedSpriteToAsset(folder, fileName, ppu)`：把运行时生成的贴图写入磁盘并导入为 Sprite，同时设置 `spritePixelsPerUnit=ppu`，并把背景 Image 指向导入的 Sprite；若项目启用 Addressables，保存后会尝试把该 Sprite 加入 Addressables（通过反射，若可用）。
- `UIButtonStyle.ClearSpriteCache()`：编辑器下清理静态贴图缓存并释放纹理资源。

### 测试
- 已包含 EditMode 单元测试：`Assets/Editor/Tests/UIButtonStyleTests.cs`（使用 Unity Test Runner 的 EditMode 测试）。运行位置：Window -> Test Runner -> EditMode。

### 常见问题与排查
- 如果 TextMeshPro 已安装但 `TMP_PRESENT` 未生效：打开 `Tools -> HUD -> Enable TMP Strong Typing` 手动添加 define，然后重启或令编辑器重新编译。
- 如果生成的 Sprite PPU/边界不符合预期：检查 HUD Prefab Settings 中的 Sprite Pixels Per Unit 值，并重新 Bake 或 Save Generated Sprite。
- 如果内存占用高：运行 `Clear Sprite Cache` 释放生成贴图的内存。
