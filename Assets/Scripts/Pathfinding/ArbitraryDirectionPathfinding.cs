using UnityEngine;
using System.Collections.Generic;
using System;

namespace TD_RTS.Pathfinding
{
    /// <summary>
    /// 任意方向寻路系统 - 支持从任意起点到任意终点的直线移动
    /// </summary>
    public class ArbitraryDirectionPathfinding : MonoBehaviour
    {
        [Header("寻路配置")]
        public float pathResolution = 0.5f; // 路径分辨率（米）
        public float maxPathLength = 1000f; // 最大路径长度
        public bool enablePathSmoothing = true; // 启用路径平滑
        public float smoothingFactor = 0.1f; // 平滑因子
        
        [Header("移动类型配置")]
        public bool supportGroundUnits = true; // 支持地面单位
        public bool supportFlyingUnits = true; // 支持飞行单位
        public bool supportNavalUnits = false; // 支持海军单位
        
        [Header("性能配置")]
        public int maxPathPoints = 2000; // 最大路径点数
        public bool enablePathCaching = true; // 启用路径缓存
        public float cacheValidDuration = 30f; // 缓存有效期
        
        // 路径缓存
        private Dictionary<string, CachedArbitraryPath> pathCache = new Dictionary<string, CachedArbitraryPath>();
        
        private struct CachedArbitraryPath
        {
            public List<Vector3> path;
            public float cacheTime;
            public int mapHash;
        }
        
        /// <summary>
        /// 计算从起点到终点的任意方向路径
        /// </summary>
        public List<Vector3> FindArbitraryPath(Vector3 start, Vector3 end, Unit unit, MapGrid mapGrid)
        {
            if (unit == null || mapGrid == null)
            {
                Debug.LogWarning("ArbitraryDirectionPathfinding: unit 或 mapGrid 为空");
                return new List<Vector3> { start, end };
            }
            
            // 检查缓存
            if (enablePathCaching)
            {
                string cacheKey = GetCacheKey(start, end, unit);
                if (pathCache.TryGetValue(cacheKey, out CachedArbitraryPath cachedPath))
                {
                    if (Time.time - cachedPath.cacheTime < cacheValidDuration && 
                        cachedPath.mapHash == mapGrid.GetMapHash())
                    {
                        return new List<Vector3>(cachedPath.path);
                    }
                }
            }
            
            // 计算路径
            List<Vector3> path = CalculateArbitraryPath(start, end, unit, mapGrid);
            
            // 缓存路径
            if (enablePathCaching && path.Count > 0)
            {
                CachePath(start, end, unit, path, mapGrid.GetMapHash());
            }
            
            return path;
        }
        
        /// <summary>
        /// 计算任意方向路径的核心算法
        /// </summary>
        private List<Vector3> CalculateArbitraryPath(Vector3 start, Vector3 end, Unit unit, MapGrid mapGrid)
        {
            List<Vector3> path = new List<Vector3>();
            
            // 计算直线距离和方向
            Vector3 direction = (end - start).normalized;
            float totalDistance = Vector3.Distance(start, end);
            
            // 限制最大路径长度
            if (totalDistance > maxPathLength)
            {
                end = start + direction * maxPathLength;
                totalDistance = maxPathLength;
            }
            
            // 根据单位类型选择寻路策略
            switch (GetUnitMovementType(unit))
            {
                case MovementType.Ground:
                    path = CalculateGroundPath(start, end, direction, totalDistance, unit, mapGrid);
                    break;
                case MovementType.Flying:
                    path = CalculateFlyingPath(start, end, direction, totalDistance, unit, mapGrid);
                    break;
                case MovementType.Naval:
                    path = CalculateNavalPath(start, end, direction, totalDistance, unit, mapGrid);
                    break;
                default:
                    path = CalculateDirectPath(start, end, direction, totalDistance);
                    break;
            }
            
            // 路径平滑
            if (enablePathSmoothing && path.Count > 2)
            {
                path = SmoothPath(path, unit, mapGrid);
            }
            
            // 限制路径点数
            if (path.Count > maxPathPoints)
            {
                path = SimplifyPath(path, maxPathPoints);
            }
            
            return path;
        }
        
