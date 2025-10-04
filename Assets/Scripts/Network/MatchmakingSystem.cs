using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using System.Linq;

/// <summary>
/// 匹配系统
/// 管理玩家匹配、房间创建、匹配算法和排行榜
/// </summary>
public class MatchmakingSystem : MonoBehaviour
{
    [Header("匹配系统配置")]
    public bool enableMatchmaking = true;
    public bool enableDebugMode = false;
    public float matchmakingUpdateInterval = 1f; // 匹配更新间隔（秒）
    
    [Header("匹配参数")]
    public int maxPlayersPerMatch = 2;
    public float matchmakingTimeout = 300f; // 5分钟匹配超时
    public float skillRangeMultiplier = 0.2f; // 技能范围倍数
    public int maxMatchmakingAttempts = 10; // 最大匹配尝试次数
    
    [Header("房间配置")]
    public int maxRooms = 100;
    public float roomTimeout = 600f; // 10分钟房间超时
    public int maxPlayersPerRoom = 8;
    
    // 单例模式
    private static MatchmakingSystem _instance;
    public static MatchmakingSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<MatchmakingSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("MatchmakingSystem");
                    _instance = go.AddComponent<MatchmakingSystem>();
                }
            }
            return _instance;
        }
    }
    
    // 匹配数据
    private List<PlayerMatchmakingData> matchmakingQueue = new List<PlayerMatchmakingData>();
    private List<MatchRoom> activeRooms = new List<MatchRoom>();
    private Dictionary<int, PlayerProfile> playerProfiles = new Dictionary<int, PlayerProfile>();
    private List<MatchResult> matchHistory = new List<MatchResult>();
    
    // 匹配状态
    private bool isMatchmaking = false;
    private float matchmakingStartTime = 0f;
    private int currentMatchmakingAttempts = 0;
    
    // 匹配统计
    private MatchmakingStatistics matchmakingStats = new MatchmakingStatistics();
    
    // 事件系统
    public static System.Action<MatchRoom> OnMatchFound;
    public static System.Action<MatchRoom> OnMatchStarted;
    public static System.Action<MatchResult> OnMatchCompleted;
    public static System.Action<PlayerMatchmakingData> OnPlayerJoinedQueue;
    public static System.Action<PlayerMatchmakingData> OnPlayerLeftQueue;
    public static System.Action<string> OnMatchmakingError;
    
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
        InitializeMatchmakingSystem();
        StartMatchmakingProcess();
    }
    
    void Update()
    {
        if (enableMatchmaking)
        {
            UpdateMatchmaking();
            UpdateRooms();
            UpdatePlayerProfiles();
        }
    }
    
    /// <summary>
    /// 初始化匹配系统
    /// </summary>
    void InitializeMatchmakingSystem()
    {
        matchmakingQueue.Clear();
        activeRooms.Clear();
        playerProfiles.Clear();
        matchHistory.Clear();
        
        isMatchmaking = false;
        matchmakingStartTime = 0f;
        currentMatchmakingAttempts = 0;
        
        if (enableDebugMode)
        {
            Debug.Log("匹配系统初始化完成");
        }
    }
    
    /// <summary>
    /// 开始匹配流程
    /// </summary>
    void StartMatchmakingProcess()
    {
        InvokeRepeating(nameof(ProcessMatchmaking), matchmakingUpdateInterval, matchmakingUpdateInterval);
    }
    
    /// <summary>
    /// 更新匹配系统
    /// </summary>
    void UpdateMatchmaking()
    {
        // 检查匹配超时
        if (isMatchmaking && Time.time - matchmakingStartTime > matchmakingTimeout)
        {
            HandleMatchmakingTimeout();
        }
        
        // 更新匹配统计
        UpdateMatchmakingStatistics();
    }
    
    /// <summary>
    /// 更新房间
    /// </summary>
    void UpdateRooms()
    {
        var expiredRooms = new List<MatchRoom>();
        
        foreach (var room in activeRooms)
        {
            room.Update();
            
            if (room.IsExpired())
            {
                expiredRooms.Add(room);
            }
        }
        
        // 清理过期房间
        foreach (var room in expiredRooms)
        {
            RemoveRoom(room);
        }
    }
    
    /// <summary>
    /// 更新玩家档案
    /// </summary>
    void UpdatePlayerProfiles()
    {
        // 这里可以添加玩家档案更新逻辑
        // 例如：更新技能等级、胜率等
    }
    
    /// <summary>
    /// 处理匹配
    /// </summary>
    void ProcessMatchmaking()
    {
        if (matchmakingQueue.Count >= maxPlayersPerMatch)
        {
            TryFindMatch();
        }
    }
    
    /// <summary>
    /// 尝试找到匹配
    /// </summary>
    void TryFindMatch()
    {
        if (currentMatchmakingAttempts >= maxMatchmakingAttempts)
        {
            HandleMatchmakingFailure();
            return;
        }
        
        currentMatchmakingAttempts++;
        
        // 尝试匹配玩家
        List<PlayerMatchmakingData> matchedPlayers = FindMatchingPlayers();
        
        if (matchedPlayers.Count >= maxPlayersPerMatch)
        {
            CreateMatch(matchedPlayers);
        }
        else
        {
            // 扩大匹配范围
            ExpandMatchmakingRange();
        }
    }
    
    /// <summary>
    /// 寻找匹配的玩家
    /// </summary>
    List<PlayerMatchmakingData> FindMatchingPlayers()
    {
        List<PlayerMatchmakingData> matchedPlayers = new List<PlayerMatchmakingData>();
        
        // 按技能等级排序
        var sortedQueue = matchmakingQueue.OrderBy(p => p.skillRating).ToList();
        
        for (int i = 0; i < sortedQueue.Count; i++)
        {
            PlayerMatchmakingData player = sortedQueue[i];
            
            if (matchedPlayers.Count == 0)
            {
                matchedPlayers.Add(player);
            }
            else
            {
                // 检查技能等级是否在范围内
                float skillRange = player.skillRating * skillRangeMultiplier;
                bool canMatch = true;
                
                foreach (var matchedPlayer in matchedPlayers)
                {
                    if (Mathf.Abs(player.skillRating - matchedPlayer.skillRating) > skillRange)
                    {
                        canMatch = false;
                        break;
                    }
                }
                
                if (canMatch)
                {
                    matchedPlayers.Add(player);
                    
                    if (matchedPlayers.Count >= maxPlayersPerMatch)
                    {
                        break;
                    }
                }
            }
        }
        
        return matchedPlayers;
    }
    
    /// <summary>
    /// 创建匹配
    /// </summary>
    void CreateMatch(List<PlayerMatchmakingData> players)
    {
        MatchRoom room = new MatchRoom
        {
            roomID = GenerateRoomID(),
            players = new List<PlayerMatchmakingData>(players),
            matchType = MatchType.Ranked,
            mapID = SelectRandomMap(),
            status = RoomStatus.Waiting,
            createdTime = Time.time,
            startTime = 0f,
            endTime = 0f
        };
        
        activeRooms.Add(room);
        
        // 从匹配队列中移除玩家
        foreach (var player in players)
        {
            matchmakingQueue.Remove(player);
        }
        
        // 重置匹配状态
        isMatchmaking = false;
        currentMatchmakingAttempts = 0;
        
        if (enableDebugMode)
        {
            Debug.Log($"创建匹配房间: {room.roomID}, 玩家数量: {players.Count}");
        }
        
        OnMatchFound?.Invoke(room);
        
        // 开始匹配
        StartCoroutine(StartMatchAfterDelay(room, 5f)); // 5秒后开始
    }
    
    /// <summary>
    /// 延迟开始匹配
    /// </summary>
    IEnumerator StartMatchAfterDelay(MatchRoom room, float delay)
    {
        yield return new WaitForSeconds(delay);
        
        StartMatch(room);
    }
    
    /// <summary>
    /// 开始匹配
    /// </summary>
    void StartMatch(MatchRoom room)
    {
        room.status = RoomStatus.InProgress;
        room.startTime = Time.time;
        
        if (enableDebugMode)
        {
            Debug.Log($"开始匹配: {room.roomID}");
        }
        
        OnMatchStarted?.Invoke(room);
    }
    
    /// <summary>
    /// 完成匹配
    /// </summary>
    public void CompleteMatch(string roomID, MatchResult result)
    {
        MatchRoom room = GetRoomByID(roomID);
        if (room == null) return;
        
        room.status = RoomStatus.Completed;
        room.endTime = Time.time;
        
        // 更新玩家档案
        UpdatePlayerProfilesAfterMatch(room, result);
        
        // 添加到匹配历史
        matchHistory.Add(result);
        
        if (enableDebugMode)
        {
            Debug.Log($"完成匹配: {roomID}, 获胜者: {result.winnerID}");
        }
        
        OnMatchCompleted?.Invoke(result);
        
        // 移除房间
        RemoveRoom(room);
    }
    
    /// <summary>
    /// 更新玩家档案
    /// </summary>
    void UpdatePlayerProfilesAfterMatch(MatchRoom room, MatchResult result)
    {
        foreach (var player in room.players)
        {
            if (!playerProfiles.ContainsKey(player.playerID))
            {
                playerProfiles[player.playerID] = new PlayerProfile
                {
                    playerID = player.playerID,
                    playerName = player.playerName,
                    skillRating = player.skillRating,
                    wins = 0,
                    losses = 0,
                    draws = 0,
                    totalMatches = 0
                };
            }
            
            PlayerProfile profile = playerProfiles[player.playerID];
            profile.totalMatches++;
            
            if (player.playerID == result.winnerID)
            {
                profile.wins++;
                profile.skillRating += CalculateSkillRatingChange(profile.skillRating, true);
            }
            else if (result.winnerID == -1) // 平局
            {
                profile.draws++;
                profile.skillRating += CalculateSkillRatingChange(profile.skillRating, null);
            }
            else
            {
                profile.losses++;
                profile.skillRating += CalculateSkillRatingChange(profile.skillRating, false);
            }
            
            profile.skillRating = Mathf.Max(0, profile.skillRating); // 确保技能等级不为负数
        }
    }
    
    /// <summary>
    /// 计算技能等级变化
    /// </summary>
    float CalculateSkillRatingChange(float currentRating, bool? won)
    {
        float baseChange = 25f; // 基础变化值
        
        if (won == true)
        {
            return baseChange;
        }
        else if (won == false)
        {
            return -baseChange;
        }
        else // 平局
        {
            return 0f;
        }
    }
    
    /// <summary>
    /// 扩大匹配范围
    /// </summary>
    void ExpandMatchmakingRange()
    {
        skillRangeMultiplier += 0.1f; // 扩大10%
        
        if (enableDebugMode)
        {
            Debug.Log($"扩大匹配范围: {skillRangeMultiplier}");
        }
    }
    
    /// <summary>
    /// 处理匹配超时
    /// </summary>
    void HandleMatchmakingTimeout()
    {
        isMatchmaking = false;
        currentMatchmakingAttempts = 0;
        
        if (enableDebugMode)
        {
            Debug.Log("匹配超时");
        }
        
        OnMatchmakingError?.Invoke("匹配超时，请重试");
    }
    
    /// <summary>
    /// 处理匹配失败
    /// </summary>
    void HandleMatchmakingFailure()
    {
        isMatchmaking = false;
        currentMatchmakingAttempts = 0;
        
        if (enableDebugMode)
        {
            Debug.Log("匹配失败");
        }
        
        OnMatchmakingError?.Invoke("匹配失败，请重试");
    }
    
    /// <summary>
    /// 更新匹配统计
    /// </summary>
    void UpdateMatchmakingStatistics()
    {
        matchmakingStats.queueSize = matchmakingQueue.Count;
        matchmakingStats.activeRooms = activeRooms.Count;
        matchmakingStats.totalPlayers = playerProfiles.Count;
        matchmakingStats.isMatchmaking = isMatchmaking;
        matchmakingStats.matchmakingTime = isMatchmaking ? Time.time - matchmakingStartTime : 0f;
    }
    
    // 公共方法
    public void JoinMatchmakingQueue(int playerID, string playerName, float skillRating)
    {
        PlayerMatchmakingData player = new PlayerMatchmakingData
        {
            playerID = playerID,
            playerName = playerName,
            skillRating = skillRating,
            joinTime = Time.time,
            preferences = new MatchmakingPreferences()
        };
        
        matchmakingQueue.Add(player);
        
        if (!isMatchmaking)
        {
            isMatchmaking = true;
            matchmakingStartTime = Time.time;
            currentMatchmakingAttempts = 0;
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"玩家加入匹配队列: {playerName} (ID: {playerID})");
        }
        
        OnPlayerJoinedQueue?.Invoke(player);
    }
    
    public void LeaveMatchmakingQueue(int playerID)
    {
        PlayerMatchmakingData player = matchmakingQueue.FirstOrDefault(p => p.playerID == playerID);
        if (player != null)
        {
            matchmakingQueue.Remove(player);
            
            if (enableDebugMode)
            {
                Debug.Log($"玩家离开匹配队列: {player.playerName} (ID: {playerID})");
            }
            
            OnPlayerLeftQueue?.Invoke(player);
        }
    }
    
    public MatchRoom GetRoomByID(string roomID)
    {
        return activeRooms.FirstOrDefault(r => r.roomID == roomID);
    }
    
    public List<MatchRoom> GetActiveRooms()
    {
        return new List<MatchRoom>(activeRooms);
    }
    
    public List<PlayerMatchmakingData> GetMatchmakingQueue()
    {
        return new List<PlayerMatchmakingData>(matchmakingQueue);
    }
    
    public PlayerProfile GetPlayerProfile(int playerID)
    {
        if (playerProfiles.ContainsKey(playerID))
        {
            return playerProfiles[playerID];
        }
        return null;
    }
    
    public List<PlayerProfile> GetTopPlayers(int count = 10)
    {
        return playerProfiles.Values
            .OrderByDescending(p => p.skillRating)
            .Take(count)
            .ToList();
    }
    
    public MatchmakingStatistics GetMatchmakingStatistics()
    {
        return matchmakingStats;
    }
    
    public void RemoveRoom(MatchRoom room)
    {
        activeRooms.Remove(room);
        
        if (enableDebugMode)
        {
            Debug.Log($"移除房间: {room.roomID}");
        }
    }
    
    // 辅助方法
    string GenerateRoomID()
    {
        return $"room_{System.DateTime.Now.Ticks}";
    }
    
    string SelectRandomMap()
    {
        string[] maps = { "map_001", "map_002", "map_003", "map_004", "map_005" };
        return maps[Random.Range(0, maps.Length)];
    }
    
    /// <summary>
    /// 重置匹配系统
    /// </summary>
    public void ResetMatchmakingSystem()
    {
        matchmakingQueue.Clear();
        activeRooms.Clear();
        matchHistory.Clear();
        
        isMatchmaking = false;
        matchmakingStartTime = 0f;
        currentMatchmakingAttempts = 0;
        
        if (enableDebugMode)
        {
            Debug.Log("匹配系统重置");
        }
    }
}

