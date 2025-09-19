using UnityEngine;

public class Unit : MonoBehaviour
{
    public string unitId;
    public string unitType; // e.g., Infantry, Fighter, Bomber
    public string teamId = "Player"; // 新增：阵营标识

    // 位置（格子与世界）
    public Vector2Int gridPosition;
    public Vector3 worldPosition;

    // 移动/属性
    public float speed = 1.0f; // 地面移动速度

    // 飞行相关
    public bool isFlying = false;            // 是否为空中单位
    public float flySpeedMultiplier = 1.0f;  // 飞行速度倍率
    public float maxFuel = 100f;             // 最大燃料
    public float fuel = 100f;                // 当前燃料
    public float fuelConsumptionPerTile = 1f;// 每格燃料消耗
    public int altitudeLayer = 0;            // 0 = 地面/低空, 1 = 低空, 2 = 高空
    public bool canLand = false;             // 是否允许在 noLanding 区域降落/占领

    // 战斗/防空相关
    public float attack = 10f;
    public float attackRange = 3f;          // 支持小数（格子为单位）
    public float attackCooldown = 1.0f;
    public float currentCooldown = 0f;

    // 是否能攻击空中单位（例如防空车/防空塔）
    public bool canAttackAir = false;
    // 飞行单位受到防空额外伤害乘数（越高越脆弱）
    public float antiAirVulnerability = 1.0f;

    // 新增：AI和自动攻击相关
    [Header("AI行为配置")]
    public bool autoAttack = true;           // 是否自动攻击
    public float detectionRadius = 0f;       // 探测半径（0表示使用攻击范围）
    private Unit currentTarget;              // 当前攻击目标

    void Start()
    {
        try
        {
            // 注册到战斗检测系统
            if (CombatDetectionSystem.Instance != null)
            {
                CombatDetectionSystem.Instance.RegisterUnit(this);
            }
            else
            {
                Debug.LogWarning($"CombatDetectionSystem not found when initializing unit {unitId}. Combat detection may not work properly.");
            }

            // 触发单位创建事件
            CombatDetectionSystem.OnUnitCreated?.Invoke(this);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error initializing unit {unitId}: {e.Message}");
        }
    }

    void Update()
    {
        // 简单冷却计时
        if (currentCooldown > 0) currentCooldown -= Time.deltaTime;

        // 同步 worldPosition（如果单位使用 Transform 移动）
        worldPosition = transform.position;

        // 自动攻击逻辑
        if (autoAttack && currentCooldown <= 0)
        {
            UpdateAutoAttack();
        }
    }

    /// <summary>
    /// 自动攻击更新逻辑
    /// </summary>
    private void UpdateAutoAttack()
    {
        // 检查当前目标是否仍然有效
        if (currentTarget != null && !IsValidTarget(currentTarget))
        {
            currentTarget = null;
        }

        // 如果没有目标，寻找新目标
        if (currentTarget == null)
        {
            currentTarget = FindBestTarget();
        }

        // 尝试攻击当前目标
        if (currentTarget != null && TryAttack(currentTarget))
        {
            // 攻击成功，目标可能被摧毁，清除引用
            if (currentTarget.GetComponent<HealthComponent>()?.currentHealth <= 0)
            {
                currentTarget = null;
            }
        }
    }

    /// <summary>
    /// 寻找最佳攻击目标
    /// </summary>
    private Unit FindBestTarget()
    {
        if (CombatDetectionSystem.Instance == null) return null;

        var enemiesInRange = CombatDetectionSystem.Instance.GetEnemiesInRange(this);
        return CombatDetectionSystem.Instance.GetBestTarget(this, enemiesInRange);
    }

    /// <summary>
    /// 检查目标是否仍然有效
    /// </summary>
    private bool IsValidTarget(Unit target)
    {
        if (target == null || !target.gameObject.activeInHierarchy) return false;

        var healthComp = target.GetComponent<HealthComponent>();
        if (healthComp != null && healthComp.currentHealth <= 0) return false;

        return CombatDetectionSystem.Instance?.CanAttackTarget(this, target) ?? false;
    }

    public bool HasFuelForTiles(int tiles)
    {
        if (!isFlying) return true;
        return fuel >= tiles * fuelConsumptionPerTile;
    }

    public void ConsumeFuelForTiles(int tiles)
    {
        if (!isFlying) return;
        fuel = Mathf.Max(0f, fuel - tiles * fuelConsumptionPerTile);
    }

    public void Refuel(float amount)
    {
        fuel = Mathf.Min(maxFuel, fuel + amount);
    }

    public bool IsAirUnit()
    {
        return isFlying || altitudeLayer > 0;
    }

