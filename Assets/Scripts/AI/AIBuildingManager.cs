using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// AI建筑管理器
/// 管理AI的建筑建造、升级和决策逻辑
/// </summary>
public class AIBuildingManager : MonoBehaviour
{
    [Header("AI建筑配置")]
    public bool enableDebugMode = false;
    public bool enableBuildingAI = true;
    public float buildingDecisionInterval = 3f; // 建筑决策间隔（秒）
    
    [Header("建筑优先级配置")]
    public float defensiveBuildingPriority = 8f;
    public float productionBuildingPriority = 6f;
    public float infrastructurePriority = 5f;
    public float upgradePriority = 7f;
    
    [Header("资源管理配置")]
    public float resourceReserveRatio = 0.3f; // 资源储备比例
    public int minGoldReserve = 200;
    public int minTechPointReserve = 50;
    
    // 单例模式
    private static AIBuildingManager _instance;
    public static AIBuildingManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<AIBuildingManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("AIBuildingManager");
                    _instance = go.AddComponent<AIBuildingManager>();
                }
            }
            return _instance;
        }
    }
    
    // AI建筑数据
    private List<Building> aiBuildings = new List<Building>();
    private List<BuildingPlan> buildingPlans = new List<BuildingPlan>();
    private float lastBuildingDecision = 0f;
    
    // 建筑统计
    private BuildingStatistics buildingStats = new BuildingStatistics();
    
    // 事件系统
    public static System.Action<Building, BuildingType> OnAIBuildingPlanned;
    public static System.Action<Building, BuildingType> OnAIBuildingBuilt;
    public static System.Action<Building, int> OnAIBuildingUpgraded;
    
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
        if (!enableBuildingAI) return;
        
        if (Time.time - lastBuildingDecision >= buildingDecisionInterval)
        {
            MakeBuildingDecisions();
            lastBuildingDecision = Time.time;
        }
    }
    
    /// <summary>
    /// 执行防御策略
    /// </summary>
    public void ExecuteDefensiveStrategy()
    {
        if (enableDebugMode)
        {
            Debug.Log("AI执行防御策略");
        }
        
        // 优先建造防御建筑
        PlanDefensiveBuildings();
        
        // 升级现有防御建筑
        PlanDefensiveUpgrades();
        
        // 建造基础设施
        PlanInfrastructureBuildings();
    }
    
    /// <summary>
    /// 执行攻击策略
    /// </summary>
    public void ExecuteAggressiveStrategy()
    {
        if (enableDebugMode)
        {
            Debug.Log("AI执行攻击策略");
        }
        
        // 优先建造生产建筑
        PlanProductionBuildings();
        
        // 升级生产建筑
        PlanProductionUpgrades();
        
        // 建造必要的防御建筑
        PlanEssentialDefenses();
    }
    
    /// <summary>
    /// 执行扩张策略
    /// </summary>
    public void ExecuteExpansionStrategy()
    {
        if (enableDebugMode)
        {
            Debug.Log("AI执行扩张策略");
        }
        
        // 占领中立建筑
        PlanNeutralBuildingCapture();
        
        // 建造前哨站
        PlanOutpostBuildings();
        
        // 平衡发展
        PlanBalancedDevelopment();
    }
    
    /// <summary>
    /// 执行紧急策略
    /// </summary>
    public void ExecuteEmergencyStrategy()
    {
        if (enableDebugMode)
        {
            Debug.Log("AI执行紧急策略");
        }
        
        // 全力建造防御建筑
        PlanEmergencyDefenses();
        
        // 紧急修复建筑
        PlanEmergencyRepairs();
        
        // 停止非必要建造
        CancelNonEssentialBuildings();
    }
    
    /// <summary>
    /// 制定建筑决策
    /// </summary>
    void MakeBuildingDecisions()
    {
        // 更新建筑统计
        UpdateBuildingStatistics();
        
        // 检查是否有足够的资源
        if (!HasEnoughResourcesForBuilding()) return;
        
        // 根据当前状态制定建筑计划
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
    /// 规划防御建筑
    /// </summary>
    void PlanDefensiveBuildings()
    {
        // 检查是否需要更多防御建筑
        if (GetDefensiveBuildingCount() < GetRequiredDefensiveBuildingCount())
        {
            BuildingType buildingType = SelectDefensiveBuildingType();
            Vector3 buildPosition = FindDefensiveBuildingPosition();
            
            if (buildPosition != Vector3.zero)
            {
                PlanBuilding(buildingType, buildPosition, defensiveBuildingPriority);
            }
        }
    }
    
    /// <summary>
    /// 规划生产建筑
    /// </summary>
    void PlanProductionBuildings()
    {
        // 检查是否需要更多生产建筑
        if (GetProductionBuildingCount() < GetRequiredProductionBuildingCount())
        {
            BuildingType buildingType = SelectProductionBuildingType();
            Vector3 buildPosition = FindProductionBuildingPosition();
            
            if (buildPosition != Vector3.zero)
            {
                PlanBuilding(buildingType, buildPosition, productionBuildingPriority);
            }
        }
    }
    
    /// <summary>
    /// 规划基础设施
    /// </summary>
    void PlanInfrastructureBuildings()
    {
        // 检查是否需要基础设施
        if (GetInfrastructureBuildingCount() < GetRequiredInfrastructureBuildingCount())
        {
            BuildingType buildingType = SelectInfrastructureBuildingType();
            Vector3 buildPosition = FindInfrastructureBuildingPosition();
            
            if (buildPosition != Vector3.zero)
            {
                PlanBuilding(buildingType, buildPosition, infrastructurePriority);
            }
        }
    }
    
    /// <summary>
    /// 规划建筑升级
    /// </summary>
    void PlanDefensiveUpgrades()
    {
        // 寻找可以升级的防御建筑
        var defensiveBuildings = GetDefensiveBuildings();
        foreach (var building in defensiveBuildings)
        {
            if (CanUpgradeBuilding(building))
            {
                PlanBuildingUpgrade(building, upgradePriority);
            }
        }
    }
    
    /// <summary>
    /// 规划生产建筑升级
    /// </summary>
    void PlanProductionUpgrades()
    {
        // 寻找可以升级的生产建筑
        var productionBuildings = GetProductionBuildings();
        foreach (var building in productionBuildings)
        {
            if (CanUpgradeBuilding(building))
            {
                PlanBuildingUpgrade(building, upgradePriority);
            }
        }
    }
    
    /// <summary>
    /// 规划中立建筑占领
    /// </summary>
    void PlanNeutralBuildingCapture()
    {
        // 寻找中立建筑
        var neutralBuildings = FindNeutralBuildings();
        foreach (var building in neutralBuildings)
        {
            if (ShouldCaptureNeutralBuilding(building))
            {
                PlanNeutralBuildingCapture(building);
            }
        }
    }
    
    /// <summary>
    /// 规划前哨站建造
    /// </summary>
    void PlanOutpostBuildings()
    {
        // 在战略位置建造前哨站
        Vector3 outpostPosition = FindStrategicOutpostPosition();
        if (outpostPosition != Vector3.zero)
        {
            PlanBuilding(BuildingType.Outpost, outpostPosition, 6f);
        }
    }
    
    /// <summary>
    /// 规划平衡发展
    /// </summary>
    void PlanBalancedDevelopment()
    {
        // 平衡建造各种建筑
        PlanDefensiveBuildings();
        PlanProductionBuildings();
        PlanInfrastructureBuildings();
    }
    
    /// <summary>
    /// 规划紧急防御
    /// </summary>
    void PlanEmergencyDefenses()
    {
        // 在基地周围快速建造防御建筑
        var positions = FindEmergencyDefensePositions();
        foreach (var position in positions)
        {
            PlanBuilding(BuildingType.CannonTower, position, 10f);
        }
    }
    
    /// <summary>
    /// 规划紧急修复
    /// </summary>
    void PlanEmergencyRepairs()
    {
        // 修复受损建筑
        var damagedBuildings = GetDamagedBuildings();
        foreach (var building in damagedBuildings)
        {
            PlanBuildingRepair(building);
        }
    }
    
    /// <summary>
    /// 取消非必要建造
    /// </summary>
    void CancelNonEssentialBuildings()
    {
        // 取消低优先级的建筑计划
        var nonEssentialPlans = buildingPlans.Where(p => p.priority < 7f).ToList();
        foreach (var plan in nonEssentialPlans)
        {
            CancelBuildingPlan(plan);
        }
    }
    
    /// <summary>
    /// 规划建筑
    /// </summary>
    void PlanBuilding(BuildingType buildingType, Vector3 position, float priority)
    {
        // 检查是否已有相同位置的建筑计划
        if (buildingPlans.Any(p => Vector3.Distance(p.position, position) < 2f))
        {
            return;
        }
        
        // 检查资源是否足够
        if (!CanAffordBuilding(buildingType)) return;
        
        // 创建建筑计划
        BuildingPlan plan = new BuildingPlan
        {
            buildingType = buildingType,
            position = position,
            priority = priority,
            plannedTime = Time.time,
            status = BuildingPlanStatus.Planned
        };
        
        buildingPlans.Add(plan);
        
        if (enableDebugMode)
        {
            Debug.Log($"AI规划建筑: {buildingType} 在位置 {position}, 优先级 {priority}");
        }
        
        OnAIBuildingPlanned?.Invoke(null, buildingType);
    }
    
    /// <summary>
    /// 规划建筑升级
    /// </summary>
    void PlanBuildingUpgrade(Building building, float priority)
    {
        if (building == null) return;
        
        // 检查是否已有升级计划
        if (buildingPlans.Any(p => p.building == building && p.type == BuildingPlanType.Upgrade))
        {
            return;
        }
        
        // 创建升级计划
        BuildingPlan plan = new BuildingPlan
        {
            building = building,
            type = BuildingPlanType.Upgrade,
            priority = priority,
            plannedTime = Time.time,
            status = BuildingPlanStatus.Planned
        };
        
        buildingPlans.Add(plan);
        
        if (enableDebugMode)
        {
            Debug.Log($"AI规划建筑升级: {building.name} 到等级 {building.currentLevel + 1}");
        }
    }
    
    /// <summary>
    /// 规划中立建筑占领
    /// </summary>
    void PlanNeutralBuildingCapture(Building neutralBuilding)
    {
        if (neutralBuilding == null) return;
        
        // 创建占领计划
        BuildingPlan plan = new BuildingPlan
        {
            building = neutralBuilding,
            type = BuildingPlanType.Capture,
            priority = 8f,
            plannedTime = Time.time,
            status = BuildingPlanStatus.Planned
        };
        
        buildingPlans.Add(plan);
        
        if (enableDebugMode)
        {
            Debug.Log($"AI规划占领中立建筑: {neutralBuilding.name}");
        }
    }
    
    /// <summary>
    /// 规划建筑修复
    /// </summary>
    void PlanBuildingRepair(Building building)
    {
        if (building == null) return;
        
        // 创建修复计划
        BuildingPlan plan = new BuildingPlan
        {
            building = building,
            type = BuildingPlanType.Repair,
            priority = 9f,
            plannedTime = Time.time,
            status = BuildingPlanStatus.Planned
        };
        
        buildingPlans.Add(plan);
        
        if (enableDebugMode)
        {
            Debug.Log($"AI规划修复建筑: {building.name}");
        }
    }
    
    /// <summary>
    /// 取消建筑计划
    /// </summary>
    void CancelBuildingPlan(BuildingPlan plan)
    {
        if (plan == null) return;
        
        plan.status = BuildingPlanStatus.Cancelled;
        buildingPlans.Remove(plan);
        
        if (enableDebugMode)
        {
            Debug.Log($"AI取消建筑计划: {plan.buildingType}");
        }
    }
    
    /// <summary>
    /// 选择防御建筑类型
    /// </summary>
    BuildingType SelectDefensiveBuildingType()
    {
        // 根据威胁类型选择防御建筑
        var threatAssessment = UnifiedAIController.Instance?.GetThreatAssessment();
        
        if (threatAssessment?.primaryThreat == ThreatType.EnemyUnits)
        {
            return BuildingType.CannonTower;
        }
        else if (threatAssessment?.primaryThreat == ThreatType.BaseUnderAttack)
        {
            return BuildingType.AAGun;
        }
        
        // 默认选择炮塔
        return BuildingType.CannonTower;
    }
    
    /// <summary>
    /// 选择生产建筑类型
    /// </summary>
    BuildingType SelectProductionBuildingType()
    {
        // 根据当前生产建筑数量选择
        int barracksCount = GetBuildingCount(BuildingType.Barracks);
        int factoryCount = GetBuildingCount(BuildingType.Factory);
        int airfieldCount = GetBuildingCount(BuildingType.Airfield);
        
        if (barracksCount <= factoryCount && barracksCount <= airfieldCount)
        {
            return BuildingType.Barracks;
        }
        else if (factoryCount <= airfieldCount)
        {
            return BuildingType.Factory;
        }
        else
        {
            return BuildingType.Airfield;
        }
    }
    
    /// <summary>
    /// 选择基础设施类型
    /// </summary>
    BuildingType SelectInfrastructureBuildingType()
    {
        // 优先建造发电厂
        if (GetBuildingCount(BuildingType.PowerPlant) < 2)
        {
            return BuildingType.PowerPlant;
        }
        
        // 然后建造资源库
        if (GetBuildingCount(BuildingType.ResourceDepot) < 1)
        {
            return BuildingType.ResourceDepot;
        }
        
        return BuildingType.PowerPlant;
    }
    
    /// <summary>
    /// 查找防御建筑位置
    /// </summary>
    Vector3 FindDefensiveBuildingPosition()
    {
        // 在基地周围寻找合适的防御位置
        Vector3 basePosition = FindBasePosition();
        if (basePosition == Vector3.zero) return Vector3.zero;
        
        // 在基地周围搜索合适位置
        for (int i = 0; i < 10; i++)
        {
            Vector3 randomOffset = new Vector3(
                Random.Range(-5f, 5f),
                0f,
                Random.Range(-5f, 5f)
            );
            
            Vector3 position = basePosition + randomOffset;
            
            if (IsValidBuildingPosition(position, BuildingType.CannonTower))
            {
                return position;
            }
        }
        
        return Vector3.zero;
    }
    
    /// <summary>
    /// 查找生产建筑位置
    /// </summary>
    Vector3 FindProductionBuildingPosition()
    {
        // 在基地附近寻找生产建筑位置
        Vector3 basePosition = FindBasePosition();
        if (basePosition == Vector3.zero) return Vector3.zero;
        
        // 在基地周围搜索合适位置
        for (int i = 0; i < 10; i++)
        {
            Vector3 randomOffset = new Vector3(
                Random.Range(-3f, 3f),
                0f,
                Random.Range(-3f, 3f)
            );
            
            Vector3 position = basePosition + randomOffset;
            
            if (IsValidBuildingPosition(position, BuildingType.Barracks))
            {
                return position;
            }
        }
        
        return Vector3.zero;
    }
    
    /// <summary>
    /// 查找基础设施位置
    /// </summary>
    Vector3 FindInfrastructureBuildingPosition()
    {
        // 基础设施通常建在基地附近
        Vector3 basePosition = FindBasePosition();
        if (basePosition == Vector3.zero) return Vector3.zero;
        
        // 在基地周围搜索合适位置
        for (int i = 0; i < 10; i++)
        {
            Vector3 randomOffset = new Vector3(
                Random.Range(-2f, 2f),
                0f,
                Random.Range(-2f, 2f)
            );
            
            Vector3 position = basePosition + randomOffset;
            
            if (IsValidBuildingPosition(position, BuildingType.PowerPlant))
            {
                return position;
            }
        }
        
        return Vector3.zero;
    }
    
    /// <summary>
    /// 查找战略前哨位置
    /// </summary>
    Vector3 FindStrategicOutpostPosition()
    {
        // 在战略要地建造前哨站
        // 这里需要根据实际地图实现
        return Vector3.zero;
    }
    
    /// <summary>
    /// 查找紧急防御位置
    /// </summary>
    List<Vector3> FindEmergencyDefensePositions()
    {
        List<Vector3> positions = new List<Vector3>();
        
        Vector3 basePosition = FindBasePosition();
        if (basePosition == Vector3.zero) return positions;
        
        // 在基地周围快速布置防御
        Vector3[] offsets = {
            new Vector3(3f, 0f, 0f),
            new Vector3(-3f, 0f, 0f),
            new Vector3(0f, 0f, 3f),
            new Vector3(0f, 0f, -3f)
        };
        
        foreach (var offset in offsets)
        {
            Vector3 position = basePosition + offset;
            if (IsValidBuildingPosition(position, BuildingType.CannonTower))
            {
                positions.Add(position);
            }
        }
        
        return positions;
    }
    
    /// <summary>
    /// 检查是否有足够资源建造建筑
    /// </summary>
    bool CanAffordBuilding(BuildingType buildingType)
    {
        if (DualResourceSystem.Instance == null) return false;
        
        int requiredGold = GetBuildingCost(buildingType);
        int requiredTechPoints = GetBuildingTechCost(buildingType);
        
        return DualResourceSystem.Instance.HasEnoughResources(requiredGold, requiredTechPoints);
    }
    
    /// <summary>
    /// 检查是否有足够资源进行建造
    /// </summary>
    bool HasEnoughResourcesForBuilding()
    {
        if (DualResourceSystem.Instance == null) return false;
        
        int gold = DualResourceSystem.Instance.GetGold();
        int techPoints = DualResourceSystem.Instance.GetTechPoints();
        
        // 保留一定比例的资源
        int reservedGold = Mathf.Max(minGoldReserve, Mathf.RoundToInt(gold * resourceReserveRatio));
        int reservedTechPoints = Mathf.Max(minTechPointReserve, Mathf.RoundToInt(techPoints * resourceReserveRatio));
        
        return gold > reservedGold && techPoints > reservedTechPoints;
    }
    
    /// <summary>
    /// 获取建筑成本
    /// </summary>
    int GetBuildingCost(BuildingType buildingType)
    {
        // 这里需要根据实际的建筑数据实现
        switch (buildingType)
        {
            case BuildingType.Barracks:
                return 200;
            case BuildingType.Factory:
                return 400;
            case BuildingType.Airfield:
                return 500;
            case BuildingType.CannonTower:
                return 150;
            case BuildingType.AAGun:
                return 200;
            case BuildingType.PowerPlant:
                return 100;
            case BuildingType.ResourceDepot:
                return 150;
            default:
                return 100;
        }
    }
    
    /// <summary>
    /// 获取建筑科技成本
    /// </summary>
    int GetBuildingTechCost(BuildingType buildingType)
    {
        // 这里需要根据实际的建筑数据实现
        switch (buildingType)
        {
            case BuildingType.Barracks:
                return 0;
            case BuildingType.Factory:
                return 20;
            case BuildingType.Airfield:
                return 30;
            case BuildingType.CannonTower:
                return 0;
            case BuildingType.AAGun:
                return 10;
            case BuildingType.PowerPlant:
                return 0;
            case BuildingType.ResourceDepot:
                return 5;
            default:
                return 0;
        }
    }
    
    /// <summary>
    /// 检查是否为有效建筑位置
    /// </summary>
    bool IsValidBuildingPosition(Vector3 position, BuildingType buildingType)
    {
        // 这里需要根据实际的地图系统实现
        // 检查位置是否被占用、是否在可建造区域等
        return true; // 临时返回true
    }
    
    /// <summary>
    /// 查找基地位置
    /// </summary>
    Vector3 FindBasePosition()
    {
        // 这里需要根据实际的建筑管理系统实现
        // 临时返回固定位置
        return Vector3.zero;
    }
    
    /// <summary>
    /// 更新建筑统计
    /// </summary>
    void UpdateBuildingStatistics()
    {
        buildingStats.totalBuildings = aiBuildings.Count;
        buildingStats.defensiveBuildings = GetDefensiveBuildingCount();
        buildingStats.productionBuildings = GetProductionBuildingCount();
        buildingStats.infrastructureBuildings = GetInfrastructureBuildingCount();
        buildingStats.plannedBuildings = buildingPlans.Count(p => p.status == BuildingPlanStatus.Planned);
    }
    
    /// <summary>
    /// 获取防御建筑数量
    /// </summary>
    int GetDefensiveBuildingCount()
    {
        return GetBuildingCount(BuildingType.CannonTower) + GetBuildingCount(BuildingType.AAGun);
    }
    
    /// <summary>
    /// 获取生产建筑数量
    /// </summary>
    int GetProductionBuildingCount()
    {
        return GetBuildingCount(BuildingType.Barracks) + GetBuildingCount(BuildingType.Factory) + GetBuildingCount(BuildingType.Airfield);
    }
    
    /// <summary>
    /// 获取基础设施数量
    /// </summary>
    int GetInfrastructureBuildingCount()
    {
        return GetBuildingCount(BuildingType.PowerPlant) + GetBuildingCount(BuildingType.ResourceDepot);
    }
    
    /// <summary>
    /// 获取指定类型建筑数量
    /// </summary>
    int GetBuildingCount(BuildingType buildingType)
    {
        return aiBuildings.Count(b => b.buildingType == buildingType);
    }
    
    /// <summary>
    /// 获取所需防御建筑数量
    /// </summary>
    int GetRequiredDefensiveBuildingCount()
    {
        // 根据威胁等级计算所需防御建筑数量
        var threatAssessment = UnifiedAIController.Instance?.GetThreatAssessment();
        float threatLevel = threatAssessment?.threatLevel ?? 0.5f;
        
        return Mathf.RoundToInt(3 + threatLevel * 5);
    }
    
    /// <summary>
    /// 获取所需生产建筑数量
    /// </summary>
    int GetRequiredProductionBuildingCount()
    {
        // 根据资源状态计算所需生产建筑数量
        var resourceAssessment = UnifiedAIController.Instance?.GetResourceAssessment();
        if (resourceAssessment?.resourceStatus == ResourceStatus.High)
        {
            return 6;
        }
        else if (resourceAssessment?.resourceStatus == ResourceStatus.Medium)
        {
            return 4;
        }
        else
        {
            return 2;
        }
    }
    
    /// <summary>
    /// 获取所需基础设施数量
    /// </summary>
    int GetRequiredInfrastructureBuildingCount()
    {
        return 3; // 基础需求
    }
    
    /// <summary>
    /// 获取防御建筑列表
    /// </summary>
    List<Building> GetDefensiveBuildings()
    {
        return aiBuildings.Where(b => b.buildingType == BuildingType.CannonTower || b.buildingType == BuildingType.AAGun).ToList();
    }
    
    /// <summary>
    /// 获取生产建筑列表
    /// </summary>
    List<Building> GetProductionBuildings()
    {
        return aiBuildings.Where(b => b.buildingType == BuildingType.Barracks || b.buildingType == BuildingType.Factory || b.buildingType == BuildingType.Airfield).ToList();
    }
    
    /// <summary>
    /// 获取受损建筑列表
    /// </summary>
    List<Building> GetDamagedBuildings()
    {
        return aiBuildings.Where(b => b.currentHealth < b.maxHealth * 0.8f).ToList();
    }
    
    /// <summary>
    /// 查找中立建筑
    /// </summary>
    List<Building> FindNeutralBuildings()
    {
        // 这里需要根据实际的建筑管理系统实现
        return new List<Building>();
    }
    
    /// <summary>
    /// 检查是否可以升级建筑
    /// </summary>
    bool CanUpgradeBuilding(Building building)
    {
        if (building == null) return false;
        if (building.currentLevel >= building.maxLevel) return false;
        
        // 检查资源是否足够
        int upgradeCost = GetUpgradeCost(building);
        int techCost = GetUpgradeTechCost(building);
        
        return DualResourceSystem.Instance?.HasEnoughResources(upgradeCost, techCost) ?? false;
    }
    
    /// <summary>
    /// 获取升级成本
    /// </summary>
    int GetUpgradeCost(Building building)
    {
        // 这里需要根据实际的建筑数据实现
        return 200;
    }
    
    /// <summary>
    /// 获取升级科技成本
    /// </summary>
    int GetUpgradeTechCost(Building building)
    {
        // 这里需要根据实际的建筑数据实现
        return 30;
    }
    
    /// <summary>
    /// 检查是否应该占领中立建筑
    /// </summary>
    bool ShouldCaptureNeutralBuilding(Building building)
    {
        if (building == null) return false;
        if (building.currentOwner != Team.Neutral) return false;
        
        // 检查距离是否合适
        float distance = Vector3.Distance(FindBasePosition(), building.transform.position);
        return distance < 10f;
    }
    
    /// <summary>
    /// 注册AI建筑
    /// </summary>
    public void RegisterAIBuilding(Building building)
    {
        if (building == null) return;
        
        if (!aiBuildings.Contains(building))
        {
            aiBuildings.Add(building);
        }
    }
    
    /// <summary>
    /// 注销AI建筑
    /// </summary>
    public void UnregisterAIBuilding(Building building)
    {
        if (building == null) return;
        
        aiBuildings.Remove(building);
    }
    
    /// <summary>
    /// 获取建筑统计
    /// </summary>
    public BuildingStatistics GetBuildingStatistics()
    {
        return buildingStats;
    }
    
    /// <summary>
    /// 获取建筑计划列表
    /// </summary>
    public List<BuildingPlan> GetBuildingPlans()
    {
        return new List<BuildingPlan>(buildingPlans);
    }
}

/// <summary>
/// 建筑计划类型
/// </summary>
public enum BuildingPlanType
{
    Build,    // 建造
    Upgrade,  // 升级
    Repair,   // 修复
    Capture   // 占领
}

/// <summary>
/// 建筑计划状态
/// </summary>
public enum BuildingPlanStatus
{
    Planned,   // 已规划
    InProgress, // 进行中
    Completed, // 已完成
    Cancelled  // 已取消
}

/// <summary>
/// 建筑计划
/// </summary>
[System.Serializable]
public class BuildingPlan
{
    public BuildingType buildingType;
    public Vector3 position;
    public float priority;
    public float plannedTime;
    public BuildingPlanStatus status;
    public BuildingPlanType type;
    public Building building;
}

/// <summary>
/// 建筑统计
/// </summary>
[System.Serializable]
public class BuildingStatistics
{
    public int totalBuildings;
    public int defensiveBuildings;
    public int productionBuildings;
    public int infrastructureBuildings;
    public int plannedBuildings;
}

