// 文件: Assets/Scripts/HighPerformancePhysicsDetection.cs
// 说明: 一个面向高性能场景的物理检测助手，提供高频的近距离检测/Overlap 查询的优化方法。
// 目的: 在性能敏感场景中替代频繁的 Physics.OverlapSphere/Box 调用，减少分配和重复开销。
// 注意: 该脚本对调用频率和缓存策略敏感，使用时请在注释中说明期望的调用频率与线程限制（仅主线程调用）。

using UnityEngine;
using System.Collections.Generic;
using System;

public static class HighPerformancePhysicsDetection
{
    // 简化示例：缓存Collider数组以减少 GC 分配
    private static Collider[] overlapBuffer = new Collider[64];

    /// <summary>
    /// 高性能的球形重叠检测，返回命中数量并复用内部缓冲区，避免每帧分配新数组
    /// 输入: center/ radius / layerMask
    /// 输出: 返回命中 collider 数量并把结果复制到 outHits（调用方需提供足够容量）
    /// 注意: 如果命中数量超过缓冲区容量，结果会被截断；可改为动态增长但会增加分配
    /// </summary>
    public static int OverlapSphereNonAlloc(Vector3 center, float radius, out Collider[] outHits, int layerMask)
    {
        int count = Physics.OverlapSphereNonAlloc(center, radius, overlapBuffer, layerMask);
        outHits = overlapBuffer;
        return count;
    }

    // 其他优化工具方法可以在此处扩展（例如非分配射线检测等）
}

/// <summary>
/// 高性能物理检测系统，使用OverlapSphereNonAlloc和对象池减少GC
/// </summary>
public class HighPerformancePhysicsDetection : MonoBehaviour
{
    [Header("性能配置")]
    public int maxColliderBuffer = 100;    // Collider缓冲区大小
    public int poolInitialSize = 50;       // 对象池初始大小
    public bool enableProfiling = false;   // 启用性能分析
    [Tooltip("碰撞体缓冲的最大硬上限，防止异常场景无限扩容")]
    public int colliderBufferHardCap = 4096;
    
    [Header("空间分区配置")]
    [Tooltip("空间分区类型：None=禁用, Grid=网格, SpatialHash=空间哈希, QuadTree=四叉树")]
    public SpatialPartitionType spatialPartitionType = SpatialPartitionType.SpatialHash;
    [Tooltip("空间分区的单元大小（单位：米），仅在启用网格分区时生效")]
    public float spatialGridSize = 10f;
    [Tooltip("空间哈希的单元格大小")]
    public float spatialHashCellSize = 15f;
    [Tooltip("四叉树的世界大小")]
    public float quadTreeWorldSize = 1000f;
    [Tooltip("四叉树每个节点的最大对象数")]
    public int quadTreeMaxObjectsPerNode = 10;
    
    [Header("层级配置")]
    [Tooltip("使用统一的游戏层级配置")]
    public bool useGameLayers = true;
    [Tooltip("自定义层级掩码（当useGameLayers为false时使用）")]
    public LayerMask customLayerMask = -1;
    
    [Header("多形状采样配置")]
    [Tooltip("启用多形状采样检测")]
    public bool enableMultiShapeSampling = true;
    [Tooltip("采样点数量")]
    public int samplingPointCount = 5;
    [Tooltip("采样形状：Circle=圆形, Square=方形, Cross=十字形")]
    public SamplingShape samplingShape = SamplingShape.Circle;
    
    public enum SpatialPartitionType
    {
        None,
        Grid,
        SpatialHash,
        QuadTree
    }
    
    public enum SamplingShape
    {
        Circle,
        Square,
        Cross
    }

    // 对象池
    private Queue<List<Unit>> listPool = new Queue<List<Unit>>();
    private Queue<List<Collider>> colliderListPool = new Queue<List<Collider>>();

    // 缓冲区（避免每次分配）
    private Collider[] colliderBuffer;

