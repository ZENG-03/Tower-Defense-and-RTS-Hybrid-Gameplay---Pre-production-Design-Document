using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/// <summary>
/// 排行榜系统
/// 管理游戏中的各种排行榜，包括全局排行榜、好友排行榜、公会排行榜等
/// </summary>
public class LeaderboardSystem : MonoBehaviour
{
    [Header("排行榜系统配置")]
    public bool enableLeaderboardSystem = true;
    public bool enableDebugMode = false;
    public float leaderboardUpdateInterval = 30f; // 排行榜更新间隔（秒）
    public int maxLeaderboardEntries = 100;

    [Header("排行榜配置")]
    public bool enableRealTimeUpdates = true;
    public bool enableSeasonalLeaderboards = true;
    public int seasonalDurationDays = 30;

    // 单例模式
    private static LeaderboardSystem _instance;
    public static LeaderboardSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<LeaderboardSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("LeaderboardSystem");
                    _instance = go.AddComponent<LeaderboardSystem>();
                }
            }
            return _instance;
        }
    }

    // 排行榜数据
    private Dictionary<LeaderboardType, LeaderboardData> leaderboards = new Dictionary<LeaderboardType, LeaderboardData>();
    private Dictionary<string, PlayerStats> playerStats = new Dictionary<string, PlayerStats>();

    // 季节性排行榜
    private SeasonalLeaderboard currentSeason;
    private List<SeasonalLeaderboard> pastSeasons = new List<SeasonalLeaderboard>();

    // 排行榜统计
    private LeaderboardMetrics leaderboardMetrics = new LeaderboardMetrics();

    // 事件系统
    public static System.Action<LeaderboardType> OnLeaderboardUpdated;
    public static System.Action<SeasonalLeaderboard> OnSeasonEnded;
    public static System.Action<string, int, int> OnPlayerRankChanged;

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

        InitializeLeaderboards();
        InitializeSeasonalLeaderboard();
    }

    void Start()
    {
        StartCoroutine(LeaderboardUpdateLoop());
        SetupEventListeners();
    }

    /// <summary>
    /// 初始化排行榜
    /// </summary>
    void InitializeLeaderboards()
    {
        leaderboards.Clear();

        // 初始化各种排行榜
        leaderboards[LeaderboardType.Score] = new LeaderboardData
        {
            type = LeaderboardType.Score,
            name = "总分排行榜",
            description = "基于游戏总分的排行榜",
            entries = new List<LeaderboardEntry>(),
            lastUpdateTime = Time.time
        };

        leaderboards[LeaderboardType.Victories] = new LeaderboardData
        {
            type = LeaderboardType.Victories,
            name = "胜利次数排行榜",
            description = "基于胜利次数的排行榜",
            entries = new List<LeaderboardEntry>(),
            lastUpdateTime = Time.time
        };

        leaderboards[LeaderboardType.Level] = new LeaderboardData
        {
            type = LeaderboardType.Level,
            name = "等级排行榜",
            description = "基于玩家等级的排行榜",
            entries = new List<LeaderboardEntry>(),
            lastUpdateTime = Time.time
        };

        leaderboards[LeaderboardType.Wealth] = new LeaderboardData
        {
            type = LeaderboardType.Wealth,
            name = "财富排行榜",
            description = "基于玩家财富的排行榜",
            entries = new List<LeaderboardEntry>(),
            lastUpdateTime = Time.time
        };

        leaderboards[LeaderboardType.Streak] = new LeaderboardData
        {
            type = LeaderboardType.Streak,
            name = "连胜排行榜",
            description = "基于连胜次数的排行榜",
            entries = new List<LeaderboardEntry>(),
            lastUpdateTime = Time.time
        };

        // 添加一些示例数据
        GenerateSampleLeaderboardData();
    }

    /// <summary>
    /// 初始化季节性排行榜
    /// </summary>
    void InitializeSeasonalLeaderboard()
    {
        if (!enableSeasonalLeaderboards) return;

        currentSeason = new SeasonalLeaderboard
        {
            seasonId = $"season_{System.DateTime.Now.Year}_{System.DateTime.Now.Month}",
            seasonName = $"第{System.DateTime.Now.Month}赛季",
            startTime = Time.time,
            endTime = Time.time + (seasonalDurationDays * 24 * 3600), // 30天
            leaderboard = new LeaderboardData
            {
                type = LeaderboardType.Score,
                name = "赛季排行榜",
                description = "当前赛季的排行榜",
                entries = new List<LeaderboardEntry>(),
                lastUpdateTime = Time.time
            },
            rewards = new Dictionary<int, SeasonalReward>
            {
                { 1, new SeasonalReward { rank = 1, title = "赛季冠军", bonusCurrencies = new Dictionary<CurrencyType, int> { { CurrencyType.HardCurrency, 1000 } } } },
                { 2, new SeasonalReward { rank = 2, title = "赛季亚军", bonusCurrencies = new Dictionary<CurrencyType, int> { { CurrencyType.HardCurrency, 500 } } } },
                { 3, new SeasonalReward { rank = 3, title = "赛季季军", bonusCurrencies = new Dictionary<CurrencyType, int> { { CurrencyType.HardCurrency, 250 } } } }
            }
        };
    }

    /// <summary>
    /// 生成示例排行榜数据
    /// </summary>
    void GenerateSampleLeaderboardData()
    {
        string[] sampleNames = { "DragonSlayer", "MightyWarrior", "ShadowHunter", "IceQueen", "FireLord", "StormBreaker", "NightCrawler", "DawnBringer", "VoidWalker", "StarGazer" };

        for (int i = 0; i < 50; i++)
        {
            string playerId = $"player_{i}";
            string playerName = sampleNames[Random.Range(0, sampleNames.Length)] + "_" + i;

            PlayerStats stats = new PlayerStats
            {
                playerId = playerId,
                playerName = playerName,
                score = Random.Range(1000, 50000),
                victories = Random.Range(0, 200),
                level = Random.Range(1, 100),
                wealth = Random.Range(1000, 100000),
                currentStreak = Random.Range(0, 20),
                bestStreak = Random.Range(5, 50)
            };

            playerStats[playerId] = stats;

            // 添加到各个排行榜
            foreach (var kvp in leaderboards)
            {
                LeaderboardData leaderboard = kvp.Value;
                LeaderboardEntry entry = CreateLeaderboardEntry(stats, leaderboard.type);
                leaderboard.entries.Add(entry);
            }
        }

        // 排序所有排行榜
        foreach (var kvp in leaderboards)
        {
            SortLeaderboard(kvp.Value);
        }
    }

    /// <summary>
    /// 创建排行榜条目
    /// </summary>
    LeaderboardEntry CreateLeaderboardEntry(PlayerStats stats, LeaderboardType type)
    {
        int value = 0;
        switch (type)
        {
            case LeaderboardType.Score: value = stats.score; break;
            case LeaderboardType.Victories: value = stats.victories; break;
            case LeaderboardType.Level: value = stats.level; break;
            case LeaderboardType.Wealth: value = stats.wealth; break;
            case LeaderboardType.Streak: value = stats.bestStreak; break;
        }

        return new LeaderboardEntry
        {
            playerId = stats.playerId,
            playerName = stats.playerName,
            value = value,
            rank = 0, // 稍后设置
            lastUpdateTime = Time.time,
            metadata = new Dictionary<string, string>
            {
                { "level", stats.level.ToString() },
                { "victories", stats.victories.ToString() }
            }
        };
    }

    /// <summary>
    /// 设置事件监听器
    /// </summary>
    void SetupEventListeners()
    {
        // 游戏事件
        VictoryConditionSystem.OnGameEnded += OnGameEnded;
    }

    /// <summary>
    /// 排行榜更新循环
    /// </summary>
    IEnumerator LeaderboardUpdateLoop()
    {
        while (true)
        {
            if (enableLeaderboardSystem)
            {
                UpdateLeaderboards();
                CheckSeasonalLeaderboard();
                UpdateLeaderboardMetrics();
            }

            yield return new WaitForSeconds(leaderboardUpdateInterval);
        }
    }

    /// <summary>
    /// 更新排行榜
    /// </summary>
    void UpdateLeaderboards()
    {
        // 这里可以从服务器获取最新数据
        // 简化实现：随机更新一些玩家的分数

        if (enableRealTimeUpdates)
        {
            foreach (var kvp in playerStats)
            {
                PlayerStats stats = kvp.Value;

                // 随机更新分数（模拟游戏进行）
                if (Random.value < 0.1f) // 10%概率更新
                {
                    stats.score += Random.Range(10, 100);
                    UpdatePlayerInLeaderboards(stats);
                }
            }
        }

        foreach (var kvp in leaderboards)
        {
            kvp.Value.lastUpdateTime = Time.time;
            OnLeaderboardUpdated?.Invoke(kvp.Key);
        }
    }

    /// <summary>
    /// 检查季节性排行榜
    /// </summary>
    void CheckSeasonalLeaderboard()
    {
        if (!enableSeasonalLeaderboards || currentSeason == null) return;

        if (Time.time >= currentSeason.endTime)
        {
            // 赛季结束
            EndSeason();
            InitializeSeasonalLeaderboard();
        }
    }

    /// <summary>
    /// 结束赛季
    /// </summary>
    void EndSeason()
    {
        if (currentSeason == null) return;

        currentSeason.endTime = Time.time;
        pastSeasons.Add(currentSeason);

        // 发放赛季奖励
        DistributeSeasonalRewards(currentSeason);

        OnSeasonEnded?.Invoke(currentSeason);

        if (enableDebugMode)
        {
            Debug.Log($"赛季结束: {currentSeason.seasonName}");
        }
    }

    /// <summary>
    /// 发放赛季奖励
    /// </summary>
    void DistributeSeasonalRewards(SeasonalLeaderboard season)
    {
        foreach (var kvp in season.rewards)
        {
            int rank = kvp.Key;
            SeasonalReward reward = kvp.Value;

            if (rank <= season.leaderboard.entries.Count)
            {
                LeaderboardEntry entry = season.leaderboard.entries[rank - 1];

                // 发放奖励
                if (reward.bonusCurrencies != null)
                {
                    foreach (var currencyKvp in reward.bonusCurrencies)
                    {
                        CurrencySystem.Instance.AddCurrency(currencyKvp.Key, currencyKvp.Value);
                    }
                }

                if (enableDebugMode)
                {
                    Debug.Log($"发放赛季奖励: {entry.playerName} 获得 {reward.title}");
                }
            }
        }
    }

    /// <summary>
    /// 更新排行榜指标
    /// </summary>
    void UpdateLeaderboardMetrics()
    {
        leaderboardMetrics.totalPlayers = playerStats.Count;
        leaderboardMetrics.totalLeaderboards = leaderboards.Count;
        leaderboardMetrics.lastUpdateTime = Time.time;
    }

    /// <summary>
    /// 获取排行榜
    /// </summary>
    public LeaderboardData GetLeaderboard(LeaderboardType type)
    {
        if (leaderboards.ContainsKey(type))
        {
            return leaderboards[type];
        }
        return null;
    }

    /// <summary>
    /// 获取排行榜条目
    /// </summary>
    public List<LeaderboardEntry> GetLeaderboardEntries(LeaderboardType type, int maxEntries = 50)
    {
        LeaderboardData leaderboard = GetLeaderboard(type);
        if (leaderboard == null) return new List<LeaderboardEntry>();

        if (leaderboard.entries.Count > maxEntries)
        {
            return leaderboard.entries.GetRange(0, maxEntries);
        }

        return new List<LeaderboardEntry>(leaderboard.entries);
    }

    /// <summary>
    /// 获取玩家排名
    /// </summary>
    public int GetPlayerRank(string playerId, LeaderboardType type)
    {
        LeaderboardData leaderboard = GetLeaderboard(type);
        if (leaderboard == null) return -1;

        LeaderboardEntry entry = leaderboard.entries.Find(e => e.playerId == playerId);
        return entry != null ? entry.rank : -1;
    }

    /// <summary>
    /// 获取玩家分数
    /// </summary>
    public int GetPlayerScore(string playerId, LeaderboardType type)
    {
        LeaderboardData leaderboard = GetLeaderboard(type);
        if (leaderboard == null) return 0;

        LeaderboardEntry entry = leaderboard.entries.Find(e => e.playerId == playerId);
        return entry != null ? entry.value : 0;
    }

    /// <summary>
    /// 更新玩家统计
    /// </summary>
    public void UpdatePlayerStats(string playerId, PlayerStats newStats)
    {
        playerStats[playerId] = newStats;
        UpdatePlayerInLeaderboards(newStats);
    }

    /// <summary>
    /// 更新玩家在所有排行榜中的数据
    /// </summary>
    void UpdatePlayerInLeaderboards(PlayerStats stats)
    {
        foreach (var kvp in leaderboards)
        {
            LeaderboardData leaderboard = kvp.Value;
            LeaderboardEntry existingEntry = leaderboard.entries.Find(e => e.playerId == stats.playerId);

            if (existingEntry != null)
            {
                int oldRank = existingEntry.rank;
                existingEntry.value = GetValueForLeaderboardType(stats, leaderboard.type);
                existingEntry.lastUpdateTime = Time.time;

                SortLeaderboard(leaderboard);

                int newRank = existingEntry.rank;
                if (oldRank != newRank)
                {
                    OnPlayerRankChanged?.Invoke(stats.playerId, oldRank, newRank);
                }
            }
            else
            {
                // 添加新玩家
                LeaderboardEntry newEntry = CreateLeaderboardEntry(stats, leaderboard.type);
                leaderboard.entries.Add(newEntry);
                SortLeaderboard(leaderboard);
            }
        }

        // 更新季节性排行榜
        if (currentSeason != null)
        {
            UpdatePlayerInSeasonalLeaderboard(stats);
        }
    }

    /// <summary>
    /// 更新玩家在季节性排行榜中的数据
    /// </summary>
    void UpdatePlayerInSeasonalLeaderboard(PlayerStats stats)
    {
        LeaderboardEntry existingEntry = currentSeason.leaderboard.entries.Find(e => e.playerId == stats.playerId);

        if (existingEntry != null)
        {
            existingEntry.value = stats.score; // 季节性排行榜使用总分
            existingEntry.lastUpdateTime = Time.time;
        }
        else
        {
            LeaderboardEntry newEntry = new LeaderboardEntry
            {
                playerId = stats.playerId,
                playerName = stats.playerName,
                value = stats.score,
                rank = 0,
                lastUpdateTime = Time.time
            };
            currentSeason.leaderboard.entries.Add(newEntry);
        }

        SortLeaderboard(currentSeason.leaderboard);
    }

    /// <summary>
    /// 获取排行榜类型的数值
    /// </summary>
    int GetValueForLeaderboardType(PlayerStats stats, LeaderboardType type)
    {
        switch (type)
        {
            case LeaderboardType.Score: return stats.score;
            case LeaderboardType.Victories: return stats.victories;
            case LeaderboardType.Level: return stats.level;
            case LeaderboardType.Wealth: return stats.wealth;
            case LeaderboardType.Streak: return stats.bestStreak;
            default: return 0;
        }
    }

    /// <summary>
    /// 排序排行榜
    /// </summary>
    void SortLeaderboard(LeaderboardData leaderboard)
    {
        // 降序排序（高分在前）
        leaderboard.entries.Sort((a, b) => b.value.CompareTo(a.value));

        // 更新排名
        for (int i = 0; i < leaderboard.entries.Count; i++)
        {
            leaderboard.entries[i].rank = i + 1;
        }

        // 限制条目数量
        if (leaderboard.entries.Count > maxLeaderboardEntries)
        {
            leaderboard.entries.RemoveRange(maxLeaderboardEntries, leaderboard.entries.Count - maxLeaderboardEntries);
        }
    }

    /// <summary>
    /// 获取当前赛季
    /// </summary>
    public SeasonalLeaderboard GetCurrentSeason()
    {
        return currentSeason;
    }

    /// <summary>
    /// 获取历史赛季
    /// </summary>
    public List<SeasonalLeaderboard> GetPastSeasons(int maxSeasons = 10)
    {
        if (pastSeasons.Count > maxSeasons)
        {
            return pastSeasons.GetRange(pastSeasons.Count - maxSeasons, maxSeasons);
        }
        return new List<SeasonalLeaderboard>(pastSeasons);
    }

    /// <summary>
    /// 获取排行榜指标
    /// </summary>
    public LeaderboardMetrics GetLeaderboardMetrics()
    {
        return leaderboardMetrics;
    }

    /// <summary>
    /// 重置排行榜系统
    /// </summary>
    public void ResetLeaderboardSystem()
    {
        leaderboards.Clear();
        playerStats.Clear();
        currentSeason = null;
        pastSeasons.Clear();
        leaderboardMetrics = new LeaderboardMetrics();

        InitializeLeaderboards();
        InitializeSeasonalLeaderboard();

        if (enableDebugMode)
        {
            Debug.Log("排行榜系统重置");
        }
    }

    // 事件处理方法
    void OnGameEnded(GameResult result, VictoryConditionType condition)
    {
        // 游戏结束后更新玩家统计
        string currentPlayerId = "current_player"; // 当前玩家ID

        if (!playerStats.ContainsKey(currentPlayerId))
        {
            playerStats[currentPlayerId] = new PlayerStats
            {
                playerId = currentPlayerId,
                playerName = "当前玩家",
                score = 0,
                victories = 0,
                level = 1,
                wealth = 1000,
                currentStreak = 0,
                bestStreak = 0
            };
        }

        PlayerStats stats = playerStats[currentPlayerId];

        if (result == GameResult.PlayerVictory)
        {
            stats.victories++;
            stats.currentStreak++;
            stats.bestStreak = Mathf.Max(stats.bestStreak, stats.currentStreak);
            stats.score += 100; // 胜利加分
        }
        else
        {
            stats.currentStreak = 0;
            stats.score += 10; // 失败也给少量分数
        }

        UpdatePlayerInLeaderboards(stats);
    }
}

