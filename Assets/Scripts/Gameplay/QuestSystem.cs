using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/// <summary>
/// 任务系统
/// 管理游戏中的各种任务，包括主线任务、支线任务、日常任务等
/// </summary>
public class QuestSystem : MonoBehaviour
{
    [Header("任务系统配置")]
    public bool enableQuestSystem = true;
    public bool enableDebugMode = false;
    public float questUpdateInterval = 1f; // 任务更新间隔（秒）

    [Header("任务配置")]
    public int maxActiveQuests = 5;
    public int maxCompletedQuests = 50;
    public bool autoAcceptMainQuests = true;

    // 单例模式
    private static QuestSystem _instance;
    public static QuestSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<QuestSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("QuestSystem");
                    _instance = go.AddComponent<QuestSystem>();
                }
            }
            return _instance;
        }
    }

    // 任务数据
    private List<Quest> availableQuests = new List<Quest>();
    private List<Quest> activeQuests = new List<Quest>();
    private List<Quest> completedQuests = new List<Quest>();
    private Dictionary<string, QuestTemplate> questTemplates = new Dictionary<string, QuestTemplate>();

    // 任务进度跟踪
    private Dictionary<string, QuestProgress> questProgresses = new Dictionary<string, QuestProgress>();

    // 任务统计
    private QuestMetrics questMetrics = new QuestMetrics();

    // 事件系统
    public static System.Action<Quest> OnQuestAccepted;
    public static System.Action<Quest> OnQuestCompleted;
    public static System.Action<Quest> OnQuestFailed;
    public static System.Action<QuestObjective> OnObjectiveUpdated;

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

        InitializeQuestTemplates();
        InitializeDefaultQuests();
    }

    void Start()
    {
        StartCoroutine(QuestUpdateLoop());
        SetupEventListeners();
    }

    /// <summary>
    /// 初始化任务模板
    /// </summary>
    void InitializeQuestTemplates()
    {
        questTemplates.Clear();

        // 主线任务模板
        questTemplates["main_tutorial"] = new QuestTemplate
        {
            id = "main_tutorial",
            title = "新手教程",
            description = "学习游戏基础操作",
            type = QuestType.Main,
            difficulty = QuestDifficulty.Easy,
            estimatedTime = 300, // 5分钟
            objectives = new List<QuestObjectiveTemplate>
            {
                new QuestObjectiveTemplate
                {
                    id = "build_first_building",
                    description = "建造第一个建筑",
                    type = ObjectiveType.BuildBuilding,
                    targetType = "barracks",
                    targetCount = 1
                },
                new QuestObjectiveTemplate
                {
                    id = "train_first_unit",
                    description = "训练第一个单位",
                    type = ObjectiveType.TrainUnit,
                    targetType = "warrior",
                    targetCount = 1
                }
            },
            rewards = new QuestRewards
            {
                experience = 100,
                currencies = new Dictionary<CurrencyType, int> { { CurrencyType.SoftCurrency, 500 } },
                items = new List<string> { "starter_pack" }
            }
        };

        questTemplates["main_defend_base"] = new QuestTemplate
        {
            id = "main_defend_base",
            title = "保卫基地",
            description = "抵御敌人的第一次进攻",
            type = QuestType.Main,
            difficulty = QuestDifficulty.Medium,
            estimatedTime = 600, // 10分钟
            objectives = new List<QuestObjectiveTemplate>
            {
                new QuestObjectiveTemplate
                {
                    id = "survive_waves",
                    description = "存活指定波数",
                    type = ObjectiveType.SurviveWaves,
                    targetCount = 5
                }
            },
            rewards = new QuestRewards
            {
                experience = 250,
                currencies = new Dictionary<CurrencyType, int> { { CurrencyType.SoftCurrency, 1000 } }
            }
        };

        // 日常任务模板
        questTemplates["daily_resource_gather"] = new QuestTemplate
        {
            id = "daily_resource_gather",
            title = "资源收集",
            description = "收集指定数量的资源",
            type = QuestType.Daily,
            difficulty = QuestDifficulty.Easy,
            estimatedTime = 1800, // 30分钟
            objectives = new List<QuestObjectiveTemplate>
            {
                new QuestObjectiveTemplate
                {
                    id = "gather_gold",
                    description = "收集黄金",
                    type = ObjectiveType.GatherResource,
                    targetType = "gold",
                    targetCount = 1000
                }
            },
            rewards = new QuestRewards
            {
                experience = 50,
                currencies = new Dictionary<CurrencyType, int> { { CurrencyType.SoftCurrency, 200 } }
            }
        };

        // 成就任务模板
        questTemplates["achievement_first_victory"] = new QuestTemplate
        {
            id = "achievement_first_victory",
            title = "首胜",
            description = "赢得第一场胜利",
            type = QuestType.Achievement,
            difficulty = QuestDifficulty.Easy,
            estimatedTime = 900, // 15分钟
            objectives = new List<QuestObjectiveTemplate>
            {
                new QuestObjectiveTemplate
                {
                    id = "win_first_game",
                    description = "赢得一场游戏",
                    type = ObjectiveType.WinGame,
                    targetCount = 1
                }
            },
            rewards = new QuestRewards
            {
                experience = 150,
                currencies = new Dictionary<CurrencyType, int> { { CurrencyType.Tokens, 10 } }
            }
        };
    }

    /// <summary>
    /// 初始化默认任务
    /// </summary>
    void InitializeDefaultQuests()
    {
        // 添加新手教程任务
        if (autoAcceptMainQuests)
        {
            AcceptQuest("main_tutorial");
        }

        // 添加一些可用任务
        AddAvailableQuest(CreateQuestFromTemplate("main_defend_base"));
        AddAvailableQuest(CreateQuestFromTemplate("daily_resource_gather"));
        AddAvailableQuest(CreateQuestFromTemplate("achievement_first_victory"));
    }

    /// <summary>
    /// 从模板创建任务
    /// </summary>
    Quest CreateQuestFromTemplate(string templateId)
    {
        if (!questTemplates.ContainsKey(templateId))
        {
            return null;
        }

        QuestTemplate template = questTemplates[templateId];
        Quest quest = new Quest
        {
            id = System.Guid.NewGuid().ToString(),
            templateId = templateId,
            title = template.title,
            description = template.description,
            type = template.type,
            difficulty = template.difficulty,
            status = QuestStatus.Available,
            objectives = new List<QuestObjective>(),
            rewards = template.rewards,
            timeLimit = template.estimatedTime,
            startTime = 0f
        };

        // 创建任务目标
        foreach (QuestObjectiveTemplate objTemplate in template.objectives)
        {
            QuestObjective objective = new QuestObjective
            {
                id = objTemplate.id,
                description = objTemplate.description,
                type = objTemplate.type,
                targetType = objTemplate.targetType,
                targetCount = objTemplate.targetCount,
                currentCount = 0,
                isCompleted = false
            };
            quest.objectives.Add(objective);
        }

        return quest;
    }

    /// <summary>
    /// 设置事件监听器
    /// </summary>
    void SetupEventListeners()
    {
        // 游戏事件
        VictoryConditionSystem.OnGameEnded += OnGameEnded;

        // 建筑事件
        BuildingUpgradeSystem.OnBuildingConstructed += OnBuildingConstructed;

        // 单位事件
        // 注册单位训练事件等

        // 经济事件
        EconomySystem.OnResourceChanged += OnResourceChanged;
    }

    /// <summary>
    /// 任务更新循环
    /// </summary>
    IEnumerator QuestUpdateLoop()
    {
        while (true)
        {
            if (enableQuestSystem)
            {
                UpdateActiveQuests();
                CheckQuestTimeouts();
                UpdateQuestMetrics();
            }

            yield return new WaitForSeconds(questUpdateInterval);
        }
    }

    /// <summary>
    /// 更新活跃任务
    /// </summary>
    void UpdateActiveQuests()
    {
        foreach (Quest quest in activeQuests)
        {
            if (quest.status == QuestStatus.Active)
            {
                // 检查任务完成条件
                bool allObjectivesCompleted = true;
                foreach (QuestObjective objective in quest.objectives)
                {
                    if (!objective.isCompleted)
                    {
                        allObjectivesCompleted = false;
                        break;
                    }
                }

                if (allObjectivesCompleted)
                {
                    CompleteQuest(quest.id);
                }
            }
        }
    }

    /// <summary>
    /// 检查任务超时
    /// </summary>
    void CheckQuestTimeouts()
    {
        foreach (Quest quest in activeQuests.ToArray())
        {
            if (quest.timeLimit > 0 && Time.time - quest.startTime > quest.timeLimit)
            {
                FailQuest(quest.id);
            }
        }
    }

    /// <summary>
    /// 更新任务指标
    /// </summary>
    void UpdateQuestMetrics()
    {
        questMetrics.activeQuests = activeQuests.Count;
        questMetrics.completedQuests = completedQuests.Count;
        questMetrics.availableQuests = availableQuests.Count;
        questMetrics.totalExperienceGained = 0;

        foreach (Quest quest in completedQuests)
        {
            questMetrics.totalExperienceGained += quest.rewards.experience;
        }
    }

    /// <summary>
    /// 接受任务
    /// </summary>
    public bool AcceptQuest(string questId)
    {
        Quest quest = GetQuestById(questId);
        if (quest == null || quest.status != QuestStatus.Available)
        {
            return false;
        }

        if (activeQuests.Count >= maxActiveQuests)
        {
            if (enableDebugMode)
            {
                Debug.LogWarning("活跃任务数量已达上限");
            }
            return false;
        }

        quest.status = QuestStatus.Active;
        quest.startTime = Time.time;
        activeQuests.Add(quest);
        availableQuests.Remove(quest);

        // 初始化任务进度跟踪
        questProgresses[quest.id] = new QuestProgress
        {
            questId = quest.id,
            startTime = quest.startTime,
            objectivesProgress = new Dictionary<string, int>()
        };

        OnQuestAccepted?.Invoke(quest);

        if (enableDebugMode)
        {
            Debug.Log($"接受任务: {quest.title}");
        }

        return true;
    }

    /// <summary>
    /// 完成任务
    /// </summary>
    public bool CompleteQuest(string questId)
    {
        Quest quest = GetActiveQuestById(questId);
        if (quest == null)
        {
            return false;
        }

        quest.status = QuestStatus.Completed;
        quest.completionTime = Time.time;
        activeQuests.Remove(quest);
        completedQuests.Add(quest);

        // 限制已完成任务数量
        if (completedQuests.Count > maxCompletedQuests)
        {
            completedQuests.RemoveAt(0);
        }

        // 发放奖励
        GrantQuestRewards(quest);

        // 更新统计
        questMetrics.completedQuests++;

        OnQuestCompleted?.Invoke(quest);

        if (enableDebugMode)
        {
            Debug.Log($"完成任务: {quest.title}");
        }

        return true;
    }

    /// <summary>
    /// 失败任务
    /// </summary>
    public bool FailQuest(string questId)
    {
        Quest quest = GetActiveQuestById(questId);
        if (quest == null)
        {
            return false;
        }

        quest.status = QuestStatus.Failed;
        activeQuests.Remove(quest);

        OnQuestFailed?.Invoke(quest);

        if (enableDebugMode)
        {
            Debug.Log($"任务失败: {quest.title}");
        }

        return true;
    }

    /// <summary>
    /// 发放任务奖励
    /// </summary>
    void GrantQuestRewards(Quest quest)
    {
        QuestRewards rewards = quest.rewards;

        // 经验奖励
        if (rewards.experience > 0)
        {
            // 假设有经验系统
            // ExperienceSystem.Instance.AddExperience(rewards.experience);
        }

        // 货币奖励
        if (rewards.currencies != null)
        {
            foreach (var kvp in rewards.currencies)
            {
                CurrencySystem.Instance.AddCurrency(kvp.Key, kvp.Value);
            }
        }

        // 物品奖励
        if (rewards.items != null)
        {
            foreach (string itemId in rewards.items)
            {
                // 假设有物品系统
                // InventorySystem.Instance.AddItem(itemId);
            }
        }
    }

    /// <summary>
    /// 更新任务目标进度
    /// </summary>
    public void UpdateObjectiveProgress(string objectiveId, int progressAmount = 1)
    {
        foreach (Quest quest in activeQuests)
        {
            foreach (QuestObjective objective in quest.objectives)
            {
                if (objective.id == objectiveId && !objective.isCompleted)
                {
                    objective.currentCount = Mathf.Min(objective.currentCount + progressAmount, objective.targetCount);

                    if (objective.currentCount >= objective.targetCount)
                    {
                        objective.isCompleted = true;
                    }

                    OnObjectiveUpdated?.Invoke(objective);

                    if (enableDebugMode)
                    {
                        Debug.Log($"任务目标进度更新: {objective.description} {objective.currentCount}/{objective.targetCount}");
                    }

                    return;
                }
            }
        }
    }

    /// <summary>
    /// 添加可用任务
    /// </summary>
    public void AddAvailableQuest(Quest quest)
    {
        if (quest != null && !availableQuests.Contains(quest))
        {
            availableQuests.Add(quest);
        }
    }

    /// <summary>
    /// 移除可用任务
    /// </summary>
    public void RemoveAvailableQuest(string questId)
    {
        Quest quest = GetAvailableQuestById(questId);
        if (quest != null)
        {
            availableQuests.Remove(quest);
        }
    }

    /// <summary>
    /// 获取任务通过ID
    /// </summary>
    public Quest GetQuestById(string questId)
    {
        Quest quest = GetActiveQuestById(questId);
        if (quest != null) return quest;

        quest = GetAvailableQuestById(questId);
        if (quest != null) return quest;

        quest = GetCompletedQuestById(questId);
        return quest;
    }

    Quest GetActiveQuestById(string questId)
    {
        return activeQuests.Find(q => q.id == questId);
    }

    Quest GetAvailableQuestById(string questId)
    {
        return availableQuests.Find(q => q.id == questId);
    }

    Quest GetCompletedQuestById(string questId)
    {
        return completedQuests.Find(q => q.id == questId);
    }

    /// <summary>
    /// 获取活跃任务列表
    /// </summary>
    public List<Quest> GetActiveQuests()
    {
        return new List<Quest>(activeQuests);
    }

    /// <summary>
    /// 获取可用任务列表
    /// </summary>
    public List<Quest> GetAvailableQuests()
    {
        return new List<Quest>(availableQuests);
    }

    /// <summary>
    /// 获取已完成任务列表
    /// </summary>
    public List<Quest> GetCompletedQuests(int maxEntries = 20)
    {
        int startIndex = Mathf.Max(0, completedQuests.Count - maxEntries);
        return completedQuests.GetRange(startIndex, completedQuests.Count - startIndex);
    }

    /// <summary>
    /// 获取任务指标
    /// </summary>
    public QuestMetrics GetQuestMetrics()
    {
        return questMetrics;
    }

    /// <summary>
    /// 重置任务系统
    /// </summary>
    public void ResetQuestSystem()
    {
        availableQuests.Clear();
        activeQuests.Clear();
        completedQuests.Clear();
        questProgresses.Clear();
        questMetrics = new QuestMetrics();

        InitializeDefaultQuests();

        if (enableDebugMode)
        {
            Debug.Log("任务系统重置");
        }
    }

    // 事件处理方法
    void OnGameEnded(GameResult result, VictoryConditionType condition)
    {
        // 游戏胜利相关任务
        if (result == GameResult.PlayerVictory)
        {
            UpdateObjectiveProgress("win_first_game");
        }
    }

    void OnBuildingConstructed(Building building)
    {
        // 建筑建造相关任务
        UpdateObjectiveProgress("build_first_building");
    }

    void OnResourceChanged(ResourceType resourceType, int newAmount)
    {
        // 资源收集相关任务
        if (resourceType == ResourceType.Gold)
        {
            // 这里需要跟踪资源变化量，简化实现
        }
    }
}

