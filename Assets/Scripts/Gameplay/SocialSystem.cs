using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/// <summary>
/// 社交系统
/// 管理游戏中的社交功能，包括好友、排行榜、公会、聊天等
/// </summary>
public class SocialSystem : MonoBehaviour
{
    [Header("社交系统配置")]
    public bool enableSocialSystem = true;
    public bool enableDebugMode = false;
    public float socialUpdateInterval = 5f; // 社交更新间隔（秒）

    [Header("好友系统配置")]
    public int maxFriends = 100;
    public int maxFriendRequests = 50;

    [Header("公会系统配置")]
    public int maxGuildMembers = 50;
    public int maxGuildLevel = 10;

    // 单例模式
    private static SocialSystem _instance;
    public static SocialSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<SocialSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("SocialSystem");
                    _instance = go.AddComponent<SocialSystem>();
                }
            }
            return _instance;
        }
    }

    // 好友数据
    private List<FriendData> friends = new List<FriendData>();
    private List<FriendRequest> sentRequests = new List<FriendRequest>();
    private List<FriendRequest> receivedRequests = new List<FriendRequest>();

    // 公会数据
    private GuildData currentGuild;
    private List<GuildData> availableGuilds = new List<GuildData>();

    // 排行榜数据
    private List<LeaderboardEntry> globalLeaderboard = new List<LeaderboardEntry>();
    private List<LeaderboardEntry> friendsLeaderboard = new List<LeaderboardEntry>();
    private Dictionary<LeaderboardType, List<LeaderboardEntry>> leaderboards = new Dictionary<LeaderboardType, List<LeaderboardEntry>>();

    // 聊天数据
    private List<ChatMessage> globalChat = new List<ChatMessage>();
    private List<ChatMessage> guildChat = new List<ChatMessage>();
    private Dictionary<string, List<ChatMessage>> privateChats = new Dictionary<string, List<ChatMessage>>();

    // 社交统计
    private SocialMetrics socialMetrics = new SocialMetrics();

    // 事件系统
    public static System.Action<FriendData> OnFriendAdded;
    public static System.Action<FriendData> OnFriendRemoved;
    public static System.Action<FriendRequest> OnFriendRequestReceived;
    public static System.Action<GuildData> OnGuildJoined;
    public static System.Action<ChatMessage> OnChatMessageReceived;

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
        InitializeDefaultGuilds();
    }

    void Start()
    {
        StartCoroutine(SocialUpdateLoop());
        SetupEventListeners();
    }

    /// <summary>
    /// 初始化排行榜
    /// </summary>
    void InitializeLeaderboards()
    {
        leaderboards.Clear();

        // 初始化各种排行榜
        leaderboards[LeaderboardType.GlobalScore] = new List<LeaderboardEntry>();
        leaderboards[LeaderboardType.FriendsScore] = new List<LeaderboardEntry>();
        leaderboards[LeaderboardType.GuildScore] = new List<LeaderboardEntry>();
        leaderboards[LeaderboardType.Victories] = new List<LeaderboardEntry>();
        leaderboards[LeaderboardType.Level] = new List<LeaderboardEntry>();

        // 添加一些示例数据
        for (int i = 0; i < 20; i++)
        {
            LeaderboardEntry entry = new LeaderboardEntry
            {
                playerId = $"player_{i}",
                playerName = $"玩家{i + 1}",
                score = Random.Range(1000, 10000),
                rank = i + 1,
                level = Random.Range(1, 50),
                victories = Random.Range(0, 100)
            };
            leaderboards[LeaderboardType.GlobalScore].Add(entry);
        }

        // 按分数排序
        leaderboards[LeaderboardType.GlobalScore].Sort((a, b) => b.score.CompareTo(a.score));
        for (int i = 0; i < leaderboards[LeaderboardType.GlobalScore].Count; i++)
        {
            leaderboards[LeaderboardType.GlobalScore][i].rank = i + 1;
        }
    }

    /// <summary>
    /// 初始化默认公会
    /// </summary>
    void InitializeDefaultGuilds()
    {
        availableGuilds.Clear();

        availableGuilds.Add(new GuildData
        {
            id = "guild_warriors",
            name = "勇士联盟",
            description = "由最勇敢的战士组成的联盟",
            level = 5,
            memberCount = 23,
            maxMembers = 50,
            leaderId = "leader_1",
            leaderName = "战神",
            totalScore = 150000,
            requirements = new Dictionary<string, int> { { "level", 5 }, { "score", 1000 } }
        });

        availableGuilds.Add(new GuildData
        {
            id = "guild_mages",
            name = "法师公会",
            description = "智慧与魔法的殿堂",
            level = 4,
            memberCount = 18,
            maxMembers = 50,
            leaderId = "leader_2",
            leaderName = "大法师",
            totalScore = 120000,
            requirements = new Dictionary<string, int> { { "level", 3 }, { "score", 800 } }
        });

        availableGuilds.Add(new GuildData
        {
            id = "guild_engineers",
            name = "工程师联盟",
            description = "科技与创新的先锋",
            level = 3,
            memberCount = 15,
            maxMembers = 50,
            leaderId = "leader_3",
            leaderName = "首席工程师",
            totalScore = 90000,
            requirements = new Dictionary<string, int> { { "level", 2 }, { "score", 500 } }
        });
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
    /// 社交更新循环
    /// </summary>
    IEnumerator SocialUpdateLoop()
    {
        while (true)
        {
            if (enableSocialSystem)
            {
                UpdateLeaderboards();
                UpdateSocialMetrics();
                CleanupOldChatMessages();
            }

            yield return new WaitForSeconds(socialUpdateInterval);
        }
    }

    /// <summary>
    /// 更新排行榜
    /// </summary>
    void UpdateLeaderboards()
    {
        // 这里可以从服务器获取最新排行榜数据
        // 简化实现
    }

    /// <summary>
    /// 更新社交指标
    /// </summary>
    void UpdateSocialMetrics()
    {
        socialMetrics.friendCount = friends.Count;
        socialMetrics.guildMemberCount = currentGuild != null ? currentGuild.memberCount : 0;
        socialMetrics.totalChatMessages = globalChat.Count + guildChat.Count;

        foreach (var chat in privateChats.Values)
        {
            socialMetrics.totalChatMessages += chat.Count;
        }
    }

    /// <summary>
    /// 清理旧聊天消息
    /// </summary>
    void CleanupOldChatMessages()
    {
        float maxAge = 3600f; // 1小时
        float currentTime = Time.time;

        // 清理全局聊天
        globalChat.RemoveAll(msg => currentTime - msg.timestamp > maxAge);

        // 清理公会聊天
        guildChat.RemoveAll(msg => currentTime - msg.timestamp > maxAge);

        // 清理私聊
        foreach (var chat in privateChats)
        {
            chat.Value.RemoveAll(msg => currentTime - msg.timestamp > maxAge);
        }
    }

    // 好友系统方法
    /// <summary>
    /// 发送好友请求
    /// </summary>
    public bool SendFriendRequest(string playerId, string playerName)
    {
        if (friends.Count >= maxFriends)
        {
            if (enableDebugMode)
            {
                Debug.LogWarning("好友数量已达上限");
            }
            return false;
        }

        // 检查是否已经是好友
        if (friends.Exists(f => f.playerId == playerId))
        {
            return false;
        }

        // 检查是否已经发送过请求
        if (sentRequests.Exists(r => r.targetPlayerId == playerId))
        {
            return false;
        }

        FriendRequest request = new FriendRequest
        {
            id = System.Guid.NewGuid().ToString(),
            senderPlayerId = "current_player", // 当前玩家ID
            senderPlayerName = "当前玩家", // 当前玩家名称
            targetPlayerId = playerId,
            targetPlayerName = playerName,
            timestamp = Time.time,
            status = RequestStatus.Pending
        };

        sentRequests.Add(request);

        if (enableDebugMode)
        {
            Debug.Log($"发送好友请求给: {playerName}");
        }

        return true;
    }

    /// <summary>
    /// 接受好友请求
    /// </summary>
    public bool AcceptFriendRequest(string requestId)
    {
        FriendRequest request = receivedRequests.Find(r => r.id == requestId);
        if (request == null || request.status != RequestStatus.Pending)
        {
            return false;
        }

        request.status = RequestStatus.Accepted;

        // 添加好友
        FriendData friend = new FriendData
        {
            playerId = request.senderPlayerId,
            playerName = request.senderPlayerName,
            level = 1, // 默认等级
            isOnline = true,
            lastSeen = Time.time
        };

        friends.Add(friend);
        receivedRequests.Remove(request);

        OnFriendAdded?.Invoke(friend);

        if (enableDebugMode)
        {
            Debug.Log($"接受好友请求: {request.senderPlayerName}");
        }

        return true;
    }

    /// <summary>
    /// 拒绝好友请求
    /// </summary>
    public bool RejectFriendRequest(string requestId)
    {
        FriendRequest request = receivedRequests.Find(r => r.id == requestId);
        if (request == null)
        {
            return false;
        }

        request.status = RequestStatus.Rejected;
        receivedRequests.Remove(request);

        if (enableDebugMode)
        {
            Debug.Log($"拒绝好友请求: {request.senderPlayerName}");
        }

        return true;
    }

    /// <summary>
    /// 移除好友
    /// </summary>
    public bool RemoveFriend(string playerId)
    {
        FriendData friend = friends.Find(f => f.playerId == playerId);
        if (friend == null)
        {
            return false;
        }

        friends.Remove(friend);
        OnFriendRemoved?.Invoke(friend);

        if (enableDebugMode)
        {
            Debug.Log($"移除好友: {friend.playerName}");
        }

        return true;
    }

    /// <summary>
    /// 接收好友请求（模拟）
    /// </summary>
    public void ReceiveFriendRequest(string senderId, string senderName)
    {
        FriendRequest request = new FriendRequest
        {
            id = System.Guid.NewGuid().ToString(),
            senderPlayerId = senderId,
            senderPlayerName = senderName,
            targetPlayerId = "current_player",
            targetPlayerName = "当前玩家",
            timestamp = Time.time,
            status = RequestStatus.Pending
        };

        receivedRequests.Add(request);
        OnFriendRequestReceived?.Invoke(request);

        if (enableDebugMode)
        {
            Debug.Log($"收到好友请求: {senderName}");
        }
    }

    // 公会系统方法
    /// <summary>
    /// 加入公会
    /// </summary>
    public bool JoinGuild(string guildId)
    {
        if (currentGuild != null)
        {
            if (enableDebugMode)
            {
                Debug.LogWarning("已经加入公会");
            }
            return false;
        }

        GuildData guild = availableGuilds.Find(g => g.id == guildId);
        if (guild == null || guild.memberCount >= guild.maxMembers)
        {
            return false;
        }

        // 检查加入要求
        if (!CheckGuildRequirements(guild))
        {
            if (enableDebugMode)
            {
                Debug.LogWarning("不符合公会加入要求");
            }
            return false;
        }

        currentGuild = guild;
        guild.memberCount++;

        OnGuildJoined?.Invoke(guild);

        if (enableDebugMode)
        {
            Debug.Log($"加入公会: {guild.name}");
        }

        return true;
    }

    /// <summary>
    /// 离开公会
    /// </summary>
    public bool LeaveGuild()
    {
        if (currentGuild == null)
        {
            return false;
        }

        currentGuild.memberCount--;
        currentGuild = null;

        if (enableDebugMode)
        {
            Debug.Log("离开公会");
        }

        return true;
    }

    /// <summary>
    /// 检查公会加入要求
    /// </summary>
    bool CheckGuildRequirements(GuildData guild)
    {
        if (guild.requirements == null)
        {
            return true;
        }

        foreach (var requirement in guild.requirements)
        {
            switch (requirement.Key)
            {
                case "level":
                    // 检查玩家等级
                    // if (PlayerLevel < requirement.Value) return false;
                    break;
                case "score":
                    // 检查玩家分数
                    // if (PlayerScore < requirement.Value) return false;
                    break;
            }
        }

        return true;
    }

    // 排行榜方法
    /// <summary>
    /// 获取排行榜
    /// </summary>
    public List<LeaderboardEntry> GetLeaderboard(LeaderboardType type, int maxEntries = 50)
    {
        if (!leaderboards.ContainsKey(type))
        {
            return new List<LeaderboardEntry>();
        }

        List<LeaderboardEntry> entries = leaderboards[type];
        if (entries.Count > maxEntries)
        {
            return entries.GetRange(0, maxEntries);
        }

        return new List<LeaderboardEntry>(entries);
    }

    /// <summary>
    /// 更新玩家排行榜分数
    /// </summary>
    public void UpdatePlayerScore(string playerId, int newScore, LeaderboardType type = LeaderboardType.GlobalScore)
    {
        if (!leaderboards.ContainsKey(type))
        {
            return;
        }

        List<LeaderboardEntry> entries = leaderboards[type];
        LeaderboardEntry entry = entries.Find(e => e.playerId == playerId);

        if (entry != null)
        {
            entry.score = newScore;
            entries.Sort((a, b) => b.score.CompareTo(a.score));

            // 更新排名
            for (int i = 0; i < entries.Count; i++)
            {
                entries[i].rank = i + 1;
            }
        }
    }

    // 聊天系统方法
    /// <summary>
    /// 发送全局聊天消息
    /// </summary>
    public void SendGlobalChatMessage(string message)
    {
        ChatMessage chatMessage = new ChatMessage
        {
            id = System.Guid.NewGuid().ToString(),
            senderId = "current_player",
            senderName = "当前玩家",
            message = message,
            timestamp = Time.time,
            channel = ChatChannel.Global
        };

        globalChat.Add(chatMessage);

        if (enableDebugMode)
        {
            Debug.Log($"发送全局聊天: {message}");
        }
    }

    /// <summary>
    /// 发送公会聊天消息
    /// </summary>
    public void SendGuildChatMessage(string message)
    {
        if (currentGuild == null)
        {
            return;
        }

        ChatMessage chatMessage = new ChatMessage
        {
            id = System.Guid.NewGuid().ToString(),
            senderId = "current_player",
            senderName = "当前玩家",
            message = message,
            timestamp = Time.time,
            channel = ChatChannel.Guild
        };

        guildChat.Add(chatMessage);

        if (enableDebugMode)
        {
            Debug.Log($"发送公会聊天: {message}");
        }
    }

    /// <summary>
    /// 发送私聊消息
    /// </summary>
    public void SendPrivateMessage(string targetPlayerId, string message)
    {
        if (!privateChats.ContainsKey(targetPlayerId))
        {
            privateChats[targetPlayerId] = new List<ChatMessage>();
        }

        ChatMessage chatMessage = new ChatMessage
        {
            id = System.Guid.NewGuid().ToString(),
            senderId = "current_player",
            senderName = "当前玩家",
            message = message,
            timestamp = Time.time,
            channel = ChatChannel.Private
        };

        privateChats[targetPlayerId].Add(chatMessage);

        if (enableDebugMode)
        {
            Debug.Log($"发送私聊给 {targetPlayerId}: {message}");
        }
    }

    /// <summary>
    /// 获取聊天消息
    /// </summary>
    public List<ChatMessage> GetChatMessages(ChatChannel channel, string targetId = null, int maxMessages = 50)
    {
        List<ChatMessage> messages = null;

        switch (channel)
        {
            case ChatChannel.Global:
                messages = globalChat;
                break;
            case ChatChannel.Guild:
                messages = guildChat;
                break;
            case ChatChannel.Private:
                if (targetId != null && privateChats.ContainsKey(targetId))
                {
                    messages = privateChats[targetId];
                }
                break;
        }

        if (messages == null)
        {
            return new List<ChatMessage>();
        }

        // 获取最新的消息
        int startIndex = Mathf.Max(0, messages.Count - maxMessages);
        return messages.GetRange(startIndex, messages.Count - startIndex);
    }

    // 获取方法
    public List<FriendData> GetFriends() { return new List<FriendData>(friends); }
    public List<FriendRequest> GetReceivedRequests() { return new List<FriendRequest>(receivedRequests); }
    public List<FriendRequest> GetSentRequests() { return new List<FriendRequest>(sentRequests); }
    public GuildData GetCurrentGuild() { return currentGuild; }
    public List<GuildData> GetAvailableGuilds() { return new List<GuildData>(availableGuilds); }
    public SocialMetrics GetSocialMetrics() { return socialMetrics; }

    /// <summary>
    /// 重置社交系统
    /// </summary>
    public void ResetSocialSystem()
    {
        friends.Clear();
        sentRequests.Clear();
        receivedRequests.Clear();
        currentGuild = null;
        globalChat.Clear();
        guildChat.Clear();
        privateChats.Clear();
        socialMetrics = new SocialMetrics();

        if (enableDebugMode)
        {
            Debug.Log("社交系统重置");
        }
    }

    // 事件处理方法
    void OnGameEnded(GameResult result, VictoryConditionType condition)
    {
        // 游戏结束后可以更新排行榜分数等
        // 这里可以调用 UpdatePlayerScore
    }
}

