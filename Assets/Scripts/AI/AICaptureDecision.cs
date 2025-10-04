// filepath: c:\Users\12632\塔防与RTS融合玩法前期设计文档（未开发）\Assets\Scripts\AI\AICaptureDecision.cs

using UnityEngine;

namespace TD_RTS.AI
{
    // 占领点动作枚举：表示 AI 对某个点的建议行为
    public enum CaptureAction
    {
        None = 0,
        AirDrop = 1,       // 使用空投/空降方式占领
        GroundAssault = 2, // 使用地面部队直接夺取
        Ignore = 3         // 不采取行动
    }

    // 简化的占领点数据结构（与 CapturePointComponent.ToCapturePoint 配合使用）
    public struct CapturePoint
    {
        public Vector2Int position; // 格子坐标（tile）
        public float resource;      // 资源价值
        public float strategic;     // 战略价值
        public float baseValue;     // 基础价值
        public bool allowAirCapture; // 是否允许空中占领
    }

    /// <summary>
    /// AI 占领决策工具类
    /// 目的：给出对单个占领点的价值评估与占领方式建议（轻量实现，便于单元测试）
    /// </summary>
    public static class AICaptureDecision
    {
        /// <summary>
        /// 评估占领点的综合价值分数（数值越高越值得占领）
        /// 输入：地图网格（可为 null）、占领点、用于评估的运输单位（可为 null）
        /// 输出：非负分数（未归一化，便于做加权）
        /// 简要说明：当前实现为轻量启发式评分，结合 baseValue、resource 与 strategic 权重；后续可接入更多因素（距离、敌势力、补给等）
        /// </summary>
        public static float EvaluateCapturePoint(MapGrid mapGrid, CapturePoint point, Unit transport)
        {
            // 权重参数（便于调优）
            const float wBase = 1.0f;
            const float wResource = 0.5f;
            const float wStrategic = 1.5f;

            float score = 0f;

            score += point.baseValue * wBase;
            score += point.resource * wResource;
            score += point.strategic * wStrategic;

            // 若地图存在且该格禁止着陆（noLanding），则降低空投相关值（但不完全否定地面夺取价值）
            if (mapGrid != null)
            {
                var tile = mapGrid.GetTile(point.position);
                if (tile != null && tile.noLanding)
                {
                    score *= 0.6f; // 乘以惩罚系数
                }
            }

            // 运输单位加分系统
            if (transport != null)
            {
                score += CalculateTransportBonus(transport, point, mapGrid);
            }

            // 保证非负
            score = Mathf.Max(0f, score);
            return score;
        }

        /// <summary>
        /// 根据分数、是否允许空投与防空风险计算最终建议动作
        /// 输入：score（EvaluateCapturePoint 的输出）、allowAirCapture（点是否允许空投）、antiAirRisk（0..1）
        /// 输出：CaptureAction 建议
        /// 规则说明（可调整）：
        ///  - 若分数接近 0 则返回 None
        ///  - 若允许空投并且防空风险低于阈值（0.4），优先选择 AirDrop
        ///  - 若防空风险极高（>=0.7），选择 GroundAssault
        ///  - 否则根据是否允许空投与中间风险做折中
        /// </summary>
        public static CaptureAction DecideCaptureAction(float score, bool allowAirCapture, float antiAirRisk)
        {
            // 基本阈值，可根据游戏平衡调整
            const float ignoreThreshold = 0.01f; // 分数过低则忽略
            const float airRiskPrefer = 0.4f;    // 优先选择空投的风险上限
            const float airRiskReject = 0.7f;    // 拒绝空投并选择地面突击的风险下限

            if (score <= ignoreThreshold)
                return CaptureAction.None;

            // 如果不允许空投，直接选择地面夺取
            if (!allowAirCapture)
                return CaptureAction.GroundAssault;

            // 防空风险很高 -> 地面突击
            if (antiAirRisk >= airRiskReject)
                return CaptureAction.GroundAssault;

            // 防空风险低 -> 空投
            if (antiAirRisk <= airRiskPrefer)
                return CaptureAction.AirDrop;

            // 中间风险区间：基于分数和风险做折中
            // 如果分数非常高，仍可选择空投（快速夺取）；否则选择地面夺取
            if (score >= 20f)
                return CaptureAction.AirDrop;

            return CaptureAction.GroundAssault;
        }