// 任务类
[System.Serializable]
public class Quest
{
    public string id;
    public string templateId;
    public string title;
    public string description;
    public QuestType type;
    public QuestDifficulty difficulty;
    public QuestStatus status;
    public List<QuestObjective> objectives;
    public QuestRewards rewards;
    public float timeLimit;
    public float startTime;
    public float completionTime;
}

// 任务目标类
[System.Serializable]
public class QuestObjective
{
    public string id;
    public string description;
    public ObjectiveType type;
    public string targetType;
    public int targetCount;
    public int currentCount;
    public bool isCompleted;
}

// 任务模板类
[System.Serializable]
public class QuestTemplate
{
    public string id;
    public string title;
    public string description;
    public QuestType type;
    public QuestDifficulty difficulty;
    public float estimatedTime;
    public List<QuestObjectiveTemplate> objectives;
    public QuestRewards rewards;
}

// 任务目标模板类
[System.Serializable]
public class QuestObjectiveTemplate
{
    public string id;
    public string description;
    public ObjectiveType type;
    public string targetType;
    public int targetCount;
}

// 任务奖励类
[System.Serializable]
public class QuestRewards
{
    public int experience;
    public Dictionary<CurrencyType, int> currencies;
    public List<string> items;
}

// 任务进度类
[System.Serializable]
public class QuestProgress
{
    public string questId;
    public float startTime;
    public Dictionary<string, int> objectivesProgress;
}

// 任务指标类
[System.Serializable]
public class QuestMetrics
{
    public int activeQuests;
    public int completedQuests;
    public int availableQuests;
    public int totalExperienceGained;
    public float averageCompletionTime;
}

// 枚举定义
public enum QuestType
{
    Main,        // 主线
    Side,        // 支线
    Daily,       // 日常
    Weekly,      // 每周
    Achievement, // 成就
    Event        // 活动
}

public enum QuestDifficulty
{
    Easy,
    Medium,
    Hard,
    Expert
}

public enum QuestStatus
{
    Available,   // 可用
    Active,      // 进行中
    Completed,   // 已完成
    Failed       // 已失败
}

public enum ObjectiveType
{
    KillEnemies,      // 击杀敌人
    BuildBuilding,    // 建造建筑
    TrainUnit,        // 训练单位
    GatherResource,   // 收集资源
    SurviveWaves,     // 存活波数
    WinGame,          // 赢得游戏
    ReachLevel,       // 达到等级
    CompleteTutorial  // 完成教程
}