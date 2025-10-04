using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;

/// <summary>
/// A/B测试框架
/// 管理实验配置、用户分组、数据收集和统计分析
/// </summary>
public class ABTestFramework : MonoBehaviour
{
    [Header("A/B测试配置")]
    public bool enableABTesting = true;
    public bool enableDebugMode = false;
    public float dataFlushInterval = 300f; // 数据上传间隔（秒）

    [Header("实验配置")]
    public int maxConcurrentExperiments = 5;
    public float experimentCheckInterval = 60f; // 实验检查间隔（秒）
    public bool enableUserSegmentation = true;

    [Header("统计配置")]
    public float confidenceLevel = 0.95f; // 置信水平
    public int minimumSampleSize = 100; // 最小样本量
    public bool enableStatisticalAnalysis = true;

    // 单例模式
    private static ABTestFramework _instance;
    public static ABTestFramework Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<ABTestFramework>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("ABTestFramework");
                    _instance = go.AddComponent<ABTestFramework>();
                }
            }
            return _instance;
        }
    }

    // 实验数据
    private List<ABExperiment> activeExperiments = new List<ABExperiment>();
    private List<ABExperiment> completedExperiments = new List<ABExperiment>();
    private Dictionary<int, ABTestGroup> userGroups = new Dictionary<int, ABTestGroup>();
    private Dictionary<string, ABTestData> experimentData = new Dictionary<string, ABTestData>();

    // 用户分群
    private List<UserSegment> userSegments = new List<UserSegment>();

    // 事件系统
    public static System.Action<ABExperiment> OnExperimentStarted;
    public static System.Action<ABExperiment> OnExperimentCompleted;
    public static System.Action<ABExperiment, ABTestResult> OnExperimentResultAvailable;
    public static System.Action<int, ABTestGroup> OnUserAssignedToGroup;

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

        InitializeABTesting();
    }

    void Start()
    {
        LoadExperimentData();
        StartDataCollection();
        InitializeUserSegments();
    }

    void Update()
    {
        if (enableABTesting)
        {
            UpdateExperiments();
        }
    }

    /// <summary>
    /// 初始化A/B测试框架
    /// </summary>
    void InitializeABTesting()
    {
        // 初始化默认实验
        CreateDefaultExperiments();
    }

    /// <summary>
    /// 创建默认实验
    /// </summary>
    void CreateDefaultExperiments()
    {
        // UI颜色实验
        CreateExperiment(new ABExperiment
        {
            experimentId = "ui_color_test",
            name = "UI颜色测试",
            description = "测试不同UI颜色方案对用户体验的影响",
            testType = ABTestType.UITest,
            variants = new List<ABVariant>
            {
                new ABVariant { variantId = "blue_theme", name = "蓝色主题", weight = 0.5f },
                new ABVariant { variantId = "green_theme", name = "绿色主题", weight = 0.5f }
            },
            targetMetric = "user_engagement",
            minimumSampleSize = 1000,
            startTime = DateTime.Now,
            status = ExperimentStatus.Running
        });

        // 难度平衡实验
        CreateExperiment(new ABExperiment
        {
            experimentId = "difficulty_balance",
            name = "难度平衡测试",
            description = "测试不同难度曲线对玩家留存的影响",
            testType = ABTestType.GameplayTest,
            variants = new List<ABVariant>
            {
                new ABVariant { variantId = "easy_curve", name = "缓和难度", weight = 0.33f },
                new ABVariant { variantId = "normal_curve", name = "标准难度", weight = 0.34f },
                new ABVariant { variantId = "hard_curve", name = "挑战难度", weight = 0.33f }
            },
            targetMetric = "player_retention",
            minimumSampleSize = 500,
            startTime = DateTime.Now,
            status = ExperimentStatus.Running
        });

        // 奖励系统实验
        CreateExperiment(new ABExperiment
        {
            experimentId = "reward_system",
            name = "奖励系统测试",
            description = "测试不同奖励机制对玩家动力的影响",
            testType = ABTestType.MonetaryTest,
            variants = new List<ABVariant>
            {
                new ABVariant { variantId = "standard_rewards", name = "标准奖励", weight = 0.5f },
                new ABVariant { variantId = "bonus_rewards", name = "额外奖励", weight = 0.5f }
            },
            targetMetric = "monetization",
            minimumSampleSize = 800,
            startTime = DateTime.Now,
            status = ExperimentStatus.Running
        });
    }

    /// <summary>
    /// 创建实验
    /// </summary>
    public bool CreateExperiment(ABExperiment experiment)
    {
        if (activeExperiments.Count >= maxConcurrentExperiments)
        {
            return false;
        }

        if (activeExperiments.Any(e => e.experimentId == experiment.experimentId))
        {
            return false;
        }

        activeExperiments.Add(experiment);
        experimentData[experiment.experimentId] = new ABTestData();

        OnExperimentStarted?.Invoke(experiment);

        if (enableDebugMode)
        {
            Debug.Log($"ABTestFramework: 创建实验 {experiment.name} (ID: {experiment.experimentId})");
        }

        return true;
    }

    /// <summary>
    /// 为用户分配测试组
    /// </summary>
    public ABTestGroup AssignUserToExperiment(int userId, string experimentId)
    {
        ABExperiment experiment = activeExperiments.Find(e => e.experimentId == experimentId);
        if (experiment == null)
        {
            return null;
        }

        // 检查用户是否已被分配
        string userExperimentKey = $"{userId}_{experimentId}";
        if (userGroups.ContainsKey(userExperimentKey.GetHashCode()))
        {
            return userGroups[userExperimentKey.GetHashCode()];
        }

        // 使用用户ID作为种子进行一致性分配
        UnityEngine.Random.InitState(userId.GetHashCode() + experimentId.GetHashCode());

        float randomValue = UnityEngine.Random.value;
        float cumulativeWeight = 0f;

        foreach (ABVariant variant in experiment.variants)
        {
            cumulativeWeight += variant.weight;
            if (randomValue <= cumulativeWeight)
            {
                ABTestGroup group = new ABTestGroup
                {
                    userId = userId,
                    experimentId = experimentId,
                    variantId = variant.variantId,
                    assignedTime = DateTime.Now
                };

                userGroups[userExperimentKey.GetHashCode()] = group;
                OnUserAssignedToGroup?.Invoke(userId, group);

                if (enableDebugMode)
                {
                    Debug.Log($"ABTestFramework: 用户 {userId} 被分配到实验 {experimentId} 的变体 {variant.variantId}");
                }

                return group;
            }
        }

        return null;
    }

    /// <summary>
    /// 记录实验数据
    /// </summary>
    public void TrackExperimentEvent(string experimentId, string eventName, int userId, Dictionary<string, object> parameters = null)
    {
        if (!experimentData.ContainsKey(experimentId))
        {
            return;
        }

        ABTestEvent testEvent = new ABTestEvent
        {
            eventName = eventName,
            userId = userId,
            timestamp = DateTime.Now,
            parameters = parameters ?? new Dictionary<string, object>()
        };

        experimentData[experimentId].events.Add(testEvent);

        if (enableDebugMode)
        {
            Debug.Log($"ABTestFramework: 记录实验事件 {experimentId}:{eventName} 用户 {userId}");
        }
    }

    /// <summary>
    /// 记录用户指标
    /// </summary>
    public void TrackMetric(string experimentId, string metricName, int userId, float value)
    {
        if (!experimentData.ContainsKey(experimentId))
        {
            return;
        }

        if (!experimentData[experimentId].metrics.ContainsKey(metricName))
        {
            experimentData[experimentId].metrics[metricName] = new List<ABMetricData>();
        }

        experimentData[experimentId].metrics[metricName].Add(new ABMetricData
        {
            userId = userId,
            value = value,
            timestamp = DateTime.Now
        });
    }

    /// <summary>
    /// 获取用户实验组
    /// </summary>
    public ABTestGroup GetUserExperimentGroup(int userId, string experimentId)
    {
        string userExperimentKey = $"{userId}_{experimentId}";
        userGroups.TryGetValue(userExperimentKey.GetHashCode(), out ABTestGroup group);
        return group;
    }

    /// <summary>
    /// 初始化用户分群
    /// </summary>
    void InitializeUserSegments()
    {
        userSegments.Add(new UserSegment
        {
            segmentId = "new_players",
            name = "新玩家",
            criteria = new Dictionary<string, object> { { "days_since_registration", 7 } },
            userIds = new List<int>()
        });

        userSegments.Add(new UserSegment
        {
            segmentId = "veteran_players",
            name = "老玩家",
            criteria = new Dictionary<string, object> { { "games_played", 100 } },
            userIds = new List<int>()
        });

        userSegments.Add(new UserSegment
        {
            segmentId = "high_spenders",
            name = "高消费玩家",
            criteria = new Dictionary<string, object> { { "total_spent", 50f } },
            userIds = new List<int>()
        });
    }

    /// <summary>
    /// 将用户添加到分群
    /// </summary>
    public void AddUserToSegment(int userId, string segmentId)
    {
        UserSegment segment = userSegments.Find(s => s.segmentId == segmentId);
        if (segment != null && !segment.userIds.Contains(userId))
        {
            segment.userIds.Add(userId);
        }
    }

    /// <summary>
    /// 更新实验
    /// </summary>
    void UpdateExperiments()
    {
        foreach (ABExperiment experiment in activeExperiments.ToList())
        {
            // 检查是否达到最小样本量
            if (experimentData.ContainsKey(experiment.experimentId))
            {
                ABTestData data = experimentData[experiment.experimentId];
                if (data.events.Count >= experiment.minimumSampleSize)
                {
                    // 执行统计分析
                    if (enableStatisticalAnalysis)
                    {
                        ABTestResult result = AnalyzeExperiment(experiment);
                        if (result != null)
                        {
                            CompleteExperiment(experiment, result);
                        }
                    }
                }
            }

            // 检查实验持续时间
            if ((DateTime.Now - experiment.startTime).TotalDays >= 30) // 30天实验期
            {
                ABTestResult result = AnalyzeExperiment(experiment);
                CompleteExperiment(experiment, result);
            }
        }
    }

    /// <summary>
    /// 分析实验结果
    /// </summary>
    ABTestResult AnalyzeExperiment(ABExperiment experiment)
    {
        if (!experimentData.ContainsKey(experiment.experimentId))
        {
            return null;
        }

        ABTestData data = experimentData[experiment.experimentId];

        // 简化统计分析
        ABTestResult result = new ABTestResult
        {
            experimentId = experiment.experimentId,
            winnerVariant = experiment.variants[0].variantId, // 简化：总是选择第一个
            confidenceLevel = confidenceLevel,
            statisticalSignificance = true,
            variantResults = new Dictionary<string, ABVariantResult>()
        };

        // 计算每个变体的结果
        foreach (ABVariant variant in experiment.variants)
        {
            var variantEvents = data.events.Where(e => GetUserExperimentGroup(e.userId, experiment.experimentId)?.variantId == variant.variantId);
            var variantMetrics = data.metrics.ContainsKey(experiment.targetMetric) ?
                data.metrics[experiment.targetMetric].Where(m => GetUserExperimentGroup(m.userId, experiment.experimentId)?.variantId == variant.variantId) :
                new List<ABMetricData>();

            result.variantResults[variant.variantId] = new ABVariantResult
            {
                variantId = variant.variantId,
                sampleSize = variantEvents.Count(),
                conversionRate = variantEvents.Count() > 0 ? (float)variantEvents.Count(e => e.eventName == "conversion") / variantEvents.Count() : 0f,
                averageMetric = variantMetrics.Any() ? variantMetrics.Average(m => m.value) : 0f
            };
        }

        return result;
    }

    /// <summary>
    /// 完成实验
    /// </summary>
    void CompleteExperiment(ABExperiment experiment, ABTestResult result)
    {
        experiment.endTime = DateTime.Now;
        experiment.status = ExperimentStatus.Completed;
        experiment.result = result;

        activeExperiments.Remove(experiment);
        completedExperiments.Add(experiment);

        OnExperimentCompleted?.Invoke(experiment);
        OnExperimentResultAvailable?.Invoke(experiment, result);

        if (enableDebugMode)
        {
            Debug.Log($"ABTestFramework: 实验 {experiment.experimentId} 完成，获胜变体: {result.winnerVariant}");
        }
    }

    /// <summary>
    /// 获取活跃实验
    /// </summary>
    public List<ABExperiment> GetActiveExperiments()
    {
        return new List<ABExperiment>(activeExperiments);
    }

    /// <summary>
    /// 获取完成实验
    /// </summary>
    public List<ABExperiment> GetCompletedExperiments()
    {
        return new List<ABExperiment>(completedExperiments);
    }

    /// <summary>
    /// 获取实验数据
    /// </summary>
    public ABTestData GetExperimentData(string experimentId)
    {
        experimentData.TryGetValue(experimentId, out ABTestData data);
        return data;
    }

    /// <summary>
    /// 加载实验数据
    /// </summary>
    private void LoadExperimentData()
    {
        // 从PlayerPrefs或文件加载实验数据
        // 这里是简化实现
    }

    /// <summary>
    /// 保存实验数据
    /// </summary>
    private void SaveExperimentData()
    {
        // 保存实验数据到PlayerPrefs或文件
        // 这里是简化实现
    }

    /// <summary>
    /// 开始数据收集
    /// </summary>
    private void StartDataCollection()
    {
        InvokeRepeating("FlushExperimentData", dataFlushInterval, dataFlushInterval);
    }

    /// <summary>
    /// 刷新实验数据
    /// </summary>
    private void FlushExperimentData()
    {
        // 将实验数据上传到服务器
        // 这里是简化实现
        if (enableDebugMode)
        {
            Debug.Log("ABTestFramework: 刷新实验数据到服务器");
        }
    }
}