    // 性能统计
    private int totalAllocations = 0;
    private int poolHits = 0;
    private float totalDetectionTime = 0f;
    private int detectionCount = 0;
    private int bufferResizes = 0;
    private int lastHitCountPeak = 0;
    
    // 空间分区系统引用
    private SpatialHashSystem spatialHashSystem;
    private QuadTreeSystem quadTreeSystem;
    
    // 层级配置
    private LayerMask currentLayerMask;

    private static HighPerformancePhysicsDetection _instance;
    public static HighPerformancePhysicsDetection Instance
    {
        get
        {
            if (_instance == null)
                _instance = FindObjectOfType<HighPerformancePhysicsDetection>();
            return _instance;
        }
    }

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            InitializeSystem();
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void InitializeSystem()
    {
        // 初始化缓冲区
        colliderBuffer = new Collider[maxColliderBuffer];

        // 预热对象池
        for (int i = 0; i < poolInitialSize; i++)
        {
            listPool.Enqueue(new List<Unit>());
            colliderListPool.Enqueue(new List<Collider>());
        }
        
        // 初始化空间分区系统
        InitializeSpatialPartition();
        
        // 初始化层级配置
        InitializeLayerMask();
    }
    
    private void InitializeSpatialPartition()
    {
        switch (spatialPartitionType)
        {
            case SpatialPartitionType.SpatialHash:
                spatialHashSystem = FindObjectOfType<SpatialHashSystem>();
                if (spatialHashSystem == null)
                {
                    GameObject spatialHashGO = new GameObject("SpatialHashSystem");
                    spatialHashSystem = spatialHashGO.AddComponent<SpatialHashSystem>();
                    spatialHashSystem.cellSize = spatialHashCellSize;
                }
                break;
                
            case SpatialPartitionType.QuadTree:
                quadTreeSystem = FindObjectOfType<QuadTreeSystem>();
                if (quadTreeSystem == null)
                {
                    GameObject quadTreeGO = new GameObject("QuadTreeSystem");
                    quadTreeSystem = quadTreeGO.AddComponent<QuadTreeSystem>();
                    quadTreeSystem.worldSize = quadTreeWorldSize;
                    quadTreeSystem.maxObjectsPerNode = quadTreeMaxObjectsPerNode;
                }
                break;
        }
    }
    
    private void InitializeLayerMask()
    {
        if (useGameLayers)
        {
            currentLayerMask = GameLayers.CombatDetectionMask;
        }
        else
        {
            currentLayerMask = customLayerMask;
        }
    }

    private void EnsureColliderBuffer(int minNeeded)
    {
        if (colliderBuffer == null)
        {
            colliderBuffer = new Collider[Mathf.Max(maxColliderBuffer, minNeeded)];
            return;
        }

        if (minNeeded <= colliderBuffer.Length) return;

        int newSize = colliderBuffer.Length;
        while (newSize < minNeeded)
        {
            newSize = Mathf.Min(newSize * 2, colliderBufferHardCap);
            if (newSize == colliderBuffer.Length) break;
        }

        if (newSize > colliderBuffer.Length)
        {
            var newArr = new Collider[newSize];
            // 无需拷贝旧内容，Overlap 会覆盖
            colliderBuffer = newArr;
            bufferResizes++;
        }
    }

