using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 统一的攻击检测系统，支持世界坐标、遮挡检测和性能优化
/// 增强版：智能缓存失效、事件驱动更新、更高效的分帧策略
/// </summary>
public class CombatDetectionSystem : MonoBehaviour
{
    [Header("攻击检测配置")]
    public bool enableLineOfSightCheck = true; // 是否启用视线遮挡检测
    public LayerMask obstacleLayerMask = -1;   // 遮挡物层级（默认检测所有层）
    public LayerMask unitLayerMask = -1;       // 单位层级
    public float gridCellSize = 1.0f;          // 格子对应的世界单位大小

    [Header("性能优化配置")]
    public int maxDetectionPerFrame = 15;      // 每帧最大检测数量（增加）
    public float detectionUpdateInterval = 0.08f; // 检测更新间隔（秒，更频繁）
    public bool useSmartCaching = true;        // 启用智能缓存
    public float cacheValidDuration = 0.5f;    // 缓存有效期（秒）
    [Tooltip("每帧在空间哈希上更新的单位数量（用于维护单位位置索引）。设置为0将禁用增量更新，改为完全由 Register/RefreshAll 控制索引更新）")]
    public int spatialHashUpdatesPerFrame = 50;

    [Header("调试信息")]
    public bool showDebugInfo = false;
    public int currentCacheSize = 0;
    public int detectionThisFrame = 0;
    public float averageDetectionTime = 0f;

    // 增强的缓存系统
    private Dictionary<Unit, CachedDetectionData> enhancedCache = new Dictionary<Unit, CachedDetectionData>();
    private Queue<Unit> detectionQueue = new Queue<Unit>();
    private HashSet<Unit> activeUnits = new HashSet<Unit>();

    // 性能监控
    private float lastDetectionUpdate = 0f;
    private float totalDetectionTime = 0f;
    private int totalDetections = 0;

    // 事件系统
    public static System.Action<Unit> OnUnitCreated;
    public static System.Action<Unit> OnUnitDestroyed;
    public static System.Action OnMapChanged;

    private static CombatDetectionSystem _instance;
    public static CombatDetectionSystem Instance
    {
        get
        {
            if (_instance == null)
                _instance = FindObjectOfType<CombatDetectionSystem>();
            return _instance;
        }
    }

    [Header("外部配置")]
    public CombatSystemConfig combatConfig; // 可在 Inspector 中引用全局战斗配置

    void OnValidate()
    {
        // 若外部配置存在，则从中同步部分参数（编辑器友好）
        if (combatConfig != null)
        {
            gridCellSize = combatConfig.gridCellSize;
            maxDetectionPerFrame = combatConfig.maxDetectionPerFrame;
            detectionUpdateInterval = combatConfig.detectionUpdateInterval;
            cacheValidDuration = combatConfig.cacheValidDuration;
        }
    }

    private struct CachedDetectionData
    {
        public List<Unit> targets;
        public float cacheTime;
        public Vector3 lastPosition;
        public bool isValid;

