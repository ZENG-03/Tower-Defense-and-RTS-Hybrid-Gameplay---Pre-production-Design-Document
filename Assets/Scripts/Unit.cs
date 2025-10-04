// 文件: Assets/Scripts/Unit.cs
// 说明: 游戏中单位的基类实现，包含移动/飞行/战斗/自动攻击等通用属性与行为。
// 目的: 为具体单位（如防御塔、地面兵种、空军等）提供统一的接口与公共逻辑（自动攻击、冷却、燃料管理等）。
// 注意: 该类与 CombatDetectionSystem 等系统耦合较多，注释会在关键方法处说明契约（输入/输出、边界情况）。

using UnityEngine;

[System.Obsolete("旧版 Unit 类：请迁移到 TD_RTS.Core.Unit，当前类仅作为过渡适配器保留。")]
public class Unit : MonoBehaviour
{
    // 新增：单位类型枚举（供建筑生产、AI和检测系统统一使用）
    public enum UnitType
    {
        Infantry,
        Engineer,
        Tank,
        HeavyTank,
        LightTank,
        Fighter,
        Bomber,
        Base,     // 用于基地/特殊目标在战斗优先级中识别
        Tower      // 用于防御塔在战斗优先级中识别
    }

    public string unitId;
    public string unitType; // 例如: Infantry, Fighter, Bomber
    public UnitType unitTypeEnum; // 新增：与字符串并存，逐步迁移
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
    // 新增：防空单位的实际防空能力值，用于 AI 的 anti-air 风险评估
    public float antiAirPower = 5.0f;

    // 新增：AI和自动攻击相关
    [Header("AI行为配置")]
    public bool autoAttack = true;           // 是否自动攻击
    public float detectionRadius = 0f;       // 探测半径（0表示使用攻击范围）
    private Unit currentTarget;              // 当前攻击目标

    public TD_RTS.Core.GameEntity.Owner owner; // 新增：归属方
    private TD_RTS.Core.Building producer;     // 新增：生产来源
    private Vector3 pendingTarget;             // 新增：简单目标点

    // 临时无敌（例如投放后短时间内不可被攻击）
    private bool invulnerable = false;
    private float invulnerableExpiry = 0f;

    // Adapter to new core Unit implementation
    private TD_RTS.Core.Unit coreUnit;

    void Awake()
    {
        // ensure we have a core Unit component to unify behavior
        coreUnit = GetComponent<TD_RTS.Core.Unit>();
        if (coreUnit == null)
        {
            coreUnit = gameObject.AddComponent<TD_RTS.Core.Unit>();
        }

        // If legacy fields are present, try to initialize core fields conservatively
        // Do not overwrite core runtime values if they were set in editor on the core component
        if (!string.IsNullOrEmpty(unitId) && string.IsNullOrEmpty(coreUnit.entityId))
        {
            coreUnit.entityId = unitId;
        }

        // try to map unitType string to core enum if possible
        if (!string.IsNullOrEmpty(unitType))
        {
            try
            {
                var parsed = (TD_RTS.Core.Unit.UnitType)System.Enum.Parse(typeof(TD_RTS.Core.Unit.UnitType), unitType, true);
                coreUnit.unitType = parsed;
            }
            catch { }
        }

        // sync owner if set
        try
        {
            coreUnit.owner = this.owner;
        }
        catch { }

        // sync positional data
        coreUnit.gridPosition = this.gridPosition;
        coreUnit.worldPosition = this.worldPosition;

        // sync movement/fuel flags conservatively
        coreUnit.isFlying = this.isFlying;
        coreUnit.maxFuel = this.maxFuel;
        coreUnit.fuel = this.fuel;
        coreUnit.fuelConsumptionPerTile = this.fuelConsumptionPerTile;

        // copy combat-relevant basic values if core hasn't been explicitly set
        if (coreUnit.attack == 0f && this.attack != 0f)
        {
            coreUnit.attack = this.attack;
        }
        coreUnit.attackRange = this.attackRange;

        // call existing Start logic in this component after core sync
    }