    /// <summary>
    /// 高性能获取范围内的单位（支持多种空间分区算法）
    /// </summary>
    public List<Unit> GetUnitsInRange(Vector3 center, float radius, LayerMask layerMask)
    {
        float startTime = enableProfiling ? Time.realtimeSinceStartup : 0f;

        // 从对象池获取List
        var unitList = GetPooledUnitList();

        // 使用有效的层级掩码
        LayerMask effectiveLayerMask = useGameLayers ? currentLayerMask : layerMask;

        switch (spatialPartitionType)
        {
            case SpatialPartitionType.None:
                // 直接物理检测
                PerformDirectPhysicsDetection(center, radius, effectiveLayerMask, unitList);
                break;
                
            case SpatialPartitionType.Grid:
                // 网格分区检测
                PerformGridPartitionDetection(center, radius, effectiveLayerMask, unitList);
                break;
                
            case SpatialPartitionType.SpatialHash:
                // 空间哈希检测
                PerformSpatialHashDetection(center, radius, effectiveLayerMask, unitList);
                break;
                
            case SpatialPartitionType.QuadTree:
                // 四叉树检测
                PerformQuadTreeDetection(center, radius, effectiveLayerMask, unitList);
                break;
        }

        // 性能统计
        if (enableProfiling)
        {
            UpdatePerformanceStats(Time.realtimeSinceStartup - startTime);
        }

        return unitList;
    }
    
    private void PerformDirectPhysicsDetection(Vector3 center, float radius, LayerMask layerMask, List<Unit> unitList)
    {
        // 一次性球体检测，必要时自适应扩容并重试一次
        EnsureColliderBuffer(Mathf.Max(8, maxColliderBuffer));
        int hitCount = Physics.OverlapSphereNonAlloc(center, radius, colliderBuffer, layerMask);
        if (hitCount == colliderBuffer.Length && colliderBuffer.Length < colliderBufferHardCap)
        {
            // 可能溢出，尝试扩容后重试一次
            EnsureColliderBuffer(colliderBuffer.Length * 2);
            hitCount = Physics.OverlapSphereNonAlloc(center, radius, colliderBuffer, layerMask);
        }
        if (hitCount > lastHitCountPeak) lastHitCountPeak = hitCount;

        for (int i = 0; i < hitCount; i++)
        {
            var unit = colliderBuffer[i].GetComponent<Unit>();
            if (unit != null)
            {
                unitList.Add(unit);
            }
        }
    }
    
    private void PerformGridPartitionDetection(Vector3 center, float radius, LayerMask layerMask, List<Unit> unitList)
    {
        // 网格分区检测（原有逻辑）
        float gridSize = Mathf.Max(1f, spatialGridSize);
        int minGridX = Mathf.FloorToInt((center.x - radius) / gridSize);
        int maxGridX = Mathf.CeilToInt((center.x + radius) / gridSize);
        int minGridZ = Mathf.FloorToInt((center.z - radius) / gridSize);
        int maxGridZ = Mathf.CeilToInt((center.z + radius) / gridSize);

        EnsureColliderBuffer(Mathf.Max(32, maxColliderBuffer));
        Vector3 halfExtents = new Vector3(gridSize * 0.5f, radius, gridSize * 0.5f);

        for (int gx = minGridX; gx <= maxGridX; gx++)
        {
            for (int gz = minGridZ; gz <= maxGridZ; gz++)
            {
                Vector3 cellCenter = new Vector3(gx * gridSize + gridSize * 0.5f, center.y,
                                                 gz * gridSize + gridSize * 0.5f);
                // 与圆形范围的粗略相交测试，减少无效格
                if (Vector3.Distance(new Vector3(cellCenter.x, 0, cellCenter.z), new Vector3(center.x, 0, center.z))
                    > radius + gridSize * 0.707f)
                {
                    continue;
                }

                int hitCount = Physics.OverlapBoxNonAlloc(cellCenter, halfExtents, colliderBuffer, Quaternion.identity, layerMask);
                if (hitCount == colliderBuffer.Length && colliderBuffer.Length < colliderBufferHardCap)
                {
                    EnsureColliderBuffer(colliderBuffer.Length * 2);
                    hitCount = Physics.OverlapBoxNonAlloc(cellCenter, halfExtents, colliderBuffer, Quaternion.identity, layerMask);
                }
                if (hitCount > lastHitCountPeak) lastHitCountPeak = hitCount;

                for (int i = 0; i < hitCount; i++)
                {
                    var unit = colliderBuffer[i].GetComponent<Unit>();
                    if (unit == null) continue;

                    // 精确圆内过滤与去重
                    if ((unit.worldPosition - center).sqrMagnitude <= radius * radius)
                    {
                        if (!unitList.Contains(unit)) unitList.Add(unit);
                    }
                }
            }
        }
    }
    
