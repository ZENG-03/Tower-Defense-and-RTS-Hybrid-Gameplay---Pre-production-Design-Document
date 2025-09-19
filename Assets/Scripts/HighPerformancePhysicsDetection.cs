using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 高性能物理检测系统，使用OverlapSphereNonAlloc和对象池减少GC
/// </summary>
public class HighPerformancePhysicsDetection : MonoBehaviour
{
    [Header("性能配置")]
    public int maxColliderBuffer = 100;    // Collider缓冲区大小
    public int poolInitialSize = 50;       // 对象池初始大小
    public bool enableProfiling = false;   // 启用性能分析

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
    }

    /// <summary>
    /// 高性能获取范围内的单位（使用OverlapSphereNonAlloc）
    /// </summary>
    public List<Unit> GetUnitsInRange(Vector3 center, float radius, LayerMask layerMask)
    {
        float startTime = enableProfiling ? Time.realtimeSinceStartup : 0f;

        // 从对象池获取List
        var unitList = GetPooledUnitList();

        // 使用OverlapSphereNonAlloc避免GC
        int hitCount = Physics.OverlapSphereNonAlloc(center, radius, colliderBuffer, layerMask);

        // 处理检测结果
        for (int i = 0; i < hitCount; i++)
        {
            var unit = colliderBuffer[i].GetComponent<Unit>();
            if (unit != null)
            {
                unitList.Add(unit);
            }
        }

        // 性能统计
        if (enableProfiling)
        {
            UpdatePerformanceStats(Time.realtimeSinceStartup - startTime);
        }

        return unitList;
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
        int hitCount = Physics.OverlapSphereNonAlloc(center, searchRadius, colliderBuffer, layerMask);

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
    /// 检测路径上的障碍物（用于视线检测）
    /// </summary>
    public bool HasObstacleInPath(Vector3 start, Vector3 end, LayerMask obstacleLayerMask)
    {
        Vector3 direction = end - start;
        float distance = direction.magnitude;

        // 使用CapsuleCast检测路径上的障碍物（比Raycast更可靠）
        RaycastHit hit;
        return Physics.CapsuleCast(start, start + direction.normalized * 0.1f, 0.1f,
                                 direction.normalized, out hit, distance, obstacleLayerMask);
    }

    /// <summary>
    /// 多点射线检测（用于复杂地形的视线检查）
    /// </summary>
    public bool HasClearLineOfSight(Vector3 start, Vector3 end, LayerMask obstacleLayerMask, int rayCount = 3)
    {
        if (rayCount == 1)
        {
            return !Physics.Raycast(start, end - start, Vector3.Distance(start, end), obstacleLayerMask);
        }

        // 多条射线检测，增加准确性
        Vector3 direction = end - start;
        float distance = direction.magnitude;
        Vector3 normalizedDirection = direction.normalized;

        // 主射线
        if (Physics.Raycast(start, normalizedDirection, distance, obstacleLayerMask))
            return false;

        // 额外的偏移射线
        Vector3 perpendicular = Vector3.Cross(normalizedDirection, Vector3.up).normalized * 0.2f;

        for (int i = 1; i < rayCount; i++)
        {
            float offset = (i % 2 == 0) ? i * 0.5f : -i * 0.5f;
            Vector3 offsetStart = start + perpendicular * offset;

            if (Physics.Raycast(offsetStart, normalizedDirection, distance, obstacleLayerMask))
                return false;
        }

        return true;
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

    public void ReturnUnitListToPool(List<Unit> list)
    {
        if (list != null)
        {
            list.Clear();
            if (listPool.Count < poolInitialSize * 2) // 限制池大小
            {
                listPool.Enqueue(list);
            }
        }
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

    /// <summary>
    /// 空间分区检测（用于大量单位场景）
    /// </summary>
    public List<Unit> GetUnitsInRangeWithSpatialPartition(Vector3 center, float radius, LayerMask layerMask)
    {
        // 简化的空间分区实现
        // 实际项目中可以使用更复杂的四叉树或空间哈希

        var unitList = GetPooledUnitList();

        // 计算需要检查的网格区域
        float gridSize = 10f; // 网格大小
        int minGridX = Mathf.FloorToInt((center.x - radius) / gridSize);
        int maxGridX = Mathf.CeilToInt((center.x + radius) / gridSize);
        int minGridZ = Mathf.FloorToInt((center.z - radius) / gridSize);
        int maxGridZ = Mathf.CeilToInt((center.z + radius) / gridSize);

        // 在每个网格中进行检测
        for (int gridX = minGridX; gridX <= maxGridX; gridX++)
        {
            for (int gridZ = minGridZ; gridZ <= maxGridZ; gridZ++)
            {
                Vector3 gridCenter = new Vector3(gridX * gridSize + gridSize * 0.5f, center.y,
                                                gridZ * gridSize + gridSize * 0.5f);

                // 只检测与目标范围相交的网格
                if (Vector3.Distance(gridCenter, center) <= radius + gridSize * 0.7f)
                {
                    var gridUnits = GetUnitsInRange(gridCenter, gridSize * 0.7f, layerMask);

                    foreach (var unit in gridUnits)
                    {
                        if (Vector3.Distance(unit.worldPosition, center) <= radius)
                        {
                            if (!unitList.Contains(unit))
                            {
                                unitList.Add(unit);
                            }
                        }
                    }

                    ReturnUnitListToPool(gridUnits);
                }
            }
        }

        return unitList;
    }

    void OnDrawGizmosSelected()
    {
        if (enableProfiling && Application.isPlaying)
        {
            // 在Scene视图显示性能信息
            var style = new GUIStyle();
            style.normal.textColor = Color.white;

            UnityEditor.Handles.Label(transform.position + Vector3.up * 2f,
                $"Avg Detection Time: {GetAverageDetectionTime():F4}ms\n" +
                $"Pool Hit Ratio: {GetPoolHitRatio():P1}\n" +
                $"Total Allocations: {totalAllocations}", style);
        }
    }
}
