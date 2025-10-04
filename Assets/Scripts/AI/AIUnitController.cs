using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// AI单位控制器
/// 管理AI单位的移动、攻击和战术执行
/// </summary>
public class AIUnitController : MonoBehaviour
{
    [Header("AI单位配置")]
    public bool enableDebugMode = false;
    public bool enableUnitAI = true;
    public float unitDecisionInterval = 1f; // 单位决策间隔（秒）
    
    [Header("单位行为配置")]
    public float attackRange = 5f;
    public float retreatHealthThreshold = 0.3f;
    public float regroupDistance = 3f;
    public float formationSpacing = 2f;
    
    [Header("战术配置")]
    public float flankingDistance = 8f;
    public float ambushDistance = 6f;
    public float siegeDistance = 4f;
    
    // 单例模式
    private static AIUnitController _instance;
    public static AIUnitController Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<AIUnitController>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("AIUnitController");
                    _instance = go.AddComponent<AIUnitController>();
                }
            }
            return _instance;
        }
    }
    
    // AI单位数据
    private List<Unit> aiUnits = new List<Unit>();
    private List<UnitGroup> unitGroups = new List<UnitGroup>();
    private float lastUnitDecision = 0f;
    
    // 单位统计
    private UnitStatistics unitStats = new UnitStatistics();
    
    // 事件系统
    public static System.Action<Unit, UnitCommand> OnAIUnitCommand;
    public static System.Action<UnitGroup, FormationType> OnUnitGroupFormation;
    public static System.Action<Unit, Vector3> OnAIUnitMovement;
    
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
        if (!enableUnitAI) return;
        
        if (Time.time - lastUnitDecision >= unitDecisionInterval)
        {
            MakeUnitDecisions();
            lastUnitDecision = Time.time;
        }
    }
    
    /// <summary>
    /// 执行防御策略
    /// </summary>
    public void ExecuteDefensiveStrategy()
    {
        if (enableDebugMode)
        {
            Debug.Log("AI单位执行防御策略");
        }
        
        // 集结单位到防御位置
        GatherUnitsForDefense();
        
        // 建立防御阵型
        FormDefensiveFormation();
        
        // 执行防御战术
        ExecuteDefensiveTactics();
    }
    
    /// <summary>
    /// 执行攻击策略
    /// </summary>
    public void ExecuteAggressiveStrategy()
    {
        if (enableDebugMode)
        {
            Debug.Log("AI单位执行攻击策略");
        }
        
        // 集结攻击单位
        GatherUnitsForAttack();
        
        // 建立攻击阵型
        FormAttackFormation();
        
        // 执行攻击战术
        ExecuteAttackTactics();
    }
    
    /// <summary>
    /// 执行扩张策略
    /// </summary>
    public void ExecuteExpansionStrategy()
    {
        if (enableDebugMode)
        {
            Debug.Log("AI单位执行扩张策略");
        }
        
        // 派遣单位占领中立建筑
        DispatchUnitsForCapture();
        
        // 建立扩张阵型
        FormExpansionFormation();
        
        // 执行扩张战术
        ExecuteExpansionTactics();
    }
    
    /// <summary>
    /// 执行紧急策略
    /// </summary>
    public void ExecuteEmergencyStrategy()
    {
        if (enableDebugMode)
        {
            Debug.Log("AI单位执行紧急策略");
        }
        
        // 紧急集结到基地
        EmergencyGatherToBase();
        
        // 建立紧急防御
        FormEmergencyDefense();
        
        // 执行紧急战术
        ExecuteEmergencyTactics();
    }
    
    /// <summary>
    /// 制定单位决策
    /// </summary>
    void MakeUnitDecisions()
    {
        // 更新单位统计
        UpdateUnitStatistics();
        
        // 检查单位状态
        CheckUnitStatus();
        
        // 根据当前状态制定单位计划
        var currentState = UnifiedAIController.Instance?.GetCurrentState() ?? AIBehaviorState.Defensive;
        
        switch (currentState)
        {
            case AIBehaviorState.Defensive:
                ExecuteDefensiveStrategy();
                break;
                
            case AIBehaviorState.Aggressive:
                ExecuteAggressiveStrategy();
                break;
                
            case AIBehaviorState.Expansion:
                ExecuteExpansionStrategy();
                break;
                
            case AIBehaviorState.Emergency:
                ExecuteEmergencyStrategy();
                break;
        }
    }
    
    /// <summary>
    /// 集结单位进行防御
    /// </summary>
    void GatherUnitsForDefense()
    {
        // 寻找防御位置
        Vector3 defensePosition = FindDefensePosition();
        
        // 集结所有单位到防御位置
        foreach (var unit in aiUnits)
        {
            if (unit != null && unit.currentHealth > unit.maxHealth * retreatHealthThreshold)
            {
                MoveUnitToPosition(unit, defensePosition);
            }
        }
    }
    
    /// <summary>
    /// 建立防御阵型
    /// </summary>
    void FormDefensiveFormation()
    {
        // 创建防御单位组
        var defensiveUnits = GetDefensiveUnits();
        
        if (defensiveUnits.Count > 0)
        {
            UnitGroup defenseGroup = new UnitGroup
            {
                units = defensiveUnits,
                formation = FormationType.Defensive,
                centerPosition = FindDefensePosition(),
                priority = 8f
            };
            
            unitGroups.Add(defenseGroup);
            
            // 排列防御阵型
            ArrangeDefensiveFormation(defenseGroup);
        }
    }
    
    /// <summary>
    /// 执行防御战术
    /// </summary>
    void ExecuteDefensiveTactics()
    {
        // 寻找攻击目标
        var targets = FindAttackTargets();
        
        // 分配攻击任务
        AssignAttackTargets(targets);
        
        // 执行防御射击
        ExecuteDefensiveShooting();
    }
    
    /// <summary>
    /// 集结单位进行攻击
    /// </summary>
    void GatherUnitsForAttack()
    {
        // 寻找攻击目标
        Vector3 attackTarget = FindAttackTarget();
        
        if (attackTarget != Vector3.zero)
        {
            // 集结所有单位到攻击位置
            foreach (var unit in aiUnits)
            {
                if (unit != null && unit.currentHealth > unit.maxHealth * retreatHealthThreshold)
                {
                    MoveUnitToPosition(unit, attackTarget);
                }
            }
        }
    }
    
    /// <summary>
    /// 建立攻击阵型
    /// </summary>
    void FormAttackFormation()
    {
        // 创建攻击单位组
        var attackUnits = GetAttackUnits();
        
        if (attackUnits.Count > 0)
        {
            UnitGroup attackGroup = new UnitGroup
            {
                units = attackUnits,
                formation = FormationType.Attack,
                centerPosition = FindAttackTarget(),
                priority = 9f
            };
            
            unitGroups.Add(attackGroup);
            
            // 排列攻击阵型
            ArrangeAttackFormation(attackGroup);
        }
    }
    
    /// <summary>
    /// 执行攻击战术
    /// </summary>
    void ExecuteAttackTactics()
    {
        // 执行正面攻击
        ExecuteFrontalAttack();
        
        // 执行侧翼攻击
        ExecuteFlankingAttack();
        
        // 执行围攻
        ExecuteSiegeAttack();
    }
    
    /// <summary>
    /// 派遣单位占领
    /// </summary>
    void DispatchUnitsForCapture()
    {
        // 寻找中立建筑
        var neutralBuildings = FindNeutralBuildings();
        
        foreach (var building in neutralBuildings)
        {
            if (ShouldCaptureBuilding(building))
            {
                // 派遣单位占领
                DispatchUnitsToCapture(building);
            }
        }
    }
    
    /// <summary>
    /// 建立扩张阵型
    /// </summary>
    void FormExpansionFormation()
    {
        // 创建扩张单位组
        var expansionUnits = GetExpansionUnits();
        
        if (expansionUnits.Count > 0)
        {
            UnitGroup expansionGroup = new UnitGroup
            {
                units = expansionUnits,
                formation = FormationType.Expansion,
                centerPosition = FindExpansionTarget(),
                priority = 7f
            };
            
            unitGroups.Add(expansionGroup);
            
            // 排列扩张阵型
            ArrangeExpansionFormation(expansionGroup);
        }
    }
    
    /// <summary>
    /// 执行扩张战术
    /// </summary>
    void ExecuteExpansionTactics()
    {
        // 执行占领战术
        ExecuteCaptureTactics();
        
        // 执行保护战术
        ExecuteProtectionTactics();
        
        // 执行侦察战术
        ExecuteScoutingTactics();
    }
    
    /// <summary>
    /// 紧急集结到基地
    /// </summary>
    void EmergencyGatherToBase()
    {
        // 寻找基地位置
        Vector3 basePosition = FindBasePosition();
        
        if (basePosition != Vector3.zero)
        {
            // 紧急集结所有单位到基地
            foreach (var unit in aiUnits)
            {
                if (unit != null)
                {
                    MoveUnitToPosition(unit, basePosition);
                }
            }
        }
    }
    
    /// <summary>
    /// 建立紧急防御
    /// </summary>
    void FormEmergencyDefense()
    {
        // 创建紧急防御单位组
        var emergencyUnits = GetEmergencyUnits();
        
        if (emergencyUnits.Count > 0)
        {
            UnitGroup emergencyGroup = new UnitGroup
            {
                units = emergencyUnits,
                formation = FormationType.Emergency,
                centerPosition = FindBasePosition(),
                priority = 10f
            };
            
            unitGroups.Add(emergencyGroup);
            
            // 排列紧急防御阵型
            ArrangeEmergencyFormation(emergencyGroup);
        }
    }
    
    /// <summary>
    /// 执行紧急战术
    /// </summary>
    void ExecuteEmergencyTactics()
    {
        // 执行紧急防御
        ExecuteEmergencyDefense();
        
        // 执行撤退战术
        ExecuteRetreatTactics();
        
        // 执行最后一搏
        ExecuteLastStand();
    }
    
    /// <summary>
    /// 移动单位到位置
    /// </summary>
    void MoveUnitToPosition(Unit unit, Vector3 position)
    {
        if (unit == null) return;
        
        // 发送移动命令
        UnitCommand command = new UnitCommand
        {
            type = UnitCommandType.Move,
            targetPosition = position,
            priority = 5f
        };
        
        ExecuteUnitCommand(unit, command);
        
        if (enableDebugMode)
        {
            Debug.Log($"AI单位 {unit.name} 移动到位置 {position}");
        }
    }
    
    /// <summary>
    /// 攻击目标
    /// </summary>
    void AttackTarget(Unit unit, Unit target)
    {
        if (unit == null || target == null) return;
        
        // 发送攻击命令
        UnitCommand command = new UnitCommand
        {
            type = UnitCommandType.Attack,
            targetUnit = target,
            priority = 8f
        };
        
        ExecuteUnitCommand(unit, command);
        
        if (enableDebugMode)
        {
            Debug.Log($"AI单位 {unit.name} 攻击目标 {target.name}");
        }
    }
    
    /// <summary>
    /// 执行单位命令
    /// </summary>
    void ExecuteUnitCommand(Unit unit, UnitCommand command)
    {
        if (unit == null) return;
        
        // 这里需要根据实际的单位控制系统实现
        // 例如：unit.ExecuteCommand(command);
        
        OnAIUnitCommand?.Invoke(unit, command);
    }
    
    /// <summary>
    /// 排列防御阵型
    /// </summary>
    void ArrangeDefensiveFormation(UnitGroup group)
    {
        if (group.units.Count == 0) return;
        
        Vector3 center = group.centerPosition;
        int unitCount = group.units.Count;
        
        // 排列成防御阵型
        for (int i = 0; i < unitCount; i++)
        {
            Unit unit = group.units[i];
            if (unit == null) continue;
            
            // 计算阵型位置
            Vector3 formationPosition = CalculateFormationPosition(center, i, unitCount, FormationType.Defensive);
            
            // 移动单位到阵型位置
            MoveUnitToPosition(unit, formationPosition);
        }
        
        OnUnitGroupFormation?.Invoke(group, FormationType.Defensive);
    }
    
    /// <summary>
    /// 排列攻击阵型
    /// </summary>
    void ArrangeAttackFormation(UnitGroup group)
    {
        if (group.units.Count == 0) return;
        
        Vector3 center = group.centerPosition;
        int unitCount = group.units.Count;
        
        // 排列成攻击阵型
        for (int i = 0; i < unitCount; i++)
        {
            Unit unit = group.units[i];
            if (unit == null) continue;
            
            // 计算阵型位置
            Vector3 formationPosition = CalculateFormationPosition(center, i, unitCount, FormationType.Attack);
            
            // 移动单位到阵型位置
            MoveUnitToPosition(unit, formationPosition);
        }
        
        OnUnitGroupFormation?.Invoke(group, FormationType.Attack);
    }
    
    /// <summary>
    /// 排列扩张阵型
    /// </summary>
    void ArrangeExpansionFormation(UnitGroup group)
    {
        if (group.units.Count == 0) return;
        
        Vector3 center = group.centerPosition;
        int unitCount = group.units.Count;
        
        // 排列成扩张阵型
        for (int i = 0; i < unitCount; i++)
        {
            Unit unit = group.units[i];
            if (unit == null) continue;
            
            // 计算阵型位置
            Vector3 formationPosition = CalculateFormationPosition(center, i, unitCount, FormationType.Expansion);
            
            // 移动单位到阵型位置
            MoveUnitToPosition(unit, formationPosition);
        }
        
        OnUnitGroupFormation?.Invoke(group, FormationType.Expansion);
    }
    
    /// <summary>
    /// 排列紧急阵型
    /// </summary>
    void ArrangeEmergencyFormation(UnitGroup group)
    {
        if (group.units.Count == 0) return;
        
        Vector3 center = group.centerPosition;
        int unitCount = group.units.Count;
        
        // 排列成紧急阵型
        for (int i = 0; i < unitCount; i++)
        {
            Unit unit = group.units[i];
            if (unit == null) continue;
            
            // 计算阵型位置
            Vector3 formationPosition = CalculateFormationPosition(center, i, unitCount, FormationType.Emergency);
            
            // 移动单位到阵型位置
            MoveUnitToPosition(unit, formationPosition);
        }
        
        OnUnitGroupFormation?.Invoke(group, FormationType.Emergency);
    }
    
    /// <summary>
    /// 计算阵型位置
    /// </summary>
    Vector3 CalculateFormationPosition(Vector3 center, int index, int totalCount, FormationType formation)
    {
        Vector3 position = center;
        
        switch (formation)
        {
            case FormationType.Defensive:
                // 防御阵型：围绕中心排列
                float angle = (360f / totalCount) * index;
                float radius = formationSpacing * (totalCount / 4f);
                position = center + new Vector3(
                    Mathf.Cos(angle * Mathf.Deg2Rad) * radius,
                    0f,
                    Mathf.Sin(angle * Mathf.Deg2Rad) * radius
                );
                break;
                
            case FormationType.Attack:
                // 攻击阵型：直线排列
                int row = index / 3;
                int col = index % 3;
                position = center + new Vector3(
                    (col - 1) * formationSpacing,
                    0f,
                    row * formationSpacing
                );
                break;
                
            case FormationType.Expansion:
                // 扩张阵型：分散排列
                float expansionAngle = (360f / totalCount) * index;
                float expansionRadius = formationSpacing * 2f;
                position = center + new Vector3(
                    Mathf.Cos(expansionAngle * Mathf.Deg2Rad) * expansionRadius,
                    0f,
                    Mathf.Sin(expansionAngle * Mathf.Deg2Rad) * expansionRadius
                );
                break;
                
            case FormationType.Emergency:
                // 紧急阵型：紧密排列
                float emergencyAngle = (360f / totalCount) * index;
                float emergencyRadius = formationSpacing * 0.5f;
                position = center + new Vector3(
                    Mathf.Cos(emergencyAngle * Mathf.Deg2Rad) * emergencyRadius,
                    0f,
                    Mathf.Sin(emergencyAngle * Mathf.Deg2Rad) * emergencyRadius
                );
                break;
        }
        
        return position;
    }
    
    /// <summary>
    /// 寻找防御位置
    /// </summary>
    Vector3 FindDefensePosition()
    {
        // 在基地附近寻找防御位置
        Vector3 basePosition = FindBasePosition();
        if (basePosition == Vector3.zero) return Vector3.zero;
        
        // 返回基地位置作为防御位置
        return basePosition;
    }
    
    /// <summary>
    /// 寻找攻击目标
    /// </summary>
    Vector3 FindAttackTarget()
    {
        // 寻找敌方基地
        Vector3 enemyBasePosition = FindEnemyBasePosition();
        if (enemyBasePosition != Vector3.zero)
        {
            return enemyBasePosition;
        }
        
        // 寻找敌方单位
        var enemyUnits = FindEnemyUnits();
        if (enemyUnits.Count > 0)
        {
            return enemyUnits[0].transform.position;
        }
        
        return Vector3.zero;
    }
    
    /// <summary>
    /// 寻找攻击目标列表
    /// </summary>
    List<Unit> FindAttackTargets()
    {
        // 寻找敌方单位
        return FindEnemyUnits();
    }
    
    /// <summary>
    /// 分配攻击目标
    /// </summary>
    void AssignAttackTargets(List<Unit> targets)
    {
        if (targets.Count == 0) return;
        
        // 为每个AI单位分配攻击目标
        for (int i = 0; i < aiUnits.Count; i++)
        {
            Unit unit = aiUnits[i];
            if (unit == null) continue;
            
            // 选择目标
            Unit target = targets[i % targets.Count];
            if (target != null)
            {
                AttackTarget(unit, target);
            }
        }
    }
    
    /// <summary>
    /// 执行防御射击
    /// </summary>
    void ExecuteDefensiveShooting()
    {
        // 寻找攻击范围内的敌人
        var enemiesInRange = FindEnemiesInRange();
        
        // 分配射击任务
        foreach (var enemy in enemiesInRange)
        {
            Unit closestUnit = FindClosestUnitToTarget(enemy);
            if (closestUnit != null)
            {
                AttackTarget(closestUnit, enemy);
            }
        }
    }
    
    /// <summary>
    /// 执行正面攻击
    /// </summary>
    void ExecuteFrontalAttack()
    {
        // 正面攻击敌方目标
        var targets = FindAttackTargets();
        if (targets.Count > 0)
        {
            Unit primaryTarget = targets[0];
            var attackUnits = GetAttackUnits();
            
            foreach (var unit in attackUnits)
            {
                AttackTarget(unit, primaryTarget);
            }
        }
    }
    
    /// <summary>
    /// 执行侧翼攻击
    /// </summary>
    void ExecuteFlankingAttack()
    {
        // 派遣部分单位进行侧翼攻击
        var flankingUnits = GetFlankingUnits();
        var targets = FindAttackTargets();
        
        if (targets.Count > 0 && flankingUnits.Count > 0)
        {
            Unit target = targets[0];
            Vector3 flankingPosition = CalculateFlankingPosition(target.transform.position);
            
            foreach (var unit in flankingUnits)
            {
                MoveUnitToPosition(unit, flankingPosition);
            }
        }
    }
    
    /// <summary>
    /// 执行围攻
    /// </summary>
    void ExecuteSiegeAttack()
    {
        // 围攻敌方建筑
        var siegeTargets = FindSiegeTargets();
        if (siegeTargets.Count > 0)
        {
            Building target = siegeTargets[0];
            var siegeUnits = GetSiegeUnits();
            
            foreach (var unit in siegeUnits)
            {
                Vector3 siegePosition = CalculateSiegePosition(target.transform.position);
                MoveUnitToPosition(unit, siegePosition);
            }
        }
    }
    
    /// <summary>
    /// 派遣单位占领
    /// </summary>
    void DispatchUnitsToCapture(Building building)
    {
        // 派遣单位占领建筑
        var captureUnits = GetCaptureUnits();
        
        foreach (var unit in captureUnits)
        {
            MoveUnitToPosition(unit, building.transform.position);
        }
    }
    
    /// <summary>
    /// 执行占领战术
    /// </summary>
    void ExecuteCaptureTactics()
    {
        // 占领中立建筑
        var neutralBuildings = FindNeutralBuildings();
        
        foreach (var building in neutralBuildings)
        {
            if (ShouldCaptureBuilding(building))
            {
                DispatchUnitsToCapture(building);
            }
        }
    }
    
    /// <summary>
    /// 执行保护战术
    /// </summary>
    void ExecuteProtectionTactics()
    {
        // 保护已占领的建筑
        var protectedBuildings = FindProtectedBuildings();
        
        foreach (var building in protectedBuildings)
        {
            var protectionUnits = GetProtectionUnits();
            
            foreach (var unit in protectionUnits)
            {
                Vector3 protectionPosition = CalculateProtectionPosition(building.transform.position);
                MoveUnitToPosition(unit, protectionPosition);
            }
        }
    }
    
    /// <summary>
    /// 执行侦察战术
    /// </summary>
    void ExecuteScoutingTactics()
    {
        // 派遣侦察单位
        var scoutUnits = GetScoutUnits();
        
        foreach (var unit in scoutUnits)
        {
            Vector3 scoutPosition = FindScoutPosition();
            MoveUnitToPosition(unit, scoutPosition);
        }
    }
    
    /// <summary>
    /// 执行紧急防御
    /// </summary>
    void ExecuteEmergencyDefense()
    {
        // 紧急防御基地
        Vector3 basePosition = FindBasePosition();
        var emergencyUnits = GetEmergencyUnits();
        
        foreach (var unit in emergencyUnits)
        {
            MoveUnitToPosition(unit, basePosition);
        }
    }
    
    /// <summary>
    /// 执行撤退战术
    /// </summary>
    void ExecuteRetreatTactics()
    {
        // 撤退受伤单位
        var injuredUnits = GetInjuredUnits();
        
        foreach (var unit in injuredUnits)
        {
            Vector3 retreatPosition = FindRetreatPosition();
            MoveUnitToPosition(unit, retreatPosition);
        }
    }
    
    /// <summary>
    /// 执行最后一搏
    /// </summary>
    void ExecuteLastStand()
    {
        // 所有单位攻击最近的目标
        var targets = FindAttackTargets();
        if (targets.Count > 0)
        {
            Unit target = targets[0];
            
            foreach (var unit in aiUnits)
            {
                if (unit != null)
                {
                    AttackTarget(unit, target);
                }
            }
        }
    }
    
    /// <summary>
    /// 更新单位统计
    /// </summary>
    void UpdateUnitStatistics()
    {
        unitStats.totalUnits = aiUnits.Count;
        unitStats.activeUnits = aiUnits.Count(u => u != null && u.currentHealth > 0);
        unitStats.injuredUnits = aiUnits.Count(u => u != null && u.currentHealth < u.maxHealth * 0.5f);
        unitStats.unitGroups = unitGroups.Count;
    }
    
    /// <summary>
    /// 检查单位状态
    /// </summary>
    void CheckUnitStatus()
    {
        // 移除无效单位
        aiUnits.RemoveAll(u => u == null);
        
        // 检查单位健康状态
        foreach (var unit in aiUnits)
        {
            if (unit.currentHealth <= 0)
            {
                // 单位死亡，从列表中移除
                aiUnits.Remove(unit);
            }
        }
    }
    
    /// <summary>
    /// 获取防御单位
    /// </summary>
    List<Unit> GetDefensiveUnits()
    {
        return aiUnits.Where(u => u != null && u.unitType == UnitType.Infantry).ToList();
    }
    
    /// <summary>
    /// 获取攻击单位
    /// </summary>
    List<Unit> GetAttackUnits()
    {
        return aiUnits.Where(u => u != null && (u.unitType == UnitType.Tank || u.unitType == UnitType.Fighter)).ToList();
    }
    
    /// <summary>
    /// 获取扩张单位
    /// </summary>
    List<Unit> GetExpansionUnits()
    {
        return aiUnits.Where(u => u != null && u.unitType == UnitType.Infantry).ToList();
    }
    
    /// <summary>
    /// 获取紧急单位
    /// </summary>
    List<Unit> GetEmergencyUnits()
    {
        return aiUnits.Where(u => u != null && u.currentHealth > u.maxHealth * 0.3f).ToList();
    }
    
    /// <summary>
    /// 获取侧翼单位
    /// </summary>
    List<Unit> GetFlankingUnits()
    {
        return aiUnits.Where(u => u != null && u.unitType == UnitType.Fighter).ToList();
    }
    
    /// <summary>
    /// 获取围攻单位
    /// </summary>
    List<Unit> GetSiegeUnits()
    {
        return aiUnits.Where(u => u != null && u.unitType == UnitType.Tank).ToList();
    }
    
    /// <summary>
    /// 获取占领单位
    /// </summary>
    List<Unit> GetCaptureUnits()
    {
        return aiUnits.Where(u => u != null && u.unitType == UnitType.Infantry).ToList();
    }
    
    /// <summary>
    /// 获取保护单位
    /// </summary>
    List<Unit> GetProtectionUnits()
    {
        return aiUnits.Where(u => u != null && u.unitType == UnitType.Infantry).ToList();
    }
    
    /// <summary>
    /// 获取侦察单位
    /// </summary>
    List<Unit> GetScoutUnits()
    {
        return aiUnits.Where(u => u != null && u.unitType == UnitType.Fighter).ToList();
    }
    
    /// <summary>
    /// 获取受伤单位
    /// </summary>
    List<Unit> GetInjuredUnits()
    {
        return aiUnits.Where(u => u != null && u.currentHealth < u.maxHealth * retreatHealthThreshold).ToList();
    }
    
    /// <summary>
    /// 寻找敌方单位
    /// </summary>
    List<Unit> FindEnemyUnits()
    {
        // 这里需要根据实际的单位管理系统实现
        return new List<Unit>();
    }
    
    /// <summary>
    /// 寻找攻击范围内的敌人
    /// </summary>
    List<Unit> FindEnemiesInRange()
    {
        List<Unit> enemiesInRange = new List<Unit>();
        
        foreach (var unit in aiUnits)
        {
            if (unit == null) continue;
            
            var enemies = FindEnemyUnits();
            foreach (var enemy in enemies)
            {
                float distance = Vector3.Distance(unit.transform.position, enemy.transform.position);
                if (distance <= attackRange)
                {
                    enemiesInRange.Add(enemy);
                }
            }
        }
        
        return enemiesInRange;
    }
    
    /// <summary>
    /// 寻找最近单位到目标
    /// </summary>
    Unit FindClosestUnitToTarget(Unit target)
    {
        Unit closestUnit = null;
        float closestDistance = float.MaxValue;
        
        foreach (var unit in aiUnits)
        {
            if (unit == null) continue;
            
            float distance = Vector3.Distance(unit.transform.position, target.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestUnit = unit;
            }
        }
        
        return closestUnit;
    }
    
    /// <summary>
    /// 寻找围攻目标
    /// </summary>
    List<Building> FindSiegeTargets()
    {
        // 这里需要根据实际的建筑管理系统实现
        return new List<Building>();
    }
    
    /// <summary>
    /// 寻找中立建筑
    /// </summary>
    List<Building> FindNeutralBuildings()
    {
        // 这里需要根据实际的建筑管理系统实现
        return new List<Building>();
    }
    
    /// <summary>
    /// 寻找保护建筑
    /// </summary>
    List<Building> FindProtectedBuildings()
    {
        // 这里需要根据实际的建筑管理系统实现
        return new List<Building>();
    }
    
    /// <summary>
    /// 寻找基地位置
    /// </summary>
    Vector3 FindBasePosition()
    {
        // 这里需要根据实际的建筑管理系统实现
        return Vector3.zero;
    }
    
    /// <summary>
    /// 寻找敌方基地位置
    /// </summary>
    Vector3 FindEnemyBasePosition()
    {
        // 这里需要根据实际的建筑管理系统实现
        return Vector3.zero;
    }
    
    /// <summary>
    /// 检查是否应该占领建筑
    /// </summary>
    bool ShouldCaptureBuilding(Building building)
    {
        if (building == null) return false;
        if (building.currentOwner != Team.Neutral) return false;
        
        // 检查距离
        float distance = Vector3.Distance(FindBasePosition(), building.transform.position);
        return distance < 15f;
    }
    
    /// <summary>
    /// 计算侧翼位置
    /// </summary>
    Vector3 CalculateFlankingPosition(Vector3 targetPosition)
    {
        // 计算侧翼位置
        Vector3 basePosition = FindBasePosition();
        Vector3 direction = (targetPosition - basePosition).normalized;
        Vector3 flankingDirection = new Vector3(-direction.z, 0f, direction.x);
        
        return targetPosition + flankingDirection * flankingDistance;
    }
    
    /// <summary>
    /// 计算围攻位置
    /// </summary>
    Vector3 CalculateSiegePosition(Vector3 targetPosition)
    {
        // 计算围攻位置
        Vector3 basePosition = FindBasePosition();
        Vector3 direction = (targetPosition - basePosition).normalized;
        
        return targetPosition + direction * siegeDistance;
    }
    
    /// <summary>
    /// 计算保护位置
    /// </summary>
    Vector3 CalculateProtectionPosition(Vector3 targetPosition)
    {
        // 计算保护位置
        Vector3 basePosition = FindBasePosition();
        Vector3 direction = (targetPosition - basePosition).normalized;
        
        return targetPosition + direction * 2f;
    }
    
    /// <summary>
    /// 寻找侦察位置
    /// </summary>
    Vector3 FindScoutPosition()
    {
        // 寻找侦察位置
        Vector3 basePosition = FindBasePosition();
        Vector3 randomDirection = new Vector3(
            Random.Range(-1f, 1f),
            0f,
            Random.Range(-1f, 1f)
        ).normalized;
        
        return basePosition + randomDirection * 10f;
    }
    
    /// <summary>
    /// 寻找撤退位置
    /// </summary>
    Vector3 FindRetreatPosition()
    {
        // 寻找撤退位置
        Vector3 basePosition = FindBasePosition();
        Vector3 retreatDirection = new Vector3(
            Random.Range(-1f, 1f),
            0f,
            Random.Range(-1f, 1f)
        ).normalized;
        
        return basePosition + retreatDirection * 5f;
    }
    
    /// <summary>
    /// 注册AI单位
    /// </summary>
    public void RegisterAIUnit(Unit unit)
    {
        if (unit == null) return;
        
        if (!aiUnits.Contains(unit))
        {
            aiUnits.Add(unit);
        }
    }
    
    /// <summary>
    /// 注销AI单位
    /// </summary>
    public void UnregisterAIUnit(Unit unit)
    {
        if (unit == null) return;
        
        aiUnits.Remove(unit);
    }
    
    /// <summary>
    /// 获取单位统计
    /// </summary>
    public UnitStatistics GetUnitStatistics()
    {
        return unitStats;
    }
    
    /// <summary>
    /// 获取单位组列表
    /// </summary>
    public List<UnitGroup> GetUnitGroups()
    {
        return new List<UnitGroup>(unitGroups);
    }
}

/// <summary>
/// 单位命令类型
/// </summary>
public enum UnitCommandType
{
    Move,    // 移动
    Attack,  // 攻击
    Defend,  // 防御
    Patrol,  // 巡逻
    Retreat  // 撤退
}

/// <summary>
/// 阵型类型
/// </summary>
public enum FormationType
{
    Defensive,  // 防御阵型
    Attack,     // 攻击阵型
    Expansion,  // 扩张阵型
    Emergency   // 紧急阵型
}

/// <summary>
/// 单位命令
/// </summary>
[System.Serializable]
public class UnitCommand
{
    public UnitCommandType type;
    public Vector3 targetPosition;
    public Unit targetUnit;
    public float priority;
    public float duration;
}

/// <summary>
/// 单位组
/// </summary>
[System.Serializable]
public class UnitGroup
{
    public List<Unit> units;
    public FormationType formation;
    public Vector3 centerPosition;
    public float priority;
    public float formationTime;
}

/// <summary>
/// 单位统计
/// </summary>
[System.Serializable]
public class UnitStatistics
{
    public int totalUnits;
    public int activeUnits;
    public int injuredUnits;
    public int unitGroups;
}