    private void PerformSpatialHashDetection(Vector3 center, float radius, LayerMask layerMask, List<Unit> unitList)
    {
        if (spatialHashSystem == null) return;
        
        // 使用空间哈希系统获取附近对象
        var nearbyObjects = spatialHashSystem.GetNearbyObjects(center, radius, layerMask);
        
        foreach (GameObject obj in nearbyObjects)
        {
            var unit = obj.GetComponent<Unit>();
            if (unit != null)
            {
                unitList.Add(unit);
            }
        }
    }
    
    private void PerformQuadTreeDetection(Vector3 center, float radius, LayerMask layerMask, List<Unit> unitList)
    {
        if (quadTreeSystem == null) return;
        
        // 使用四叉树系统获取附近对象
        var nearbyObjects = quadTreeSystem.GetNearbyObjects(center, radius, layerMask);
        
        foreach (GameObject obj in nearbyObjects)
        {
            var unit = obj.GetComponent<Unit>();
            if (unit != null)
            {
                unitList.Add(unit);
            }
        }
    }

    /// <summary>
    /// 高性能获取敌方单位
    /// </summary>
    public List<Unit> GetEnemyUnitsInRange(Unit attacker, float radius)
    {
        var allUnits = GetUnitsInRange(attacker.worldPosition, radius, CombatDetectionSystem.Instance.unitLayerMask);
        var enemyUnits = GetPooledUnitList();

        foreach (var unit in allUnits)
        {
            if (unit.teamId != attacker.teamId)
            {
                enemyUnits.Add(unit);
            }
        }

        // 归还第一个列表到池中
        ReturnUnitListToPool(allUnits);

        return enemyUnits;
    }

    /// <summary>
    /// 批量距离检测（使用平方距离优化）
    /// </summary>
    public List<Unit> GetUnitsInRangeSqr(Vector3 center, float radiusSqr, LayerMask layerMask)
    {
        float startTime = enableProfiling ? Time.realtimeSinceStartup : 0f;

        var unitList = GetPooledUnitList();

        // 使用略大的检测半径来捕获可能的目标
        float searchRadius = Mathf.Sqrt(radiusSqr) * 1.1f;
        EnsureColliderBuffer(Mathf.Max(8, maxColliderBuffer));
        int hitCount = Physics.OverlapSphereNonAlloc(center, searchRadius, colliderBuffer, layerMask);
        if (hitCount == colliderBuffer.Length && colliderBuffer.Length < colliderBufferHardCap)
        {
            EnsureColliderBuffer(colliderBuffer.Length * 2);
            hitCount = Physics.OverlapSphereNonAlloc(center, searchRadius, colliderBuffer, layerMask);
        }
        if (hitCount > lastHitCountPeak) lastHitCountPeak = hitCount;

        // 精确的平方距离检测
        for (int i = 0; i < hitCount; i++)
        {
            var unit = colliderBuffer[i].GetComponent<Unit>();
            if (unit != null)
            {
                float sqrDistance = (unit.worldPosition - center).sqrMagnitude;
                if (sqrDistance <= radiusSqr)
                {
                    unitList.Add(unit);
                }
            }
        }

        if (enableProfiling)
        {
            UpdatePerformanceStats(Time.realtimeSinceStartup - startTime);
        }

        return unitList;
    }

