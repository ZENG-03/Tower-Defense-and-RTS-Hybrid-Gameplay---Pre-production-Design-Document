说明 — ProceduralPrefabs 目录

这个目录用于保存通过编辑器脚本生成的占位低多边形（LowPoly）Prefab，便于快速迭代玩法与场景搭建。

快速使用（在 Unity Editor 中）

1. 生成单个占位 Prefab
   - 菜单：Tools > Generate > LowPoly Tower
     生成的 prefab 路径示例：Assets/ProceduralPrefabs/Procedural_Tower.prefab
   - 菜单：Tools > Generate > LowPoly Unit
     生成的 prefab 路径示例：Assets/ProceduralPrefabs/Procedural_Unit.prefab

2. 批量生成变体
   - 菜单：Tools > Generate > Batch Generate Tower Variants
     会生成若干名为 Procedural_Tower_Var_0..N.prefab 的塔变体
   - 菜单：Tools > Generate > Batch Generate Unit Variants
     会生成若干名为 Procedural_Unit_Var_0..N.prefab 的单位变体
   - 菜单：Tools > Generate > Batch Generate Mixed Prefabs
     同时生成塔与单位的批量变体

如何将占位 Prefab 替换为最终模型（无外部依赖的推荐流程）

流程要点：先把最终美术模型（FBX/GLB）导入到项目，再用 Unity 编辑器把模型应用到占位 prefab 上并 Apply 保存。

推荐步骤（手工、可靠）
1. 将最终模型导入到项目，比如导入到：Assets/FinalModels/MyTower.fbx
2. 在 Project 视图中选中占位 Prefab（例如 `Assets/ProceduralPrefabs/Procedural_Tower.prefab`），双击打开 Prefab 编辑模式，或在场景中实例化一个占位 Prefab。
3. 将导入的模型从 Project 面板拖到 Prefab 的合适位置（作为根或替换掉占位子对象），调整位置/旋转/缩放以匹配原有 pivot 与尺寸。
4. 在 Prefab 编辑器中，点击右上角的 Apply 按钮把修改保存到 Prefab（或者在层级面板里选中 Prefab 的实例，菜单：Overrides > Apply All），这样占位 Prefab 就被最终模型替换了。

替换注意事项
- 先对一个 prefab 完成替换并验证（碰撞体、导航、动画、材质是否正确），再批量替换其它 prefab。
- 如果最终模型自带多个子网格、材质或骨骼，需要在 Prefab 中正确连接 Animator、SkinnedMeshRenderer、Avatar 等组件。
- 保持原占位 prefab 的根命名与使用的引用（例如脚本引用 prefab 名称或路径）一致，以减少工程里引用的替换工作。

自动化提示（可选后续工作）
- 若需要批量把一批 FBX 自动替换对应命名的占位 prefab，可以实现一个简单的 Editor 脚本：遍历 `Assets/FinalModels/`，按名称查找 `Assets/ProceduralPrefabs/` 中的同名 prefab，然后在 Editor 中用 `PrefabUtility.SaveAsPrefabAsset` 或 `PrefabUtility.SaveAsPrefabAssetAndConnect` 完成替换。
- 当前脚本已实现快速批量生成变体，后续我可以为你增加“按名称自动替换”脚本（需要你确认命名规则）。

联系与故障排查
- 如果生成后看不到 prefab：在 Unity 中执行 AssetDatabase > Refresh，或者重启 Unity 编辑器。
- 如果要我继续：选择“自动替换脚本”或“导出 FBX（Unity FBX Exporter / Blender 脚本）”其中一项，我会继续实现。