/// <summary>
/// 匹配类型
/// </summary>
public enum MatchType
{
    Casual,
    Ranked,
    Tournament,
    Custom
}

/// <summary>
/// 房间状态
/// </summary>
public enum RoomStatus
{
    Waiting,
    InProgress,
    Completed,
    Cancelled
}

/// <summary>
/// 玩家匹配数据
/// </summary>
[System.Serializable]
public class PlayerMatchmakingData
{
    public int playerID;
    public string playerName;
    public float skillRating;
    public float joinTime;
    public MatchmakingPreferences preferences;
}

/// <summary>
/// 匹配偏好
/// </summary>
[System.Serializable]
public class MatchmakingPreferences
{
    public MatchType preferredMatchType;
    public string preferredMap;
    public int maxWaitTime;
    public bool allowSkillDifference;
}

/// <summary>
/// 匹配房间
/// </summary>
[System.Serializable]
public class MatchRoom
{
    public string roomID;
    public List<PlayerMatchmakingData> players;
    public MatchType matchType;
    public string mapID;
    public RoomStatus status;
    public float createdTime;
    public float startTime;
    public float endTime;
    
    public void Update()
    {
        // 这里可以添加房间更新逻辑
    }
    
    public bool IsExpired()
    {
        return Time.time - createdTime > 600f; // 10分钟超时
    }
}

/// <summary>
/// 匹配结果
/// </summary>
[System.Serializable]
public class MatchResult
{
    public string roomID;
    public int winnerID;
    public float duration;
    public System.DateTime endTime;
    public List<PlayerMatchResult> playerResults;
}

/// <summary>
/// 玩家匹配结果
/// </summary>
[System.Serializable]
public class PlayerMatchResult
{
    public int playerID;
    public bool won;
    public float score;
    public Dictionary<string, object> statistics;
}

/// <summary>
/// 玩家档案
/// </summary>
[System.Serializable]
public class PlayerProfile
{
    public int playerID;
    public string playerName;
    public float skillRating;
    public int wins;
    public int losses;
    public int draws;
    public int totalMatches;
    
    public float WinRate => totalMatches > 0 ? (float)wins / totalMatches : 0f;
}

/// <summary>
/// 匹配统计
/// </summary>
[System.Serializable]
public class MatchmakingStatistics
{
    public int queueSize;
    public int activeRooms;
    public int totalPlayers;
    public bool isMatchmaking;
    public float matchmakingTime;
}