    void Start()
    {
        // invoke legacy Start behavior (existing code)

        // original registration to CombatDetectionSystem moved here remains unchanged
        // preserve original flow but avoid double-registering by checking core
        try
        {
            if (TD_RTS.Core.CombatDetectionSystem.Instance != null)
            {
                // The core Unit will register itself; keep legacy registration as a fallback
                TD_RTS.Core.CombatDetectionSystem.Instance.RegisterUnit(this);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Legacy Unit Start registration warning: {e.Message}");
        }

        // fire legacy created event if needed
        try
        {
            TD_RTS.Core.CombatDetectionSystem.OnUnitCreated?.Invoke(this);
        }
        catch { }
    }

    void Update()
    {
        // 简单冷却计时
        if (currentCooldown > 0) currentCooldown -= Time.deltaTime;

        // 更新 invulnerable 状态
        if (invulnerable && Time.time >= invulnerableExpiry)
        {
            invulnerable = false;
        }

        // 同步 worldPosition（如果单位使用 Transform 移动）
        worldPosition = transform.position;

        // 自动攻击逻辑（当启用且冷却完成时）
        if (autoAttack && currentCooldown <= 0)
        {
            UpdateAutoAttack();
        }
    }

    /// <summary>
    /// 自动攻击更新逻辑
    /// 说明: 维护 currentTarget 的有效性，寻找并尝试攻击最佳目标
    /// 注意: 该方法依赖 CombatDetectionSystem 提供的敌人列表和攻击许可判断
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
            // 攻击成功后，若目标已死亡则清除引用
            if (currentTarget.GetComponent<HealthComponent>()?.currentHealth <= 0)
            {
                currentTarget = null;
            }
        }
    }

    /// <summary>
    /// 寻找最佳攻击目标
    /// 返回: 最佳目标或 null
    /// 说明: 调用 CombatDetectionSystem 获取附近敌人并使用其目标选择策略
    /// </summary>
    private Unit FindBestTarget()
    {
        if (CombatDetectionSystem.Instance == null) return null;

        var enemiesInRange = CombatDetectionSystem.Instance.GetEnemiesInRange(this);
        return CombatDetectionSystem.Instance.GetBestTarget(this, enemiesInRange);
    }

    /// <summary>
    /// 检查目标是否仍然有效
    /// 返回: true 表示目标可继续攻击
    /// 注意: 会检查激活状态、生命值以及 CombatDetectionSystem 的 CanAttackTarget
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
    /// 返回: true 表示可攻击目标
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
            Debug.LogWarning($"CanAttack 出错（单位 {unitId}）：{e.Message}。使用回退检测方法。");
            return CanAttackFallback(target);
        }
    }

    /// <summary>
    /// 降级方案：基础攻击检查（当主系统不可用时）
    /// 返回: true 表示通过基础检查
    /// 注意: 该方法仅做简化的运行时保护
        Scout,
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
    /// 返回: 两个单位间的世界坐标距离
    /// </summary>
    public float DistanceTo(Unit other)
    {
        if (other == null)
        {
            Debug.LogWarning($"DistanceTo 被空目标调用，来源单位: {unitId}");
            return float.MaxValue;
        }

        try
        {
            return Vector3.Distance(this.worldPosition, other.worldPosition);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"计算距离时出错（{unitId} 与 {other?.unitId}）：{e.Message}");
            return float.MaxValue;
        }
    }

    /// <summary>
    /// 新增：尝试发动攻击（会设置冷却并返回是否成功）
    /// 说明: 子类应覆盖 TryAttack 来实现具体攻击方式；这里提供默认实现/保护。
    /// </summary>
    public bool TryAttack(Unit target)
    {
        try
        {
            // 默认行为：检查是否可以攻击并直接造成伤害（子类应该覆盖以实现更多逻辑）
            if (!CanAttack(target)) return false;

            var hc = target.GetComponent<HealthComponent>();
            if (hc != null)
            {
                hc.TakeDamage(attack);
            }

            currentCooldown = attackCooldown;
            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"TryAttack 异常（单位 {unitId}）：{ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 设置单位临时无敌（短时间内不会受到伤害）
    /// </summary>
    public void SetInvulnerable(float duration)
    {
        if (duration <= 0f) return;
        invulnerable = true;
        invulnerableExpiry = Time.time + duration;
    }

    // 移动到目标格子
    public void MoveTo(Vector2Int target)
    {
        gridPosition = target;
        // 可扩展：移动动画和寻路
    }
    // 攻击目标
    public void Attack(Unit target)
    {
        if (Vector3.Distance(worldPosition, target.worldPosition) <= attackRange)
        {
            target.TakeDamage(attack);
        }
    }

    // 新增：运输/占领能力判断属性，供 AI/决策逻辑使用
    public bool CanAirDrop
    {
        get
        {
            // 简单规则：如果是飞行单位并且有足够燃料，则可执行空投
            if (!isFlying) return false;
            return fuel > Mathf.Max(1f, fuelConsumptionPerTile * 2);
        }
    }

    public bool CanGroundAssault
    {
        get
        {
            // 简单规则：如果允许降落（canLand）并且不是纯空中单位
            return canLand && !isFlying;
        }
    }

    // 受到伤害
    public void TakeDamage(float damage)
    {
        // 保护性检查：若单位处于临时无敌则忽略伤害
        if (invulnerable) return;

        // 优先委派给 HealthComponent（若存在）
        var hc = GetComponent<HealthComponent>();
        if (hc != null)
        {
            hc.TakeDamage(damage);
            return;
        }

        // 若无 HealthComponent，采用简化处理：销毁或记录
        // 这里选择在伤害大于0时直接销毁（保底），并记录日志
        if (damage > 0f)
        {
            Debug.LogWarning($"Unit {unitId} 接收到伤害但无 HealthComponent，直接销毁（{damage}）。");
            Destroy(gameObject);
        }
    }

    // 同步字符串类型到枚举（兼容旧数据）
    private void SyncStringToEnum()
    {
        if (string.IsNullOrEmpty(unitType)) return;
        try
        {
            unitTypeEnum = (UnitType)System.Enum.Parse(typeof(UnitType), unitType, true);
        }
        catch { }
    }
}