        /// <summary>
        /// 建议占领动作：基于占领点属性与运输单位能力，给出初步的占领动作建议
        /// 输入：目标占领点、可用运输单位
        /// 输出：CaptureAction 建议
        /// 规则说明：
        ///  - 优先考虑空投（AirDrop），前提是占领点允许空中占领且运输单位支持空投
        ///  - 其次考虑地面突击（GroundAssault），前提是运输单位支持地面夺取
        ///  - 默认返回忽略（Ignore），表示不采取行动
        /// </summary>
        public static CaptureAction SuggestCaptureAction(CapturePoint point, Unit transport)
        {
            // 如果允许空中占领且 transport 支持空投
            if (point.allowAirCapture && transport != null && transport.CanAirDrop)
            {
                return CaptureAction.AirDrop;
            }
            // 否则优先地面部队
            if (transport != null && transport.CanGroundAssault)
            {
                return CaptureAction.GroundAssault;
            }
            // 默认不行动
            return CaptureAction.Ignore;
        }

        /// <summary>
        /// 兼容方法：基于评分、是否允许空中占领与防空风险，返回最终建议动作
        /// 说明：某些 AI 模块直接传入 score 与 risk，使用此方法保持兼容
        /// </summary>
        public static CaptureAction DecideCaptureAction(float score, bool allowAirCapture, float antiAirRisk, Unit transport = null)
        {
            // 简单阈值规则：如果分数过低则忽略
            if (score <= 0.1f) return CaptureAction.Ignore;

            // 高防空风险且不允许空投 => 放弃
            if (antiAirRisk > 0.75f && !allowAirCapture)
                return CaptureAction.Ignore;

            // 如果允许空投且风险可接受，选择空投
            if (allowAirCapture && antiAirRisk < 0.6f && transport != null && transport.CanAirDrop)
                return CaptureAction.AirDrop;

            // 否则优先地面突击（若 transport 支持）
            if (transport != null && transport.CanGroundAssault)
                return CaptureAction.GroundAssault;

            // 最后兜底：若允许空投且风险不极高，选空投
            if (allowAirCapture && antiAirRisk < 0.85f)
                return CaptureAction.AirDrop;

            return CaptureAction.Ignore;
        }
        
        /// <summary>
        /// 计算运输单位加分
        /// </summary>
        private static float CalculateTransportBonus(Unit transport, CapturePoint point, MapGrid mapGrid)
        {
            float bonus = 0f;
            
            // 基础运输能力加分
            if (transport.CanAirDrop)
            {
                bonus += 2.0f; // 空投能力基础加分
                
                // 如果目标允许空投，额外加分
                if (point.allowAirCapture)
                {
                    bonus += 1.5f;
                }
            }
            
            if (transport.CanGroundAssault)
            {
                bonus += 1.0f; // 地面突击能力加分
            }
            
            // 运输容量加分
            if (transport.carryCapacity > 0)
            {
                bonus += transport.carryCapacity * 0.3f; // 每单位容量0.3分
            }
            
            // 速度加分（快速运输更有价值）
            if (transport.moveSpeed > 0)
            {
                bonus += transport.moveSpeed * 0.2f; // 每单位速度0.2分
            }
            
            // 装甲加分（更安全的运输）
            if (transport.armorValue > 0)
            {
                bonus += transport.armorValue * 0.1f; // 每点护甲0.1分
            }
            
            // 距离惩罚（距离越远，运输价值越低）
            if (mapGrid != null)
            {
                float distance = Vector2Int.Distance(transport.gridPosition, point.position);
                if (distance > 10f)
                {
                    bonus *= Mathf.Max(0.5f, 1f - (distance - 10f) * 0.05f);
                }
            }
            
            return bonus;
        }
        
        /// <summary>
        /// 战术价值评估
        /// </summary>
        public static float EvaluateTacticalValue(CapturePoint point, MapGrid mapGrid, Unit transport = null)
        {
            float tacticalScore = 0f;
            
            // 资源价值评估
            tacticalScore += point.resource * 0.8f;
            
            // 战略位置价值
            tacticalScore += point.strategic * 1.2f;
            
            // 控制区域价值（周围可控制的地块数量）
            if (mapGrid != null)
            {
                int controlledArea = CountControllableArea(point.position, mapGrid);
                tacticalScore += controlledArea * 0.5f;
            }
            
            // 交通要道价值
            if (IsChokepoint(point.position, mapGrid))
            {
                tacticalScore += 3.0f;
            }
            
            // 防御价值
            if (HasDefensiveAdvantage(point.position, mapGrid))
            {
                tacticalScore += 2.0f;
            }
            
            // 运输单位适应性
            if (transport != null)
            {
                tacticalScore += CalculateTransportAdaptability(transport, point, mapGrid);
            }
            
            return tacticalScore;
        }
        
