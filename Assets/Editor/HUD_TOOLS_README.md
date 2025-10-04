HUD 工具使用说明

概述
- 本目录下的编辑器脚本为 HUD 资源快速创建与样式管理工具，包含：
  - HUD Prefab Settings 窗口（Tools -> HUD Prefab Settings）用于配置默认字体/图标/颜色/圆角/烘焙与 prefab 模板参数。
  - CreateHUDAndPrefab：基于 HUD 窗口配置生成一个示例 Canvas + Button prefab（保存到 Assets/Editor/HUDGenerated）。
  - UIButtonStyle：运行时/编辑器可用组件，用于把样式（颜色/圆角/图标/文字）应用到 UI 元件；支持生成运行时渐变贴图并导出为 Sprite。
  - UIButtonStyleEditor：自定义 Inspector，提供 Apply/Save/Clear 操作按钮。
  - EnsureTMPDefine：检测项目是否安装 TextMeshPro，并提供菜单帮助添加脚本定义符号 TMP_PRESENT（启用强类型 TMP 支持）。

快速上手（在 Unity 编辑器中）
1. 打开菜单 Tools -> HUD Prefab Settings。设置你想要的 Button Top/Bottom 颜色、圆角、Bake 尺寸。
2. 在 Prefab Template 区域设置按钮宽高、图标大小、文字、字号、icon 偏移以及 Sprite PPU（像素每单位）。点击 Save Settings 保存到 EditorPrefs。
3. 若需要生成纹理文件：点击 Bake Button Background（会在 Assets/Editor/HUDGenerated 下生成 PNG 并导入为 Sprite）。
4. 点击 Create HUD Now：会创建一个 Canvas + Button 的 prefab 并保存到 Assets/Editor/HUDGenerated（若已存在会询问覆盖/取消/另存为）。
5. 将 prefab 拖入场景即可看到示例 UI；或者在场景中添加组件 `TD_RTS.UI.UIButtonStyle` 并在 Inspector 里填入 background/icon/label，然后使用 Apply Style。

TextMeshPro 支持
- 如果项目安装了 TextMeshPro：
  - 打开 EnsureTMPDefine 菜单或在首次启动时会弹窗询问是否添加 TMP_PRESENT define（Enable TMP Strong Typing）。
  - 添加后，`UIButtonStyle` 会在编译期以强类型 `TextMeshProUGUI` 字段显示并使用该类型（更安全、Inspector 更友好）。
- 如果你不想自动添加 define，可通过菜单 Tools -> HUD -> Enable TMP Strong Typing 手动添加，或在 PlayerSettings 中编辑 Scripting Define Symbols。

EditorPrefs 键（重要）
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

运行时/编辑器行为说明
- `UIButtonStyle.ApplyStyle()`：会优先使用已存在的 Sliced Sprite；否则动态生成渐变贴图并创建可 9-sliced 的 Sprite（缓存以避免重复生成）。
- `UIButtonStyle.SaveGeneratedSpriteToAsset(folder, fileName, ppu)`：把运行时生成的贴图写入磁盘并导入为 Sprite，同时设置 spritePixelsPerUnit=pau（PPU），并把背景 Image 指向导入的 Sprite。
- `UIButtonStyle.ClearSpriteCache()`：编辑器下清理静态贴图缓存并释放纹理资源。

测试
- 已包含 EditMode 单元测试：Assets/Editor/Tests/UIButtonStyleTests.cs（使用 Unity Test Runner 的 EditMode 测试）。运行位置：Window -> Test Runner -> EditMode。

常见问题与排查
- 如果 TextMeshPro 已安装但 `TMP_PRESENT` 未生效：打开 Tools -> HUD -> Enable TMP Strong Typing 手动添加 define，然后重启或令编辑器重新编译。
- 如果生成的 Sprite PPU/边界不符合预期：检查 HUD Prefab Settings 中的 Sprite Pixels Per Unit 值，并重新 Bake 或 Save Generated Sprite。
- 如果内存占用高：运行 Clear Sprite Cache 释放生成贴图的内存。

备注与扩展建议
- 当前实现主要为示例/工具级；生产项目可将生成的 Sprite/Prefab 经过美术审批并替换为项目持久资源。也可扩展支持 TextMeshPro 的自动创建（若 prefer TMP），或把生成资源集成到 Addressables（可作为下一步扩展）。

文件位置
- 编辑器脚本：Assets/Editor/
- 运行时组件：Assets/TD_RTS/UI/UIButtonStyle.cs
- 生成资源：Assets/Editor/HUDGenerated/

如果你希望我：
- 把 TMP define 改为仅提示不修改 PlayerSettings（已做为默认弹窗询问）；
- 自动将生成资源加入 Addressables（我可实现条件支持）；
- 添加更多模板字段或生成更复杂的 HUD 布局；
请告诉我下一步偏好，我会立刻继续实现并运行检查。