    /// <summary>
    /// 检测路径上的障碍物（支持多形状采样和地形自适配）
    /// </summary>
    public bool HasObstacleInPath(Vector3 start, Vector3 end, LayerMask obstacleLayerMask)
    {
        Vector3 direction = end - start;
        float distance = direction.magnitude;
        
        // 使用有效的层级掩码
        LayerMask effectiveLayerMask = useGameLayers ? GameLayers.LineOfSightMask : obstacleLayerMask;

        if (!enableMultiShapeSampling)
        {
            // 使用CapsuleCast检测路径上的障碍物（比Raycast更可靠）
            RaycastHit hit;
            return Physics.CapsuleCast(start, start + direction.normalized * 0.1f, 0.1f,
                                     direction.normalized, out hit, distance, effectiveLayerMask);
        }
        else
        {
            // 多形状采样检测
            return PerformMultiShapeObstacleDetection(start, end, effectiveLayerMask);
        }
    }

    /// <summary>
    /// 多点射线检测（支持多形状采样和地形自适配）
    /// </summary>
    public bool HasClearLineOfSight(Vector3 start, Vector3 end, LayerMask obstacleLayerMask, int rayCount = 3)
    {
        // 使用有效的层级掩码
        LayerMask effectiveLayerMask = useGameLayers ? GameLayers.LineOfSightMask : obstacleLayerMask;
        
        if (!enableMultiShapeSampling)
        {
            // 传统多点射线检测
            return PerformTraditionalLineOfSight(start, end, effectiveLayerMask, rayCount);
        }
        else
        {
            // 多形状采样视线检测
            return PerformMultiShapeLineOfSight(start, end, effectiveLayerMask);
        }
    }
    
    private bool PerformTraditionalLineOfSight(Vector3 start, Vector3 end, LayerMask layerMask, int rayCount)
    {
        if (rayCount == 1)
        {
            return !Physics.Raycast(start, end - start, Vector3.Distance(start, end), layerMask);
        }

        // 多条射线检测，增加准确性
        Vector3 direction = end - start;
        float distance = direction.magnitude;
        Vector3 normalizedDirection = direction.normalized;

        // 主射线
        if (Physics.Raycast(start, normalizedDirection, distance, layerMask))
            return false;

        // 额外的偏移射线
        Vector3 perpendicular = Vector3.Cross(normalizedDirection, Vector3.up).normalized * 0.2f;

        for (int i = 1; i < rayCount; i++)
        {
            float offset = (i % 2 == 0) ? i * 0.5f : -i * 0.5f;
            Vector3 offsetStart = start + perpendicular * offset;

            if (Physics.Raycast(offsetStart, normalizedDirection, distance, layerMask))
                return false;
        }

        return true;
    }
    
    private bool PerformMultiShapeObstacleDetection(Vector3 start, Vector3 end, LayerMask layerMask)
    {
        Vector3 direction = end - start;
        float distance = direction.magnitude;
        Vector3 normalizedDirection = direction.normalized;
        
        // 根据采样形状生成采样点
        Vector3[] samplingPoints = GenerateSamplingPoints(start, normalizedDirection, distance);
        
        // 对每个采样点进行检测
        foreach (Vector3 point in samplingPoints)
        {
            // 使用CapsuleCast检测
            RaycastHit hit;
            if (Physics.CapsuleCast(point, point + normalizedDirection * 0.1f, 0.1f,
                                   normalizedDirection, out hit, distance, layerMask))
            {
                return true; // 发现障碍物
            }
        }
        
        return false; // 没有障碍物
    }
    
    private bool PerformMultiShapeLineOfSight(Vector3 start, Vector3 end, LayerMask layerMask)
    {
        Vector3 direction = end - start;
        float distance = direction.magnitude;
        Vector3 normalizedDirection = direction.normalized;
        
        // 根据采样形状生成采样点
        Vector3[] samplingPoints = GenerateSamplingPoints(start, normalizedDirection, distance);
        
        // 对每个采样点进行射线检测
        foreach (Vector3 point in samplingPoints)
        {
            if (Physics.Raycast(point, normalizedDirection, distance, layerMask))
            {
                return false; // 视线被阻挡
            }
        }
        
        return true; // 视线清晰
    }
    
