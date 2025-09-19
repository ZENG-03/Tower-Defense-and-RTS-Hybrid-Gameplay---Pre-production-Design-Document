目的
- 说明如何将空中单位与防空要素集成到 AI 决策、占领逻辑与战术评估中，明确攻击可穿透不可破坏地形的规则与实现要点。

要点概览
1. 特殊地形（Unbuildable）仅阻挡地面移动与建造，不阻挡投射/射程类攻击。判断攻击可达性时不得把 Unbuildable 当作射线阻挡，除非另行实现遮蔽机制。
2. 飞行单位：可以穿越 Unbuildable，可被设置 flightCostMultiplier 增加移动代价；某些格子设置 noLanding=true 禁止着陆/占领。
3. 飞行单位消耗 fuel，transport/air units 在空中操作前需判断燃料是否充足；可在机场/基地/特定资源点补给。
4. 防空评估：AI 通过 CalculateAntiAirRisk(pos) 统计周围防空单位及其覆盖，作为是否使用空军（空运/轰炸/侦察）的关键输入。

AI 行为调整（实现思路）
- 占领决策：对每个中立点计算评分 score = base + resource*1.2 + strategic*1.5 - antiAirRisk*2 - fuelCost*0.5；当 score > 阈值且 allowAirCapture=true 且 antiAirRisk < 阈值，AI 优先空投；否则地面夺取。
- 轰炸/空袭决策：计算预期伤害 vs 被拦截概率（由 antiAirRisk 映射），若损益比超过阈值则执行空袭。
- 侦察/视野：AI 会优先派低燃料/高速度侦察机探测障碍内侧与资源点，若防空高风险则采用远端侦察或电子侦查手段。

伪码（关键函数）
```
function CalculateAntiAirRisk(pos, radius):
    defenders = GetDefensiveAirUnitsInRadius(pos, radius)
    risk = 0
    for d in defenders:
        risk += d.antiAirPower * d.coverageFactor
    return Normalize(risk)

function EstimateFuelCost(unit, path):
    tiles = PathTileCount(path)
    return tiles * unit.fuelConsumptionPerTile * pathFlightCostMultiplier(path)

function EvaluateCapturePoint(point, ai):
    antiAirRisk = CalculateAntiAirRisk(point.position, 6)
    fuelCost = EstimateFuelCost(bestTransport, pathTo(point))
    score = base + point.resource*1.2 + point.strategic*1.5 - antiAirRisk*2 - fuelCost*0.5
    return score
```

实现与集成要点
- 寻路：A* 在判断可通行性时区分 unit.isFlying；飞行路径使用 tile.flightCostMultiplier 影响代价；使用 flightPathCache 缓存经常查询的空中路线。
- 攻击判定：在 AttackRange 检查不以 TileType.Unbuildable 为阻挡条件；若需要遮蔽则额外加入 cover 计算。
- 单位数据：Unit 需包含 isFlying、fuel、fuelConsumptionPerTile、altitudeLayer、antiAirVulnerability、canLand 等字段。
- 地图序列化：MapDescriptor 包含 airPassable、flightCostMultiplier、noLanding、allowAirCapture 字段以便复现关卡。

测试建议
- 在不同防空密度下批量模拟 AI 占领决策，统计空投成功率、空中单位损失率、资源收益。
- 评估 flightCostMultiplier 对空中路径偏好的影响，优化默认数值（参见默认数值文档）。

