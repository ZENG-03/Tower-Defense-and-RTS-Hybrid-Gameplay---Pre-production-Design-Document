using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 公会系统
/// 管理玩家的公会组织、成员管理和公会活动
/// </summary>
public class GuildSystem : MonoBehaviour
{
    [Header("公会系统配置")]
    public bool enableGuildSystem = true;
    public int maxGuildMembers = 50;
    public int maxGuildNameLength = 20;
    public int guildCreationCost = 1000;
    public float guildActivityTimeout = 604800f; // 7天

    // 单例模式
    private static GuildSystem _instance;
    public static GuildSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<GuildSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("GuildSystem");
                    _instance = go.AddComponent<GuildSystem>();
                }
            }
            return _instance;
        }
    }

    // 公会数据
    private Dictionary<string, Guild> guilds = new Dictionary<string, Guild>();
    private Dictionary<string, string> playerGuildMap = new Dictionary<string, string>(); // 玩家ID -> 公会ID

    // 公会申请和邀请
    private Dictionary<string, List<GuildApplication>> guildApplications = new Dictionary<string, List<GuildApplication>>();
    private Dictionary<string, List<GuildInvitation>> guildInvitations = new Dictionary<string, List<GuildInvitation>>();

    // 事件系统
    public static System.Action<string> OnGuildCreated;
    public static System.Action<string, string> OnPlayerJoinedGuild;
    public static System.Action<string, string> OnPlayerLeftGuild;
    public static System.Action<string> OnGuildDisbanded;
    public static System.Action<string, GuildEventType> OnGuildEvent;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            LoadGuildData();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 创建公会
    /// </summary>
    public bool CreateGuild(string guildName, string creatorId, string description = "")
    {
        if (!enableGuildSystem)
            return false;

        // 检查参数
        if (string.IsNullOrEmpty(guildName) || string.IsNullOrEmpty(creatorId))
            return false;

        if (guildName.Length > maxGuildNameLength)
            return false;

        // 检查玩家是否已经在公会中
        if (playerGuildMap.ContainsKey(creatorId))
            return false;

        // 检查公会名是否已存在
        if (guilds.ContainsKey(guildName))
            return false;

        // 检查创建费用
        if (!HasEnoughCurrency(creatorId, guildCreationCost))
            return false;

        // 扣除创建费用
        DeductCurrency(creatorId, guildCreationCost);

        // 创建公会
        Guild newGuild = new Guild
        {
            id = GenerateGuildId(),
            name = guildName,
            description = description,
            leaderId = creatorId,
            createdTime = Time.time,
            level = 1,
            experience = 0,
            memberCount = 1,
            maxMembers = 10,
            members = new List<GuildMember>
            {
                new GuildMember
                {
                    playerId = creatorId,
                    role = GuildRole.Leader,
                    joinedTime = Time.time,
                    contribution = 0
                }
            },
            settings = new GuildSettings
            {
                isOpen = true,
                requireApproval = false,
                minLevel = 1
            }
        };

        guilds[guildName] = newGuild;
        playerGuildMap[creatorId] = guildName;

        OnGuildCreated?.Invoke(guildName);
        SaveGuildData();

        Debug.Log($"公会创建成功: {guildName} 由 {creatorId} 创建");
        return true;
    }

    /// <summary>
    /// 解散公会
    /// </summary>
    public bool DisbandGuild(string guildName, string requesterId)
    {
        if (!guilds.ContainsKey(guildName))
            return false;

        Guild guild = guilds[guildName];

        // 只有会长可以解散公会
        if (guild.leaderId != requesterId)
            return false;

        // 通知所有成员
        foreach (GuildMember member in guild.members)
        {
            playerGuildMap.Remove(member.playerId);
            OnPlayerLeftGuild?.Invoke(member.playerId, guildName);
        }

        guilds.Remove(guildName);
        OnGuildDisbanded?.Invoke(guildName);
        SaveGuildData();

        Debug.Log($"公会解散: {guildName}");
        return true;
    }

    /// <summary>
    /// 申请加入公会
    /// </summary>
    public bool ApplyToGuild(string guildName, string playerId, string message = "")
    {
        if (!guilds.ContainsKey(guildName) || playerGuildMap.ContainsKey(playerId))
            return false;

        Guild guild = guilds[guildName];

        // 检查公会是否已满
        if (guild.memberCount >= guild.maxMembers)
            return false;

        // 检查是否已有申请
        if (!guildApplications.ContainsKey(guildName))
        {
            guildApplications[guildName] = new List<GuildApplication>();
        }

        if (guildApplications[guildName].Exists(a => a.playerId == playerId))
            return false;

        // 添加申请
        GuildApplication application = new GuildApplication
        {
            playerId = playerId,
            guildName = guildName,
            message = message,
            appliedTime = Time.time
        };

        guildApplications[guildName].Add(application);

        Debug.Log($"玩家 {playerId} 申请加入公会 {guildName}");
        return true;
    }

    /// <summary>
    /// 处理入会申请
    /// </summary>
    public bool ProcessApplication(string guildName, string playerId, bool approved, string processorId)
    {
        if (!guilds.ContainsKey(guildName) || !guildApplications.ContainsKey(guildName))
            return false;

        Guild guild = guilds[guildName];

        // 检查权限（只有会长和官员可以处理申请）
        GuildMember processor = guild.members.Find(m => m.playerId == processorId);
        if (processor == null || (processor.role != GuildRole.Leader && processor.role != GuildRole.Officer))
            return false;

        GuildApplication application = guildApplications[guildName].Find(a => a.playerId == playerId);
        if (application == null)
            return false;

        guildApplications[guildName].Remove(application);

        if (approved)
        {
            // 添加成员
            GuildMember newMember = new GuildMember
            {
                playerId = playerId,
                role = GuildRole.Member,
                joinedTime = Time.time,
                contribution = 0
            };

            guild.members.Add(newMember);
            guild.memberCount++;
            playerGuildMap[playerId] = guildName;

            OnPlayerJoinedGuild?.Invoke(playerId, guildName);
            OnGuildEvent?.Invoke(guildName, GuildEventType.MemberJoined);

            Debug.Log($"玩家 {playerId} 加入公会 {guildName}");
        }
        else
        {
            Debug.Log($"玩家 {playerId} 的入会申请被拒绝");
        }

        SaveGuildData();
        return true;
    }

    /// <summary>
    /// 邀请玩家加入公会
    /// </summary>
    public bool InvitePlayer(string guildName, string targetPlayerId, string inviterId)
    {
        if (!guilds.ContainsKey(guildName) || playerGuildMap.ContainsKey(targetPlayerId))
            return false;

        Guild guild = guilds[guildName];

        // 检查权限
        GuildMember inviter = guild.members.Find(m => m.playerId == inviterId);
        if (inviter == null || (inviter.role != GuildRole.Leader && inviter.role != GuildRole.Officer))
            return false;

        // 检查公会是否已满
        if (guild.memberCount >= guild.maxMembers)
            return false;

        // 添加邀请
        if (!guildInvitations.ContainsKey(targetPlayerId))
        {
            guildInvitations[targetPlayerId] = new List<GuildInvitation>();
        }

        GuildInvitation invitation = new GuildInvitation
        {
            guildName = guildName,
            inviterId = inviterId,
            invitedTime = Time.time
        };

        guildInvitations[targetPlayerId].Add(invitation);

        Debug.Log($"玩家 {inviterId} 邀请 {targetPlayerId} 加入公会 {guildName}");
        return true;
    }

    /// <summary>
    /// 响应公会邀请
    /// </summary>
    public bool RespondToInvitation(string guildName, string playerId, bool accepted)
    {
        if (!guildInvitations.ContainsKey(playerId))
            return false;

        GuildInvitation invitation = guildInvitations[playerId].Find(i => i.guildName == guildName);
        if (invitation == null)
            return false;

        guildInvitations[playerId].Remove(invitation);

        if (accepted)
        {
            // 直接加入公会
            Guild guild = guilds[guildName];
            GuildMember newMember = new GuildMember
            {
                playerId = playerId,
                role = GuildRole.Member,
                joinedTime = Time.time,
                contribution = 0
            };

            guild.members.Add(newMember);
            guild.memberCount++;
            playerGuildMap[playerId] = guildName;

            OnPlayerJoinedGuild?.Invoke(playerId, guildName);
            OnGuildEvent?.Invoke(guildName, GuildEventType.MemberJoined);

            Debug.Log($"玩家 {playerId} 接受邀请加入公会 {guildName}");
        }
        else
        {
            Debug.Log($"玩家 {playerId} 拒绝加入公会 {guildName}");
        }

        SaveGuildData();
        return true;
    }

    /// <summary>
    /// 离开公会
    /// </summary>
    public bool LeaveGuild(string playerId)
    {
        if (!playerGuildMap.ContainsKey(playerId))
            return false;

        string guildName = playerGuildMap[playerId];
        Guild guild = guilds[guildName];

        // 会长不能直接离开，需要转让会长或解散公会
        if (guild.leaderId == playerId)
            return false;

        // 移除成员
        GuildMember member = guild.members.Find(m => m.playerId == playerId);
        if (member != null)
        {
            guild.members.Remove(member);
            guild.memberCount--;
        }

        playerGuildMap.Remove(playerId);
        OnPlayerLeftGuild?.Invoke(playerId, guildName);
        OnGuildEvent?.Invoke(guildName, GuildEventType.MemberLeft);

        SaveGuildData();

        Debug.Log($"玩家 {playerId} 离开公会 {guildName}");
        return true;
    }

    /// <summary>
    /// 转让会长
    /// </summary>
    public bool TransferLeadership(string guildName, string currentLeaderId, string newLeaderId)
    {
        if (!guilds.ContainsKey(guildName))
            return false;

        Guild guild = guilds[guildName];

        if (guild.leaderId != currentLeaderId)
            return false;

        GuildMember newLeader = guild.members.Find(m => m.playerId == newLeaderId);
        if (newLeader == null)
            return false;

        guild.leaderId = newLeaderId;
        newLeader.role = GuildRole.Leader;

        // 原会长变为官员
        GuildMember oldLeader = guild.members.Find(m => m.playerId == currentLeaderId);
        if (oldLeader != null)
        {
            oldLeader.role = GuildRole.Officer;
        }

        SaveGuildData();

        Debug.Log($"公会 {guildName} 会长转让: {currentLeaderId} -> {newLeaderId}");
        return true;
    }

    /// <summary>
    /// 升级公会
    /// </summary>
    public bool UpgradeGuild(string guildName, string playerId)
    {
        if (!guilds.ContainsKey(guildName))
            return false;

        Guild guild = guilds[guildName];

        // 检查权限
        GuildMember member = guild.members.Find(m => m.playerId == playerId);
        if (member == null || (member.role != GuildRole.Leader && member.role != GuildRole.Officer))
            return false;

        // 计算升级费用
        int upgradeCost = CalculateGuildUpgradeCost(guild.level);
        if (!HasEnoughCurrency(playerId, upgradeCost))
            return false;

        // 升级公会
        guild.level++;
        guild.maxMembers += 5;
        guild.experience = 0; // 重置经验

        DeductCurrency(playerId, upgradeCost);

        OnGuildEvent?.Invoke(guildName, GuildEventType.GuildUpgraded);
        SaveGuildData();

        Debug.Log($"公会 {guildName} 升级到等级 {guild.level}");
        return true;
    }

    /// <summary>
    /// 添加公会贡献
    /// </summary>
    public void AddGuildContribution(string playerId, int contribution)
    {
        if (!playerGuildMap.ContainsKey(playerId))
            return;

        string guildName = playerGuildMap[playerId];
        Guild guild = guilds[guildName];

        GuildMember member = guild.members.Find(m => m.playerId == playerId);
        if (member != null)
        {
            member.contribution += contribution;
            guild.experience += contribution;

            // 检查是否可以升级
            if (guild.experience >= GetGuildUpgradeExperience(guild.level))
            {
                // 这里可以触发升级提示
            }
        }

        SaveGuildData();
    }

    /// <summary>
    /// 获取公会信息
    /// </summary>
    public Guild GetGuild(string guildName)
    {
        return guilds.ContainsKey(guildName) ? guilds[guildName] : null;
    }

    /// <summary>
    /// 获取玩家所在公会
    /// </summary>
    public Guild GetPlayerGuild(string playerId)
    {
        if (playerGuildMap.ContainsKey(playerId))
        {
            return guilds[playerGuildMap[playerId]];
        }
        return null;
    }

    /// <summary>
    /// 获取所有公会
    /// </summary>
    public Dictionary<string, Guild> GetAllGuilds()
    {
        return new Dictionary<string, Guild>(guilds);
    }

    /// <summary>
    /// 获取公会申请列表
    /// </summary>
    public List<GuildApplication> GetGuildApplications(string guildName)
    {
        return guildApplications.ContainsKey(guildName) ?
            new List<GuildApplication>(guildApplications[guildName]) : new List<GuildApplication>();
    }

    /// <summary>
    /// 获取玩家收到的邀请
    /// </summary>
    public List<GuildInvitation> GetPlayerInvitations(string playerId)
    {
        return guildInvitations.ContainsKey(playerId) ?
            new List<GuildInvitation>(guildInvitations[playerId]) : new List<GuildInvitation>();
    }

    /// <summary>
    /// 生成公会ID
    /// </summary>
    private string GenerateGuildId()
    {
        return "guild_" + System.Guid.NewGuid().ToString().Substring(0, 8);
    }

    /// <summary>
    /// 检查是否有足够的货币
    /// </summary>
    private bool HasEnoughCurrency(string playerId, int amount)
    {
        // 这里应该检查玩家的货币
        // 暂时返回true
        return true;
    }

    /// <summary>
    /// 扣除货币
    /// </summary>
    private void DeductCurrency(string playerId, int amount)
    {
        // 这里应该扣除玩家的货币
        // 暂时不做任何操作
    }

    /// <summary>
    /// 计算公会升级费用
    /// </summary>
    private int CalculateGuildUpgradeCost(int currentLevel)
    {
        return currentLevel * 500; // 每级500金币
    }

    /// <summary>
    /// 获取公会升级所需经验
    /// </summary>
    private int GetGuildUpgradeExperience(int level)
    {
        return level * 1000; // 每级1000经验
    }

    /// <summary>
    /// 保存公会数据
    /// </summary>
    private void SaveGuildData()
    {
        if (SaveSystem.Instance != null)
        {
            GuildSaveData saveData = new GuildSaveData
            {
                guilds = new List<Guild>(this.guilds.Values),
                playerGuildMap = new Dictionary<string, string>(this.playerGuildMap),
                guildApplications = this.guildApplications,
                guildInvitations = this.guildInvitations
            };

            SaveSystem.Instance.SaveData("guilds", saveData);
        }
    }

    /// <summary>
    /// 加载公会数据
    /// </summary>
    private void LoadGuildData()
    {
        if (SaveSystem.Instance != null)
        {
            GuildSaveData saveData = SaveSystem.Instance.LoadData<GuildSaveData>("guilds");
            if (saveData != null)
            {
                guilds.Clear();
                foreach (Guild guild in saveData.guilds)
                {
                    guilds[guild.name] = guild;
                }

                playerGuildMap = new Dictionary<string, string>(saveData.playerGuildMap);
                guildApplications = saveData.guildApplications;
                guildInvitations = saveData.guildInvitations;
            }
        }
    }
}