        /// <summary>
        /// 计算可控制区域
        /// </summary>
        private static int CountControllableArea(Vector2Int center, MapGrid mapGrid)
        {
            int count = 0;
            int radius = 3; // 控制半径
            
            for (int x = center.x - radius; x <= center.x + radius; x++)
            {
                for (int y = center.y - radius; y <= center.y + radius; y++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    var tile = mapGrid.GetTile(pos);
                    if (tile != null && tile.tileType == MapGrid.TileType.Empty)
                    {
                        count++;
                    }
                }
            }
            
            return count;
        }
        
        /// <summary>
        /// 判断是否为交通要道
        /// </summary>
        private static bool IsChokepoint(Vector2Int position, MapGrid mapGrid)
        {
            if (mapGrid == null) return false;
            
            // 检查周围是否有障碍物形成瓶颈
            int obstacleCount = 0;
            var directions = new Vector2Int[] 
            {
                new Vector2Int(1, 0), new Vector2Int(-1, 0),
                new Vector2Int(0, 1), new Vector2Int(0, -1)
            };
            
            foreach (var dir in directions)
            {
                var tile = mapGrid.GetTile(position + dir);
                if (tile != null && (tile.tileType == MapGrid.TileType.Obstacle || tile.tileType == MapGrid.TileType.Unbuildable))
                {
                    obstacleCount++;
                }
            }
            
            return obstacleCount >= 2; // 至少两个方向有障碍物
        }
        
        /// <summary>
        /// 判断是否有防御优势
        /// </summary>
        private static bool HasDefensiveAdvantage(Vector2Int position, MapGrid mapGrid)
        {
            if (mapGrid == null) return false;
            
            var tile = mapGrid.GetTile(position);
            if (tile == null) return false;
            
            // 高地优势
            if (tile.tileType == MapGrid.TileType.Resource) // 假设资源点通常是高地
            {
                return true;
            }
            
            // 周围有掩护
            int coverCount = 0;
            var directions = new Vector2Int[] 
            {
                new Vector2Int(1, 1), new Vector2Int(-1, 1),
                new Vector2Int(1, -1), new Vector2Int(-1, -1)
            };
            
            foreach (var dir in directions)
            {
                var neighborTile = mapGrid.GetTile(position + dir);
                if (neighborTile != null && neighborTile.tileType == MapGrid.TileType.Obstacle)
                {
                    coverCount++;
                }
            }
            
            return coverCount >= 2; // 至少两个角有掩护
        }
        
        /// <summary>
        /// 计算运输单位适应性
        /// </summary>
        private static float CalculateTransportAdaptability(Unit transport, CapturePoint point, MapGrid mapGrid)
        {
            float adaptability = 0f;
            
            if (mapGrid == null) return adaptability;
            
            var tile = mapGrid.GetTile(point.position);
            if (tile == null) return adaptability;
            
            // 空投适应性
            if (transport.CanAirDrop && point.allowAirCapture)
            {
                adaptability += 2.0f;
                
                // 如果地面难以到达，空投适应性更高
                if (tile.noLanding || IsGroundAccessDifficult(point.position, mapGrid))
                {
                    adaptability += 1.5f;
                }
            }
            
            // 地面突击适应性
            if (transport.CanGroundAssault && !tile.noLanding)
            {
                adaptability += 1.0f;
                
                // 如果地面容易到达，地面适应性更高
                if (!IsGroundAccessDifficult(point.position, mapGrid))
                {
                    adaptability += 1.0f;
                }
            }
            
            return adaptability;
        }
        
        /// <summary>
        /// 判断地面到达是否困难
        /// </summary>
        private static bool IsGroundAccessDifficult(Vector2Int position, MapGrid mapGrid)
        {
            // 检查周围是否有大量障碍物
            int obstacleCount = 0;
            int totalNeighbors = 0;
            
            for (int x = position.x - 2; x <= position.x + 2; x++)
            {
                for (int y = position.y - 2; y <= position.y + 2; y++)
                {
                    if (x == position.x && y == position.y) continue;
                    
                    var tile = mapGrid.GetTile(new Vector2Int(x, y));
                    if (tile != null)
                    {
                        totalNeighbors++;
                        if (tile.tileType == MapGrid.TileType.Obstacle || tile.tileType == MapGrid.TileType.Unbuildable)
                        {
                            obstacleCount++;
                        }
                    }
                }
            }
            
            return totalNeighbors > 0 && (float)obstacleCount / totalNeighbors > 0.6f;
        }
    }
}