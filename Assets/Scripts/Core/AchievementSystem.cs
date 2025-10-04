using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 成就系统
/// 管理游戏的成就定义、进度追踪、解锁和奖励
/// </summary>
public class AchievementSystem : MonoBehaviour
{
    [Header("成就系统配置")]
    public bool enableDebugMode = false;
    public bool enableAchievements = true;
    public float achievementCheckInterval = 1f; // 成就检查间隔（秒）
    
    [Header("成就数据")]
    public AchievementDatabase achievementDatabase;
    
    // 单例模式
    private static AchievementSystem _instance;
    public static AchievementSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<AchievementSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("AchievementSystem");
                    _instance = go.AddComponent<AchievementSystem>();
                }
            }
            return _instance;
        }
    }
    
    // 成就数据
    private Dictionary<AchievementType, Achievement> achievements = new Dictionary<AchievementType, Achievement>();
    private List<Achievement> unlockedAchievements = new List<Achievement>();
    private List<Achievement> inProgressAchievements = new List<Achievement>();
    private AchievementStatistics achievementStats = new AchievementStatistics();
    
    // 事件系统
    public static System.Action<Achievement> OnAchievementUnlocked;
    public static System.Action<Achievement, float> OnAchievementProgressUpdated;
    public static System.Action<Achievement> OnAchievementRewardClaimed;
    
    // 成就链和隐藏成就
    private Dictionary<AchievementType, List<AchievementType>> achievementChains = new Dictionary<AchievementType, List<AchievementType>>();
    private List<AchievementType> hiddenAchievements = new List<AchievementType>();
    private Dictionary<AchievementType, System.Func<bool>> dynamicConditions = new Dictionary<AchievementType, System.Func<bool>>();
    
    // 新增事件
    public static System.Action<Achievement> OnAchievementChainCompleted;
    public static System.Action<Achievement> OnHiddenAchievementRevealed;
    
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
        
        // 初始化成就数据库
        InitializeAchievementDatabase();
    }
    
    void Start()
    {
        LoadAchievementData();
        StartAchievementTracking();
    }
    
    void Update()
    {
        if (enableAchievements)
        {
            CheckAchievementProgress();
        }
    }
    
    /// <summary>
    /// 初始化成就数据库
    /// </summary>
    void InitializeAchievementDatabase()
    {
        achievements.Clear();
        
        // 战斗类成就
        AddAchievement(AchievementType.FirstKill, new Achievement
        {
            type = AchievementType.FirstKill,
            name = "初试锋芒",
            description = "击杀第一个敌人",
            category = AchievementCategory.Combat,
            difficulty = AchievementDifficulty.Easy,
            progress = 0f,
            targetValue = 1f,
            isUnlocked = false,
            rewards = new List<AchievementReward>
            {
                new AchievementReward { type = RewardType.Gold, value = 100 },
                new AchievementReward { type = RewardType.TechPoints, value = 20 }
            }
        });
        
        AddAchievement(AchievementType.KillStreak, new Achievement
        {
            type = AchievementType.KillStreak,
            name = "连击大师",
            description = "连续击杀10个敌人",
            category = AchievementCategory.Combat,
            difficulty = AchievementDifficulty.Medium,
            progress = 0f,
            targetValue = 10f,
            isUnlocked = false,
            rewards = new List<AchievementReward>
            {
                new AchievementReward { type = RewardType.Gold, value = 500 },
                new AchievementReward { type = RewardType.TechPoints, value = 100 }
            }
        });
        
        AddAchievement(AchievementType.DestroyBuildings, new Achievement
        {
            type = AchievementType.DestroyBuildings,
            name = "拆迁专家",
            description = "摧毁50座建筑",
            category = AchievementCategory.Combat,
            difficulty = AchievementDifficulty.Hard,
            progress = 0f,
            targetValue = 50f,
            isUnlocked = false,
            rewards = new List<AchievementReward>
            {
                new AchievementReward { type = RewardType.Gold, value = 1000 },
                new AchievementReward { type = RewardType.TechPoints, value = 200 }
            }
        });
        
        // 建造类成就
        AddAchievement(AchievementType.FirstBuilding, new Achievement
        {
            type = AchievementType.FirstBuilding,
            name = "建筑师",
            description = "建造第一座建筑",
            category = AchievementCategory.Building,
            difficulty = AchievementDifficulty.Easy,
            progress = 0f,
            targetValue = 1f,
            isUnlocked = false,
            rewards = new List<AchievementReward>
            {
                new AchievementReward { type = RewardType.Gold, value = 200 },
                new AchievementReward { type = RewardType.TechPoints, value = 50 }
            }
        });
        
        AddAchievement(AchievementType.BuildAllTypes, new Achievement
        {
            type = AchievementType.BuildAllTypes,
            name = "全能建造者",
            description = "建造所有类型的建筑",
            category = AchievementCategory.Building,
            difficulty = AchievementDifficulty.Medium,
            progress = 0f,
            targetValue = 8f, // 假设有8种建筑类型
            isUnlocked = false,
            rewards = new List<AchievementReward>
            {
                new AchievementReward { type = RewardType.Gold, value = 800 },
                new AchievementReward { type = RewardType.TechPoints, value = 150 }
            }
        });
        
        // 科技类成就
        AddAchievement(AchievementType.FirstTech, new Achievement
        {
            type = AchievementType.FirstTech,
            name = "科技先锋",
            description = "解锁第一项科技",
            category = AchievementCategory.Tech,
            difficulty = AchievementDifficulty.Easy,
            progress = 0f,
            targetValue = 1f,
            isUnlocked = false,
            rewards = new List<AchievementReward>
            {
                new AchievementReward { type = RewardType.Gold, value = 150 },
                new AchievementReward { type = RewardType.TechPoints, value = 30 }
            }
        });
        
        AddAchievement(AchievementType.CompleteTechTree, new Achievement
        {
            type = AchievementType.CompleteTechTree,
            name = "科技大师",
            description = "解锁所有科技",
            category = AchievementCategory.Tech,
            difficulty = AchievementDifficulty.Hard,
            progress = 0f,
            targetValue = 13f, // 假设有13项科技
            isUnlocked = false,
            rewards = new List<AchievementReward>
            {
                new AchievementReward { type = RewardType.Gold, value = 2000 },
                new AchievementReward { type = RewardType.TechPoints, value = 500 }
            }
        });
        
        // 基地类成就
        AddAchievement(AchievementType.BaseUpgrade, new Achievement
        {
            type = AchievementType.BaseUpgrade,
            name = "基地升级者",
            description = "将基地升级到最高等级",
            category = AchievementCategory.Base,
            difficulty = AchievementDifficulty.Medium,
            progress = 0f,
            targetValue = 5f, // 假设最高等级为5
            isUnlocked = false,
            rewards = new List<AchievementReward>
            {
                new AchievementReward { type = RewardType.Gold, value = 1500 },
                new AchievementReward { type = RewardType.TechPoints, value = 300 }
            }
        });
        
        // 占领类成就
        AddAchievement(AchievementType.CaptureBuildings, new Achievement
        {
            type = AchievementType.CaptureBuildings,
            name = "征服者",
            description = "占领10座中立建筑",
            category = AchievementCategory.Capture,
            difficulty = AchievementDifficulty.Medium,
            progress = 0f,
            targetValue = 10f,
            isUnlocked = false,
            rewards = new List<AchievementReward>
            {
                new AchievementReward { type = RewardType.Gold, value = 1000 },
                new AchievementReward { type = RewardType.TechPoints, value = 200 }
            }
        });
        
        // 时间类成就
        AddAchievement(AchievementType.QuickVictory, new Achievement
        {
            type = AchievementType.QuickVictory,
            name = "闪电战",
            description = "在5分钟内获得胜利",
            category = AchievementCategory.Time,
            difficulty = AchievementDifficulty.Hard,
            progress = 0f,
            targetValue = 300f, // 5分钟 = 300秒
            isUnlocked = false,
            rewards = new List<AchievementReward>
            {
                new AchievementReward { type = RewardType.Gold, value = 1500 },
                new AchievementReward { type = RewardType.TechPoints, value = 400 }
            }
        });
        
        // 特殊成就
        AddAchievement(AchievementType.PerfectGame, new Achievement
        {
            type = AchievementType.PerfectGame,
            name = "完美游戏",
            description = "在不损失任何单位的情况下获胜",
            category = AchievementCategory.Special,
            difficulty = AchievementDifficulty.Extreme,
            progress = 0f,
            targetValue = 1f,
            isUnlocked = false,
            rewards = new List<AchievementReward>
            {
                new AchievementReward { type = RewardType.Gold, value = 3000 },
                new AchievementReward { type = RewardType.TechPoints, value = 800 }
            }
        });
        
        if (enableDebugMode)
        {
            Debug.Log($"成就数据库初始化完成，共 {achievements.Count} 项成就");
        }
    }
    
    /// <summary>
    /// 添加成就
    /// </summary>
    void AddAchievement(AchievementType type, Achievement achievement)
    {
        achievements[type] = achievement;
    }
    
    /// <summary>
    /// 开始成就追踪
    /// </summary>
    void StartAchievementTracking()
    {
        // 设置事件监听器
        UnifiedAttackSystem.OnDamageDealt += OnDamageDealt;
        BuildingUpgradeSystem.OnBuildingUpgraded += OnBuildingUpgraded;
        TechUnlockSystem.OnTechUnlocked += OnTechUnlocked;
        BaseUpgradeSystem.OnBaseLevelChanged += OnBaseLevelChanged;
        NeutralBuildingCaptureSystem.OnBuildingCaptured += OnBuildingCaptured;
        VictoryConditionSystem.OnGameEnded += OnGameEnded;
        
        // 初始化进行中的成就列表
        UpdateInProgressAchievements();
    }
    
    /// <summary>
    /// 检查成就进度
    /// </summary>
    void CheckAchievementProgress()
    {
        foreach (var achievement in inProgressAchievements.ToList())
        {
            if (achievement.isUnlocked) continue;
            
            float newProgress = CalculateAchievementProgress(achievement);
            
            if (Mathf.Abs(newProgress - achievement.progress) > 0.01f)
            {
                achievement.progress = newProgress;
                OnAchievementProgressUpdated?.Invoke(achievement, achievement.progress);
                
                // 检查是否解锁
                if (achievement.progress >= achievement.targetValue)
                {
                    UnlockAchievement(achievement);
                }
            }
        }
    }
    
    /// <summary>
    /// 计算成就进度
    /// </summary>
    float CalculateAchievementProgress(Achievement achievement)
    {
        switch (achievement.type)
        {
            case AchievementType.FirstKill:
                return GetTotalKills() >= 1 ? 1f : 0f;
                
            case AchievementType.KillStreak:
                return Mathf.Min(GetCurrentKillStreak() / achievement.targetValue, 1f);
                
            case AchievementType.DestroyBuildings:
                return Mathf.Min(GetDestroyedBuildings() / achievement.targetValue, 1f);
                
            case AchievementType.FirstBuilding:
                return GetBuiltBuildings() >= 1 ? 1f : 0f;
                
            case AchievementType.BuildAllTypes:
                return Mathf.Min(GetUniqueBuildingTypes() / achievement.targetValue, 1f);
                
            case AchievementType.FirstTech:
                return GetUnlockedTechs() >= 1 ? 1f : 0f;
                
            case AchievementType.CompleteTechTree:
                return Mathf.Min(GetUnlockedTechs() / achievement.targetValue, 1f);
                
            case AchievementType.BaseUpgrade:
                return Mathf.Min(GetBaseLevel() / achievement.targetValue, 1f);
                
            case AchievementType.CaptureBuildings:
                return Mathf.Min(GetCapturedBuildings() / achievement.targetValue, 1f);
                
            case AchievementType.QuickVictory:
                return GetQuickVictoryAchieved() ? 1f : 0f;
                
            case AchievementType.PerfectGame:
                return GetPerfectGameAchieved() ? 1f : 0f;
                
            default:
                return 0f;
        }
    }
    
    /// <summary>
    /// 解锁成就
    /// </summary>
    void UnlockAchievement(Achievement achievement)
    {
        if (achievement.isUnlocked) return;
        
        achievement.isUnlocked = true;
        unlockedAchievements.Add(achievement);
        inProgressAchievements.Remove(achievement);
        
        // 发放奖励
        ClaimAchievementRewards(achievement);
        
        if (enableDebugMode)
        {
            Debug.Log($"成就解锁: {achievement.name} - {achievement.description}");
        }
        
        OnAchievementUnlocked?.Invoke(achievement);
        
        // 显示成就解锁通知
        if (GameMainUI.Instance != null)
        {
            GameMainUI.Instance.ShowNotification($"成就解锁: {achievement.name}");
        }
        
        // 检查成就链
        CheckAchievementChains(achievement);
        
        // 检查动态成就
        CheckDynamicAchievements();
    }
    
    /// <summary>
    /// 领取成就奖励
    /// </summary>
    void ClaimAchievementRewards(Achievement achievement)
    {
        if (achievement.rewards == null) return;
        
        foreach (var reward in achievement.rewards)
        {
            ApplyAchievementReward(reward);
        }
        
        OnAchievementRewardClaimed?.Invoke(achievement);
        
        if (enableDebugMode)
        {
            Debug.Log($"成就奖励已发放: {achievement.name}");
        }
    }
    
    /// <summary>
    /// 应用成就奖励
    /// </summary>
    void ApplyAchievementReward(AchievementReward reward)
    {
        switch (reward.type)
        {
            case RewardType.Gold:
                if (DualResourceSystem.Instance != null)
                {
                    DualResourceSystem.Instance.AddGold((int)reward.value, $"成就奖励: {reward.type}");
                }
                break;
                
            case RewardType.TechPoints:
                if (DualResourceSystem.Instance != null)
                {
                    DualResourceSystem.Instance.AddTechPoints((int)reward.value, $"成就奖励: {reward.type}");
                }
                break;
                
            case RewardType.Experience:
                // 这里需要根据实际的经验系统实现
                break;
                
            case RewardType.UnlockItem:
                // 这里需要根据实际的物品系统实现
                break;
        }
    }
    
    /// <summary>
    /// 更新进行中的成就列表
    /// </summary>
    void UpdateInProgressAchievements()
    {
        inProgressAchievements.Clear();
        
        foreach (var kvp in achievements)
        {
            if (!kvp.Value.isUnlocked)
            {
                inProgressAchievements.Add(kvp.Value);
            }
        }
    }
    
    // 事件处理方法
    void OnDamageDealt(Unit attacker, Unit target, float damage)
    {
        // 更新战斗相关成就进度
        UpdateCombatAchievements();
    }
    
    void OnBuildingUpgraded(Building building, int newLevel)
    {
        // 更新建造相关成就进度
        UpdateBuildingAchievements();
    }
    
    void OnTechUnlocked(TechType techType)
    {
        // 更新科技相关成就进度
        UpdateTechAchievements();
    }
    
    void OnBaseLevelChanged(int newLevel)
    {
        // 更新基地相关成就进度
        UpdateBaseAchievements();
    }
    
    void OnBuildingCaptured(Building building, Team newOwner)
    {
        // 更新占领相关成就进度
        UpdateCaptureAchievements();
    }
    
    void OnGameEnded(GameResult result, VictoryConditionType condition)
    {
        // 更新游戏结束相关成就进度
        UpdateGameEndAchievements(result);
    }
    
    // 成就进度更新方法
    void UpdateCombatAchievements()
    {
        // 这里需要根据实际的战斗统计更新成就进度
    }
    
    void UpdateBuildingAchievements()
    {
        // 这里需要根据实际的建筑统计更新成就进度
    }
    
    void UpdateTechAchievements()
    {
        // 这里需要根据实际的科技统计更新成就进度
    }
    
    void UpdateBaseAchievements()
    {
        // 这里需要根据实际的基地统计更新成就进度
    }
    
    void UpdateCaptureAchievements()
    {
        // 这里需要根据实际的占领统计更新成就进度
    }
    
    void UpdateGameEndAchievements(GameResult result)
    {
        // 这里需要根据实际的游戏结果更新成就进度
    }
    
    // 统计数据获取方法
    int GetTotalKills()
    {
        // 这里需要根据实际的战斗统计返回击杀数量
        return 0;
    }
    
    int GetCurrentKillStreak()
    {
        // 这里需要根据实际的战斗统计返回当前连击数
        return 0;
    }
    
    int GetDestroyedBuildings()
    {
        // 这里需要根据实际的建筑统计返回摧毁建筑数量
        return 0;
    }
    
    int GetBuiltBuildings()
    {
        // 这里需要根据实际的建筑统计返回建造建筑数量
        return 0;
    }
    
    int GetUniqueBuildingTypes()
    {
        // 这里需要根据实际的建筑统计返回建造的建筑类型数量
        return 0;
    }
    
    int GetUnlockedTechs()
    {
        if (TechUnlockSystem.Instance != null)
        {
            return TechUnlockSystem.Instance.GetUnlockedTechs().Count;
        }
        return 0;
    }
    
    int GetBaseLevel()
    {
        if (BaseUpgradeSystem.Instance != null)
        {
            return BaseUpgradeSystem.Instance.GetCurrentBaseLevel();
        }
        return 1;
    }
    
    int GetCapturedBuildings()
    {
        if (NeutralBuildingCaptureSystem.Instance != null)
        {
            var stats = NeutralBuildingCaptureSystem.Instance.GetCaptureStatistics();
            return stats.playerControlledBuildings;
        }
        return 0;
    }
    
    bool GetQuickVictoryAchieved()
    {
        // 这里需要根据实际的游戏时间判断是否快速胜利
        return false;
    }
    
    bool GetPerfectGameAchieved()
    {
        // 这里需要根据实际的游戏结果判断是否完美游戏
        return false;
    }
    
    /// <summary>
    /// 获取成就
    /// </summary>
    public Achievement GetAchievement(AchievementType type)
    {
        if (achievements.ContainsKey(type))
        {
            return achievements[type];
        }
        return null;
    }
    
    /// <summary>
    /// 获取所有成就
    /// </summary>
    public Dictionary<AchievementType, Achievement> GetAllAchievements()
    {
        return new Dictionary<AchievementType, Achievement>(achievements);
    }
    
    /// <summary>
    /// 获取已解锁的成就
    /// </summary>
    public List<Achievement> GetUnlockedAchievements()
    {
        return new List<Achievement>(unlockedAchievements);
    }
    
    /// <summary>
    /// 获取进行中的成就
    /// </summary>
    public List<Achievement> GetInProgressAchievements()
    {
        return new List<Achievement>(inProgressAchievements);
    }
    
    /// <summary>
    /// 获取成就统计
    /// </summary>
    public AchievementStatistics GetAchievementStatistics()
    {
        achievementStats.totalAchievements = achievements.Count;
        achievementStats.unlockedAchievements = unlockedAchievements.Count;
        achievementStats.inProgressAchievements = inProgressAchievements.Count;
        achievementStats.completionRate = (float)unlockedAchievements.Count / achievements.Count;
        
        return achievementStats;
    }
    
    /// <summary>
    /// 重置成就系统
    /// </summary>
    public void ResetAchievementSystem()
    {
        unlockedAchievements.Clear();
        inProgressAchievements.Clear();
        
        foreach (var kvp in achievements)
        {
            kvp.Value.isUnlocked = false;
            kvp.Value.progress = 0f;
        }
        
        UpdateInProgressAchievements();
        
        if (enableDebugMode)
        {
            Debug.Log("成就系统重置");
        }
    }
    
    /// <summary>
    /// 保存成就数据
    /// </summary>
    public AchievementSaveData SaveAchievementData()
    {
        return new AchievementSaveData
        {
            unlockedAchievements = unlockedAchievements.Select(a => a.type).ToArray(),
            achievementProgress = achievements.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.progress)
        };
    }
    
    /// <summary>
    /// 加载成就数据
    /// </summary>
    public void LoadAchievementData(AchievementSaveData data = null)
    {
        if (data == null) return;
        
        // 重置所有成就
        foreach (var kvp in achievements)
        {
            kvp.Value.isUnlocked = false;
            kvp.Value.progress = 0f;
        }
        
        unlockedAchievements.Clear();
        
        // 恢复已解锁的成就
        if (data.unlockedAchievements != null)
        {
            foreach (var type in data.unlockedAchievements)
            {
                if (achievements.ContainsKey(type))
                {
                    achievements[type].isUnlocked = true;
                    unlockedAchievements.Add(achievements[type]);
                }
            }
        }
        
        // 恢复成就进度
        if (data.achievementProgress != null)
        {
            foreach (var kvp in data.achievementProgress)
            {
                if (achievements.ContainsKey(kvp.Key))
                {
                    achievements[kvp.Key].progress = kvp.Value;
                }
            }
        }
        
        UpdateInProgressAchievements();
        
        if (enableDebugMode)
        {
            Debug.Log($"加载成就数据: {unlockedAchievements.Count} 已解锁, {inProgressAchievements.Count} 进行中");
        }
    }
    
    void OnDestroy()
    {
        // 移除事件监听器
        UnifiedAttackSystem.OnDamageDealt -= OnDamageDealt;
        BuildingUpgradeSystem.OnBuildingUpgraded -= OnBuildingUpgraded;
        TechUnlockSystem.OnTechUnlocked -= OnTechUnlocked;
        BaseUpgradeSystem.OnBaseLevelChanged -= OnBaseLevelChanged;
        NeutralBuildingCaptureSystem.OnBuildingCaptured -= OnBuildingCaptured;
        VictoryConditionSystem.OnGameEnded -= OnGameEnded;
    }
    
    /// <summary>
    /// 检查成就链
    /// </summary>
    void CheckAchievementChains(Achievement achievement)
    {
        if (achievementChains.ContainsKey(achievement.type))
        {
            foreach (var chainedAchievementType in achievementChains[achievement.type])
            {
                if (achievements.ContainsKey(chainedAchievementType))
                {
                    var chainedAchievement = achievements[chainedAchievementType];
                    
                    // 如果所有前置成就都已解锁，则解锁该成就
                    if (chainedAchievement.prerequisites.All(p => unlockedAchievements.Any(u => u.type == p)))
                    {
                        UnlockAchievement(chainedAchievement);
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// 检查动态成就
    /// </summary>
    void CheckDynamicAchievements()
    {
        foreach (var kvp in dynamicConditions)
        {
            if (!achievements[kvp.Key].isUnlocked && kvp.Value.Invoke())
            {
                UnlockAchievement(achievements[kvp.Key]);
            }
        }
    }
}

/// <summary>
/// 成就类型
/// </summary>
public enum AchievementType
{
    // 战斗类
    FirstKill,
    KillStreak,
    DestroyBuildings,
    
    // 建造类
    FirstBuilding,
    BuildAllTypes,
    
    // 科技类
    FirstTech,
    CompleteTechTree,
    
    // 基地类
    BaseUpgrade,
    
    // 占领类
    CaptureBuildings,
    
    // 时间类
    QuickVictory,
    
    // 特殊类
    PerfectGame
}

/// <summary>
/// 成就分类
/// </summary>
public enum AchievementCategory
{
    Combat,
    Building,
    Tech,
    Base,
    Capture,
    Time,
    Special
}

/// <summary>
/// 成就难度
/// </summary>
public enum AchievementDifficulty
{
    Easy,
    Medium,
    Hard,
    Extreme
}

/// <summary>
/// 奖励类型
/// </summary>
public enum RewardType
{
    Gold,
    TechPoints,
    Experience,
    UnlockItem
}

/// <summary>
/// 成就
/// </summary>
[System.Serializable]
public class Achievement
{
    public AchievementType type;
    public string name;
    public string description;
    public AchievementCategory category;
    public AchievementDifficulty difficulty;
    public float progress;
    public float targetValue;
    public bool isUnlocked;
    public List<AchievementReward> rewards;
    public System.DateTime unlockTime;
    public List<AchievementType> prerequisites; // 前置成就
}

/// <summary>
/// 成就奖励
/// </summary>
[System.Serializable]
public class AchievementReward
{
    public RewardType type;
    public float value;
    public string description;
}

/// <summary>
/// 成就统计
/// </summary>
[System.Serializable]
public class AchievementStatistics
{
    public int totalAchievements;
    public int unlockedAchievements;
    public int inProgressAchievements;
    public float completionRate;
}

/// <summary>
/// 成就保存数据
/// </summary>
[System.Serializable]
public class AchievementSaveData
{
    public AchievementType[] unlockedAchievements;
    public Dictionary<AchievementType, float> achievementProgress;
}
