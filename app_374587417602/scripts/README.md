gen_world.js — 世界描述符生成器

目的
- 为演示应用程序生成更大或随机化的 `data/world_example_descriptor.json`。

使用方法
- 需要在本地安装 Node.js。
- 从项目根目录运行（`scripts/` 所在的位置）：

```cmd
cd app_374587417602
node scripts\gen_world.js --nodes 48 --regions 12 --seed 12345
```

命令行选项
- --nodes <number> : 要生成的节点数量（默认 36）
- --regions <number> : 要生成的区域数量（默认 12）
- --seed <number> : 生成器的确定性种子（默认 12345）

注意
- 生成器会写入 `app_374587417602/data/world_example_descriptor.json`。
- 如果您的环境中没有 `node`，您仍然可以手动编辑 JSON — 该存储库已经包含了一个扩展的示例。
- 生成的 JSON 与 `services/worldApi.ts` 以及 `screens/p-world_map` / `screens/p-explore_detail` 中预期的形状相匹配。

接下来的步骤
- 生成后，在本地运行应用程序（安装软件包），并检查世界地图页面以查看增加的兴趣点密度。
