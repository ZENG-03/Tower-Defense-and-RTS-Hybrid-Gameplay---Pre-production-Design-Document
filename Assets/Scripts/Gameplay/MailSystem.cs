using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 邮件系统
/// 管理游戏中的邮件发送、接收和管理
/// </summary>
public class MailSystem : MonoBehaviour
{
    [Header("邮件系统配置")]
    public bool enableMailSystem = true;
    public int maxMailPerPlayer = 100;
    public float mailExpiryTime = 2592000f; // 30天
    public int maxAttachments = 5;

    // 单例模式
    private static MailSystem _instance;
    public static MailSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<MailSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("MailSystem");
                    _instance = go.AddComponent<MailSystem>();
                }
            }
            return _instance;
        }
    }

    // 邮件数据
    private Dictionary<string, List<Mail>> playerMailboxes = new Dictionary<string, List<Mail>>();
    private Dictionary<string, MailTemplate> mailTemplates = new Dictionary<string, MailTemplate>();

    // 事件系统
    public static System.Action<string, Mail> OnMailReceived;
    public static System.Action<string, string> OnMailRead;
    public static System.Action<string, string> OnMailDeleted;
    public static System.Action<string, List<MailAttachment>> OnAttachmentsClaimed;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeMailTemplates();
            LoadMailData();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        // 定期清理过期邮件
        CleanupExpiredMail();
    }

    /// <summary>
    /// 初始化邮件模板
    /// </summary>
    void InitializeMailTemplates()
    {
        // 系统邮件模板
        RegisterMailTemplate(new MailTemplate
        {
            id = "welcome",
            title = "欢迎来到游戏！",
            content = "欢迎加入我们的游戏！这是您的欢迎邮件，祝您游戏愉快！",
            type = MailType.System,
            attachments = new List<MailAttachment>
            {
                new MailAttachment { type = AttachmentType.Item, itemId = "health_potion", count = 5 }
            }
        });

        RegisterMailTemplate(new MailTemplate
        {
            id = "level_up_reward",
            title = "等级提升奖励",
            content = "恭喜您等级提升！这是您的等级奖励。",
            type = MailType.System,
            attachments = new List<MailAttachment>
            {
                new MailAttachment { type = AttachmentType.Currency, currencyType = "gold", amount = 1000 }
            }
        });

        RegisterMailTemplate(new MailTemplate
        {
            id = "guild_invitation",
            title = "公会邀请",
            content = "您收到一个公会邀请。",
            type = MailType.Guild,
            attachments = new List<MailAttachment>()
        });

        RegisterMailTemplate(new MailTemplate
        {
            id = "achievement_reward",
            title = "成就奖励",
            content = "恭喜您获得新成就！",
            type = MailType.System,
            attachments = new List<MailAttachment>
            {
                new MailAttachment { type = AttachmentType.Currency, currencyType = "diamonds", amount = 50 }
            }
        });

        RegisterMailTemplate(new MailTemplate
        {
            id = "event_reward",
            title = "活动奖励",
            content = "感谢您参与活动，这是您的奖励。",
            type = MailType.Event,
            attachments = new List<MailAttachment>
            {
                new MailAttachment { type = AttachmentType.Item, itemId = "mana_potion", count = 3 }
            }
        });

        Debug.Log($"邮件模板初始化完成，共注册 {mailTemplates.Count} 个模板");
    }

    /// <summary>
    /// 注册邮件模板
    /// </summary>
    public void RegisterMailTemplate(MailTemplate template)
    {
        if (!mailTemplates.ContainsKey(template.id))
        {
            mailTemplates[template.id] = template;
        }
    }

    /// <summary>
    /// 发送邮件
    /// </summary>
    public bool SendMail(string recipientId, string title, string content, MailType type = MailType.Player,
                        List<MailAttachment> attachments = null, string senderId = "")
    {
        if (!enableMailSystem || string.IsNullOrEmpty(recipientId))
            return false;

        // 初始化收件人邮箱
        if (!playerMailboxes.ContainsKey(recipientId))
        {
            playerMailboxes[recipientId] = new List<Mail>();
        }

        // 检查邮箱是否已满
        if (playerMailboxes[recipientId].Count >= maxMailPerPlayer)
        {
            Debug.LogWarning($"玩家 {recipientId} 的邮箱已满");
            return false;
        }

        // 创建邮件
        Mail newMail = new Mail
        {
            id = GenerateMailId(),
            senderId = senderId,
            recipientId = recipientId,
            title = title,
            content = content,
            type = type,
            sentTime = Time.time,
            expiryTime = Time.time + mailExpiryTime,
            isRead = false,
            attachments = attachments ?? new List<MailAttachment>()
        };

        playerMailboxes[recipientId].Add(newMail);
        OnMailReceived?.Invoke(recipientId, newMail);

        SaveMailData();

        Debug.Log($"邮件发送成功: {title} -> {recipientId}");
        return true;
    }

    /// <summary>
    /// 使用模板发送邮件
    /// </summary>
    public bool SendMailFromTemplate(string recipientId, string templateId, Dictionary<string, string> replacements = null)
    {
        if (!mailTemplates.ContainsKey(templateId))
            return false;

        MailTemplate template = mailTemplates[templateId];

        string title = template.title;
        string content = template.content;

        // 应用替换
        if (replacements != null)
        {
            foreach (var replacement in replacements)
            {
                title = title.Replace($"{{{replacement.Key}}}", replacement.Value);
                content = content.Replace($"{{{replacement.Key}}}", replacement.Value);
            }
        }

        // 复制附件
        List<MailAttachment> attachments = new List<MailAttachment>();
        foreach (MailAttachment attachment in template.attachments)
        {
            attachments.Add(new MailAttachment
            {
                type = attachment.type,
                itemId = attachment.itemId,
                currencyType = attachment.currencyType,
                amount = attachment.amount,
                count = attachment.count
            });
        }

        return SendMail(recipientId, title, content, template.type, attachments);
    }

    /// <summary>
    /// 读取邮件
    /// </summary>
    public bool ReadMail(string playerId, string mailId)
    {
        Mail mail = GetMail(playerId, mailId);
        if (mail == null || mail.isRead)
            return false;

        mail.isRead = true;
        OnMailRead?.Invoke(playerId, mailId);

        SaveMailData();
        return true;
    }

    /// <summary>
    /// 删除邮件
    /// </summary>
    public bool DeleteMail(string playerId, string mailId)
    {
        if (!playerMailboxes.ContainsKey(playerId))
            return false;

        Mail mail = playerMailboxes[playerId].Find(m => m.id == mailId);
        if (mail == null)
            return false;

        playerMailboxes[playerId].Remove(mail);
        OnMailDeleted?.Invoke(playerId, mailId);

        SaveMailData();
        return true;
    }

    /// <summary>
    /// 领取邮件附件
    /// </summary>
    public bool ClaimAttachments(string playerId, string mailId)
    {
        Mail mail = GetMail(playerId, mailId);
        if (mail == null || mail.attachments.Count == 0)
            return false;

        // 尝试领取所有附件
        List<MailAttachment> claimedAttachments = new List<MailAttachment>();
        bool allClaimed = true;

        foreach (MailAttachment attachment in mail.attachments)
        {
            if (TryClaimAttachment(playerId, attachment))
            {
                claimedAttachments.Add(attachment);
            }
            else
            {
                allClaimed = false;
                break;
            }
        }

        if (allClaimed)
        {
            // 清空附件
            mail.attachments.Clear();
            OnAttachmentsClaimed?.Invoke(playerId, claimedAttachments);
            SaveMailData();

            Debug.Log($"玩家 {playerId} 领取邮件 {mailId} 的附件");
            return true;
        }
        else
        {
            // 撤销已领取的附件（这里应该有回滚逻辑）
            Debug.LogWarning($"玩家 {playerId} 领取邮件 {mailId} 附件失败");
            return false;
        }
    }

    /// <summary>
    /// 获取玩家邮件列表
    /// </summary>
    public List<Mail> GetPlayerMails(string playerId)
    {
        return playerMailboxes.ContainsKey(playerId) ?
            new List<Mail>(playerMailboxes[playerId]) : new List<Mail>();
    }

    /// <summary>
    /// 获取未读邮件数量
    /// </summary>
    public int GetUnreadMailCount(string playerId)
    {
        if (!playerMailboxes.ContainsKey(playerId))
            return 0;

        return playerMailboxes[playerId].FindAll(m => !m.isRead).Count;
    }

    /// <summary>
    /// 获取邮件
    /// </summary>
    public Mail GetMail(string playerId, string mailId)
    {
        if (!playerMailboxes.ContainsKey(playerId))
            return null;

        return playerMailboxes[playerId].Find(m => m.id == mailId);
    }

    /// <summary>
    /// 批量删除邮件
    /// </summary>
    public int DeleteExpiredMails(string playerId)
    {
        if (!playerMailboxes.ContainsKey(playerId))
            return 0;

        int deletedCount = playerMailboxes[playerId].RemoveAll(m => Time.time > m.expiryTime);

        if (deletedCount > 0)
        {
            SaveMailData();
            Debug.Log($"清理玩家 {playerId} 的 {deletedCount} 封过期邮件");
        }

        return deletedCount;
    }

    /// <summary>
    /// 发送系统邮件给所有玩家
    /// </summary>
    public void SendSystemMailToAll(string title, string content, List<MailAttachment> attachments = null)
    {
        // 在实际项目中，这里需要获取所有玩家ID
        // 这里只是示例
        string[] allPlayerIds = GetAllPlayerIds();
        foreach (string playerId in allPlayerIds)
        {
            SendMail(playerId, title, content, MailType.System, attachments, "system");
        }
    }

    /// <summary>
    /// 生成邮件ID
    /// </summary>
    private string GenerateMailId()
    {
        return "mail_" + System.Guid.NewGuid().ToString().Substring(0, 8);
    }

    /// <summary>
    /// 尝试领取附件
    /// </summary>
    private bool TryClaimAttachment(string playerId, MailAttachment attachment)
    {
        switch (attachment.type)
        {
            case AttachmentType.Item:
                if (InventorySystem.Instance != null)
                {
                    return InventorySystem.Instance.AddItem(attachment.itemId, attachment.count);
                }
                break;

            case AttachmentType.Currency:
                if (CurrencySystem.Instance != null)
                {
                    return CurrencySystem.Instance.AddCurrency(playerId, attachment.currencyType, attachment.amount);
                }
                break;
        }

        return false;
    }

    /// <summary>
    /// 清理过期邮件
    /// </summary>
    private void CleanupExpiredMail()
    {
        foreach (var mailbox in playerMailboxes)
        {
            mailbox.Value.RemoveAll(m => Time.time > m.expiryTime);
        }
    }

    /// <summary>
    /// 获取所有玩家ID（示例方法）
    /// </summary>
    private string[] GetAllPlayerIds()
    {
        // 在实际项目中，这里应该从玩家管理系统获取
        // 这里返回示例数据
        return new string[] { "player1", "player2", "player3" };
    }

    /// <summary>
    /// 保存邮件数据
    /// </summary>
    private void SaveMailData()
    {
        if (SaveSystem.Instance != null)
        {
            MailSaveData saveData = new MailSaveData
            {
                playerMailboxes = this.playerMailboxes,
                mailTemplates = new List<MailTemplate>(this.mailTemplates.Values)
            };

            SaveSystem.Instance.SaveData("mail", saveData);
        }
    }

    /// <summary>
    /// 加载邮件数据
    /// </summary>
    private void LoadMailData()
    {
        if (SaveSystem.Instance != null)
        {
            MailSaveData saveData = SaveSystem.Instance.LoadData<MailSaveData>("mail");
            if (saveData != null)
            {
                playerMailboxes = saveData.playerMailboxes;
                mailTemplates.Clear();
                foreach (MailTemplate template in saveData.mailTemplates)
                {
                    mailTemplates[template.id] = template;
                }
            }
        }
    }
}