// 数据类定义
[System.Serializable]
public class FriendData
{
    public string playerId;
    public string playerName;
    public int level;
    public bool isOnline;
    public float lastSeen;
    public string statusMessage;
}

[System.Serializable]
public class FriendRequest
{
    public string id;
    public string senderPlayerId;
    public string senderPlayerName;
    public string targetPlayerId;
    public string targetPlayerName;
    public float timestamp;
    public RequestStatus status;
}

[System.Serializable]
public class GuildData
{
    public string id;
    public string name;
    public string description;
    public int level;
    public int memberCount;
    public int maxMembers;
    public string leaderId;
    public string leaderName;
    public int totalScore;
    public Dictionary<string, int> requirements;
}

[System.Serializable]
public class LeaderboardEntry
{
    public string playerId;
    public string playerName;
    public int score;
    public int rank;
    public int level;
    public int victories;
}

[System.Serializable]
public class ChatMessage
{
    public string id;
    public string senderId;
    public string senderName;
    public string message;
    public float timestamp;
    public ChatChannel channel;
}

[System.Serializable]
public class SocialMetrics
{
    public int friendCount;
    public int guildMemberCount;
    public int totalChatMessages;
    public int leaderboardRank;
}

// 枚举定义
public enum RequestStatus
{
    Pending,
    Accepted,
    Rejected
}

public enum LeaderboardType
{
    GlobalScore,
    FriendsScore,
    GuildScore,
    Victories,
    Level
}

public enum ChatChannel
{
    Global,
    Guild,
    Private
}