/// <summary>
/// 公会数据结构
/// </summary>
[System.Serializable]
public class Guild
{
    public string id;
    public string name;
    public string description;
    public string leaderId;
    public float createdTime;
    public int level;
    public int experience;
    public int memberCount;
    public int maxMembers;
    public List<GuildMember> members;
    public GuildSettings settings;
}

/// <summary>
/// 公会成员数据结构
/// </summary>
[System.Serializable]
public class GuildMember
{
    public string playerId;
    public GuildRole role;
    public float joinedTime;
    public int contribution;
}

/// <summary>
/// 公会设置数据结构
/// </summary>
[System.Serializable]
public class GuildSettings
{
    public bool isOpen;
    public bool requireApproval;
    public int minLevel;
}

/// <summary>
/// 公会申请数据结构
/// </summary>
[System.Serializable]
public class GuildApplication
{
    public string playerId;
    public string guildName;
    public string message;
    public float appliedTime;
}

/// <summary>
/// 公会邀请数据结构
/// </summary>
[System.Serializable]
public class GuildInvitation
{
    public string guildName;
    public string inviterId;
    public float invitedTime;
}

/// <summary>
/// 公会角色枚举
/// </summary>
public enum GuildRole
{
    Member,
    Officer,
    Leader
}

/// <summary>
/// 公会事件类型枚举
/// </summary>
public enum GuildEventType
{
    MemberJoined,
    MemberLeft,
    GuildUpgraded,
    GuildDisbanded,
    AchievementUnlocked
}

/// <summary>
/// 公会保存数据
/// </summary>
[System.Serializable]
public class GuildSaveData
{
    public List<Guild> guilds;
    public Dictionary<string, string> playerGuildMap;
    public Dictionary<string, List<GuildApplication>> guildApplications;
    public Dictionary<string, List<GuildInvitation>> guildInvitations;
}