UI 令牌（json）和 Unity 可脚本化对象模板

文件：
- ui_tokens.json : 颜色、字体和间距标记
- Assets/Scripts/UI/UIStylesSO.cs : 示例 Unity ScriptableObject 用于加载标记

用法：
- 前端：在构建或运行时加载 ui_tokens.json 并将键映射到样式
- Unity：使用 UIStylesSO 脚本创建资产并从标记填充字段

要将 ui_tokens.json 转换为 Unity ScriptableObject 资产，请编写一个小型编辑器脚本或手动将字段复制到资产检查器中。
