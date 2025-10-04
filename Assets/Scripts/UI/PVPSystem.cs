using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// PVP系统
/// 管理玩家对战、排行榜、匹配和统计
/// </summary>
public class PVPSystem : MonoBehaviour
{
    [Header("PVP系统配置")]
    public bool enablePVPSystem = true;
    public bool enableDebugMode = false;
    public float pvpUpdateInterval = 1f; // PVP更新间隔（秒）

    [Header("匹配配置")]
    public int maxPlayersPerMatch = 2;
    public float matchmakingTimeout = 300f; // 匹配超时（秒）
    public float skillRangeMultiplier = 0.2f; // 技能范围倍数
    public int maxMatchmakingAttempts = 10;

    [Header("排行榜配置")]
    public int leaderboardSize = 100;
    public float ratingUpdateInterval = 3600f; // 排行榜更新间隔（秒）

    [Header("奖励配置")]
    public int baseRewardGold = 100;
    public int baseRewardRating = 25;
    public float rewardMultiplier = 1.5f;

    // 单例模式
    private static PVPSystem _instance;
    public static PVPSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<PVPSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("PVPSystem");
                    _instance = go.AddComponent<PVPSystem>();
                }
            }
            return _instance;
        }
    }

    // PVP数据
    private List<PVPPlayer> pvpPlayers = new List<PVPPlayer>();
    private List<PVPMatch> activeMatches = new List<PVPMatch>();
    private List<PVPMatch> matchHistory = new List<PVPMatch>();
    private List<PVPPlayer> leaderboard = new List<PVPPlayer>();
    private Queue<PVPPlayer> matchmakingQueue = new Queue<PVPPlayer>();

    // 匹配状态
    private bool isMatchmakingActive = false;
    private float lastLeaderboardUpdate = 0f;

    // PVP统计
    private PVPStatistics pvpStats = new PVPStatistics();

    // 事件系统
    public static System.Action<PVPMatch> OnMatchStarted;
    public static System.Action<PVPMatch> OnMatchEnded;
    public static System.Action<PVPPlayer> OnPlayerRankChanged;
    public static System.Action<List<PVPPlayer>> OnLeaderboardUpdated;
    public static System.Action<PVPPlayer> OnPlayerJoinedQueue;
    public static System.Action<PVPPlayer> OnPlayerLeftQueue;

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

        InitializePVPSystem();
    }

    void Start()
    {
        LoadPVPData();
        StartPVPUpdates();
        UpdateLeaderboard();
    }

    void Update()
    {
        if (enablePVPSystem)
        {
            UpdatePVPSystem();
        }
    }

    /// <summary>
    /// 初始化PVP系统
    /// </summary>
    void InitializePVPSystem()
    {
        // 初始化排行榜
        UpdateLeaderboard();
    }

    /// <summary>
    /// 注册PVP玩家
    /// </summary>
    public PVPPlayer RegisterPlayer(int playerId, string playerName)
    {
        PVPPlayer existingPlayer = pvpPlayers.Find(p => p.playerId == playerId);
        if (existingPlayer != null)
        {
            return existingPlayer;
        }

        PVPPlayer newPlayer = new PVPPlayer
        {
            playerId = playerId,
            playerName = playerName,
            rating = 1000, // 初始评分
            gamesPlayed = 0,
            gamesWon = 0,
            gamesLost = 0,
            currentStreak = 0,
            bestStreak = 0,
            rank = PVPRank.Bronze,
            isOnline = false,
            lastActiveTime = Time.time
        };

        pvpPlayers.Add(newPlayer);
        UpdatePlayerRank(newPlayer);

        if (enableDebugMode)
        {
            Debug.Log($"PVPSystem: 注册新玩家 {playerName} (ID: {playerId})");
        }

        return newPlayer;
    }

    /// <summary>
    /// 加入匹配队列
    /// </summary>
    public bool JoinMatchmakingQueue(int playerId)
    {
        PVPPlayer player = pvpPlayers.Find(p => p.playerId == playerId);
        if (player == null || player.isInQueue)
        {
            return false;
        }

        player.isInQueue = true;
        player.queueJoinTime = Time.time;
        matchmakingQueue.Enqueue(player);

        OnPlayerJoinedQueue?.Invoke(player);

        if (enableDebugMode)
        {
            Debug.Log($"PVPSystem: 玩家 {player.playerName} 加入匹配队列");
        }

        return true;
    }

    /// <summary>
    /// 离开匹配队列
    /// </summary>
    public bool LeaveMatchmakingQueue(int playerId)
    {
        PVPPlayer player = pvpPlayers.Find(p => p.playerId == playerId);
        if (player == null || !player.isInQueue)
        {
            return false;
        }

        player.isInQueue = false;

        // 从队列中移除
        Queue<PVPPlayer> tempQueue = new Queue<PVPPlayer>();
        while (matchmakingQueue.Count > 0)
        {
            PVPPlayer queuedPlayer = matchmakingQueue.Dequeue();
            if (queuedPlayer.playerId != playerId)
            {
                tempQueue.Enqueue(queuedPlayer);
            }
        }
        matchmakingQueue = tempQueue;

        OnPlayerLeftQueue?.Invoke(player);

        if (enableDebugMode)
        {
            Debug.Log($"PVPSystem: 玩家 {player.playerName} 离开匹配队列");
        }

        return true;
    }

    /// <summary>
    /// 处理匹配
    /// </summary>
    void ProcessMatchmaking()
    {
        if (matchmakingQueue.Count < maxPlayersPerMatch)
        {
            return;
        }

        List<PVPPlayer> matchedPlayers = new List<PVPPlayer>();

        // 简单的匹配算法：取前N个玩家
        for (int i = 0; i < maxPlayersPerMatch && matchmakingQueue.Count > 0; i++)
        {
            matchedPlayers.Add(matchmakingQueue.Dequeue());
        }

        if (matchedPlayers.Count >= maxPlayersPerMatch)
        {
            CreateMatch(matchedPlayers);
        }
        else
        {
            // 放回队列
            foreach (PVPPlayer player in matchedPlayers)
            {
                matchmakingQueue.Enqueue(player);
            }
        }
    }

    /// <summary>
    /// 创建匹配
    /// </summary>
    void CreateMatch(List<PVPPlayer> players)
    {
        PVPMatch newMatch = new PVPMatch
        {
            matchId = GenerateMatchId(),
            players = new List<PVPPlayer>(players),
            startTime = Time.time,
            matchState = MatchState.Starting,
            mapSeed = Random.Range(0, 10000)
        };

        activeMatches.Add(newMatch);

        // 设置玩家状态
        foreach (PVPPlayer player in players)
        {
            player.isInQueue = false;
            player.currentMatch = newMatch;
            player.isInMatch = true;
        }

        OnMatchStarted?.Invoke(newMatch);

        if (enableDebugMode)
        {
            Debug.Log($"PVPSystem: 创建新匹配 (ID: {newMatch.matchId}) 玩家: {string.Join(", ", players.Select(p => p.playerName))}");
        }
    }

    /// <summary>
    /// 结束匹配
    /// </summary>
    public void EndMatch(int matchId, Dictionary<int, MatchResult> results)
    {
        PVPMatch match = activeMatches.Find(m => m.matchId == matchId);
        if (match == null)
        {
            return;
        }

        match.endTime = Time.time;
        match.matchState = MatchState.Finished;
        match.results = results;

        // 更新玩家统计和评分
        foreach (PVPPlayer player in match.players)
        {
            MatchResult result = results[player.playerId];
            UpdatePlayerStats(player, result);

            player.currentMatch = null;
            player.isInMatch = false;
        }

        // 移动到历史记录
        matchHistory.Add(match);
        activeMatches.Remove(match);

        OnMatchEnded?.Invoke(match);

        if (enableDebugMode)
        {
            Debug.Log($"PVPSystem: 匹配 {matchId} 结束");
        }
    }

    /// <summary>
    /// 更新玩家统计
    /// </summary>
    void UpdatePlayerStats(PVPPlayer player, MatchResult result)
    {
        player.gamesPlayed++;

        switch (result)
        {
            case MatchResult.Victory:
                player.gamesWon++;
                player.currentStreak++;
                if (player.currentStreak > player.bestStreak)
                {
                    player.bestStreak = player.currentStreak;
                }
                player.rating += baseRewardRating;
                break;

            case MatchResult.Defeat:
                player.gamesLost++;
                player.currentStreak = 0;
                player.rating = Mathf.Max(0, player.rating - baseRewardRating);
                break;

            case MatchResult.Draw:
                player.currentStreak = 0;
                // 评分不变
                break;
        }

        UpdatePlayerRank(player);
        OnPlayerRankChanged?.Invoke(player);
    }

    /// <summary>
    /// 更新玩家段位
    /// </summary>
    void UpdatePlayerRank(PVPPlayer player)
    {
        PVPRank oldRank = player.rank;

        if (player.rating >= 2500)
        {
            player.rank = PVPRank.Grandmaster;
        }
        else if (player.rating >= 2200)
        {
            player.rank = PVPRank.Master;
        }
        else if (player.rating >= 1900)
        {
            player.rank = PVPRank.Diamond;
        }
        else if (player.rating >= 1600)
        {
            player.rank = PVPRank.Platinum;
        }
        else if (player.rating >= 1300)
        {
            player.rank = PVPRank.Gold;
        }
        else if (player.rating >= 1000)
        {
            player.rank = PVPRank.Silver;
        }
        else
        {
            player.rank = PVPRank.Bronze;
        }

        if (oldRank != player.rank)
        {
            if (enableDebugMode)
            {
                Debug.Log($"PVPSystem: 玩家 {player.playerName} 段位变更为 {player.rank}");
            }
        }
    }

    /// <summary>
    /// 更新排行榜
    /// </summary>
    void UpdateLeaderboard()
    {
        leaderboard = pvpPlayers
            .OrderByDescending(p => p.rating)
            .ThenByDescending(p => p.gamesWon)
            .Take(leaderboardSize)
            .ToList();

        OnLeaderboardUpdated?.Invoke(leaderboard);

        if (enableDebugMode)
        {
            Debug.Log($"PVPSystem: 排行榜已更新，共 {leaderboard.Count} 名玩家");
        }
    }

    /// <summary>
    /// 获取玩家排行
    /// </summary>
    public int GetPlayerRank(int playerId)
    {
        PVPPlayer player = leaderboard.Find(p => p.playerId == playerId);
        return player != null ? leaderboard.IndexOf(player) + 1 : -1;
    }

    /// <summary>
    /// 获取排行榜
    /// </summary>
    public List<PVPPlayer> GetLeaderboard()
    {
        return new List<PVPPlayer>(leaderboard);
    }

    /// <summary>
    /// 获取玩家信息
    /// </summary>
    public PVPPlayer GetPlayer(int playerId)
    {
        return pvpPlayers.Find(p => p.playerId == playerId);
    }

    /// <summary>
    /// 获取活跃匹配
    /// </summary>
    public List<PVPMatch> GetActiveMatches()
    {
        return new List<PVPMatch>(activeMatches);
    }

    /// <summary>
    /// 获取匹配历史
    /// </summary>
    public List<PVPMatch> GetMatchHistory(int playerId = -1)
    {
        if (playerId == -1)
        {
            return new List<PVPMatch>(matchHistory);
        }
        else
        {
            return matchHistory.Where(m => m.players.Any(p => p.playerId == playerId)).ToList();
        }
    }

    /// <summary>
    /// 生成匹配ID
    /// </summary>
    int GenerateMatchId()
    {
        return Random.Range(10000, 99999);
    }

    /// <summary>
    /// 更新PVP系统
    /// </summary>
    void UpdatePVPSystem()
    {
        // 处理匹配
        if (isMatchmakingActive)
        {
            ProcessMatchmaking();
        }

        // 检查匹配超时
        CheckMatchmakingTimeouts();

        // 更新排行榜
        if (Time.time - lastLeaderboardUpdate >= ratingUpdateInterval)
        {
            UpdateLeaderboard();
            lastLeaderboardUpdate = Time.time;
        }

        // 更新玩家在线状态
        UpdatePlayerOnlineStatus();
    }

    /// <summary>
    /// 检查匹配超时
    /// </summary>
    void CheckMatchmakingTimeouts()
    {
        List<PVPPlayer> timedOutPlayers = new List<PVPPlayer>();

        foreach (PVPPlayer player in matchmakingQueue)
        {
            if (Time.time - player.queueJoinTime >= matchmakingTimeout)
            {
                timedOutPlayers.Add(player);
            }
        }

        foreach (PVPPlayer player in timedOutPlayers)
        {
            LeaveMatchmakingQueue(player.playerId);
            if (enableDebugMode)
            {
                Debug.Log($"PVPSystem: 玩家 {player.playerName} 匹配超时");
            }
        }
    }

    /// <summary>
    /// 更新玩家在线状态
    /// </summary>
    void UpdatePlayerOnlineStatus()
    {
        foreach (PVPPlayer player in pvpPlayers)
        {
            // 简化在线状态检查
            player.isOnline = (Time.time - player.lastActiveTime) < 300f; // 5分钟内活跃
        }
    }

    /// <summary>
    /// 加载PVP数据
    /// </summary>
    private void LoadPVPData()
    {
        // 从PlayerPrefs或文件加载PVP数据
        // 这里是简化实现
    }

    /// <summary>
    /// 保存PVP数据
    /// </summary>
    private void SavePVPData()
    {
        // 保存PVP数据到PlayerPrefs或文件
        // 这里是简化实现
    }

    /// <summary>
    /// 开始PVP更新
    /// </summary>
    private void StartPVPUpdates()
    {
        InvokeRepeating("UpdatePVPSystem", 0f, pvpUpdateInterval);
        isMatchmakingActive = true;
    }
}

// PVP相关数据结构
[System.Serializable]
public class PVPPlayer
{
    public int playerId;
    public string playerName;
    public int rating;
    public int gamesPlayed;
    public int gamesWon;
    public int gamesLost;
    public int currentStreak;
    public int bestStreak;
    public PVPRank rank;
    public bool isOnline;
    public bool isInQueue;
    public bool isInMatch;
    public float lastActiveTime;
    public float queueJoinTime;
    public PVPMatch currentMatch;
}

[System.Serializable]
public class PVPMatch
{
    public int matchId;
    public List<PVPPlayer> players;
    public float startTime;
    public float endTime;
    public MatchState matchState;
    public int mapSeed;
    public Dictionary<int, MatchResult> results;
}

[System.Serializable]
public class PVPStatistics
{
    public int totalMatchesPlayed;
    public int totalPlayersRegistered;
    public float averageMatchDuration;
    public Dictionary<PVPRank, int> playersByRank;
}

// 枚举定义
public enum PVPRank
{
    Bronze,
    Silver,
    Gold,
    Platinum,
    Diamond,
    Master,
    Grandmaster
}

public enum MatchState
{
    Starting,
    Ongoing,
    Finished
}

public enum MatchResult
{
    Victory,
    Defeat,
    Draw
}