        /// <summary>
        /// 计算地面单位路径（考虑地形障碍）
        /// </summary>
        private List<Vector3> CalculateGroundPath(Vector3 start, Vector3 end, Vector3 direction, float totalDistance, Unit unit, MapGrid mapGrid)
        {
            List<Vector3> path = new List<Vector3>();
            path.Add(start);
            
            float currentDistance = 0f;
            Vector3 currentPos = start;
            
            while (currentDistance < totalDistance)
            {
                // 计算下一个路径点
                float nextDistance = Mathf.Min(currentDistance + pathResolution, totalDistance);
                Vector3 nextPos = start + direction * nextDistance;
                
                // 检查路径点是否可通行
                if (IsPositionTraversable(nextPos, unit, mapGrid))
                {
                    path.Add(nextPos);
                    currentPos = nextPos;
                }
                else
                {
                    // 遇到障碍物，尝试绕行
                    Vector3 detourPos = FindDetourPosition(currentPos, nextPos, unit, mapGrid);
                    if (detourPos != Vector3.zero)
                    {
                        path.Add(detourPos);
                        currentPos = detourPos;
                    }
                    else
                    {
                        // 无法绕行，使用A*寻路
                        List<Vector3> astarPath = FindAStarDetour(currentPos, nextPos, unit, mapGrid);
                        if (astarPath.Count > 0)
                        {
                            path.AddRange(astarPath);
                            currentPos = astarPath[astarPath.Count - 1];
                        }
                        else
                        {
                            // A*也失败，直接添加目标点
                            break;
                        }
                    }
                }
                
                currentDistance = Vector3.Distance(start, currentPos);
            }
            
            path.Add(end);
            return path;
        }
        
        /// <summary>
        /// 计算飞行单位路径（直线飞行，考虑防空威胁）
        /// </summary>
        private List<Vector3> CalculateFlyingPath(Vector3 start, Vector3 end, Vector3 direction, float totalDistance, Unit unit, MapGrid mapGrid)
        {
            List<Vector3> path = new List<Vector3>();
            path.Add(start);
            
            float currentDistance = 0f;
            
            while (currentDistance < totalDistance)
            {
                float nextDistance = Mathf.Min(currentDistance + pathResolution, totalDistance);
                Vector3 nextPos = start + direction * nextDistance;
                
                // 检查防空威胁
                if (HasAntiAirThreat(nextPos, unit, mapGrid))
                {
                    // 尝试避开防空威胁
                    Vector3 avoidPos = FindAvoidancePosition(nextPos, unit, mapGrid);
                    if (avoidPos != Vector3.zero)
                    {
                        path.Add(avoidPos);
                    }
                }
                
                path.Add(nextPos);
                currentDistance = nextDistance;
            }
            
            path.Add(end);
            return path;
        }
        
        /// <summary>
        /// 计算海军单位路径（考虑水域限制）
        /// </summary>
        private List<Vector3> CalculateNavalPath(Vector3 start, Vector3 end, Vector3 direction, float totalDistance, Unit unit, MapGrid mapGrid)
        {
            List<Vector3> path = new List<Vector3>();
            path.Add(start);
            
            float currentDistance = 0f;
            
            while (currentDistance < totalDistance)
            {
                float nextDistance = Mathf.Min(currentDistance + pathResolution, totalDistance);
                Vector3 nextPos = start + direction * nextDistance;
                
                // 检查是否为水域
                if (IsWaterPosition(nextPos, mapGrid))
                {
                    path.Add(nextPos);
                }
                else
                {
                    // 寻找最近的水域路径
                    Vector3 waterPos = FindNearestWaterPosition(nextPos, mapGrid);
                    if (waterPos != Vector3.zero)
                    {
                        path.Add(waterPos);
                    }
                }
                
                currentDistance = Vector3.Distance(start, path[path.Count - 1]);
            }
            
            path.Add(end);
            return path;
        }
        
        /// <summary>
        /// 计算直接路径（无障碍物）
        /// </summary>
        private List<Vector3> CalculateDirectPath(Vector3 start, Vector3 end, Vector3 direction, float totalDistance)
        {
            List<Vector3> path = new List<Vector3>();
            path.Add(start);
            
            int steps = Mathf.CeilToInt(totalDistance / pathResolution);
            for (int i = 1; i < steps; i++)
            {
                float t = (float)i / steps;
                Vector3 point = Vector3.Lerp(start, end, t);
                path.Add(point);
            }
            
            path.Add(end);
            return path;
        }
        
