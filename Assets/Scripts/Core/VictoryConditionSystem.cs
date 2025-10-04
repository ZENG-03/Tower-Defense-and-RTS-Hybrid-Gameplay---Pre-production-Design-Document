using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 胜利条件系统
/// 管理游戏胜利条件检查、游戏结束处理和结果统计
/// </summary>
public class VictoryConditionSystem : MonoBehaviour
{
    [Header("胜利条件配置")]
    public bool enableDebugMode = false;
    public bool enableVictoryEvents = true;
    
    [Header("胜利条件设置")]
    public VictoryConditionType primaryVictoryCondition = VictoryConditionType.DestroyEnemyBase;
    public VictoryConditionType secondaryVictoryCondition = VictoryConditionType.ControlNeutralBuildings;
    public VictoryConditionType tertiaryVictoryCondition = VictoryConditionType.TimeLimit;
    
    [Header("具体条件参数")]
    public float neutralBuildingControlThreshold = 0.75f; // 控制75%中立建筑获胜
    public float timeLimitMinutes = 15f; // 15分钟时间限制
    public float resourceAdvantageThreshold = 0.3f; // 资源优势30%获胜
    
    // 单例模式
    private static VictoryConditionSystem _instance;
    public static VictoryConditionSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<VictoryConditionSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("VictoryConditionSystem");
                    _instance = go.AddComponent<VictoryConditionSystem>();
                }
            }
            return _instance;
        }
    }
    
    // 游戏状态
    private bool gameEnded = false;
    private GameResult gameResult = GameResult.None;
    private float gameStartTime = 0f;
    private float gameEndTime = 0f;
    
    // 统计数据
    private GameStatistics gameStatistics = new GameStatistics();
    
    // 事件系统
    public static System.Action<GameResult, VictoryConditionType> OnGameEnded;
    public static System.Action<VictoryConditionType> OnVictoryConditionMet;
    public static System.Action<float> OnTimeLimitWarning; // 剩余时间警告
    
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
    
    void Start()
    {
        gameStartTime = Time.time;
        gameStatistics.gameStartTime = gameStartTime;
    }
    
    void Update()
    {
        if (!gameEnded)
        {
            CheckVictoryConditions();
            UpdateGameStatistics();
            CheckTimeLimitWarning();
        }
    }
    
    /// <summary>
    /// 检查胜利条件
    /// </summary>
    void CheckVictoryConditions()
    {
        // 检查主要胜利条件
        if (CheckVictoryCondition(primaryVictoryCondition))
        {
            EndGame(GetGameResultFromCondition(primaryVictoryCondition), primaryVictoryCondition);
            return;
        }
        
        // 检查次要胜利条件
        if (CheckVictoryCondition(secondaryVictoryCondition))
        {
            EndGame(GetGameResultFromCondition(secondaryVictoryCondition), secondaryVictoryCondition);
            return;
        }
        
        // 检查第三胜利条件
        if (CheckVictoryCondition(tertiaryVictoryCondition))
        {
            EndGame(GetGameResultFromCondition(tertiaryVictoryCondition), tertiaryVictoryCondition);
            return;
        }
    }
    
    /// <summary>
    /// 检查特定胜利条件
    /// </summary>
    bool CheckVictoryCondition(VictoryConditionType condition)
    {
        switch (condition)
        {
            case VictoryConditionType.DestroyEnemyBase:
                return CheckDestroyEnemyBase();
                
            case VictoryConditionType.ControlNeutralBuildings:
                return CheckControlNeutralBuildings();
                
            case VictoryConditionType.TimeLimit:
                return CheckTimeLimit();
                
            case VictoryConditionType.ResourceAdvantage:
                return CheckResourceAdvantage();
                
            case VictoryConditionType.SurviveWaves:
                return CheckSurviveWaves();
                
            case VictoryConditionType.ReachScore:
                return CheckReachScore();
                
            default:
                return false;
        }
    }
    
    /// <summary>
    /// 检查摧毁敌方基地
    /// </summary>
    bool CheckDestroyEnemyBase()
    {
        // 检查玩家基地是否被摧毁
        Building playerBase = FindPlayerBase();
        if (playerBase == null || playerBase.currentHealth <= 0)
        {
            gameResult = GameResult.PlayerDefeat;
            return true;
        }
        
        // 检查敌方基地是否被摧毁
        Building enemyBase = FindEnemyBase();
        if (enemyBase == null || enemyBase.currentHealth <= 0)
        {
            gameResult = GameResult.PlayerVictory;
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// 检查控制中立建筑
    /// </summary>
    bool CheckControlNeutralBuildings()
    {
        List<Building> neutralBuildings = FindNeutralBuildings();
        if (neutralBuildings.Count == 0) return false;
        
        int playerControlledCount = 0;
        int enemyControlledCount = 0;
        
        foreach (var building in neutralBuildings)
        {
            if (building.currentOwner == Team.Player)
            {
                playerControlledCount++;
            }
            else if (building.currentOwner == Team.Enemy)
            {
                enemyControlledCount++;
            }
        }
        
        float playerControlRatio = (float)playerControlledCount / neutralBuildings.Count;
        float enemyControlRatio = (float)enemyControlledCount / neutralBuildings.Count;
        
        if (playerControlRatio >= neutralBuildingControlThreshold)
        {
            gameResult = GameResult.PlayerVictory;
            return true;
        }
        
        if (enemyControlRatio >= neutralBuildingControlThreshold)
        {
            gameResult = GameResult.PlayerDefeat;
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// 检查时间限制
    /// </summary>
    bool CheckTimeLimit()
    {
        float gameTime = Time.time - gameStartTime;
        float timeLimitSeconds = timeLimitMinutes * 60f;
        
        if (gameTime >= timeLimitSeconds)
        {
            // 时间到达，根据资源优势决定胜负
            float resourceAdvantage = CalculateResourceAdvantage();
            if (resourceAdvantage > resourceAdvantageThreshold)
            {
                gameResult = GameResult.PlayerVictory;
            }
            else if (resourceAdvantage < -resourceAdvantageThreshold)
            {
                gameResult = GameResult.PlayerDefeat;
            }
            else
            {
                gameResult = GameResult.Draw;
            }
            
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// 检查资源优势
    /// </summary>
    bool CheckResourceAdvantage()
    {
        float resourceAdvantage = CalculateResourceAdvantage();
        
        if (resourceAdvantage > resourceAdvantageThreshold)
        {
            gameResult = GameResult.PlayerVictory;
            return true;
        }
        
        if (resourceAdvantage < -resourceAdvantageThreshold)
        {
            gameResult = GameResult.PlayerDefeat;
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// 检查生存波次
    /// </summary>
    bool CheckSurviveWaves()
    {
        // 这里需要根据实际的波次系统实现
        // 临时返回false
        return false;
    }
    
    /// <summary>
    /// 检查达到分数
    /// </summary>
    bool CheckReachScore()
    {
        // 这里需要根据实际的分数系统实现
        // 临时返回false
        return false;
    }
    
    /// <summary>
    /// 计算资源优势
    /// </summary>
    float CalculateResourceAdvantage()
    {
        if (DualResourceSystem.Instance == null) return 0f;
        
        int playerGold = DualResourceSystem.Instance.GetGold();
        int playerTechPoints = DualResourceSystem.Instance.GetTechPoints();
        
        // 这里需要获取敌方资源数据
        // 临时使用固定值
        int enemyGold = 300;
        int enemyTechPoints = 50;
        
        float playerTotalResources = playerGold + playerTechPoints * 10f; // 科技点权重更高
        float enemyTotalResources = enemyGold + enemyTechPoints * 10f;
        
        if (enemyTotalResources == 0) return 0f;
        
        return (playerTotalResources - enemyTotalResources) / enemyTotalResources;
    }
    
    /// <summary>
    /// 检查时间限制警告
    /// </summary>
    void CheckTimeLimitWarning()
    {
        float gameTime = Time.time - gameStartTime;
        float timeLimitSeconds = timeLimitMinutes * 60f;
        float remainingTime = timeLimitSeconds - gameTime;
        
        // 在最后2分钟发出警告
        if (remainingTime <= 120f && remainingTime > 0f)
        {
            OnTimeLimitWarning?.Invoke(remainingTime);
        }
    }
    
    /// <summary>
    /// 更新游戏统计
    /// </summary>
    void UpdateGameStatistics()
    {
        gameStatistics.gameTime = Time.time - gameStartTime;
        gameStatistics.playerGold = DualResourceSystem.Instance != null ? DualResourceSystem.Instance.GetGold() : 0;
        gameStatistics.playerTechPoints = DualResourceSystem.Instance != null ? DualResourceSystem.Instance.GetTechPoints() : 0;
        
        // 更新单位统计
        UpdateUnitStatistics();
        
        // 更新建筑统计
        UpdateBuildingStatistics();
    }
    
    /// <summary>
    /// 更新单位统计
    /// </summary>
    void UpdateUnitStatistics()
    {
        // 这里需要根据实际的单位管理系统实现
        // 临时使用固定值
        gameStatistics.unitsProduced = 10;
        gameStatistics.unitsLost = 3;
        gameStatistics.enemyUnitsKilled = 15;
    }
    
    /// <summary>
    /// 更新建筑统计
    /// </summary>
    void UpdateBuildingStatistics()
    {
        // 这里需要根据实际的建筑管理系统实现
        // 临时使用固定值
        gameStatistics.buildingsBuilt = 5;
        gameStatistics.buildingsUpgraded = 2;
        gameStatistics.neutralBuildingsCaptured = 3;
    }
    
    /// <summary>
    /// 结束游戏
    /// </summary>
    void EndGame(GameResult result, VictoryConditionType condition)
    {
        if (gameEnded) return;
        
        gameEnded = true;
        gameResult = result;
        gameEndTime = Time.time;
        gameStatistics.gameEndTime = gameEndTime;
        gameStatistics.gameResult = result;
        gameStatistics.victoryCondition = condition;
        
        if (enableVictoryEvents)
        {
            OnVictoryConditionMet?.Invoke(condition);
            OnGameEnded?.Invoke(result, condition);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"游戏结束: {result} (胜利条件: {condition})");
        }
        
        // 暂停游戏
        Time.timeScale = 0f;
    }
    
    /// <summary>
    /// 从胜利条件获取游戏结果
    /// </summary>
    GameResult GetGameResultFromCondition(VictoryConditionType condition)
    {
        switch (condition)
        {
            case VictoryConditionType.DestroyEnemyBase:
                return gameResult; // 已经在检查中设置
                
            case VictoryConditionType.ControlNeutralBuildings:
                return gameResult; // 已经在检查中设置
                
            case VictoryConditionType.TimeLimit:
                return gameResult; // 已经在检查中设置
                
            case VictoryConditionType.ResourceAdvantage:
                return gameResult; // 已经在检查中设置
                
            default:
                return GameResult.None;
        }
    }
    
    /// <summary>
    /// 查找玩家基地
    /// </summary>
    Building FindPlayerBase()
    {
        // 这里需要根据实际的建筑管理系统实现
        // 临时返回null
        return null;
    }
    
    /// <summary>
    /// 查找敌方基地
    /// </summary>
    Building FindEnemyBase()
    {
        // 这里需要根据实际的建筑管理系统实现
        // 临时返回null
        return null;
    }
    
    /// <summary>
    /// 查找中立建筑
    /// </summary>
    List<Building> FindNeutralBuildings()
    {
        // 这里需要根据实际的建筑管理系统实现
        // 临时返回空列表
        return new List<Building>();
    }
    
    /// <summary>
    /// 检查游戏是否已结束
    /// </summary>
    public bool IsGameEnded()
    {
        return gameEnded;
    }
    
    /// <summary>
    /// 获取游戏结果
    /// </summary>
    public GameResult GetGameResult()
    {
        return gameResult;
    }
    
    /// <summary>
    /// 获取游戏统计
    /// </summary>
    public GameStatistics GetGameStatistics()
    {
        return gameStatistics;
    }
    
    /// <summary>
    /// 获取游戏时间
    /// </summary>
    public float GetGameTime()
    {
        if (gameEnded)
        {
            return gameEndTime - gameStartTime;
        }
        else
        {
            return Time.time - gameStartTime;
        }
    }
    
    /// <summary>
    /// 获取剩余时间
    /// </summary>
    public float GetRemainingTime()
    {
        float gameTime = Time.time - gameStartTime;
        float timeLimitSeconds = timeLimitMinutes * 60f;
        return Mathf.Max(0f, timeLimitSeconds - gameTime);
    }
    
    /// <summary>
    /// 重置游戏状态
    /// </summary>
    public void ResetGame()
    {
        gameEnded = false;
        gameResult = GameResult.None;
        gameStartTime = Time.time;
        gameEndTime = 0f;
        gameStatistics = new GameStatistics();
        
        Time.timeScale = 1f;
        
        if (enableDebugMode)
        {
            Debug.Log("重置游戏状态");
        }
    }
    
    /// <summary>
    /// 强制结束游戏
    /// </summary>
    public void ForceEndGame(GameResult result, VictoryConditionType condition)
    {
        EndGame(result, condition);
    }
    
    /// <summary>
    /// 设置胜利条件
    /// </summary>
    public void SetVictoryConditions(VictoryConditionType primary, VictoryConditionType secondary, VictoryConditionType tertiary)
    {
        primaryVictoryCondition = primary;
        secondaryVictoryCondition = secondary;
        tertiaryVictoryCondition = tertiary;
        
        if (enableDebugMode)
        {
            Debug.Log($"设置胜利条件: 主要={primary}, 次要={secondary}, 第三={tertiary}");
        }
    }
    
    /// <summary>
    /// 设置时间限制
    /// </summary>
    public void SetTimeLimit(float minutes)
    {
        timeLimitMinutes = minutes;
        
        if (enableDebugMode)
        {
            Debug.Log($"设置时间限制: {minutes} 分钟");
        }
    }
    
    /// <summary>
    /// 设置中立建筑控制阈值
    /// </summary>
    public void SetNeutralBuildingThreshold(float threshold)
    {
        neutralBuildingControlThreshold = Mathf.Clamp01(threshold);
        
        if (enableDebugMode)
        {
            Debug.Log($"设置中立建筑控制阈值: {threshold}");
        }
    }
}

/// <summary>
/// 胜利条件类型
/// </summary>
public enum VictoryConditionType
{
    DestroyEnemyBase,        // 摧毁敌方基地
    ControlNeutralBuildings, // 控制中立建筑
    TimeLimit,              // 时间限制
    ResourceAdvantage,      // 资源优势
    SurviveWaves,           // 生存波次
    ReachScore,             // 达到分数
    None                    // 无
}

/// <summary>
/// 游戏结果
/// </summary>
public enum GameResult
{
    None,           // 无结果
    PlayerVictory,  // 玩家胜利
    PlayerDefeat,   // 玩家失败
    Draw,           // 平局
    Timeout         // 超时
}

/// <summary>
/// 团队
/// </summary>
public enum Team
{
    Player,
    Enemy,
    Neutral
}

/// <summary>
/// 游戏统计
/// </summary>
[System.Serializable]
public class GameStatistics
{
    public float gameStartTime;
    public float gameEndTime;
    public float gameTime;
    public GameResult gameResult;
    public VictoryConditionType victoryCondition;
    
    // 资源统计
    public int playerGold;
    public int playerTechPoints;
    public int enemyGold;
    public int enemyTechPoints;
    
    // 单位统计
    public int unitsProduced;
    public int unitsLost;
    public int enemyUnitsKilled;
    
    // 建筑统计
    public int buildingsBuilt;
    public int buildingsUpgraded;
    public int buildingsDestroyed;
    public int neutralBuildingsCaptured;
    
    // 战斗统计
    public int totalDamageDealt;
    public int totalDamageReceived;
    public int totalAttacks;
    public int totalHits;
    public float accuracy;
    
    // 效率统计
    public float goldPerMinute;
    public float techPointsPerMinute;
    public float unitsPerMinute;
    public float buildingsPerMinute;
}