    private Vector3[] GenerateSamplingPoints(Vector3 start, Vector3 direction, float distance)
    {
        Vector3[] points = new Vector3[samplingPointCount];
        Vector3 perpendicular = Vector3.Cross(direction, Vector3.up).normalized;
        Vector3 up = Vector3.Cross(perpendicular, direction).normalized;
        
        switch (samplingShape)
        {
            case SamplingShape.Circle:
                // 圆形采样
                for (int i = 0; i < samplingPointCount; i++)
                {
                    float angle = (float)i / samplingPointCount * 2f * Mathf.PI;
                    float radius = 0.5f;
                    Vector3 offset = perpendicular * Mathf.Cos(angle) * radius + up * Mathf.Sin(angle) * radius;
                    points[i] = start + offset;
                }
                break;
                
            case SamplingShape.Square:
                // 方形采样
                int pointsPerSide = Mathf.CeilToInt(Mathf.Sqrt(samplingPointCount));
                int pointIndex = 0;
                for (int x = 0; x < pointsPerSide && pointIndex < samplingPointCount; x++)
                {
                    for (int y = 0; y < pointsPerSide && pointIndex < samplingPointCount; y++)
                    {
                        float xOffset = (float)x / (pointsPerSide - 1) * 1f - 0.5f;
                        float yOffset = (float)y / (pointsPerSide - 1) * 1f - 0.5f;
                        Vector3 offset = perpendicular * xOffset + up * yOffset;
                        points[pointIndex] = start + offset;
                        pointIndex++;
                    }
                }
                break;
                
            case SamplingShape.Cross:
                // 十字形采样
                points[0] = start; // 中心点
                for (int i = 1; i < samplingPointCount; i++)
                {
                    float offset = (float)i / (samplingPointCount - 1) * 0.5f;
                    if (i % 2 == 1)
                    {
                        points[i] = start + perpendicular * offset;
                    }
                    else
                    {
                        points[i] = start + up * offset;
                    }
                }
                break;
        }
        
        return points;
    }

    // 对象池管理
    private List<Unit> GetPooledUnitList()
    {
        if (listPool.Count > 0)
        {
            poolHits++;
            var list = listPool.Dequeue();
            list.Clear();
            return list;
        }
        else
        {
            totalAllocations++;
            return new List<Unit>();
        }
    }

    private List<Collider> GetPooledColliderList()
    {
        if (colliderListPool.Count > 0)
        {
            var list = colliderListPool.Dequeue();
            list.Clear();
            return list;
        }
        else
        {
            totalAllocations++;
            return new List<Collider>();
        }
    }

    // 示例：获取对象池中的 List<Unit>
    public List<Unit> GetUnitListFromPool()
    {
        if (listPool.Count > 0)
            return listPool.Dequeue();
        else
            return new List<Unit>(poolInitialSize);
    }
    // 回收 List<Unit> 到对象池
    public void ReturnUnitListToPool(List<Unit> list)
    {
        list.Clear();
        listPool.Enqueue(list);
    }

    public void ReturnColliderListToPool(List<Collider> list)
    {
        if (list != null)
        {
            list.Clear();
            if (colliderListPool.Count < poolInitialSize * 2)
            {
                colliderListPool.Enqueue(list);
            }
        }
    }

    // 性能统计
    private void UpdatePerformanceStats(float detectionTime)
    {
        totalDetectionTime += detectionTime;
        detectionCount++;
    }

    public float GetAverageDetectionTime()
    {
        return detectionCount > 0 ? totalDetectionTime / detectionCount : 0f;
    }

    public float GetPoolHitRatio()
    {
        int totalRequests = poolHits + totalAllocations;
        return totalRequests > 0 ? (float)poolHits / totalRequests : 0f;
    }

    public int GetBufferResizeCount()
    {
        return bufferResizes;
    }

    public int GetLastHitCountPeak()
    {
        return lastHitCountPeak;
    }