        /// <summary>
        /// 检查位置是否可通行
        /// </summary>
        private bool IsPositionTraversable(Vector3 position, Unit unit, MapGrid mapGrid)
        {
            Vector2Int gridPos = new Vector2Int(
                Mathf.RoundToInt(position.x),
                Mathf.RoundToInt(position.z)
            );
            
            var tile = mapGrid.GetTile(gridPos);
            if (tile == null) return false;
            
            // 根据单位类型检查通行性
            switch (GetUnitMovementType(unit))
            {
                case MovementType.Ground:
                    return tile.tileType != MapGrid.TileType.Obstacle && 
                           tile.tileType != MapGrid.TileType.Unbuildable &&
                           !tile.noLanding;
                case MovementType.Flying:
                    return tile.airPassable;
                case MovementType.Naval:
                    return tile.tileType == MapGrid.TileType.Water; // 假设有水域类型
                default:
                    return true;
            }
        }
        
        /// <summary>
        /// 寻找绕行位置
        /// </summary>
        private Vector3 FindDetourPosition(Vector3 current, Vector3 target, Unit unit, MapGrid mapGrid)
        {
            Vector3 direction = (target - current).normalized;
            Vector3 perpendicular = new Vector3(-direction.z, 0, direction.x);
            
            // 尝试左右绕行
            for (float offset = pathResolution; offset <= pathResolution * 3; offset += pathResolution)
            {
                Vector3 leftPos = current + perpendicular * offset;
                Vector3 rightPos = current - perpendicular * offset;
                
                if (IsPositionTraversable(leftPos, unit, mapGrid))
                {
                    return leftPos;
                }
                
                if (IsPositionTraversable(rightPos, unit, mapGrid))
                {
                    return rightPos;
                }
            }
            
            return Vector3.zero;
        }
        
        /// <summary>
        /// 使用A*寻路绕行
        /// </summary>
        private List<Vector3> FindAStarDetour(Vector3 start, Vector3 end, Unit unit, MapGrid mapGrid)
        {
            // 这里可以调用现有的A*寻路系统
            var astar = FindObjectOfType<PathfindingAStar>();
            if (astar != null)
            {
                Vector2Int startGrid = new Vector2Int(
                    Mathf.RoundToInt(start.x),
                    Mathf.RoundToInt(start.z)
                );
                Vector2Int endGrid = new Vector2Int(
                    Mathf.RoundToInt(end.x),
                    Mathf.RoundToInt(end.z)
                );
                
                var gridPath = astar.FindPath(mapGrid, startGrid, endGrid);
                if (gridPath != null && gridPath.Count > 0)
                {
                    List<Vector3> worldPath = new List<Vector3>();
                    foreach (var gridPos in gridPath)
                    {
                        worldPath.Add(new Vector3(gridPos.x, 0, gridPos.y));
                    }
                    return worldPath;
                }
            }
            
            return new List<Vector3>();
        }
        
