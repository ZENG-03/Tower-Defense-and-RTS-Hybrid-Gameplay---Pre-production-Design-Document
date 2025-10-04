using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 统一攻击逻辑系统
/// 支持玩家和AI使用相同的攻击逻辑，实现统一的目标选择、伤害计算和攻击效果
/// </summary>
public class UnifiedAttackSystem : MonoBehaviour
{
    [Header("攻击系统配置")]
    public bool enableDebugMode = false;
    public float globalAttackSpeedMultiplier = 1.0f;
    public float globalDamageMultiplier = 1.0f;
    
    [Header("目标选择配置")]
    public TargetSelectionMode defaultTargetMode = TargetSelectionMode.Priority;
    public bool enableManualTargeting = true;
    public float manualTargetRange = 10f;
    
    [Header("攻击效果配置")]
    public bool enableAttackEffects = true;
    public bool enableDamageNumbers = true;
    public bool enableHitEffects = true;
    
    // 单例模式
    private static UnifiedAttackSystem _instance;
    public static UnifiedAttackSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<UnifiedAttackSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("UnifiedAttackSystem");
                    _instance = go.AddComponent<UnifiedAttackSystem>();
                }
            }
            return _instance;
        }
    }
    
    // 目标选择优先级权重
    [System.Serializable]
    public class TargetPriorityWeights
    {
        [Header("目标类型权重")]
        public float buildingWeight = 10f;
        public float heroWeight = 8f;
        public float tankWeight = 6f;
        public float infantryWeight = 4f;
        public float airUnitWeight = 5f;
        
        [Header("距离权重")]
        public float distanceWeight = 2f;
        public float maxDistance = 15f;
        
        [Header("血量权重")]
        public float lowHealthWeight = 3f;
        public float criticalHealthThreshold = 0.3f;
        
        [Header("威胁权重")]
        public float highThreatWeight = 4f;
        public float lowThreatWeight = 1f;
    }
    
    public TargetPriorityWeights priorityWeights = new TargetPriorityWeights();
    
    // 攻击数据缓存
    private Dictionary<Unit, AttackData> attackDataCache = new Dictionary<Unit, AttackData>();
    private Queue<AttackEvent> attackEventQueue = new Queue<AttackEvent>();
    
    // 事件系统
    public static System.Action<AttackEvent> OnAttackStarted;
    public static System.Action<AttackEvent> OnAttackCompleted;
    public static System.Action<Unit, Unit, float> OnDamageDealt;
    
    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }
    
    void Update()
    {
        ProcessAttackQueue();
        UpdateAttackCooldowns();
    }
    
    /// <summary>
    /// 处理攻击队列
    /// </summary>
    void ProcessAttackQueue()
    {
        while (attackEventQueue.Count > 0)
        {
            AttackEvent attackEvent = attackEventQueue.Dequeue();
            ExecuteAttack(attackEvent);
        }
    }
    
    /// <summary>
    /// 更新攻击冷却
    /// </summary>
    void UpdateAttackCooldowns()
    {
        var unitsToRemove = new List<Unit>();
        
        foreach (var kvp in attackDataCache)
        {
            Unit unit = kvp.Key;
            AttackData data = kvp.Value;
            
            if (unit == null)
            {
                unitsToRemove.Add(unit);
                continue;
            }
            
            if (data.attackCooldown > 0f)
            {
                data.attackCooldown -= Time.deltaTime * globalAttackSpeedMultiplier;
            }
            
            if (data.attackCooldown <= 0f && data.hasTarget)
            {
                // 检查目标是否仍然有效
                if (IsValidTarget(data.currentTarget, unit))
                {
                    QueueAttack(unit, data.currentTarget);
                }
                else
                {
                    // 目标失效，寻找新目标
                    Unit newTarget = FindBestTarget(unit);
                    if (newTarget != null)
                    {
                        data.currentTarget = newTarget;
                        data.hasTarget = true;
                    }
                    else
                    {
                        data.hasTarget = false;
                    }
                }
            }
        }
        
        // 清理无效单位
        foreach (var unit in unitsToRemove)
        {
            attackDataCache.Remove(unit);
        }
    }
    
    /// <summary>
    /// 为单位寻找最佳攻击目标
    /// </summary>
    public Unit FindBestTarget(Unit attacker)
    {
        if (attacker == null) return null;
        
        List<Unit> potentialTargets = GetPotentialTargets(attacker);
        if (potentialTargets.Count == 0) return null;
        
        Unit bestTarget = null;
        float bestScore = float.MinValue;
        
        foreach (var target in potentialTargets)
        {
            float score = CalculateTargetScore(attacker, target);
            if (score > bestScore)
            {
                bestScore = score;
                bestTarget = target;
            }
        }
        
        return bestTarget;
    }
    
    /// <summary>
    /// 获取潜在目标列表
    /// </summary>
    List<Unit> GetPotentialTargets(Unit attacker)
    {
        List<Unit> targets = new List<Unit>();
        
        // 使用CombatDetectionSystem获取范围内的敌人
        if (CombatDetectionSystem.Instance != null)
        {
            var enemies = CombatDetectionSystem.Instance.GetEnemiesInRange(attacker, attacker.attackRange);
            targets.AddRange(enemies);
        }
        
        // 如果没有检测到敌人，使用简单距离检测
        if (targets.Count == 0)
        {
            Collider[] colliders = Physics.OverlapSphere(attacker.transform.position, attacker.attackRange, GetEnemyLayerMask(attacker));
            foreach (var col in colliders)
            {
                Unit unit = col.GetComponent<Unit>();
                if (unit != null && IsEnemy(attacker, unit))
                {
                    targets.Add(unit);
                }
            }
        }
        
        return targets;
    }
    
    /// <summary>
    /// 计算目标评分
    /// </summary>
    float CalculateTargetScore(Unit attacker, Unit target)
    {
        if (attacker == null || target == null) return 0f;
        
        float score = 0f;
        
        // 目标类型权重
        score += GetTargetTypeWeight(target) * priorityWeights.buildingWeight;
        
        // 距离权重（距离越近分数越高）
        float distance = Vector3.Distance(attacker.transform.position, target.transform.position);
        float normalizedDistance = 1f - (distance / priorityWeights.maxDistance);
        score += normalizedDistance * priorityWeights.distanceWeight;
        
        // 血量权重（血量越低分数越高）
        float healthRatio = target.currentHealth / target.maxHealth;
        if (healthRatio <= priorityWeights.criticalHealthThreshold)
        {
            score += priorityWeights.lowHealthWeight;
        }
        
        // 威胁权重
        float threatLevel = CalculateThreatLevel(target);
        if (threatLevel > 0.7f)
        {
            score += priorityWeights.highThreatWeight;
        }
        else
        {
            score += priorityWeights.lowThreatWeight;
        }
        
        return score;
    }
    
    /// <summary>
    /// 获取目标类型权重
    /// </summary>
    float GetTargetTypeWeight(Unit target)
    {
        switch (target.unitType)
        {
            case UnitType.Building:
                return 1f;
            case UnitType.Hero:
                return 0.8f;
            case UnitType.Tank:
                return 0.6f;
            case UnitType.AirUnit:
                return 0.5f;
            case UnitType.Infantry:
                return 0.4f;
            default:
                return 0.3f;
        }
    }
    
    /// <summary>
    /// 计算威胁等级
    /// </summary>
    float CalculateThreatLevel(Unit target)
    {
        // 基于攻击力、血量、距离等因素计算威胁等级
        float attackThreat = target.attackPower / 100f;
        float healthThreat = target.currentHealth / target.maxHealth;
        float rangeThreat = target.attackRange / 10f;
        
        return (attackThreat + healthThreat + rangeThreat) / 3f;
    }
    
    /// <summary>
    /// 检查是否为敌人
    /// </summary>
    bool IsEnemy(Unit attacker, Unit target)
    {
        if (attacker == null || target == null) return false;
        
        // 检查阵营
        if (attacker.team == target.team) return false;
        
        // 检查是否可攻击
        return target.canBeAttacked;
    }
    
    /// <summary>
    /// 检查目标是否有效
    /// </summary>
    bool IsValidTarget(Unit target, Unit attacker)
    {
        if (target == null) return false;
        if (!target.gameObject.activeInHierarchy) return false;
        if (target.currentHealth <= 0) return false;
        
        float distance = Vector3.Distance(attacker.transform.position, target.transform.position);
        return distance <= attacker.attackRange;
    }
    
    /// <summary>
    /// 获取敌人层级掩码
    /// </summary>
    LayerMask GetEnemyLayerMask(Unit attacker)
    {
        // 根据攻击者阵营返回敌人层级
        // 这里需要根据实际项目设置调整
        return LayerMask.GetMask("Enemy", "Neutral");
    }
    
    /// <summary>
    /// 队列攻击事件
    /// </summary>
    void QueueAttack(Unit attacker, Unit target)
    {
        if (attacker == null || target == null) return;
        
        AttackEvent attackEvent = new AttackEvent
        {
            attacker = attacker,
            target = target,
            attackTime = Time.time,
            damage = CalculateDamage(attacker, target)
        };
        
        attackEventQueue.Enqueue(attackEvent);
        
        // 更新攻击数据
        if (!attackDataCache.ContainsKey(attacker))
        {
            attackDataCache[attacker] = new AttackData();
        }
        
        attackDataCache[attacker].attackCooldown = attacker.attackCooldown;
        attackDataCache[attacker].currentTarget = target;
        attackDataCache[attacker].hasTarget = true;
        
        OnAttackStarted?.Invoke(attackEvent);
    }
    
    /// <summary>
    /// 执行攻击
    /// </summary>
    void ExecuteAttack(AttackEvent attackEvent)
    {
        if (attackEvent.attacker == null || attackEvent.target == null) return;
        
        // 计算最终伤害
        float finalDamage = attackEvent.damage * globalDamageMultiplier;
        
        // 应用伤害
        ApplyDamage(attackEvent.target, finalDamage, attackEvent.attacker);
        
        // 播放攻击效果
        if (enableAttackEffects)
        {
            PlayAttackEffects(attackEvent);
        }
        
        // 显示伤害数字
        if (enableDamageNumbers)
        {
            ShowDamageNumber(attackEvent.target.transform.position, finalDamage);
        }
        
        OnAttackCompleted?.Invoke(attackEvent);
        OnDamageDealt?.Invoke(attackEvent.attacker, attackEvent.target, finalDamage);
        
        if (enableDebugMode)
        {
            Debug.Log($"{attackEvent.attacker.name} 攻击 {attackEvent.target.name} 造成 {finalDamage} 伤害");
        }
    }
    
    /// <summary>
    /// 计算伤害
    /// </summary>
    float CalculateDamage(Unit attacker, Unit target)
    {
        if (attacker == null || target == null) return 0f;
        
        float baseDamage = attacker.attackPower;
        
        // 应用护甲减伤
        float armorReduction = target.armor / (target.armor + 100f);
        float finalDamage = baseDamage * (1f - armorReduction);
        
        // 应用暴击
        if (Random.Range(0f, 1f) < attacker.criticalChance)
        {
            finalDamage *= attacker.criticalMultiplier;
        }
        
        return Mathf.Max(1f, finalDamage); // 最少造成1点伤害
    }
    
    /// <summary>
    /// 应用伤害
    /// </summary>
    void ApplyDamage(Unit target, float damage, Unit attacker)
    {
        if (target == null) return;
        
        target.TakeDamage(damage, attacker);
        
        // 如果目标死亡，清理相关数据
        if (target.currentHealth <= 0)
        {
            CleanupTargetReferences(target);
        }
    }
    
    /// <summary>
    /// 播放攻击效果
    /// </summary>
    void PlayAttackEffects(AttackEvent attackEvent)
    {
        // 播放攻击动画
        if (attackEvent.attacker.animator != null)
        {
            attackEvent.attacker.animator.SetTrigger("Attack");
        }
        
        // 播放攻击音效
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("attack_hit", attackEvent.target.transform.position);
        }
        
        // 播放命中特效
        if (enableHitEffects)
        {
            PlayHitEffect(attackEvent.target.transform.position);
        }
    }
    
    /// <summary>
    /// 播放命中特效
    /// </summary>
    void PlayHitEffect(Vector3 position)
    {
        // 这里可以实例化命中特效预制体
        // 例如：Instantiate(hitEffectPrefab, position, Quaternion.identity);
    }
    
    /// <summary>
    /// 显示伤害数字
    /// </summary>
    void ShowDamageNumber(Vector3 position, float damage)
    {
        // 这里可以显示伤害数字UI
        // 例如：DamageNumberManager.Instance.ShowDamage(position, damage);
    }
    
    /// <summary>
    /// 清理目标引用
    /// </summary>
    void CleanupTargetReferences(Unit deadUnit)
    {
        var keysToRemove = new List<Unit>();
        
        foreach (var kvp in attackDataCache)
        {
            if (kvp.Value.currentTarget == deadUnit)
            {
                kvp.Value.currentTarget = null;
                kvp.Value.hasTarget = false;
            }
        }
    }
    
    /// <summary>
    /// 注册单位到攻击系统
    /// </summary>
    public void RegisterUnit(Unit unit)
    {
        if (unit == null) return;
        
        if (!attackDataCache.ContainsKey(unit))
        {
            attackDataCache[unit] = new AttackData();
        }
    }
    
    /// <summary>
    /// 从攻击系统注销单位
    /// </summary>
    public void UnregisterUnit(Unit unit)
    {
        if (unit == null) return;
        
        attackDataCache.Remove(unit);
    }
    
    /// <summary>
    /// 强制攻击目标
    /// </summary>
    public void ForceAttack(Unit attacker, Unit target)
    {
        if (attacker == null || target == null) return;
        
        QueueAttack(attacker, target);
    }
    
    /// <summary>
    /// 停止攻击
    /// </summary>
    public void StopAttack(Unit attacker)
    {
        if (attacker == null) return;
        
        if (attackDataCache.ContainsKey(attacker))
        {
            attackDataCache[attacker].hasTarget = false;
            attackDataCache[attacker].currentTarget = null;
        }
    }
    
    /// <summary>
    /// 获取攻击数据
    /// </summary>
    public AttackData GetAttackData(Unit unit)
    {
        if (unit == null) return null;
        
        if (attackDataCache.ContainsKey(unit))
        {
            return attackDataCache[unit];
        }
        
        return null;
    }
}

/// <summary>
/// 目标选择模式
/// </summary>
public enum TargetSelectionMode
{
    Priority,      // 优先级选择
    Nearest,       // 最近目标
    Weakest,       // 最弱目标
    Strongest,     // 最强目标
    Manual         // 手动选择
}

/// <summary>
/// 攻击数据
/// </summary>
[System.Serializable]
public class AttackData
{
    public float attackCooldown = 0f;
    public Unit currentTarget = null;
    public bool hasTarget = false;
    public float lastAttackTime = 0f;
}

/// <summary>
/// 攻击事件
/// </summary>
[System.Serializable]
public class AttackEvent
{
    public Unit attacker;
    public Unit target;
    public float attackTime;
    public float damage;
    public Vector3 hitPosition;
}