using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 统一AI控制器
/// 管理AI的整体决策逻辑，包括状态切换、行为控制和优先级管理
/// </summary>
public class UnifiedAIController : MonoBehaviour
{
    [Header("AI控制器配置")]
    public bool enableDebugMode = false;
    public bool enableAI = true;
    public float aiUpdateInterval = 0.5f; // AI更新间隔（秒）
    
    [Header("AI状态配置")]
    public AIBehaviorState initialState = AIBehaviorState.Defensive;
    public float stateChangeThreshold = 10f; // 状态切换阈值
    public float stateChangeCooldown = 30f; // 状态切换冷却时间
    
    [Header("AI决策配置")]
    public float threatAssessmentInterval = 2f; // 威胁评估间隔
    public float resourceAssessmentInterval = 5f; // 资源评估间隔
    public float strategicPlanningInterval = 10f; // 战略规划间隔
    
    // 单例模式
    private static UnifiedAIController _instance;
    public static UnifiedAIController Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<UnifiedAIController>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("UnifiedAIController");
                    _instance = go.AddComponent<UnifiedAIController>();
                }
            }
            return _instance;
        }
    }
    
    // AI状态
    private AIBehaviorState currentState = AIBehaviorState.Defensive;
    private float lastStateChangeTime = 0f;
    private float lastAIUpdate = 0f;
    private float lastThreatAssessment = 0f;
    private float lastResourceAssessment = 0f;
    private float lastStrategicPlanning = 0f;
    
    // AI数据
    private AIStateData aiStateData = new AIStateData();
    private ThreatAssessment threatAssessment = new ThreatAssessment();
    private ResourceAssessment resourceAssessment = new ResourceAssessment();
    private StrategicPlan strategicPlan = new StrategicPlan();
    
    // AI子系统
    private AIBuildingManager buildingManager;
    private AIUnitController unitController;
    private AIStrategyManager strategyManager;
    
    // 事件系统
    public static System.Action<AIBehaviorState, AIBehaviorState> OnAIStateChanged;
    public static System.Action<ThreatAssessment> OnThreatAssessmentUpdated;
    public static System.Action<ResourceAssessment> OnResourceAssessmentUpdated;
    public static System.Action<StrategicPlan> OnStrategicPlanUpdated;
    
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
        
        // 初始化AI状态
        currentState = initialState;
        aiStateData.currentState = currentState;
        aiStateData.stateStartTime = Time.time;
        
        // 初始化AI子系统
        InitializeAISubsystems();
    }
    
    void Start()
    {
        if (enableAI)
        {
            StartAI();
        }
    }
    
    void Update()
    {
        if (!enableAI) return;
        
        // 更新AI逻辑
        UpdateAI();
    }
    
    /// <summary>
    /// 初始化AI子系统
    /// </summary>
    void InitializeAISubsystems()
    {
        // 初始化建筑管理器
        buildingManager = GetComponent<AIBuildingManager>();
        if (buildingManager == null)
        {
            buildingManager = gameObject.AddComponent<AIBuildingManager>();
        }
        
        // 初始化单位控制器
        unitController = GetComponent<AIUnitController>();
        if (unitController == null)
        {
            unitController = gameObject.AddComponent<AIUnitController>();
        }
        
        // 初始化战略管理器
        strategyManager = GetComponent<AIStrategyManager>();
        if (strategyManager == null)
        {
            strategyManager = gameObject.AddComponent<AIStrategyManager>();
        }
    }
    
    /// <summary>
    /// 开始AI
    /// </summary>
    void StartAI()
    {
        if (enableDebugMode)
        {
            Debug.Log("AI系统启动");
        }
        
        // 初始化AI数据
        InitializeAIData();
        
        // 开始AI更新循环
        lastAIUpdate = Time.time;
    }
    
    /// <summary>
    /// 初始化AI数据
    /// </summary>
    void InitializeAIData()
    {
        aiStateData.currentState = currentState;
        aiStateData.stateStartTime = Time.time;
        aiStateData.lastStateChangeTime = 0f;
        
        threatAssessment = new ThreatAssessment();
        resourceAssessment = new ResourceAssessment();
        strategicPlan = new StrategicPlan();
    }
    
    /// <summary>
    /// 更新AI
    /// </summary>
    void UpdateAI()
    {
        if (Time.time - lastAIUpdate < aiUpdateInterval) return;
        
        lastAIUpdate = Time.time;
        
        // 更新威胁评估
        if (Time.time - lastThreatAssessment >= threatAssessmentInterval)
        {
            UpdateThreatAssessment();
            lastThreatAssessment = Time.time;
        }
        
        // 更新资源评估
        if (Time.time - lastResourceAssessment >= resourceAssessmentInterval)
        {
            UpdateResourceAssessment();
            lastResourceAssessment = Time.time;
        }
        
        // 更新战略规划
        if (Time.time - lastStrategicPlanning >= strategicPlanningInterval)
        {
            UpdateStrategicPlanning();
            lastStrategicPlanning = Time.time;
        }
        
        // 检查状态切换
        CheckStateTransition();
        
        // 执行当前状态的行为
        ExecuteCurrentStateBehavior();
    }
    
    /// <summary>
    /// 更新威胁评估
    /// </summary>
    void UpdateThreatAssessment()
    {
        threatAssessment = CalculateThreatAssessment();
        
        if (enableDebugMode)
        {
            Debug.Log($"威胁评估更新: 威胁等级 {threatAssessment.threatLevel}, 主要威胁 {threatAssessment.primaryThreat}");
        }
        
        OnThreatAssessmentUpdated?.Invoke(threatAssessment);
    }
    
    /// <summary>
    /// 计算威胁评估
    /// </summary>
    ThreatAssessment CalculateThreatAssessment()
    {
        ThreatAssessment assessment = new ThreatAssessment();
        
        // 计算敌方威胁
        float enemyThreat = CalculateEnemyThreat();
        
        // 计算资源威胁
        float resourceThreat = CalculateResourceThreat();
        
        // 计算基地威胁
        float baseThreat = CalculateBaseThreat();
        
        // 综合威胁等级
        assessment.threatLevel = (enemyThreat + resourceThreat + baseThreat) / 3f;
        
        // 确定主要威胁
        if (enemyThreat >= resourceThreat && enemyThreat >= baseThreat)
        {
            assessment.primaryThreat = ThreatType.EnemyUnits;
        }
        else if (resourceThreat >= baseThreat)
        {
            assessment.primaryThreat = ThreatType.ResourceDisadvantage;
        }
        else
        {
            assessment.primaryThreat = ThreatType.BaseUnderAttack;
        }
        
        // 计算威胁方向
        assessment.threatDirection = CalculateThreatDirection();
        
        // 计算威胁距离
        assessment.threatDistance = CalculateThreatDistance();
        
        return assessment;
    }
    
    /// <summary>
    /// 计算敌方威胁
    /// </summary>
    float CalculateEnemyThreat()
    {
        // 这里需要根据实际的单位管理系统实现
        // 临时使用固定值
        return 0.5f;
    }
    
    /// <summary>
    /// 计算资源威胁
    /// </summary>
    float CalculateResourceThreat()
    {
        if (DualResourceSystem.Instance == null) return 0f;
        
        // 检查资源是否充足
        int gold = DualResourceSystem.Instance.GetGold();
        int techPoints = DualResourceSystem.Instance.GetTechPoints();
        
        // 如果资源不足，威胁等级增加
        if (gold < 100) return 0.8f;
        if (techPoints < 20) return 0.6f;
        
        return 0.2f;
    }
    
    /// <summary>
    /// 计算基地威胁
    /// </summary>
    float CalculateBaseThreat()
    {
        // 这里需要根据实际的建筑管理系统实现
        // 临时使用固定值
        return 0.3f;
    }
    
    /// <summary>
    /// 计算威胁方向
    /// </summary>
    Vector3 CalculateThreatDirection()
    {
        // 这里需要根据实际的威胁位置计算
        // 临时返回零向量
        return Vector3.zero;
    }
    
    /// <summary>
    /// 计算威胁距离
    /// </summary>
    float CalculateThreatDistance()
    {
        // 这里需要根据实际的威胁位置计算
        // 临时返回固定值
        return 10f;
    }
    
    /// <summary>
    /// 更新资源评估
    /// </summary>
    void UpdateResourceAssessment()
    {
        resourceAssessment = CalculateResourceAssessment();
        
        if (enableDebugMode)
        {
            Debug.Log($"资源评估更新: 金币 {resourceAssessment.gold}, 科技点 {resourceAssessment.techPoints}");
        }
        
        OnResourceAssessmentUpdated?.Invoke(resourceAssessment);
    }
    
    /// <summary>
    /// 计算资源评估
    /// </summary>
    ResourceAssessment CalculateResourceAssessment()
    {
        ResourceAssessment assessment = new ResourceAssessment();
        
        if (DualResourceSystem.Instance != null)
        {
            assessment.gold = DualResourceSystem.Instance.GetGold();
            assessment.techPoints = DualResourceSystem.Instance.GetTechPoints();
            assessment.goldIncome = DualResourceSystem.Instance.GetTotalGoldIncome();
            assessment.techPointIncome = DualResourceSystem.Instance.GetTotalTechPointIncome();
        }
        
        // 计算资源状态
        if (assessment.gold < 100)
        {
            assessment.resourceStatus = ResourceStatus.Low;
        }
        else if (assessment.gold > 1000)
        {
            assessment.resourceStatus = ResourceStatus.High;
        }
        else
        {
            assessment.resourceStatus = ResourceStatus.Medium;
        }
        
        return assessment;
    }
    
    /// <summary>
    /// 更新战略规划
    /// </summary>
    void UpdateStrategicPlanning()
    {
        strategicPlan = CalculateStrategicPlan();
        
        if (enableDebugMode)
        {
            Debug.Log($"战略规划更新: 优先级 {strategicPlan.priority}, 目标 {strategicPlan.target}");
        }
        
        OnStrategicPlanUpdated?.Invoke(strategicPlan);
    }
    
    /// <summary>
    /// 计算战略规划
    /// </summary>
    StrategicPlan CalculateStrategicPlan()
    {
        StrategicPlan plan = new StrategicPlan();
        
        // 根据当前状态和威胁评估制定战略
        switch (currentState)
        {
            case AIBehaviorState.Defensive:
                plan.priority = StrategicPriority.Defense;
                plan.target = "巩固防线";
                plan.actions = new List<string> { "建造防御塔", "修复建筑", "生产防御单位" };
                break;
                
            case AIBehaviorState.Aggressive:
                plan.priority = StrategicPriority.Attack;
                plan.target = "攻击敌方基地";
                plan.actions = new List<string> { "生产攻击单位", "集结部队", "发起进攻" };
                break;
                
            case AIBehaviorState.Expansion:
                plan.priority = StrategicPriority.Expansion;
                plan.target = "占领中立建筑";
                plan.actions = new List<string> { "派遣单位占领", "保护占领点", "建立前哨" };
                break;
                
            case AIBehaviorState.Emergency:
                plan.priority = StrategicPriority.Survival;
                plan.target = "生存";
                plan.actions = new List<string> { "全力防守", "紧急修复", "撤退" };
                break;
        }
        
        return plan;
    }
    
    /// <summary>
    /// 检查状态切换
    /// </summary>
    void CheckStateTransition()
    {
        if (Time.time - lastStateChangeTime < stateChangeCooldown) return;
        
        AIBehaviorState newState = DetermineNewState();
        
        if (newState != currentState)
        {
            ChangeState(newState);
        }
    }
    
    /// <summary>
    /// 确定新状态
    /// </summary>
    AIBehaviorState DetermineNewState()
    {
        // 紧急状态判定
        if (threatAssessment.threatLevel > 0.8f)
        {
            return AIBehaviorState.Emergency;
        }
        
        // 攻击状态判定
        if (resourceAssessment.resourceStatus == ResourceStatus.High && threatAssessment.threatLevel < 0.4f)
        {
            return AIBehaviorState.Aggressive;
        }
        
        // 扩张状态判定
        if (resourceAssessment.resourceStatus == ResourceStatus.Medium && threatAssessment.threatLevel < 0.6f)
        {
            return AIBehaviorState.Expansion;
        }
        
        // 默认防御状态
        return AIBehaviorState.Defensive;
    }
    
    /// <summary>
    /// 切换状态
    /// </summary>
    void ChangeState(AIBehaviorState newState)
    {
        AIBehaviorState oldState = currentState;
        currentState = newState;
        
        aiStateData.currentState = currentState;
        aiStateData.stateStartTime = Time.time;
        aiStateData.lastStateChangeTime = Time.time;
        
        if (enableDebugMode)
        {
            Debug.Log($"AI状态切换: {oldState} -> {newState}");
        }
        
        OnAIStateChanged?.Invoke(oldState, newState);
    }
    
    /// <summary>
    /// 执行当前状态的行为
    /// </summary>
    void ExecuteCurrentStateBehavior()
    {
        switch (currentState)
        {
            case AIBehaviorState.Defensive:
                ExecuteDefensiveBehavior();
                break;
                
            case AIBehaviorState.Aggressive:
                ExecuteAggressiveBehavior();
                break;
                
            case AIBehaviorState.Expansion:
                ExecuteExpansionBehavior();
                break;
                
            case AIBehaviorState.Emergency:
                ExecuteEmergencyBehavior();
                break;
        }
    }
    
    /// <summary>
    /// 执行防御行为
    /// </summary>
    void ExecuteDefensiveBehavior()
    {
        if (buildingManager != null)
        {
            buildingManager.ExecuteDefensiveStrategy();
        }
        
        if (unitController != null)
        {
            unitController.ExecuteDefensiveStrategy();
        }
    }
    
    /// <summary>
    /// 执行攻击行为
    /// </summary>
    void ExecuteAggressiveBehavior()
    {
        if (buildingManager != null)
        {
            buildingManager.ExecuteAggressiveStrategy();
        }
        
        if (unitController != null)
        {
            unitController.ExecuteAggressiveStrategy();
        }
    }
    
    /// <summary>
    /// 执行扩张行为
    /// </summary>
    void ExecuteExpansionBehavior()
    {
        if (buildingManager != null)
        {
            buildingManager.ExecuteExpansionStrategy();
        }
        
        if (unitController != null)
        {
            unitController.ExecuteExpansionStrategy();
        }
    }
    
    /// <summary>
    /// 执行紧急行为
    /// </summary>
    void ExecuteEmergencyBehavior()
    {
        if (buildingManager != null)
        {
            buildingManager.ExecuteEmergencyStrategy();
        }
        
        if (unitController != null)
        {
            unitController.ExecuteEmergencyStrategy();
        }
    }
    
    /// <summary>
    /// 启用AI
    /// </summary>
    public void EnableAI()
    {
        enableAI = true;
        StartAI();
    }
    
    /// <summary>
    /// 禁用AI
    /// </summary>
    public void DisableAI()
    {
        enableAI = false;
    }
    
    /// <summary>
    /// 获取当前状态
    /// </summary>
    public AIBehaviorState GetCurrentState()
    {
        return currentState;
    }
    
    /// <summary>
    /// 获取AI状态数据
    /// </summary>
    public AIStateData GetAIStateData()
    {
        return aiStateData;
    }
    
    /// <summary>
    /// 获取威胁评估
    /// </summary>
    public ThreatAssessment GetThreatAssessment()
    {
        return threatAssessment;
    }
    
    /// <summary>
    /// 获取资源评估
    /// </summary>
    public ResourceAssessment GetResourceAssessment()
    {
        return resourceAssessment;
    }
    
    /// <summary>
    /// 获取战略规划
    /// </summary>
    public StrategicPlan GetStrategicPlan()
    {
        return strategicPlan;
    }
    
    /// <summary>
    /// 强制切换状态
    /// </summary>
    public void ForceChangeState(AIBehaviorState newState)
    {
        ChangeState(newState);
    }
    
    /// <summary>
    /// 设置AI更新间隔
    /// </summary>
    public void SetAIUpdateInterval(float interval)
    {
        aiUpdateInterval = interval;
    }
    
    /// <summary>
    /// 设置状态切换阈值
    /// </summary>
    public void SetStateChangeThreshold(float threshold)
    {
        stateChangeThreshold = threshold;
    }
}