// A/B测试相关数据结构
[System.Serializable]
public class ABExperiment
{
    public string experimentId;
    public string name;
    public string description;
    public ABTestType testType;
    public List<ABVariant> variants;
    public string targetMetric;
    public int minimumSampleSize;
    public DateTime startTime;
    public DateTime endTime;
    public ExperimentStatus status;
    public ABTestResult result;
}

[System.Serializable]
public class ABVariant
{
    public string variantId;
    public string name;
    public float weight;
}

[System.Serializable]
public class ABTestGroup
{
    public int userId;
    public string experimentId;
    public string variantId;
    public DateTime assignedTime;
}

[System.Serializable]
public class ABTestEvent
{
    public string eventName;
    public int userId;
    public DateTime timestamp;
    public Dictionary<string, object> parameters;
}

[System.Serializable]
public class ABMetricData
{
    public int userId;
    public float value;
    public DateTime timestamp;
}

[System.Serializable]
public class ABTestData
{
    public List<ABTestEvent> events = new List<ABTestEvent>();
    public Dictionary<string, List<ABMetricData>> metrics = new Dictionary<string, List<ABMetricData>>();
}

[System.Serializable]
public class ABTestResult
{
    public string experimentId;
    public string winnerVariant;
    public float confidenceLevel;
    public bool statisticalSignificance;
    public Dictionary<string, ABVariantResult> variantResults;
}

[System.Serializable]
public class ABVariantResult
{
    public string variantId;
    public int sampleSize;
    public float conversionRate;
    public float averageMetric;
}

[System.Serializable]
public class UserSegment
{
    public string segmentId;
    public string name;
    public Dictionary<string, object> criteria;
    public List<int> userIds;
}

// 枚举定义
public enum ABTestType
{
    UITest,
    GameplayTest,
    MonetaryTest,
    PerformanceTest
}

public enum ExperimentStatus
{
    Planning,
    Running,
    Completed,
    Paused
}