    /// <summary>
    /// 空间分区检测（用于大量单位场景）
    /// </summary>
    public List<Unit> GetUnitsInRangeWithSpatialPartition(Vector3 center, float radius, LayerMask layerMask)
    {
        // 简化的空间分区实现
        // 实际项目中可以使用更复杂的四叉树或空间哈希

        var unitList = GetPooledUnitList();

        // 计算需要检查的网格区域
        float gridSize = Mathf.Max(1f, spatialGridSize); // 网格大小（与配置同步）
        int minGridX = Mathf.FloorToInt((center.x - radius) / gridSize);
        int maxGridX = Mathf.CeilToInt((center.x + radius) / gridSize);
        int minGridZ = Mathf.FloorToInt((center.z - radius) / gridSize);
        int maxGridZ = Mathf.CeilToInt((center.z + radius) / gridSize);

        // 在每个网格中进行检测：直接 OverlapBox，避免递归调用再触发额外一次 Overlap
        EnsureColliderBuffer(Mathf.Max(32, maxColliderBuffer));
        Vector3 halfExtents = new Vector3(gridSize * 0.5f, radius, gridSize * 0.5f);

        for (int gridX = minGridX; gridX <= maxGridX; gridX++)
        {
            for (int gridZ = minGridZ; gridZ <= maxGridZ; gridZ++)
            {
                Vector3 gridCenter = new Vector3(gridX * gridSize + gridSize * 0.5f, center.y,
                                                gridZ * gridSize + gridSize * 0.5f);

                if (Vector3.Distance(new Vector3(gridCenter.x, 0, gridCenter.z), new Vector3(center.x, 0, center.z))
                    > radius + gridSize * 0.707f)
                {
                    continue;
                }

                int hitCount = Physics.OverlapBoxNonAlloc(gridCenter, halfExtents, colliderBuffer, Quaternion.identity, layerMask);
                if (hitCount == colliderBuffer.Length && colliderBuffer.Length < colliderBufferHardCap)
                {
                    EnsureColliderBuffer(colliderBuffer.Length * 2);
                    hitCount = Physics.OverlapBoxNonAlloc(gridCenter, halfExtents, colliderBuffer, Quaternion.identity, layerMask);
                }
                if (hitCount > lastHitCountPeak) lastHitCountPeak = hitCount;

                for (int i = 0; i < hitCount; i++)
                {
                    var unit = colliderBuffer[i].GetComponent<Unit>();
                    if (unit == null) continue;
                    if ((unit.worldPosition - center).sqrMagnitude <= radius * radius)
                    {
                        if (!unitList.Contains(unit)) unitList.Add(unit);
                    }
                }
            }
        }

        return unitList;
    }

    /// <summary>
    /// 获取完整的性能统计信息
    /// </summary>
    public string GetFullPerformanceStats()
    {
        var stats = new System.Text.StringBuilder();
        stats.AppendLine("=== 高性能物理检测系统统计 ===");
        stats.AppendLine($"空间分区类型: {spatialPartitionType}");
        stats.AppendLine($"使用游戏层级: {useGameLayers}");
        stats.AppendLine($"多形状采样: {enableMultiShapeSampling}");
        stats.AppendLine($"采样形状: {samplingShape}");
        stats.AppendLine($"采样点数: {samplingPointCount}");
        stats.AppendLine();
        
        stats.AppendLine("=== 性能统计 ===");
        stats.AppendLine($"平均检测时间: {GetAverageDetectionTime():F4}ms");
        stats.AppendLine($"对象池命中率: {GetPoolHitRatio():P1}");
        stats.AppendLine($"总分配次数: {totalAllocations}");
        stats.AppendLine($"缓冲区扩容次数: {GetBufferResizeCount()}");
        stats.AppendLine($"峰值命中数: {GetLastHitCountPeak()}");
        stats.AppendLine($"检测次数: {detectionCount}");
        stats.AppendLine();
        
        // 空间分区系统统计
        if (spatialPartitionType == SpatialPartitionType.SpatialHash && spatialHashSystem != null)
        {
            stats.AppendLine("=== 空间哈希统计 ===");
            stats.AppendLine(spatialHashSystem.GetPerformanceStats());
        }
        else if (spatialPartitionType == SpatialPartitionType.QuadTree && quadTreeSystem != null)
        {
            stats.AppendLine("=== 四叉树统计 ===");
            stats.AppendLine(quadTreeSystem.GetPerformanceStats());
        }
        
        return stats.ToString();
    }
    