/// <summary>
/// AI行为状态
/// </summary>
public enum AIBehaviorState
{
    Defensive,    // 防御态势
    Aggressive,   // 攻击态势
    Expansion,    // 扩张态势
    Emergency     // 紧急态势
}

/// <summary>
/// 威胁类型
/// </summary>
public enum ThreatType
{
    EnemyUnits,           // 敌方单位
    ResourceDisadvantage, // 资源劣势
    BaseUnderAttack,      // 基地受攻击
    None                  // 无威胁
}

/// <summary>
/// 资源状态
/// </summary>
public enum ResourceStatus
{
    Low,     // 低
    Medium,  // 中等
    High     // 高
}

/// <summary>
/// 战略优先级
/// </summary>
public enum StrategicPriority
{
    Defense,   // 防御
    Attack,    // 攻击
    Expansion, // 扩张
    Survival   // 生存
}

/// <summary>
/// AI状态数据
/// </summary>
[System.Serializable]
public class AIStateData
{
    public AIBehaviorState currentState;
    public float stateStartTime;
    public float lastStateChangeTime;
    public int stateChangeCount;
}

/// <summary>
/// 威胁评估
/// </summary>
[System.Serializable]
public class ThreatAssessment
{
    public float threatLevel;        // 威胁等级 (0-1)
    public ThreatType primaryThreat; // 主要威胁类型
    public Vector3 threatDirection;  // 威胁方向
    public float threatDistance;     // 威胁距离
    public float lastUpdateTime;     // 最后更新时间
}

/// <summary>
/// 资源评估
/// </summary>
[System.Serializable]
public class ResourceAssessment
{
    public int gold;                 // 当前金币
    public int techPoints;           // 当前科技点
    public float goldIncome;         // 金币收入
    public float techPointIncome;    // 科技点收入
    public ResourceStatus resourceStatus; // 资源状态
    public float lastUpdateTime;     // 最后更新时间
}

/// <summary>
/// 战略规划
/// </summary>
[System.Serializable]
public class StrategicPlan
{
    public StrategicPriority priority;    // 战略优先级
    public string target;                 // 战略目标
    public List<string> actions;          // 行动计划
    public float lastUpdateTime;          // 最后更新时间
}
