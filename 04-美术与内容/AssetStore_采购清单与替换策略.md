Asset Store 采购清单与占位替换策略（针对卡通塔防风格，Unity）

说明
- 本清单以实用性与开发效率为导向，列出优先采购/检索项、搜索关键词、优先级与预算区间。你可先用免费素材搭原型，按本清单替换关键资源以提升演示质量。

一、采购策略总览
- 阶段区分：原型期（占位素材，免费优先）→ 演示期（购买少量高质量包）→ 内测前（替换关键视觉与音效）。
- 优先级顺序：UI/主要角色立绘 > 地图瓦片/关卡背景 > 关键敌人/英雄动画 > VFX/特效 > 音效/BGM > 次要装饰。
- 购买原则：单次采购总预算控制在中等（建议$100–$300）以节省时间。

二、推荐采购项（按类别）
1) 核心角色/敌人（关键替换）
- 目标：高识别度、含多动作帧或骨骼动画的卡通角色包。
- 搜索关键词："cartoon character sprites", "2D enemy sprites", "toon characters spine"。
- 优先级：高
- 预算：$10–$80

2) 地图与瓦片集（Tilemap）
- 目标：多地形元素（道路、草地、水体）、装饰瓦片、分辨率适配。适配蓝色警戒式布局但色彩更柔和。
- 搜索关键词："topdown tileset", "strategy tileset", "isometric tileset"（如需伪3D）。
- 优先级：高
- 预算：$5–$60

3) UI 套件与图标
- 目标：卡通风格 HUD、按钮、进度条、对话框样式、Game Icon Pack。
- 搜索关键词："cartoon UI pack", "game HUD UI 2D"。
- 优先级：高
- 预算：$5–$40

4) 动画与骨骼（可选，但优先用于英雄/主敌）
- 目标：Spine 或 DragonBones 导出资源，或带骨骼的角色包以减少帧数并提高表现。
- 搜索关键词："spine characters", "dragonbones free 2d"。
- 优先级：中
- 预算：$0–$150（取决于 Spine 资源与许可证）

5) VFX / 特效包
- 目标：命中特效、爆炸、升级光效、漂浮数字、UI 动画包。
- 搜索关键词："cartoon VFX", "2D fx pack", "Cartoon FX"。
- 优先级：中
- 预算：$5–$40

6) 音效与 BGM
- 目标：短音效（放塔、升级、攻击、击杀）、循环 BGM（几个曲目不同节奏）。
- 搜索关键词："cartoon sfx pack", "game bmg loops"。
- 优先级：中
- 预算：$5–$60

7) 装饰资源（场景物件）
- 目标：树、石头、建筑、桥梁等小物件用于丰富地图。
- 搜索关键词："2D props pack", "cartoon props"。
- 优先级：低
- 预算：$0–$30

三、具体采购清单（示例化、建议先搜索再购买）
- Kenney Topdown Asset Packs（Kenney 网站或 Asset Store）：Tile/props/UI，免费或低价，适合占位与快速替换。
- Unity 2D Game Kit（Unity 官方免费）：基础角色/瓦片/交互示例，快速起步。
- Cartoon FX Lite / Cartoon FX Pack（常见 VFX 包）：用于命中特效与技能特效。
- 免费或低价 SFX Pack（搜索 "free sfx pack" 或 Kenney audio）：用于占位音效。
- 若预算允许：购买一套高质量卡通角色包（含多个朝向/动作或 Spine 导出）用于英雄与主要敌人替换。

注：以上为示例性条目，实际购买请在 Asset Store 页面确认预览效果与许可（商用授权）。

四、占位替换策略（按月进度）
- 月 0–2（原型）
  - 导入 Kenney / Unity 2D Game Kit，完成基本地图、塔、敌人、UI 占位。音效使用免费 SFX。
- 月 3（演示提升）
  - 购买并替换关键 UI（按钮、HUD）、英雄立绘、主背景瓦片集。更新 Sprite Atlas 与 Addressables 分组。
- 月 4–5（视觉细化）
  - 采购或替换高质量 VFX、BGM、主要敌人/英雄动画。对关键场景做色彩校正（统一色板）。
- 月 6（内测前）
  - 最终替换/微调，生成 Credits 列表并核验所有资源许可。

五、导入与配置建议（简短）
- 统一 PPU（建议 100 PPU），为所有 Sprite 设定 Import Preset。
- 将购买资源按类别加入 Addressables：UI（Local）、角色（Remote 可替换）、VFX（Remote）。
- 对 UI 使用 9-slice 并用 TextMeshPro 配置文本样式。

六、预算示例（可选组合）
- 最小预算（仅购买 1–2 包，其他免费）：$20–$80
- 推荐预算（关键UI + 角色/瓦片 + VFX/音频）：$120–$300
- 高质量预算（含 Spine 资源与专业 BGM）：$400–$800+

七、交付物（采购后）
- 已购资源清单（名称、来源链接、价格、许可截图）
- 导入预设文件（PPU、Compression、Sprite Atlas 分组建议）
- Credits 页面草稿（列出需署名资源）

—— 结束 ——

