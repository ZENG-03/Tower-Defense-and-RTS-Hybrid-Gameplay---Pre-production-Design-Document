// 文件: Assets/Scripts/AdvancedLineOfSight.cs
// 说明: 增强的视线（LOS）检测组件，支持高度层、遮蔽类型、穿透与多射线检测，用于命中判断与掩体判定。
// 注意: 使用物理射线检测，性能敏感处请限制采样频率或在需要时调用；详见类内方法注释。

using UnityEngine;

/// <summary>
/// 增强的视线检测系统，支持高度层、遮蔽类型、穿透规则
/// </summary>
[System.Serializable]
public class AdvancedLineOfSightConfig
{
    [Header("基础配置")]
    public bool enableLOS = true;                    // 启用视线检测
    public LayerMask obstacleLayerMask = -1;         // 障碍物层级
    public float raycastPrecision = 0.1f;           // 射线精度

    [Header("高度层配置")]
    public bool enableHeightLayers = true;          // 启用高度层
    public float groundHeight = 0f;                 // 地面高度
    public float lowAirHeight = 3f;                 // 低空高度
    public float highAirHeight = 6f;                // 高空高度

    [Header("遮蔽类型")]
    public CoverType defaultCoverType = CoverType.Complete;
    public float partialCoverDamageReduction = 0.3f; // 部分掩体伤害减免
    public float partialCoverHitChanceReduction = 0.2f; // 部分掩体命中率减少

    [Header("穿透规则")]
    public bool enablePenetration = true;           // 启用穿透
    public float laserPenetrationPower = 2f;       // 激光穿透力
    public float bulletPenetrationPower = 1f;      // 子弹穿透力
    public float missilePenetrationPower = 3f;     // 导弹穿透力

    public enum CoverType
    {
        None,       // 无遮挡
        Partial,    // 部分遮挡
        Complete    // 完全遮挡
    }
}

public class AdvancedLineOfSight : MonoBehaviour
{
    [Header("视线检测配置")]
    public AdvancedLineOfSightConfig config = new AdvancedLineOfSightConfig();

    [Header("调试配置")]
    public bool showDebugRays = false;
    public Color clearSightColor = Color.green;
    public Color blockedSightColor = Color.red;
    public Color partialCoverColor = Color.yellow;

    private static AdvancedLineOfSight _instance;
    public static AdvancedLineOfSight Instance
    {
        get
        {
            if (_instance == null)
                _instance = FindObjectOfType<AdvancedLineOfSight>();
            return _instance;
        }
    }

    void Awake()
    {
        if (_instance == null)
            _instance = this;
        else if (_instance != this)
            Destroy(gameObject);
    }

    /// <summary>
    /// 高级视线检测主接口
    /// </summary>
    public LOSResult CheckLineOfSight(Unit attacker, Unit target)
    {
        if (!config.enableLOS)
            return new LOSResult { hasLineOfSight = true, coverType = AdvancedLineOfSightConfig.CoverType.None };

        Vector3 attackerPos = GetAdjustedPosition(attacker);
        Vector3 targetPos = GetAdjustedPosition(target);

        return PerformAdvancedLOSCheck(attackerPos, targetPos, attacker, target);
    }

    /// <summary>
    /// 根据单位类型和高度层调整位置
    /// </summary>
    private Vector3 GetAdjustedPosition(Unit unit)
    {
        Vector3 position = unit.worldPosition;

        if (config.enableHeightLayers)
        {
            switch (unit.altitudeLayer)
            {
                case 0: // 地面
                    position.y = config.groundHeight;
                    if (unit.isFlying) position.y += 1f; // 低空飞行
                    break;
                case 1: // 低空
                    position.y = config.lowAirHeight;
                    break;
                case 2: // 高空
                    position.y = config.highAirHeight;
                    break;
            }
        }

        return position;
    }