    /// <summary>
    /// 更新：使用统一检测系统的攻击检查（增加异常处理）
    /// </summary>
    public bool CanAttack(Unit target)
    {
        try
        {
            if (CombatDetectionSystem.Instance != null)
            {
                return CombatDetectionSystem.Instance.CanAttackTarget(this, target);
            }
            else
            {
                // 降级方案：使用基础检查
                return CanAttackFallback(target);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Error in CanAttack for unit {unitId}: {e.Message}. Using fallback method.");
            return CanAttackFallback(target);
        }
    }

    /// <summary>
    /// 降级方案：基础攻击检查（当主系统不可用时）
    /// </summary>
    private bool CanAttackFallback(Unit target)
    {
        if (currentCooldown > 0) return false;
        if (target == null) return false;
        if (target.IsAirUnit() && !this.canAttackAir) return false;

        float distance = DistanceTo(target);
        return distance <= attackRange;
    }

    /// <summary>
    /// 安全的距离计算（添加空值检查）
    /// </summary>
    public float DistanceTo(Unit other)
    {
        if (other == null)
        {
            Debug.LogWarning($"DistanceTo called with null target from unit {unitId}");
            return float.MaxValue;
        }

        try
        {
            return Vector3.Distance(this.worldPosition, other.worldPosition);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Error calculating distance between {unitId} and {other.unitId}: {e.Message}");
            return float.MaxValue;
        }
    }

    /// <summary>
    /// 新增：尝试发动攻击（会设置冷却并返回是否成功）
    /// </summary>
    public bool TryAttack(Unit target)
    {
        try
        {
            if (!CanAttack(target)) return false;

            // 发动攻击逻辑
            float damage = this.attack;
            if (target.IsAirUnit()) damage *= this.antiAirVulnerability;

            ApplyDamageToTarget(target, damage);

            currentCooldown = attackCooldown;

            // 触发攻击事件
            OnAttackExecuted(target, damage);

            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error in TryAttack for unit {unitId} attacking {target?.unitId}: {e.Message}");
            return false;
        }
    }

    private void ApplyDamageToTarget(Unit target, float damage)
    {
        if (target == null)
        {
            Debug.LogWarning($"ApplyDamageToTarget called with null target from unit {unitId}");
            return;
        }

        try
        {
            var healthComp = target.GetComponent<HealthComponent>();
            if (healthComp != null)
            {
                healthComp.TakeDamage(damage);
            }
            else
            {
                Debug.LogWarning($"Target {target.unitId} has no HealthComponent to apply damage. Creating temporary component.");
                // 降级方案：创建临时HealthComponent
                var tempHealth = target.gameObject.AddComponent<HealthComponent>();
                tempHealth.maxHealth = 100f;
                tempHealth.TakeDamage(damage);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error applying damage to {target.unitId}: {e.Message}");
        }
    }

    /// <summary>
    /// 安全的目标查找（带超时保护）
    /// </summary>
    private Unit FindBestTarget()
    {
        try
        {
            if (CombatDetectionSystem.Instance == null)
            {
                Debug.LogWarning($"CombatDetectionSystem not available for unit {unitId}. Using fallback target finding.");
                return FindTargetFallback();
            }

            var enemiesInRange = CombatDetectionSystem.Instance.GetEnemiesInRange(this);
            return CombatDetectionSystem.Instance.GetBestTarget(this, enemiesInRange);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Error finding best target for unit {unitId}: {e.Message}. Using fallback method.");
            return FindTargetFallback();
        }
    }

    /// <summary>
    /// 降级方案：简单的目标查找
    /// </summary>
    private Unit FindTargetFallback()
    {
        try
        {
            var allUnits = FindObjectsOfType<Unit>();
            Unit closestEnemy = null;
            float closestDistance = float.MaxValue;

            foreach (var unit in allUnits)
            {
                if (unit != null && unit.teamId != this.teamId)
                {
                    float distance = DistanceTo(unit);
                    if (distance <= attackRange && distance < closestDistance)
                    {
                        closestDistance = distance;
                        closestEnemy = unit;
                    }
                }
            }

            return closestEnemy;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error in fallback target finding for unit {unitId}: {e.Message}");
            return null;
        }
    }

    void OnDestroy()
    {
        try
        {
            // 触发单位销毁事件
            CombatDetectionSystem.OnUnitDestroyed?.Invoke(this);

            // 清理检测系统中的缓存
            if (CombatDetectionSystem.Instance != null)
            {
                CombatDetectionSystem.Instance.ClearCacheForUnit(this);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error during unit {unitId} destruction: {e.Message}");
        }
    }

    void OnDrawGizmosSelected()
    {
        // 绘制攻击范围
        if (attackRange > 0)
        {
            Gizmos.color = Color.red;
            float worldRange = attackRange * (CombatDetectionSystem.Instance?.gridCellSize ?? 1f);
            Gizmos.DrawWireSphere(worldPosition, worldRange);
        }

        // 绘制到当前目标的连线
        if (currentTarget != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(worldPosition, currentTarget.worldPosition);
        }
    }
}