/// <summary>
/// 邮件数据结构
/// </summary>
[System.Serializable]
public class Mail
{
    public string id;
    public string senderId;
    public string recipientId;
    public string title;
    public string content;
    public MailType type;
    public float sentTime;
    public float expiryTime;
    public bool isRead;
    public List<MailAttachment> attachments;
}

/// <summary>
/// 邮件模板数据结构
/// </summary>
[System.Serializable]
public class MailTemplate
{
    public string id;
    public string title;
    public string content;
    public MailType type;
    public List<MailAttachment> attachments;
}

/// <summary>
/// 邮件附件数据结构
/// </summary>
[System.Serializable]
public class MailAttachment
{
    public AttachmentType type;
    public string itemId;
    public string currencyType;
    public int amount;
    public int count;
}

/// <summary>
/// 邮件类型枚举
/// </summary>
public enum MailType
{
    System,    // 系统邮件
    Player,    // 玩家邮件
    Guild,     // 公会邮件
    Event,     // 活动邮件
    Admin      // 管理员邮件
}

/// <summary>
/// 附件类型枚举
/// </summary>
public enum AttachmentType
{
    Item,      // 物品
    Currency   // 货币
}

/// <summary>
/// 邮件保存数据
/// </summary>
[System.Serializable]
public class MailSaveData
{
    public Dictionary<string, List<Mail>> playerMailboxes;
    public List<MailTemplate> mailTemplates;
}