    /// <summary>
    /// 执行高级视线检测
    /// </summary>
    private LOSResult PerformAdvancedLOSCheck(Vector3 start, Vector3 end, Unit attacker, Unit target)
    {
        Vector3 direction = end - start;
        float distance = direction.magnitude;
        Vector3 normalizedDirection = direction.normalized;

        var result = new LOSResult();

        // 多射线检测以提高准确性
        int rayCount = GetRayCount(attacker, target);
        int blockedRays = 0;
        int partiallyBlockedRays = 0;

        for (int i = 0; i < rayCount; i++)
        {
            Vector3 rayStart = GetRayStartPosition(start, normalizedDirection, i, rayCount);
            Vector3 rayEnd = GetRayEndPosition(end, normalizedDirection, i, rayCount);

            var rayResult = CheckSingleRay(rayStart, rayEnd, attacker, target);

            switch (rayResult.coverType)
            {
                case AdvancedLineOfSightConfig.CoverType.Complete:
                    blockedRays++;
                    break;
                case AdvancedLineOfSightConfig.CoverType.Partial:
                    partiallyBlockedRays++;
                    break;
            }

            // 调试射线
            if (showDebugRays)
            {
                Color rayColor = rayResult.coverType == AdvancedLineOfSightConfig.CoverType.None ?
                               clearSightColor :
                               (rayResult.coverType == AdvancedLineOfSightConfig.CoverType.Partial ?
                                partialCoverColor : blockedSightColor);
                Debug.DrawRay(rayStart, (rayEnd - rayStart), rayColor, 0.1f);
            }
        }

        // 分析整体结果
        result = AnalyzeLOSResults(rayCount, blockedRays, partiallyBlockedRays);

        return result;
    }

    /// <summary>
    /// 单条射线检测
    /// </summary>
    private LOSResult CheckSingleRay(Vector3 start, Vector3 end, Unit attacker, Unit target)
    {
        Vector3 direction = end - start;
        float distance = direction.magnitude;

        RaycastHit[] hits = Physics.RaycastAll(start, direction.normalized, distance, config.obstacleLayerMask);

        if (hits.Length == 0)
        {
            return new LOSResult
            {
                hasLineOfSight = true,
                coverType = AdvancedLineOfSightConfig.CoverType.None
            };
        }

        // 按距离排序命中点
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        float remainingPenetrationPower = GetPenetrationPower(attacker);

        foreach (var hit in hits)
        {
            // 检查是否击中目标本身
            Unit hitUnit = hit.collider.GetComponent<Unit>();
            if (hitUnit == target)
            {
                return new LOSResult
                {
                    hasLineOfSight = true,
                    coverType = AdvancedLineOfSightConfig.CoverType.None
                };
            }

            // 检查障碍物类型和厚度
            var obstacle = hit.collider.GetComponent<Obstacle>();
            if (obstacle != null)
            {
                float penetrationRequired = obstacle.GetPenetrationResistance();

                if (remainingPenetrationPower >= penetrationRequired)
                {
                    remainingPenetrationPower -= penetrationRequired;
                    continue; // 穿透成功，继续检测
                }
                else if (remainingPenetrationPower > 0)
                {
                    return new LOSResult
                    {
                        hasLineOfSight = false,
                        coverType = AdvancedLineOfSightConfig.CoverType.Partial,
                        hitPoint = hit.point,
                        obstacle = obstacle
                    };
                }
                else
                {
                    return new LOSResult
                    {
                        hasLineOfSight = false,
                        coverType = AdvancedLineOfSightConfig.CoverType.Complete,
                        hitPoint = hit.point,
                        obstacle = obstacle
                    };
                }
            }
            else
            {
                // 未知障碍物，默认完全阻挡
                return new LOSResult
                {
                    hasLineOfSight = false,
                    coverType = AdvancedLineOfSightConfig.CoverType.Complete,
                    hitPoint = hit.point
                };
            }
        }

        return new LOSResult
        {
            hasLineOfSight = true,
            coverType = AdvancedLineOfSightConfig.CoverType.None
        };
    }

    /// <summary>
    /// 获取穿透力
    /// </summary>
    private float GetPenetrationPower(Unit attacker)
    {
        if (!config.enablePenetration)
            return 0f;

        // 根据单位类型和武器类型确定穿透力
        var tower = attacker.GetComponent<DefenseTower>();
        if (tower != null)
        {
            switch (tower.towerType)
            {
                case DefenseTower.TowerType.Laser:
                    return config.laserPenetrationPower;
                case DefenseTower.TowerType.Missile:
                    return config.missilePenetrationPower;
                default:
                    return config.bulletPenetrationPower;
            }
        }

        return config.bulletPenetrationPower;
    }