        /// <summary>
        /// 检查防空威胁
        /// </summary>
        private bool HasAntiAirThreat(Vector3 position, Unit unit, MapGrid mapGrid)
        {
            // 简化实现：检查周围是否有防空建筑
            var buildings = FindObjectsOfType<Building>();
            foreach (var building in buildings)
            {
                if (building.antiAirRange > 0)
                {
                    float distance = Vector3.Distance(position, building.transform.position);
                    if (distance <= building.antiAirRange)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        
        /// <summary>
        /// 寻找避开位置
        /// </summary>
        private Vector3 FindAvoidancePosition(Vector3 position, Unit unit, MapGrid mapGrid)
        {
            // 简化实现：向威胁源的反方向移动
            var buildings = FindObjectsOfType<Building>();
            Vector3 avoidanceDirection = Vector3.zero;
            
            foreach (var building in buildings)
            {
                if (building.antiAirRange > 0)
                {
                    float distance = Vector3.Distance(position, building.transform.position);
                    if (distance <= building.antiAirRange)
                    {
                        Vector3 threatDirection = (position - building.transform.position).normalized;
                        avoidanceDirection += threatDirection;
                    }
                }
            }
            
            if (avoidanceDirection != Vector3.zero)
            {
                return position + avoidanceDirection.normalized * pathResolution * 2;
            }
            
            return Vector3.zero;
        }
        
        /// <summary>
        /// 检查是否为水域
        /// </summary>
        private bool IsWaterPosition(Vector3 position, MapGrid mapGrid)
        {
            Vector2Int gridPos = new Vector2Int(
                Mathf.RoundToInt(position.x),
                Mathf.RoundToInt(position.z)
            );
            
            var tile = mapGrid.GetTile(gridPos);
            return tile != null && tile.tileType == MapGrid.TileType.Water;
        }
        
        /// <summary>
        /// 寻找最近的水域位置
        /// </summary>
        private Vector3 FindNearestWaterPosition(Vector3 position, MapGrid mapGrid)
        {
            // 简化实现：在周围搜索水域
            for (int radius = 1; radius <= 5; radius++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    for (int z = -radius; z <= radius; z++)
                    {
                        if (Mathf.Abs(x) == radius || Mathf.Abs(z) == radius)
                        {
                            Vector3 testPos = position + new Vector3(x, 0, z);
                            if (IsWaterPosition(testPos, mapGrid))
                            {
                                return testPos;
                            }
                        }
                    }
                }
            }
            
            return Vector3.zero;
        }
        
        /// <summary>
        /// 路径平滑
        /// </summary>
        private List<Vector3> SmoothPath(List<Vector3> path, Unit unit, MapGrid mapGrid)
        {
            if (path.Count <= 2) return path;
            
            List<Vector3> smoothedPath = new List<Vector3>();
            smoothedPath.Add(path[0]);
            
            for (int i = 1; i < path.Count - 1; i++)
            {
                Vector3 prev = path[i - 1];
                Vector3 current = path[i];
                Vector3 next = path[i + 1];
                
                // 计算平滑位置
                Vector3 smoothed = Vector3.Lerp(current, (prev + next) * 0.5f, smoothingFactor);
                
                // 检查平滑后的位置是否可通行
                if (IsPositionTraversable(smoothed, unit, mapGrid))
                {
                    smoothedPath.Add(smoothed);
                }
                else
                {
                    smoothedPath.Add(current);
                }
            }
            
            smoothedPath.Add(path[path.Count - 1]);
            return smoothedPath;
        }
        
        /// <summary>
        /// 简化路径
        /// </summary>
        private List<Vector3> SimplifyPath(List<Vector3> path, int maxPoints)
        {
            if (path.Count <= maxPoints) return path;
            
            List<Vector3> simplifiedPath = new List<Vector3>();
            simplifiedPath.Add(path[0]);
            
            float step = (float)(path.Count - 1) / (maxPoints - 1);
            for (int i = 1; i < maxPoints - 1; i++)
            {
                float index = i * step;
                int lowerIndex = Mathf.FloorToInt(index);
                int upperIndex = Mathf.CeilToInt(index);
                float t = index - lowerIndex;
                
                Vector3 interpolated = Vector3.Lerp(path[lowerIndex], path[upperIndex], t);
                simplifiedPath.Add(interpolated);
            }
            
            simplifiedPath.Add(path[path.Count - 1]);
            return simplifiedPath;
        }
        
        /// <summary>
        /// 获取单位移动类型
        /// </summary>
        private MovementType GetUnitMovementType(Unit unit)
        {
            if (unit.isFlying) return MovementType.Flying;
            if (unit.isNaval) return MovementType.Naval;
            return MovementType.Ground;
        }
        
        /// <summary>
        /// 获取缓存键
        /// </summary>
        private string GetCacheKey(Vector3 start, Vector3 end, Unit unit)
        {
            return $"{start.x:F1}_{start.z:F1}_{end.x:F1}_{end.z:F1}_{unit.unitType}_{GetUnitMovementType(unit)}";
        }
        
        /// <summary>
        /// 缓存路径
        /// </summary>
        private void CachePath(Vector3 start, Vector3 end, Unit unit, List<Vector3> path, int mapHash)
        {
            string cacheKey = GetCacheKey(start, end, unit);
            pathCache[cacheKey] = new CachedArbitraryPath
            {
                path = new List<Vector3>(path),
                cacheTime = Time.time,
                mapHash = mapHash
            };
            
            // 清理过期缓存
            CleanupExpiredCache();
        }
        
        /// <summary>
        /// 清理过期缓存
        /// </summary>
        private void CleanupExpiredCache()
        {
            var expiredKeys = new List<string>();
            foreach (var kvp in pathCache)
            {
                if (Time.time - kvp.Value.cacheTime > cacheValidDuration)
                {
                    expiredKeys.Add(kvp.Key);
                }
            }
            
            foreach (var key in expiredKeys)
            {
                pathCache.Remove(key);
            }
        }
        
        /// <summary>
        /// 清除所有缓存
        /// </summary>
        public void ClearCache()
        {
            pathCache.Clear();
        }
        
        /// <summary>
        /// 获取缓存统计信息
        /// </summary>
        public string GetCacheStats()
        {
            return $"路径缓存: {pathCache.Count} 条路径";
        }
    }
    
    /// <summary>
    /// 移动类型枚举
    /// </summary>
    public enum MovementType
    {
        Ground,  // 地面
        Flying,  // 飞行
        Naval    // 海军
    }
}