// 数据类定义
[System.Serializable]
public class LeaderboardData
{
    public LeaderboardType type;
    public string name;
    public string description;
    public List<LeaderboardEntry> entries;
    public float lastUpdateTime;
}

[System.Serializable]
public class LeaderboardEntry
{
    public string playerId;
    public string playerName;
    public int value;
    public int rank;
    public float lastUpdateTime;
    public Dictionary<string, string> metadata;
}

[System.Serializable]
public class PlayerStats
{
    public string playerId;
    public string playerName;
    public int score;
    public int victories;
    public int level;
    public int wealth;
    public int currentStreak;
    public int bestStreak;
}

[System.Serializable]
public class SeasonalLeaderboard
{
    public string seasonId;
    public string seasonName;
    public float startTime;
    public float endTime;
    public LeaderboardData leaderboard;
    public Dictionary<int, SeasonalReward> rewards;
}

[System.Serializable]
public class SeasonalReward
{
    public int rank;
    public string title;
    public Dictionary<CurrencyType, int> bonusCurrencies;
    public List<string> bonusItems;
}

[System.Serializable]
public class LeaderboardMetrics
{
    public int totalPlayers;
    public int totalLeaderboards;
    public float lastUpdateTime;
    public int totalUpdates;
}

// 枚举定义
public enum LeaderboardType
{
    Score,      // 总分
    Victories,  // 胜利次数
    Level,      // 等级
    Wealth,     // 财富
    Streak      // 连胜
}