    /// <summary>
    /// 获取射线数量
    /// </summary>
    private int GetRayCount(Unit attacker, Unit target)
    {
        float distance = Vector3.Distance(attacker.worldPosition, target.worldPosition);

        // 距离越远，使用更多射线提高准确性
        if (distance > 10f) return 5;
        if (distance > 5f) return 3;
        return 1;
    }

    /// <summary>
    /// 获取射线起始位置（添加随机偏移）
    /// </summary>
    private Vector3 GetRayStartPosition(Vector3 baseStart, Vector3 direction, int rayIndex, int totalRays)
    {
        if (totalRays == 1) return baseStart;

        Vector3 perpendicular = Vector3.Cross(direction, Vector3.up).normalized;
        float offset = (rayIndex - totalRays * 0.5f + 0.5f) * config.raycastPrecision;

        return baseStart + perpendicular * offset;
    }

    /// <summary>
    /// 获取射线结束位置
    /// </summary>
    private Vector3 GetRayEndPosition(Vector3 baseEnd, Vector3 direction, int rayIndex, int totalRays)
    {
        if (totalRays == 1) return baseEnd;

        Vector3 perpendicular = Vector3.Cross(direction, Vector3.up).normalized;
        float offset = (rayIndex - totalRays * 0.5f + 0.5f) * config.raycastPrecision;

        return baseEnd + perpendicular * offset;
    }

    /// <summary>
    /// 分析多条射线的总体结果
    /// </summary>
    private LOSResult AnalyzeLOSResults(int totalRays, int blockedRays, int partiallyBlockedRays)
    {
        float blockedRatio = (float)blockedRays / totalRays;
        float partialRatio = (float)partiallyBlockedRays / totalRays;

        if (blockedRatio >= 0.8f) // 80%以上被阻挡
        {
            return new LOSResult
            {
                hasLineOfSight = false,
                coverType = AdvancedLineOfSightConfig.CoverType.Complete
            };
        }
        else if (blockedRatio + partialRatio >= 0.5f) // 50%以上有遮挡
        {
            return new LOSResult
            {
                hasLineOfSight = false,
                coverType = AdvancedLineOfSightConfig.CoverType.Partial
            };
        }
        else
        {
            return new LOSResult
            {
                hasLineOfSight = true,
                coverType = AdvancedLineOfSightConfig.CoverType.None
            };
        }
    }

    /// <summary>
    /// 应用掩体效果到攻击
    /// </summary>
    public AttackModifier ApplyCoverEffects(LOSResult losResult, float baseDamage, float baseHitChance)
    {
        var modifier = new AttackModifier
        {
            damage = baseDamage,
            hitChance = baseHitChance
        };

        switch (losResult.coverType)
        {
            case AdvancedLineOfSightConfig.CoverType.Partial:
                modifier.damage *= (1f - config.partialCoverDamageReduction);
                modifier.hitChance *= (1f - config.partialCoverHitChanceReduction);
                break;
            case AdvancedLineOfSightConfig.CoverType.Complete:
                modifier.damage = 0f;
                modifier.hitChance = 0f;
                break;
        }

        return modifier;
    }
}

/// <summary>
/// 视线检测结果
/// </summary>
[System.Serializable]
public struct LOSResult
{
    public bool hasLineOfSight;
    public AdvancedLineOfSightConfig.CoverType coverType;
    public Vector3 hitPoint;
    public Obstacle obstacle;
}

/// <summary>
/// 攻击修正器
/// </summary>
[System.Serializable]
public struct AttackModifier
{
    public float damage;
    public float hitChance;
}

/// <summary>
/// 障碍物组件
/// </summary>
public class Obstacle : MonoBehaviour
{
    [Header("障碍物属性")]
    public float penetrationResistance = 1f;    // 穿透阻力
    public ObstacleType type = ObstacleType.Wall;

    public enum ObstacleType
    {
        Wall,       // 墙体
        Tree,       // 树木
        Rock,       // 岩石
        Building,   // 建筑
        Vehicle     // 载具
    }

    public float GetPenetrationResistance()
    {
        return penetrationResistance;
    }
}
