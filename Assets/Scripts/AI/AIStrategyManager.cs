using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// AI战略管理器
/// 管理AI的高级战略决策、战术规划和长期目标
/// </summary>
public class AIStrategyManager : MonoBehaviour
{
    [Header("AI战略配置")]
    public bool enableDebugMode = false;
    public bool enableStrategyAI = true;
    public float strategyUpdateInterval = 5f; // 战略更新间隔（秒）
    
    [Header("战略权重配置")]
    public float defenseWeight = 0.3f;
    public float attackWeight = 0.4f;
    public float expansionWeight = 0.2f;
    public float economyWeight = 0.1f;
    
    [Header("战术配置")]
    public float tacticalPlanningInterval = 10f; // 战术规划间隔
    public float strategicGoalInterval = 30f; // 战略目标间隔
    public int maxConcurrentStrategies = 3;
    
    // 单例模式
    private static AIStrategyManager _instance;
    public static AIStrategyManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<AIStrategyManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("AIStrategyManager");
                    _instance = go.AddComponent<AIStrategyManager>();
                }
            }
            return _instance;
        }
    }
    
    // 战略数据
    private List<Strategy> activeStrategies = new List<Strategy>();
    private List<Tactic> activeTactics = new List<Tactic>();
    private StrategicGoal currentGoal = new StrategicGoal();
    private float lastStrategyUpdate = 0f;
    private float lastTacticalPlanning = 0f;
    private float lastStrategicGoalUpdate = 0f;
    
    // 战略统计
    private StrategyStatistics strategyStats = new StrategyStatistics();
    
    // 事件系统
    public static System.Action<Strategy> OnStrategyActivated;
    public static System.Action<Strategy> OnStrategyCompleted;
    public static System.Action<Tactic> OnTacticExecuted;
    public static System.Action<StrategicGoal> OnStrategicGoalUpdated;
    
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
        if (!enableStrategyAI) return;
        
        // 更新战略
        if (Time.time - lastStrategyUpdate >= strategyUpdateInterval)
        {
            UpdateStrategies();
            lastStrategyUpdate = Time.time;
        }
        
        // 更新战术规划
        if (Time.time - lastTacticalPlanning >= tacticalPlanningInterval)
        {
            UpdateTacticalPlanning();
            lastTacticalPlanning = Time.time;
        }
        
        // 更新战略目标
        if (Time.time - lastStrategicGoalUpdate >= strategicGoalInterval)
        {
            UpdateStrategicGoal();
            lastStrategicGoalUpdate = Time.time;
        }
    }
    
    /// <summary>
    /// 更新战略
    /// </summary>
    void UpdateStrategies()
    {
        // 评估当前战略
        EvaluateCurrentStrategies();
        
        // 制定新战略
        PlanNewStrategies();
        
        // 执行战略
        ExecuteStrategies();
        
        // 更新统计
        UpdateStrategyStatistics();
    }
    
    /// <summary>
    /// 评估当前战略
    /// </summary>
    void EvaluateCurrentStrategies()
    {
        var strategiesToRemove = new List<Strategy>();
        
        foreach (var strategy in activeStrategies)
        {
            // 检查战略是否完成
            if (IsStrategyCompleted(strategy))
            {
                CompleteStrategy(strategy);
                strategiesToRemove.Add(strategy);
            }
            // 检查战略是否失败
            else if (IsStrategyFailed(strategy))
            {
                FailStrategy(strategy);
                strategiesToRemove.Add(strategy);
            }
            // 更新战略进度
            else
            {
                UpdateStrategyProgress(strategy);
            }
        }
        
        // 移除完成的战略
        foreach (var strategy in strategiesToRemove)
        {
            activeStrategies.Remove(strategy);
        }
    }
    
    /// <summary>
    /// 制定新战略
    /// </summary>
    void PlanNewStrategies()
    {
        // 检查是否达到最大并发战略数
        if (activeStrategies.Count >= maxConcurrentStrategies) return;
        
        // 根据当前情况制定新战略
        var newStrategies = GenerateNewStrategies();
        
        foreach (var strategy in newStrategies)
        {
            if (ShouldActivateStrategy(strategy))
            {
                ActivateStrategy(strategy);
            }
        }
    }
    
    /// <summary>
    /// 执行战略
    /// </summary>
    void ExecuteStrategies()
    {
        // 按优先级排序战略
        var sortedStrategies = activeStrategies.OrderByDescending(s => s.priority).ToList();
        
        foreach (var strategy in sortedStrategies)
        {
            ExecuteStrategy(strategy);
        }
    }
    
    /// <summary>
    /// 更新战术规划
    /// </summary>
    void UpdateTacticalPlanning()
    {
        // 清理完成的战术
        activeTactics.RemoveAll(t => t.isCompleted);
        
        // 为每个活跃战略制定战术
        foreach (var strategy in activeStrategies)
        {
            if (strategy.needsTacticalPlanning)
            {
                PlanTacticsForStrategy(strategy);
                strategy.needsTacticalPlanning = false;
            }
        }
        
        // 执行战术
        ExecuteTactics();
    }
    
    /// <summary>
    /// 更新战略目标
    /// </summary>
    void UpdateStrategicGoal()
    {
        // 评估当前目标
        if (IsStrategicGoalAchieved(currentGoal))
        {
            // 制定新目标
            currentGoal = GenerateNewStrategicGoal();
            OnStrategicGoalUpdated?.Invoke(currentGoal);
            
            if (enableDebugMode)
            {
                Debug.Log($"AI制定新战略目标: {currentGoal.goalType} - {currentGoal.description}");
            }
        }
    }
    
    /// <summary>
    /// 检查战略是否完成
    /// </summary>
    bool IsStrategyCompleted(Strategy strategy)
    {
        if (strategy == null) return false;
        
        // 检查战略目标是否达成
        return strategy.progress >= 1.0f;
    }
    
    /// <summary>
    /// 检查战略是否失败
    /// </summary>
    bool IsStrategyFailed(Strategy strategy)
    {
        if (strategy == null) return false;
        
        // 检查战略是否超时
        if (Time.time - strategy.startTime > strategy.maxDuration)
        {
            return true;
        }
        
        // 检查战略条件是否不再满足
        if (!AreStrategyConditionsMet(strategy))
        {
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// 检查战略条件是否满足
    /// </summary>
    bool AreStrategyConditionsMet(Strategy strategy)
    {
        // 检查资源条件
        if (!HasEnoughResourcesForStrategy(strategy))
        {
            return false;
        }
        
        // 检查威胁条件
        if (strategy.requiresLowThreat && GetCurrentThreatLevel() > 0.7f)
        {
            return false;
        }
        
        // 检查时间条件
        if (strategy.requiresEarlyGame && GetGameTime() > 300f)
        {
            return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// 更新战略进度
    /// </summary>
    void UpdateStrategyProgress(Strategy strategy)
    {
        if (strategy == null) return;
        
        // 根据战略类型更新进度
        switch (strategy.type)
        {
            case StrategyType.Defensive:
                strategy.progress = CalculateDefensiveProgress(strategy);
                break;
                
            case StrategyType.Aggressive:
                strategy.progress = CalculateAggressiveProgress(strategy);
                break;
                
            case StrategyType.Expansion:
                strategy.progress = CalculateExpansionProgress(strategy);
                break;
                
            case StrategyType.Economic:
                strategy.progress = CalculateEconomicProgress(strategy);
                break;
        }
    }
    
    /// <summary>
    /// 生成新战略
    /// </summary>
    List<Strategy> GenerateNewStrategies()
    {
        List<Strategy> newStrategies = new List<Strategy>();
        
        // 根据当前情况生成战略
        var currentState = UnifiedAIController.Instance?.GetCurrentState() ?? AIBehaviorState.Defensive;
        var threatAssessment = UnifiedAIController.Instance?.GetThreatAssessment();
        var resourceAssessment = UnifiedAIController.Instance?.GetResourceAssessment();
        
        // 防御战略
        if (threatAssessment?.threatLevel > 0.6f)
        {
            newStrategies.Add(GenerateDefensiveStrategy());
        }
        
        // 攻击战略
        if (resourceAssessment?.resourceStatus == ResourceStatus.High && threatAssessment?.threatLevel < 0.4f)
        {
            newStrategies.Add(GenerateAggressiveStrategy());
        }
        
        // 扩张战略
        if (resourceAssessment?.resourceStatus == ResourceStatus.Medium && threatAssessment?.threatLevel < 0.5f)
        {
            newStrategies.Add(GenerateExpansionStrategy());
        }
        
        // 经济战略
        if (resourceAssessment?.resourceStatus == ResourceStatus.Low)
        {
            newStrategies.Add(GenerateEconomicStrategy());
        }
        
        return newStrategies;
    }
    
    /// <summary>
    /// 生成防御战略
    /// </summary>
    Strategy GenerateDefensiveStrategy()
    {
        return new Strategy
        {
            type = StrategyType.Defensive,
            priority = 9f,
            maxDuration = 120f,
            requiresLowThreat = false,
            requiresEarlyGame = false,
            description = "建立坚固的防御体系",
            objectives = new List<string> { "建造防御塔", "升级防御建筑", "集结防御单位" },
            tactics = new List<TacticType> { TacticType.DefensiveFormation, TacticType.Fortification }
        };
    }
    
    /// <summary>
    /// 生成攻击战略
    /// </summary>
    Strategy GenerateAggressiveStrategy()
    {
        return new Strategy
        {
            type = StrategyType.Aggressive,
            priority = 8f,
            maxDuration = 180f,
            requiresLowThreat = true,
            requiresEarlyGame = false,
            description = "主动攻击敌方基地",
            objectives = new List<string> { "集结攻击单位", "突破敌方防线", "摧毁敌方基地" },
            tactics = new List<TacticType> { TacticType.FrontalAttack, TacticType.Flanking, TacticType.Siege }
        };
    }
    
    /// <summary>
    /// 生成扩张战略
    /// </summary>
    Strategy GenerateExpansionStrategy()
    {
        return new Strategy
        {
            type = StrategyType.Expansion,
            priority = 6f,
            maxDuration = 240f,
            requiresLowThreat = true,
            requiresEarlyGame = false,
            description = "占领中立建筑扩展势力",
            objectives = new List<string> { "占领中立建筑", "建立前哨站", "扩展控制区域" },
            tactics = new List<TacticType> { TacticType.Capture, TacticType.Outpost, TacticType.Control }
        };
    }
    
    /// <summary>
    /// 生成经济战略
    /// </summary>
    Strategy GenerateEconomicStrategy()
    {
        return new Strategy
        {
            type = StrategyType.Economic,
            priority = 7f,
            maxDuration = 300f,
            requiresLowThreat = true,
            requiresEarlyGame = true,
            description = "发展经济基础",
            objectives = new List<string> { "建造生产建筑", "升级基础设施", "增加资源产出" },
            tactics = new List<TacticType> { TacticType.EconomicDevelopment, TacticType.ResourceOptimization }
        };
    }
    
    /// <summary>
    /// 检查是否应该激活战略
    /// </summary>
    bool ShouldActivateStrategy(Strategy strategy)
    {
        if (strategy == null) return false;
        
        // 检查是否已有相同类型的战略
        if (activeStrategies.Any(s => s.type == strategy.type))
        {
            return false;
        }
        
        // 检查战略条件
        if (!AreStrategyConditionsMet(strategy))
        {
            return false;
        }
        
        // 检查优先级
        if (strategy.priority < 5f)
        {
            return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// 激活战略
    /// </summary>
    void ActivateStrategy(Strategy strategy)
    {
        if (strategy == null) return;
        
        strategy.isActive = true;
        strategy.startTime = Time.time;
        strategy.progress = 0f;
        strategy.needsTacticalPlanning = true;
        
        activeStrategies.Add(strategy);
        
        if (enableDebugMode)
        {
            Debug.Log($"AI激活战略: {strategy.type} - {strategy.description}");
        }
        
        OnStrategyActivated?.Invoke(strategy);
    }
    
    /// <summary>
    /// 执行战略
    /// </summary>
    void ExecuteStrategy(Strategy strategy)
    {
        if (strategy == null || !strategy.isActive) return;
        
        // 根据战略类型执行相应行动
        switch (strategy.type)
        {
            case StrategyType.Defensive:
                ExecuteDefensiveStrategy(strategy);
                break;
                
            case StrategyType.Aggressive:
                ExecuteAggressiveStrategy(strategy);
                break;
                
            case StrategyType.Expansion:
                ExecuteExpansionStrategy(strategy);
                break;
                
            case StrategyType.Economic:
                ExecuteEconomicStrategy(strategy);
                break;
        }
    }
    
    /// <summary>
    /// 执行防御战略
    /// </summary>
    void ExecuteDefensiveStrategy(Strategy strategy)
    {
        // 执行防御战术
        ExecuteTacticsOfType(TacticType.DefensiveFormation);
        ExecuteTacticsOfType(TacticType.Fortification);
    }
    
    /// <summary>
    /// 执行攻击战略
    /// </summary>
    void ExecuteAggressiveStrategy(Strategy strategy)
    {
        // 执行攻击战术
        ExecuteTacticsOfType(TacticType.FrontalAttack);
        ExecuteTacticsOfType(TacticType.Flanking);
        ExecuteTacticsOfType(TacticType.Siege);
    }
    
    /// <summary>
    /// 执行扩张战略
    /// </summary>
    void ExecuteExpansionStrategy(Strategy strategy)
    {
        // 执行扩张战术
        ExecuteTacticsOfType(TacticType.Capture);
        ExecuteTacticsOfType(TacticType.Outpost);
        ExecuteTacticsOfType(TacticType.Control);
    }
    
    /// <summary>
    /// 执行经济战略
    /// </summary>
    void ExecuteEconomicStrategy(Strategy strategy)
    {
        // 执行经济战术
        ExecuteTacticsOfType(TacticType.EconomicDevelopment);
        ExecuteTacticsOfType(TacticType.ResourceOptimization);
    }
    
    /// <summary>
    /// 为战略制定战术
    /// </summary>
    void PlanTacticsForStrategy(Strategy strategy)
    {
        if (strategy == null) return;
        
        foreach (var tacticType in strategy.tactics)
        {
            Tactic tactic = GenerateTactic(tacticType, strategy);
            if (tactic != null)
            {
                activeTactics.Add(tactic);
            }
        }
    }
    
    /// <summary>
    /// 生成战术
    /// </summary>
    Tactic GenerateTactic(TacticType tacticType, Strategy parentStrategy)
    {
        Tactic tactic = new Tactic
        {
            type = tacticType,
            parentStrategy = parentStrategy,
            priority = parentStrategy.priority,
            startTime = Time.time,
            maxDuration = 60f,
            isActive = true,
            isCompleted = false
        };
        
        // 根据战术类型设置具体内容
        switch (tacticType)
        {
            case TacticType.DefensiveFormation:
                tactic.description = "建立防御阵型";
                tactic.actions = new List<string> { "集结防御单位", "排列防御阵型", "建立防御线" };
                break;
                
            case TacticType.Fortification:
                tactic.description = "建造防御工事";
                tactic.actions = new List<string> { "建造防御塔", "升级防御建筑", "建立防御网络" };
                break;
                
            case TacticType.FrontalAttack:
                tactic.description = "正面攻击";
                tactic.actions = new List<string> { "集结攻击单位", "正面突破", "攻击敌方基地" };
                break;
                
            case TacticType.Flanking:
                tactic.description = "侧翼攻击";
                tactic.actions = new List<string> { "派遣侧翼单位", "绕后攻击", "分散敌方注意力" };
                break;
                
            case TacticType.Siege:
                tactic.description = "围攻";
                tactic.actions = new List<string> { "包围目标", "持续攻击", "消耗敌方资源" };
                break;
                
            case TacticType.Capture:
                tactic.description = "占领";
                tactic.actions = new List<string> { "派遣占领单位", "占领目标建筑", "建立控制" };
                break;
                
            case TacticType.Outpost:
                tactic.description = "建立前哨";
                tactic.actions = new List<string> { "选择前哨位置", "建造前哨站", "建立控制区域" };
                break;
                
            case TacticType.Control:
                tactic.description = "控制";
                tactic.actions = new List<string> { "控制关键区域", "建立控制网络", "维护控制权" };
                break;
                
            case TacticType.EconomicDevelopment:
                tactic.description = "经济发展";
                tactic.actions = new List<string> { "建造生产建筑", "升级基础设施", "优化资源配置" };
                break;
                
            case TacticType.ResourceOptimization:
                tactic.description = "资源优化";
                tactic.actions = new List<string> { "优化资源产出", "减少资源浪费", "提高资源效率" };
                break;
        }
        
        return tactic;
    }
    
    /// <summary>
    /// 执行战术
    /// </summary>
    void ExecuteTactics()
    {
        var activeTacticsList = activeTactics.Where(t => t.isActive && !t.isCompleted).ToList();
        
        foreach (var tactic in activeTacticsList)
        {
            ExecuteTactic(tactic);
        }
    }
    
    /// <summary>
    /// 执行指定类型的战术
    /// </summary>
    void ExecuteTacticsOfType(TacticType tacticType)
    {
        var tactics = activeTactics.Where(t => t.type == tacticType && t.isActive && !t.isCompleted).ToList();
        
        foreach (var tactic in tactics)
        {
            ExecuteTactic(tactic);
        }
    }
    
    /// <summary>
    /// 执行战术
    /// </summary>
    void ExecuteTactic(Tactic tactic)
    {
        if (tactic == null || !tactic.isActive) return;
        
        // 检查战术是否完成
        if (IsTacticCompleted(tactic))
        {
            CompleteTactic(tactic);
            return;
        }
        
        // 执行战术行动
        ExecuteTacticActions(tactic);
        
        OnTacticExecuted?.Invoke(tactic);
    }
    
    /// <summary>
    /// 执行战术行动
    /// </summary>
    void ExecuteTacticActions(Tactic tactic)
    {
        if (tactic == null) return;
        
        // 根据战术类型执行相应行动
        switch (tactic.type)
        {
            case TacticType.DefensiveFormation:
                ExecuteDefensiveFormationTactic(tactic);
                break;
                
            case TacticType.Fortification:
                ExecuteFortificationTactic(tactic);
                break;
                
            case TacticType.FrontalAttack:
                ExecuteFrontalAttackTactic(tactic);
                break;
                
            case TacticType.Flanking:
                ExecuteFlankingTactic(tactic);
                break;
                
            case TacticType.Siege:
                ExecuteSiegeTactic(tactic);
                break;
                
            case TacticType.Capture:
                ExecuteCaptureTactic(tactic);
                break;
                
            case TacticType.Outpost:
                ExecuteOutpostTactic(tactic);
                break;
                
            case TacticType.Control:
                ExecuteControlTactic(tactic);
                break;
                
            case TacticType.EconomicDevelopment:
                ExecuteEconomicDevelopmentTactic(tactic);
                break;
                
            case TacticType.ResourceOptimization:
                ExecuteResourceOptimizationTactic(tactic);
                break;
        }
    }
    
    /// <summary>
    /// 执行防御阵型战术
    /// </summary>
    void ExecuteDefensiveFormationTactic(Tactic tactic)
    {
        // 调用AI单位控制器执行防御阵型
        if (AIUnitController.Instance != null)
        {
            AIUnitController.Instance.ExecuteDefensiveStrategy();
        }
    }
    
    /// <summary>
    /// 执行防御工事战术
    /// </summary>
    void ExecuteFortificationTactic(Tactic tactic)
    {
        // 调用AI建筑管理器执行防御工事建造
        if (AIBuildingManager.Instance != null)
        {
            AIBuildingManager.Instance.ExecuteDefensiveStrategy();
        }
    }
    
    /// <summary>
    /// 执行正面攻击战术
    /// </summary>
    void ExecuteFrontalAttackTactic(Tactic tactic)
    {
        // 调用AI单位控制器执行正面攻击
        if (AIUnitController.Instance != null)
        {
            AIUnitController.Instance.ExecuteAggressiveStrategy();
        }
    }
    
    /// <summary>
    /// 执行侧翼攻击战术
    /// </summary>
    void ExecuteFlankingTactic(Tactic tactic)
    {
        // 执行侧翼攻击逻辑
        if (enableDebugMode)
        {
            Debug.Log("执行侧翼攻击战术");
        }
    }
    
    /// <summary>
    /// 执行围攻战术
    /// </summary>
    void ExecuteSiegeTactic(Tactic tactic)
    {
        // 执行围攻逻辑
        if (enableDebugMode)
        {
            Debug.Log("执行围攻战术");
        }
    }
    
    /// <summary>
    /// 执行占领战术
    /// </summary>
    void ExecuteCaptureTactic(Tactic tactic)
    {
        // 调用AI单位控制器执行占领
        if (AIUnitController.Instance != null)
        {
            AIUnitController.Instance.ExecuteExpansionStrategy();
        }
    }
    
    /// <summary>
    /// 执行前哨战术
    /// </summary>
    void ExecuteOutpostTactic(Tactic tactic)
    {
        // 调用AI建筑管理器执行前哨建造
        if (AIBuildingManager.Instance != null)
        {
            AIBuildingManager.Instance.ExecuteExpansionStrategy();
        }
    }
    
    /// <summary>
    /// 执行控制战术
    /// </summary>
    void ExecuteControlTactic(Tactic tactic)
    {
        // 执行控制逻辑
        if (enableDebugMode)
        {
            Debug.Log("执行控制战术");
        }
    }
    
    /// <summary>
    /// 执行经济发展战术
    /// </summary>
    void ExecuteEconomicDevelopmentTactic(Tactic tactic)
    {
        // 调用AI建筑管理器执行经济发展
        if (AIBuildingManager.Instance != null)
        {
            AIBuildingManager.Instance.ExecuteDefensiveStrategy(); // 临时使用防御策略
        }
    }
    
    /// <summary>
    /// 执行资源优化战术
    /// </summary>
    void ExecuteResourceOptimizationTactic(Tactic tactic)
    {
        // 执行资源优化逻辑
        if (enableDebugMode)
        {
            Debug.Log("执行资源优化战术");
        }
    }
    
    /// <summary>
    /// 检查战术是否完成
    /// </summary>
    bool IsTacticCompleted(Tactic tactic)
    {
        if (tactic == null) return false;
        
        // 检查战术是否超时
        if (Time.time - tactic.startTime > tactic.maxDuration)
        {
            return true;
        }
        
        // 检查战术目标是否达成
        return tactic.progress >= 1.0f;
    }
    
    /// <summary>
    /// 完成战术
    /// </summary>
    void CompleteTactic(Tactic tactic)
    {
        if (tactic == null) return;
        
        tactic.isCompleted = true;
        tactic.isActive = false;
        
        if (enableDebugMode)
        {
            Debug.Log($"AI完成战术: {tactic.type} - {tactic.description}");
        }
    }
    
    /// <summary>
    /// 完成战略
    /// </summary>
    void CompleteStrategy(Strategy strategy)
    {
        if (strategy == null) return;
        
        strategy.isActive = false;
        strategy.isCompleted = true;
        
        if (enableDebugMode)
        {
            Debug.Log($"AI完成战略: {strategy.type} - {strategy.description}");
        }
        
        OnStrategyCompleted?.Invoke(strategy);
    }
    
    /// <summary>
    /// 失败战略
    /// </summary>
    void FailStrategy(Strategy strategy)
    {
        if (strategy == null) return;
        
        strategy.isActive = false;
        strategy.isFailed = true;
        
        if (enableDebugMode)
        {
            Debug.Log($"AI战略失败: {strategy.type} - {strategy.description}");
        }
    }
    
    /// <summary>
    /// 生成新战略目标
    /// </summary>
    StrategicGoal GenerateNewStrategicGoal()
    {
        StrategicGoal goal = new StrategicGoal();
        
        // 根据当前情况制定目标
        var threatAssessment = UnifiedAIController.Instance?.GetThreatAssessment();
        var resourceAssessment = UnifiedAIController.Instance?.GetResourceAssessment();
        
        if (threatAssessment?.threatLevel > 0.7f)
        {
            goal.goalType = StrategicGoalType.Survival;
            goal.description = "在威胁中生存";
            goal.priority = 10f;
        }
        else if (resourceAssessment?.resourceStatus == ResourceStatus.High)
        {
            goal.goalType = StrategicGoalType.Domination;
            goal.description = "利用资源优势取得胜利";
            goal.priority = 9f;
        }
        else if (resourceAssessment?.resourceStatus == ResourceStatus.Medium)
        {
            goal.goalType = StrategicGoalType.Expansion;
            goal.description = "扩展势力范围";
            goal.priority = 7f;
        }
        else
        {
            goal.goalType = StrategicGoalType.Economic;
            goal.description = "发展经济基础";
            goal.priority = 8f;
        }
        
        goal.startTime = Time.time;
        goal.maxDuration = 300f;
        
        return goal;
    }
    
    /// <summary>
    /// 检查战略目标是否达成
    /// </summary>
    bool IsStrategicGoalAchieved(StrategicGoal goal)
    {
        if (goal == null) return true;
        
        // 检查目标是否超时
        if (Time.time - goal.startTime > goal.maxDuration)
        {
            return true;
        }
        
        // 检查目标是否达成
        switch (goal.goalType)
        {
            case StrategicGoalType.Survival:
                return GetCurrentThreatLevel() < 0.3f;
                
            case StrategicGoalType.Domination:
                return GetResourceAdvantage() > 0.5f;
                
            case StrategicGoalType.Expansion:
                return GetControlledArea() > 0.6f;
                
            case StrategicGoalType.Economic:
                return GetResourceStatus() == ResourceStatus.High;
        }
        
        return false;
    }
    
    /// <summary>
    /// 计算防御进度
    /// </summary>
    float CalculateDefensiveProgress(Strategy strategy)
    {
        // 根据防御建筑数量和单位数量计算进度
        var buildingStats = AIBuildingManager.Instance?.GetBuildingStatistics();
        var unitStats = AIUnitController.Instance?.GetUnitStatistics();
        
        float buildingProgress = buildingStats?.defensiveBuildings / 5f ?? 0f;
        float unitProgress = unitStats?.activeUnits / 10f ?? 0f;
        
        return Mathf.Min(1f, (buildingProgress + unitProgress) / 2f);
    }
    
    /// <summary>
    /// 计算攻击进度
    /// </summary>
    float CalculateAggressiveProgress(Strategy strategy)
    {
        // 根据攻击单位数量和敌方损失计算进度
        var unitStats = AIUnitController.Instance?.GetUnitStatistics();
        
        float unitProgress = unitStats?.activeUnits / 15f ?? 0f;
        float enemyDamage = 0f; // 这里需要根据实际的战斗系统计算
        
        return Mathf.Min(1f, (unitProgress + enemyDamage) / 2f);
    }
    
    /// <summary>
    /// 计算扩张进度
    /// </summary>
    float CalculateExpansionProgress(Strategy strategy)
    {
        // 根据控制的中立建筑数量计算进度
        float controlledBuildings = 0f; // 这里需要根据实际的建筑系统计算
        float maxBuildings = 5f;
        
        return Mathf.Min(1f, controlledBuildings / maxBuildings);
    }
    
    /// <summary>
    /// 计算经济进度
    /// </summary>
    float CalculateEconomicProgress(Strategy strategy)
    {
        // 根据资源产出和建筑数量计算进度
        var resourceAssessment = UnifiedAIController.Instance?.GetResourceAssessment();
        var buildingStats = AIBuildingManager.Instance?.GetBuildingStatistics();
        
        float resourceProgress = resourceAssessment?.resourceStatus == ResourceStatus.High ? 1f : 0.5f;
        float buildingProgress = buildingStats?.totalBuildings / 10f ?? 0f;
        
        return Mathf.Min(1f, (resourceProgress + buildingProgress) / 2f);
    }
    
    /// <summary>
    /// 检查是否有足够资源执行战略
    /// </summary>
    bool HasEnoughResourcesForStrategy(Strategy strategy)
    {
        if (DualResourceSystem.Instance == null) return false;
        
        // 根据战略类型检查资源
        switch (strategy.type)
        {
            case StrategyType.Defensive:
                return DualResourceSystem.Instance.HasEnoughGold(300);
                
            case StrategyType.Aggressive:
                return DualResourceSystem.Instance.HasEnoughGold(500);
                
            case StrategyType.Expansion:
                return DualResourceSystem.Instance.HasEnoughGold(400);
                
            case StrategyType.Economic:
                return DualResourceSystem.Instance.HasEnoughGold(200);
        }
        
        return false;
    }
    
    /// <summary>
    /// 获取当前威胁等级
    /// </summary>
    float GetCurrentThreatLevel()
    {
        var threatAssessment = UnifiedAIController.Instance?.GetThreatAssessment();
        return threatAssessment?.threatLevel ?? 0.5f;
    }
    
    /// <summary>
    /// 获取游戏时间
    /// </summary>
    float GetGameTime()
    {
        return Time.time;
    }
    
    /// <summary>
    /// 获取资源优势
    /// </summary>
    float GetResourceAdvantage()
    {
        // 这里需要根据实际的资源系统计算
        return 0.5f;
    }
    
    /// <summary>
    /// 获取控制区域
    /// </summary>
    float GetControlledArea()
    {
        // 这里需要根据实际的地图系统计算
        return 0.3f;
    }
    
    /// <summary>
    /// 获取资源状态
    /// </summary>
    ResourceStatus GetResourceStatus()
    {
        var resourceAssessment = UnifiedAIController.Instance?.GetResourceAssessment();
        return resourceAssessment?.resourceStatus ?? ResourceStatus.Medium;
    }
    
    /// <summary>
    /// 更新战略统计
    /// </summary>
    void UpdateStrategyStatistics()
    {
        strategyStats.activeStrategies = activeStrategies.Count;
        strategyStats.completedStrategies = activeStrategies.Count(s => s.isCompleted);
        strategyStats.failedStrategies = activeStrategies.Count(s => s.isFailed);
        strategyStats.activeTactics = activeTactics.Count(t => t.isActive && !t.isCompleted);
        strategyStats.currentGoal = currentGoal.goalType;
    }
    
    /// <summary>
    /// 获取活跃战略列表
    /// </summary>
    public List<Strategy> GetActiveStrategies()
    {
        return new List<Strategy>(activeStrategies);
    }
    
    /// <summary>
    /// 获取活跃战术列表
    /// </summary>
    public List<Tactic> GetActiveTactics()
    {
        return new List<Tactic>(activeTactics);
    }
    
    /// <summary>
    /// 获取当前战略目标
    /// </summary>
    public StrategicGoal GetCurrentStrategicGoal()
    {
        return currentGoal;
    }
    
    /// <summary>
    /// 获取战略统计
    /// </summary>
    public StrategyStatistics GetStrategyStatistics()
    {
        return strategyStats;
    }
    
    /// <summary>
    /// 强制激活战略
    /// </summary>
    public void ForceActivateStrategy(Strategy strategy)
    {
        if (strategy != null)
        {
            ActivateStrategy(strategy);
        }
    }
    
    /// <summary>
    /// 取消战略
    /// </summary>
    public void CancelStrategy(Strategy strategy)
    {
        if (strategy != null && activeStrategies.Contains(strategy))
        {
            strategy.isActive = false;
            activeStrategies.Remove(strategy);
        }
    }
}

/// <summary>
/// 战略类型
/// </summary>
public enum StrategyType
{
    Defensive,  // 防御战略
    Aggressive, // 攻击战略
    Expansion,  // 扩张战略
    Economic    // 经济战略
}

/// <summary>
/// 战术类型
/// </summary>
public enum TacticType
{
    DefensiveFormation,    // 防御阵型
    Fortification,         // 防御工事
    FrontalAttack,         // 正面攻击
    Flanking,              // 侧翼攻击
    Siege,                 // 围攻
    Capture,               // 占领
    Outpost,               // 前哨
    Control,               // 控制
    EconomicDevelopment,   // 经济发展
    ResourceOptimization   // 资源优化
}

/// <summary>
/// 战略目标类型
/// </summary>
public enum StrategicGoalType
{
    Survival,   // 生存
    Domination, // 统治
    Expansion,  // 扩张
    Economic    // 经济
}

/// <summary>
/// 战略
/// </summary>
[System.Serializable]
public class Strategy
{
    public StrategyType type;
    public float priority;
    public float maxDuration;
    public bool requiresLowThreat;
    public bool requiresEarlyGame;
    public string description;
    public List<string> objectives;
    public List<TacticType> tactics;
    public bool isActive;
    public bool isCompleted;
    public bool isFailed;
    public float startTime;
    public float progress;
    public bool needsTacticalPlanning;
}

/// <summary>
/// 战术
/// </summary>
[System.Serializable]
public class Tactic
{
    public TacticType type;
    public Strategy parentStrategy;
    public float priority;
    public float maxDuration;
    public string description;
    public List<string> actions;
    public bool isActive;
    public bool isCompleted;
    public float startTime;
    public float progress;
}

/// <summary>
/// 战略目标
/// </summary>
[System.Serializable]
public class StrategicGoal
{
    public StrategicGoalType goalType;
    public string description;
    public float priority;
    public float maxDuration;
    public float startTime;
}

/// <summary>
/// 战略统计
/// </summary>
[System.Serializable]
public class StrategyStatistics
{
    public int activeStrategies;
    public int completedStrategies;
    public int failedStrategies;
    public int activeTactics;
    public StrategicGoalType currentGoal;
}