    /// <summary>
    /// 重置所有性能统计
    /// </summary>
    public void ResetAllPerformanceStats()
    {
        totalAllocations = 0;
        poolHits = 0;
        totalDetectionTime = 0f;
        detectionCount = 0;
        bufferResizes = 0;
        lastHitCountPeak = 0;
        
        if (spatialHashSystem != null)
        {
            spatialHashSystem.ResetPerformanceStats();
        }
        
        if (quadTreeSystem != null)
        {
            quadTreeSystem.ResetPerformanceStats();
        }
    }
    
    /// <summary>
    /// 切换空间分区类型
    /// </summary>
    public void SwitchSpatialPartitionType(SpatialPartitionType newType)
    {
        if (spatialPartitionType == newType) return;
        
        spatialPartitionType = newType;
        InitializeSpatialPartition();
        
        Debug.Log($"HighPerformancePhysicsDetection: 切换到 {newType} 空间分区");
    }
    
    /// <summary>
    /// 更新层级配置
    /// </summary>
    public void UpdateLayerMask()
    {
        InitializeLayerMask();
        Debug.Log($"HighPerformancePhysicsDetection: 层级掩码已更新为 {currentLayerMask}");
    }
    
    void OnDrawGizmosSelected()
    {
        #if UNITY_EDITOR
        if (enableProfiling && Application.isPlaying)
        {
            // 在Scene视图显示性能信息
            var style = new GUIStyle();
            style.normal.textColor = Color.white;

            UnityEditor.Handles.Label(transform.position + Vector3.up * 2f,
                $"Avg Detection Time: {GetAverageDetectionTime():F4}ms\n" +
                $"Pool Hit Ratio: {GetPoolHitRatio():P1}\n" +
                $"Total Allocations: {totalAllocations}\n" +
                $"Buffer Resizes: {GetBufferResizeCount()}  Peak Hits: {GetLastHitCountPeak()}\n" +
                $"Spatial Partition: {spatialPartitionType}\n" +
                $"Multi-Shape Sampling: {enableMultiShapeSampling}", style);
        }
        #endif
    }
    
    private void OnGUI()
    {
        if (!enableProfiling || !Application.isPlaying) return;
        
        // 在游戏运行时显示性能统计面板
        GUILayout.BeginArea(new Rect(10, 10, 400, 300));
        GUILayout.BeginVertical("box");
        
        GUILayout.Label("高性能物理检测系统");
        
        GUILayout.Label($"空间分区: {spatialPartitionType}");
        GUILayout.Label($"平均检测时间: {GetAverageDetectionTime():F4}ms");
        GUILayout.Label($"对象池命中率: {GetPoolHitRatio():P1}");
        GUILayout.Label($"总分配次数: {totalAllocations}");
        GUILayout.Label($"缓冲区扩容: {GetBufferResizeCount()}");
        GUILayout.Label($"峰值命中数: {GetLastHitCountPeak()}");
        
        if (GUILayout.Button("重置统计"))
        {
            ResetAllPerformanceStats();
        }
        
        if (GUILayout.Button("切换空间分区"))
        {
            // 循环切换空间分区类型
            int currentIndex = (int)spatialPartitionType;
            int nextIndex = (currentIndex + 1) % System.Enum.GetValues(typeof(SpatialPartitionType)).Length;
            SwitchSpatialPartitionType((SpatialPartitionType)nextIndex);
        }
        
        GUILayout.EndVertical();
        GUILayout.EndArea();
    }
}