        public bool IsExpired(float currentTime, float validDuration)
        {
            return currentTime - cacheTime > validDuration;
        }
    }

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            SetupEventListeners();
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }

        // 自动尝试加载默认配置：优先查找已创建的 ScriptableObject，若不存在则尝试读取 Assets/Configs/DefaultCombatSystemConfig.json
        if (combatConfig == null)
        {
            // 尝试 Resources（若有人把 asset 放到 Resources）
            var cfgRes = Resources.Load<CombatSystemConfig>("DefaultCombatSystemConfig");
            if (cfgRes != null)
            {
                combatConfig = cfgRes;
            }
            else
            {
                // 尝试读取 JSON 文件（编辑器或运行时均可读取 dataPath 下的文件）
                try
                {
                    string jsonPath = System.IO.Path.Combine(Application.dataPath, "Configs/DefaultCombatSystemConfig.json");
                    if (System.IO.File.Exists(jsonPath))
                    {
                        string json = System.IO.File.ReadAllText(jsonPath);
                        var data = JsonUtility.FromJson<DefaultCombatConfigData>(json);
                        if (data != null)
                        {
                            // 创建临时 ScriptableObject 实例以承载值（不会保存到磁盘）
                            combatConfig = ScriptableObject.CreateInstance<CombatSystemConfig>();
                            combatConfig.gridCellSize = data.gridCellSize;
                            combatConfig.antiAirEvalRadius = data.antiAirEvalRadius;
                            combatConfig.antiAirMaxRawRisk = data.antiAirMaxRawRisk;
                            combatConfig.maxDetectionPerFrame = data.maxDetectionPerFrame;
                            combatConfig.detectionUpdateInterval = data.detectionUpdateInterval;
                            combatConfig.cacheValidDuration = data.cacheValidDuration;
                        }
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("加载默认战斗配置 JSON 失败: " + e.Message);
                }
            }
        }
    }

    // 小数据结构：用于解析 JSON 回退数据（备用配置解析结构）
    [System.Serializable]
    private class DefaultCombatConfigData
    {
        public float gridCellSize = 1f;
        public int antiAirEvalRadius = 6;
        public float antiAirMaxRawRisk = 100f;
        public int maxDetectionPerFrame = 15;
        public float detectionUpdateInterval = 0.08f;
        public float cacheValidDuration = 0.5f;
    }

    private void SetupEventListeners()
    {
        OnUnitCreated += HandleUnitCreated;
        OnUnitDestroyed += HandleUnitDestroyed;
        OnMapChanged += HandleMapChanged;
    }

    void Update()
    {
        detectionThisFrame = 0;
        float frameStartTime = Time.realtimeSinceStartup;

        // 智能分帧更新检测
        if (Time.time - lastDetectionUpdate >= detectionUpdateInterval)
        {
            UpdateDetectionCacheSmart();
            lastDetectionUpdate = Time.time;
        }

        // 增量更新空间哈希索引中单位位置（限制每帧更新数量以降低开销）
        if (spatialHashUpdatesPerFrame > 0 && activeUnits.Count > 0)
        {
            var list = new List<Unit>(activeUnits);
            int toUpdate = Mathf.Min(spatialHashUpdatesPerFrame, list.Count);
            // 随机或循环更新 - 使用轮询索引
            for (int i = 0; i < toUpdate; i++)
            {
                int idx = (spatialHashUpdateCursor + i) % list.Count;
                UpdateUnitSpatialHashIfMoved(list[idx]);
            }
            spatialHashUpdateCursor = (spatialHashUpdateCursor + toUpdate) % Mathf.Max(1, list.Count);
        }

        // 更新调试信息
        if (showDebugInfo)
        {
            currentCacheSize = enhancedCache.Count;
            float frameTime = Time.realtimeSinceStartup - frameStartTime;
            UpdatePerformanceStats(frameTime);
        }
    }

    // 用于轮询的游标
    private int spatialHashUpdateCursor = 0;

    /// <summary>
    /// 智能缓存更新：优先处理移动的单位和即将过期的缓存
    /// </summary>
    private void UpdateDetectionCacheSmart()
    {
        var unitsToProcess = new List<Unit>();
        var unitsToRemove = new List<Unit>();

        // 收集需要处理的单位
        foreach (var kvp in enhancedCache)
        {
            Unit unit = kvp.Key;
            var cacheData = kvp.Value;

            if (unit == null || !unit.gameObject.activeInHierarchy)
            {
                unitsToRemove.Add(unit);
                continue;
            }

            // 检查是否需要更新
            if (ShouldUpdateCache(unit, cacheData))
            {
                unitsToProcess.Add(unit);
            }
        }

        // 清理无效单位
        foreach (var unit in unitsToRemove)
        {
            enhancedCache.Remove(unit);
            activeUnits.Remove(unit);
        }

        // 按优先级排序（移动中的单位优先）
        unitsToProcess.Sort((a, b) =>
        {
            bool aMoving = IsUnitMoving(a);
            bool bMoving = IsUnitMoving(b);

            if (aMoving && !bMoving) return -1;
            if (!aMoving && bMoving) return 1;
            return 0;
        });

        // 分帧处理
        int processed = 0;
        foreach (var unit in unitsToProcess)
        {
            if (processed >= maxDetectionPerFrame) break;

            RefreshCacheForUnit(unit);
            processed++;
        }

        detectionThisFrame = processed;
    }

    private bool ShouldUpdateCache(Unit unit, CachedDetectionData cacheData)
    {
        // 缓存过期
        if (cacheData.IsExpired(Time.time, cacheValidDuration))
            return true;

        // 单位移动了显著距离
        float movementThreshold = 0.5f;
        if (Vector3.Distance(unit.worldPosition, cacheData.lastPosition) > movementThreshold)
            return true;

        // 缓存标记为无效
        if (!cacheData.isValid)
            return true;

        return false;
    }

    private bool IsUnitMoving(Unit unit)
    {
        if (!enhancedCache.ContainsKey(unit)) return false;

        var cacheData = enhancedCache[unit];
        float movement = Vector3.Distance(unit.worldPosition, cacheData.lastPosition);
        return movement > 0.1f; // 移动阈值
    }

    /// <summary>
    /// 检查单位是否能攻击目标（包含距离、视线、能力检查）
    /// </summary>
    public bool CanAttackTarget(Unit attacker, Unit target)
    {
        if (attacker == null || target == null) return false;
        if (attacker.currentCooldown > 0) return false;

        // 空中/地面攻击能力限制
        if (target.IsAirUnit() && !attacker.canAttackAir) return false;

        // 距离检查（使用平方距离优化性能）
        float attackRangeInWorld = attacker.attackRange * gridCellSize;
        float sqrDistance = (attacker.worldPosition - target.worldPosition).sqrMagnitude;
        float sqrAttackRange = attackRangeInWorld * attackRangeInWorld;

        if (sqrDistance > sqrAttackRange) return false;

        // 视线遮挡检查（可选）
        if (enableLineOfSightCheck && !HasLineOfSight(attacker, target))
            return false;

        return true;
    }

    /// <summary>
    /// 获取单位攻击范围内的所有敌人（增强缓存版本）
    /// </summary>
    public List<Unit> GetEnemiesInRange(Unit attacker)
    {
        if (attacker == null) return new List<Unit>();

        // 注册单位（如果还没注册）
        RegisterUnit(attacker);

        // 检查缓存
        if (enhancedCache.ContainsKey(attacker))
        {
            var cacheData = enhancedCache[attacker];
            if (!ShouldUpdateCache(attacker, cacheData))
            {
                return new List<Unit>(cacheData.targets);
            }
        }

        // 更新缓存
        RefreshCacheForUnit(attacker);

        return enhancedCache.ContainsKey(attacker) ?
               new List<Unit>(enhancedCache[attacker].targets) :
               new List<Unit>();
    }

    private void RefreshCacheForUnit(Unit unit)
    {
        float startTime = Time.realtimeSinceStartup;

        List<Unit> enemiesInRange = new List<Unit>();
        float attackRangeInWorld = unit.attackRange * gridCellSize;

        // 使用 Physics.OverlapSphere 快速筛选候选目标
        Collider[] colliders = Physics.OverlapSphere(
            unit.worldPosition,
            attackRangeInWorld,
            unitLayerMask
        );

        foreach (var collider in colliders)
        {
            Unit target = collider.GetComponent<Unit>();
            if (target != null && IsEnemyUnit(unit, target))
            {
                if (CanAttackTarget(unit, target))
                {
                    enemiesInRange.Add(target);
                }
            }
        }

        // 更新缓存
        enhancedCache[unit] = new CachedDetectionData
        {
            targets = enemiesInRange,
            cacheTime = Time.time,
            lastPosition = unit.worldPosition,
            isValid = true
        };

        // 性能统计
        float detectionTime = Time.realtimeSinceStartup - startTime;
        UpdateDetectionStats(detectionTime);
    }

    /// <summary>
    /// 视线检查：是否有遮挡物阻挡攻击
    /// </summary>
    private bool HasLineOfSight(Unit attacker, Unit target)
    {
        Vector3 direction = target.worldPosition - attacker.worldPosition;
        float distance = direction.magnitude;

        // 飞行单位攻击地面单位时，考虑高度差
        Vector3 attackerPos = attacker.worldPosition;
        Vector3 targetPos = target.worldPosition;

        if (attacker.IsAirUnit() && !target.IsAirUnit())
        {
            attackerPos.y += 2f; // 飞行单位高度偏移
        }

        // 射线检测
        RaycastHit hit;
        if (Physics.Raycast(attackerPos, direction.normalized, out hit, distance, obstacleLayerMask))
        {
            // 检查射线是否击中目标本身或其他阻挡物
            Unit hitUnit = hit.collider.GetComponent<Unit>();
            if (hitUnit == target)
            {
                return true; // 击中目标，视线通畅
            }
            else
            {
                return false; // 击中其他物体，视线被阻挡
            }
        }

        return true; // 没有击中任何东西，视线通畅
    }

    /// <summary>
    /// 判断是否为敌方单位
    /// </summary>
    private bool IsEnemyUnit(Unit attacker, Unit target)
    {
        return attacker.teamId != target.teamId;
    }

    /// <summary>
    /// 获取最佳攻击目标（基于优先级和距离）
    /// </summary>
    public Unit GetBestTarget(Unit attacker, List<Unit> candidates)
    {
        if (candidates == null || candidates.Count == 0) return null;

        Unit bestTarget = null;
        float bestScore = float.MinValue;

        foreach (var candidate in candidates)
        {
            float score = CalculateTargetPriority(attacker, candidate);
            if (score > bestScore)
            {
                bestScore = score;
                bestTarget = candidate;
            }
        }

        return bestTarget;
    }

    /// <summary>
    /// 计算目标优先级分数
    /// </summary>
    private float CalculateTargetPriority(Unit attacker, Unit target)
    {
        float score = 0f;

        // 距离因子（越近越优先）
        float distance = Vector3.Distance(attacker.worldPosition, target.worldPosition);
        float maxRange = attacker.attackRange * gridCellSize;
        float distanceFactor = 1f - (distance / maxRange);
        score += distanceFactor * 50f;

        // 血量因子（血量越少越优先）
        var targetHealth = target.GetComponent<HealthComponent>();
        if (targetHealth != null)
        {
            float healthRatio = targetHealth.currentHealth / targetHealth.maxHealth;
            score += (1f - healthRatio) * 30f;
        }

        // 单位类型优先级
        score += GetUnitTypePriority(target) * 20f;

        return score;
    }

    /// <summary>
    /// 获取单位类型优先级
    /// </summary>
    private float GetUnitTypePriority(Unit unit)
    {
        switch (unit.unitType)
        {
            case "Base": return 10f;           // 基地最高优先级
            case "Tower": return 8f;           // 防御塔高优先级
            case "HeavyTank": return 6f;       // 重型单位
            case "LightTank": return 4f;       // 轻型单位
            case "Infantry": return 2f;        // 步兵
            default: return 1f;
        }
    }

    // 事件处理方法
    private void HandleUnitCreated(Unit unit)
    {
        RegisterUnit(unit);
    }

    private void HandleUnitDestroyed(Unit unit)
    {
        UnregisterUnit(unit);
    }

    private void HandleMapChanged()
    {
        // 地图改变时清空所有缓存
        foreach (var unit in activeUnits)
        {
            if (enhancedCache.ContainsKey(unit))
            {
                var cacheData = enhancedCache[unit];
                cacheData.isValid = false;
                enhancedCache[unit] = cacheData;
            }
        }
    }

    /// <summary>
    /// 注册单位到检测系统
    /// </summary>
    public void RegisterUnit(Unit unit)
    {
        if (unit != null && !activeUnits.Contains(unit))
        {
            activeUnits.Add(unit);
            AddUnitToSpatialHash(unit); // 同时添加到空间哈希
        }
    }

    /// <summary>
    /// 从检测系统注销单位
    /// </summary>
    public void UnregisterUnit(Unit unit)
    {
        if (unit != null)
        {
            activeUnits.Remove(unit);
            if (enhancedCache.ContainsKey(unit))
            {
                enhancedCache.Remove(unit);
            }
            RemoveUnitFromSpatialHash(unit); // 同时从空间哈希移除
        }
    }

    /// <summary>
    /// 清理指定单位的缓存
    /// </summary>
    public void ClearCacheForUnit(Unit unit)
    {
        UnregisterUnit(unit);
    }

    /// <summary>
    /// 强制刷新所有单位
    /// </summary>
    public void RefreshAllUnits()
    {
        var allUnits = FindObjectsOfType<Unit>();
        activeUnits.Clear();
        enhancedCache.Clear();
        spatialBuckets.Clear();
        unitToBucketKey.Clear();

        foreach (var unit in allUnits)
        {
            RegisterUnit(unit);
        }
    }

    /// <summary>
    /// 获取指定世界位置半径内的单位列表（优先使用物理查询，若无 collider 将回退为按距离扫描所有 Unit）
    /// </summary>
    public List<Unit> GetUnitsInRadius(Vector3 center, float radius, string excludeTeamId = null)
    {
        var res = new List<Unit>();

        // 尝试使用物理查询以获得更高性能（需要单位具有 Collider 且在 unitLayerMask 上）
        Collider[] colliders = Physics.OverlapSphere(center, radius, unitLayerMask);
        if (colliders != null && colliders.Length > 0)
        {
            foreach (var col in colliders)
            {
                var u = col.GetComponent<Unit>();
                if (u == null) continue;
                if (!string.IsNullOrEmpty(excludeTeamId) && u.teamId == excludeTeamId) continue;
                res.Add(u);
            }
            return res;
        }

        // 物理查询未命中（可能场景未添加 Collider），先尝试使用空间哈希索引，再回退到遍历所有 Unit
        if (spatialBuckets != null && spatialBuckets.Count > 0)
        {
            return QuerySpatialHash(center, radius, excludeTeamId);
        }

        Unit[] all = GameObject.FindObjectsOfType<Unit>();
        float sqr = radius * radius;
        foreach (var u in all)
        {
            if (u == null) continue;
            if (!string.IsNullOrEmpty(excludeTeamId) && u.teamId == excludeTeamId) continue;
            if ((u.worldPosition - center).sqrMagnitude <= sqr)
                res.Add(u);
        }

        return res;
    }

    /// <summary>
    /// 便利重载：以 tile 坐标和网格尺寸为输入
    /// </summary>
    public List<Unit> GetUnitsInRadius(Vector2Int centerTile, int radiusInTiles)
    {
        return GetUnitsInRadius(centerTile, radiusInTiles, null);
    }

    /// <summary>
    /// 重载：以 tile 坐标和网格尺寸为输入，支持排除指定阵营
    /// </summary>
    public List<Unit> GetUnitsInRadius(Vector2Int centerTile, int radiusInTiles, string excludeTeamId)
    {
        float cellSize = gridCellSize;
        Vector3 centerWorld = new Vector3(centerTile.x * cellSize, 0f, centerTile.y * cellSize);
        float radiusWorld = radiusInTiles * cellSize;
        return GetUnitsInRadius(centerWorld, radiusWorld, excludeTeamId);
    }

    // 性能统计方法
    private void UpdateDetectionStats(float detectionTime)
    {
        totalDetectionTime += detectionTime;
        totalDetections++;
        averageDetectionTime = totalDetectionTime / totalDetections;
    }

    private void UpdatePerformanceStats(float frameTime)
    {
        // 更新性能统计信息（可在Inspector中查看）
    }

    // 空间哈希索引（性能优化）
    private Dictionary<long, List<Unit>> spatialBuckets = new Dictionary<long, List<Unit>>();
    private Dictionary<Unit, long> unitToBucketKey = new Dictionary<Unit, long>();

    private long GetBucketKeyForPosition(Vector3 pos)
    {
        float cellSize = Mathf.Max(0.0001f, gridCellSize);
        int bx = Mathf.FloorToInt(pos.x / cellSize);
        int by = Mathf.FloorToInt(pos.z / cellSize);
        return ((long)bx << 32) | (uint)by;
    }

    private void AddUnitToSpatialHash(Unit u)
    {
        if (u == null) return;
        long key = GetBucketKeyForPosition(u.worldPosition);
        if (!spatialBuckets.TryGetValue(key, out var list))
        {
            list = new List<Unit>();
            spatialBuckets[key] = list;
        }
        if (!list.Contains(u)) list.Add(u);
        unitToBucketKey[u] = key;
    }

    private void RemoveUnitFromSpatialHash(Unit u)
    {
        if (u == null) return;
        if (unitToBucketKey.TryGetValue(u, out var key))
        {
            if (spatialBuckets.TryGetValue(key, out var list))
            {
                list.Remove(u);
                if (list.Count == 0) spatialBuckets.Remove(key);
            }
            unitToBucketKey.Remove(u);
        }
    }

    private void UpdateUnitSpatialHashIfMoved(Unit u)
    {
        if (u == null) return;
        long newKey = GetBucketKeyForPosition(u.worldPosition);
        if (unitToBucketKey.TryGetValue(u, out var oldKey))
        {
            if (oldKey != newKey)
            {
                // 移动桶
                if (spatialBuckets.TryGetValue(oldKey, out var oldList))
                {
                    oldList.Remove(u);
                    if (oldList.Count == 0) spatialBuckets.Remove(oldKey);
                }
                if (!spatialBuckets.TryGetValue(newKey, out var newList))
                {
                    newList = new List<Unit>();
                    spatialBuckets[newKey] = newList;
                }
                newList.Add(u);
                unitToBucketKey[u] = newKey;
            }
        }
        else
        {
            AddUnitToSpatialHash(u);
        }
    }

    private List<Unit> QuerySpatialHash(Vector3 center, float radius, string excludeTeamId)
    {
        var res = new List<Unit>();
        float cellSize = Mathf.Max(0.0001f, gridCellSize);
        int minX = Mathf.FloorToInt((center.x - radius) / cellSize);
        int maxX = Mathf.FloorToInt((center.x + radius) / cellSize);
        int minY = Mathf.FloorToInt((center.z - radius) / cellSize);
        int maxY = Mathf.FloorToInt((center.z + radius) / cellSize);
        float rSqr = radius * radius;
        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                long key = ((long)x << 32) | (uint)y;
                if (spatialBuckets.TryGetValue(key, out var list))
                {
                    foreach (var u in list)
                    {
                        if (u == null) continue;
                        if (!string.IsNullOrEmpty(excludeTeamId) && u.teamId == excludeTeamId) continue;
                        if ((u.worldPosition - center).sqrMagnitude <= rSqr)
                            res.Add(u);
                    }
                }
            }
        }
        return res;
    }

    /// <summary>
    /// 调试绘制攻击范围和视线
    /// </summary>
    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;

        // 绘制所有单位的攻击范围
        foreach (var unit in activeUnits)
        {
            if (unit != null && unit.attackRange > 0)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(unit.worldPosition, unit.attackRange * gridCellSize);

                // 绘制缓存状态
                if (enhancedCache.ContainsKey(unit))
                {
                    var cacheData = enhancedCache[unit];
                    Gizmos.color = cacheData.isValid ? Color.green : Color.yellow;
                    Gizmos.DrawWireCube(unit.worldPosition + Vector3.up * 0.5f, Vector3.one * 0.2f);
                }
            }
        }
    }

    void OnDestroy()
    {
        // 清理事件监听
        OnUnitCreated -= HandleUnitCreated;
        OnUnitDestroyed -= HandleUnitDestroyed;
        OnMapChanged -= HandleMapChanged;
    }
}
