using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 通知系统
/// 管理游戏中的各种通知显示和管理
/// </summary>
public class NotificationSystem : MonoBehaviour
{
    [Header("通知系统配置")]
    public bool enableNotifications = true;
    public int maxNotifications = 50;
    public float defaultDisplayTime = 3f;
    public float fadeInTime = 0.3f;
    public float fadeOutTime = 0.5f;

    // 单例模式
    private static NotificationSystem _instance;
    public static NotificationSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<NotificationSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("NotificationSystem");
                    _instance = go.AddComponent<NotificationSystem>();
                }
            }
            return _instance;
        }
    }

    // 通知队列
    private Queue<Notification> notificationQueue = new Queue<Notification>();
    private List<Notification> activeNotifications = new List<Notification>();
    private Dictionary<string, NotificationTemplate> notificationTemplates = new Dictionary<string, NotificationTemplate>();

    // UI引用（需要在实际项目中设置）
    [Header("UI引用")]
    public GameObject notificationPrefab;
    public Transform notificationContainer;

    // 事件系统
    public static System.Action<Notification> OnNotificationShown;
    public static System.Action<Notification> OnNotificationHidden;
    public static System.Action<string> OnNotificationClicked;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeNotificationTemplates();
            LoadNotificationSettings();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        // 更新活跃通知
        UpdateActiveNotifications();

        // 显示队列中的通知
        if (notificationQueue.Count > 0 && activeNotifications.Count < 3) // 最多同时显示3个通知
        {
            ShowNextNotification();
        }
    }

    /// <summary>
    /// 初始化通知模板
    /// </summary>
    void InitializeNotificationTemplates()
    {
        // 系统通知模板
        RegisterNotificationTemplate(new NotificationTemplate
        {
            id = "level_up",
            title = "等级提升",
            message = "恭喜！您的等级提升了！",
            type = NotificationType.Success,
            icon = "level_up_icon",
            sound = "level_up_sound",
            displayTime = 4f,
            priority = NotificationPriority.High
        });

        RegisterNotificationTemplate(new NotificationTemplate
        {
            id = "achievement_unlocked",
            title = "成就解锁",
            message = "您解锁了新成就！",
            type = NotificationType.Success,
            icon = "achievement_icon",
            sound = "achievement_sound",
            displayTime = 5f,
            priority = NotificationPriority.High
        });

        RegisterNotificationTemplate(new NotificationTemplate
        {
            id = "item_received",
            title = "获得物品",
            message = "您获得了新物品：{item_name}",
            type = NotificationType.Info,
            icon = "item_icon",
            sound = "item_received_sound",
            displayTime = 3f,
            priority = NotificationPriority.Medium
        });

        RegisterNotificationTemplate(new NotificationTemplate
        {
            id = "quest_completed",
            title = "任务完成",
            message = "任务已完成！",
            type = NotificationType.Success,
            icon = "quest_complete_icon",
            sound = "quest_complete_sound",
            displayTime = 4f,
            priority = NotificationPriority.High
        });

        RegisterNotificationTemplate(new NotificationTemplate
        {
            id = "guild_invitation",
            title = "公会邀请",
            message = "{sender_name} 邀请您加入公会",
            type = NotificationType.Info,
            icon = "guild_icon",
            sound = "notification_sound",
            displayTime = 6f,
            priority = NotificationPriority.Medium
        });

        RegisterNotificationTemplate(new NotificationTemplate
        {
            id = "friend_request",
            title = "好友请求",
            message = "{sender_name} 想加您为好友",
            type = NotificationType.Info,
            icon = "friend_icon",
            sound = "notification_sound",
            displayTime = 5f,
            priority = NotificationPriority.Medium
        });

        RegisterNotificationTemplate(new NotificationTemplate
        {
            id = "error",
            title = "错误",
            message = "发生了一个错误：{error_message}",
            type = NotificationType.Error,
            icon = "error_icon",
            sound = "error_sound",
            displayTime = 4f,
            priority = NotificationPriority.High
        });

        RegisterNotificationTemplate(new NotificationTemplate
        {
            id = "warning",
            title = "警告",
            message = "警告：{warning_message}",
            type = NotificationType.Warning,
            icon = "warning_icon",
            sound = "warning_sound",
            displayTime = 4f,
            priority = NotificationPriority.Medium
        });

        RegisterNotificationTemplate(new NotificationTemplate
        {
            id = "currency_gained",
            title = "获得货币",
            message = "您获得了 {amount} {currency_type}",
            type = NotificationType.Success,
            icon = "currency_icon",
            sound = "currency_sound",
            displayTime = 3f,
            priority = NotificationPriority.Low
        });

        RegisterNotificationTemplate(new NotificationTemplate
        {
            id = "battle_victory",
            title = "战斗胜利",
            message = "战斗胜利！获得奖励：{rewards}",
            type = NotificationType.Success,
            icon = "victory_icon",
            sound = "victory_sound",
            displayTime = 5f,
            priority = NotificationPriority.High
        });

        RegisterNotificationTemplate(new NotificationTemplate
        {
            id = "battle_defeat",
            title = "战斗失败",
            message = "战斗失败，再接再厉！",
            type = NotificationType.Warning,
            icon = "defeat_icon",
            sound = "defeat_sound",
            displayTime = 4f,
            priority = NotificationPriority.Medium
        });

        Debug.Log($"通知模板初始化完成，共注册 {notificationTemplates.Count} 个模板");
    }

    /// <summary>
    /// 注册通知模板
    /// </summary>
    public void RegisterNotificationTemplate(NotificationTemplate template)
    {
        if (!notificationTemplates.ContainsKey(template.id))
        {
            notificationTemplates[template.id] = template;
        }
    }

    /// <summary>
    /// 显示通知
    /// </summary>
    public void ShowNotification(string title, string message, NotificationType type = NotificationType.Info,
                                string icon = "", string sound = "", float displayTime = 0f,
                                NotificationPriority priority = NotificationPriority.Medium,
                                System.Action onClick = null)
    {
        if (!enableNotifications)
            return;

        Notification notification = new Notification
        {
            id = GenerateNotificationId(),
            title = title,
            message = message,
            type = type,
            icon = icon,
            sound = sound,
            displayTime = displayTime > 0 ? displayTime : defaultDisplayTime,
            priority = priority,
            createdTime = Time.time,
            onClick = onClick
        };

        // 根据优先级插入队列
        if (priority == NotificationPriority.High)
        {
            // 高优先级通知直接显示
            ShowNotificationImmediately(notification);
        }
        else
        {
            notificationQueue.Enqueue(notification);
        }
    }

    /// <summary>
    /// 使用模板显示通知
    /// </summary>
    public void ShowNotificationFromTemplate(string templateId, Dictionary<string, string> replacements = null)
    {
        if (!notificationTemplates.ContainsKey(templateId))
            return;

        NotificationTemplate template = notificationTemplates[templateId];

        string title = template.title;
        string message = template.message;

        // 应用替换
        if (replacements != null)
        {
            foreach (var replacement in replacements)
            {
                title = title.Replace($"{{{replacement.Key}}}", replacement.Value);
                message = message.Replace($"{{{replacement.Key}}}", replacement.Value);
            }
        }

        ShowNotification(title, message, template.type, template.icon, template.sound,
                        template.displayTime, template.priority);
    }

    /// <summary>
    /// 立即显示通知（高优先级）
    /// </summary>
    private void ShowNotificationImmediately(Notification notification)
    {
        activeNotifications.Add(notification);

        // 播放音效
        if (!string.IsNullOrEmpty(notification.sound) && SoundSystem.Instance != null)
        {
            SoundSystem.Instance.PlaySFX(notification.sound);
        }

        // 创建UI通知
        CreateNotificationUI(notification);

        OnNotificationShown?.Invoke(notification);

        Debug.Log($"显示通知: {notification.title} - {notification.message}");
    }

    /// <summary>
    /// 显示下一个队列通知
    /// </summary>
    private void ShowNextNotification()
    {
        if (notificationQueue.Count == 0)
            return;

        Notification notification = notificationQueue.Dequeue();
        ShowNotificationImmediately(notification);
    }

    /// <summary>
    /// 更新活跃通知
    /// </summary>
    private void UpdateActiveNotifications()
    {
        for (int i = activeNotifications.Count - 1; i >= 0; i--)
        {
            Notification notification = activeNotifications[i];
            notification.elapsedTime += Time.deltaTime;

            if (notification.elapsedTime >= notification.displayTime)
            {
                HideNotification(notification);
                activeNotifications.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// 隐藏通知
    /// </summary>
    private void HideNotification(Notification notification)
    {
        // 销毁UI通知
        DestroyNotificationUI(notification);

        OnNotificationHidden?.Invoke(notification);

        Debug.Log($"隐藏通知: {notification.title}");
    }

    /// <summary>
    /// 点击通知
    /// </summary>
    public void ClickNotification(string notificationId)
    {
        Notification notification = activeNotifications.Find(n => n.id == notificationId);
        if (notification != null)
        {
            notification.onClick?.Invoke();
            OnNotificationClicked?.Invoke(notificationId);

            // 点击后立即隐藏
            HideNotification(notification);
            activeNotifications.Remove(notification);
        }
    }

    /// <summary>
    /// 清除所有通知
    /// </summary>
    public void ClearAllNotifications()
    {
        foreach (Notification notification in activeNotifications)
        {
            DestroyNotificationUI(notification);
            OnNotificationHidden?.Invoke(notification);
        }

        activeNotifications.Clear();
        notificationQueue.Clear();

        Debug.Log("清除所有通知");
    }

    /// <summary>
    /// 获取活跃通知数量
    /// </summary>
    public int GetActiveNotificationCount()
    {
        return activeNotifications.Count;
    }

    /// <summary>
    /// 获取队列通知数量
    /// </summary>
    public int GetQueuedNotificationCount()
    {
        return notificationQueue.Count;
    }

    /// <summary>
    /// 创建通知UI（需要在实际项目中实现）
    /// </summary>
    private void CreateNotificationUI(Notification notification)
    {
        if (notificationPrefab == null || notificationContainer == null)
            return;

        // 这里应该实例化UI预制体并设置内容
        // 由于没有具体的UI框架，这里只是占位符
        GameObject notificationUI = Instantiate(notificationPrefab, notificationContainer);
        notificationUI.name = $"Notification_{notification.id}";

        // 设置通知数据到UI组件（需要根据实际UI框架调整）
        NotificationUI uiComponent = notificationUI.GetComponent<NotificationUI>();
        if (uiComponent != null)
        {
            uiComponent.Setup(notification);
        }
    }

    /// <summary>
    /// 销毁通知UI
    /// </summary>
    private void DestroyNotificationUI(Notification notification)
    {
        if (notificationContainer == null)
            return;

        Transform notificationTransform = notificationContainer.Find($"Notification_{notification.id}");
        if (notificationTransform != null)
        {
            Destroy(notificationTransform.gameObject);
        }
    }

    /// <summary>
    /// 生成通知ID
    /// </summary>
    private string GenerateNotificationId()
    {
        return "notification_" + System.Guid.NewGuid().ToString().Substring(0, 8);
    }

    /// <summary>
    /// 保存通知设置
    /// </summary>
    private void SaveNotificationSettings()
    {
        if (SaveSystem.Instance != null)
        {
            NotificationSettingsData settings = new NotificationSettingsData
            {
                enableNotifications = this.enableNotifications,
                maxNotifications = this.maxNotifications,
                defaultDisplayTime = this.defaultDisplayTime
            };

            SaveSystem.Instance.SaveData("notification_settings", settings);
        }
    }

    /// <summary>
    /// 加载通知设置
    /// </summary>
    private void LoadNotificationSettings()
    {
        if (SaveSystem.Instance != null)
        {
            NotificationSettingsData settings = SaveSystem.Instance.LoadData<NotificationSettingsData>("notification_settings");
            if (settings != null)
            {
                enableNotifications = settings.enableNotifications;
                maxNotifications = settings.maxNotifications;
                defaultDisplayTime = settings.defaultDisplayTime;
            }
        }
    }

    /// <summary>
    /// 设置通知启用状态
    /// </summary>
    public void SetNotificationsEnabled(bool enabled)
    {
        enableNotifications = enabled;
        SaveNotificationSettings();

        if (!enabled)
        {
            ClearAllNotifications();
        }
    }
}

/// <summary>
/// 通知数据结构
/// </summary>
[System.Serializable]
public class Notification
{
    public string id;
    public string title;
    public string message;
    public NotificationType type;
    public string icon;
    public string sound;
    public float displayTime;
    public NotificationPriority priority;
    public float createdTime;
    public float elapsedTime;
    public System.Action onClick;
}

/// <summary>
/// 通知模板数据结构
/// </summary>
[System.Serializable]
public class NotificationTemplate
{
    public string id;
    public string title;
    public string message;
    public NotificationType type;
    public string icon;
    public string sound;
    public float displayTime;
    public NotificationPriority priority;
}

/// <summary>
/// 通知类型枚举
/// </summary>
public enum NotificationType
{
    Info,      // 信息
    Success,   // 成功
    Warning,   // 警告
    Error      // 错误
}

/// <summary>
/// 通知优先级枚举
/// </summary>
public enum NotificationPriority
{
    Low,       // 低
    Medium,    // 中
    High       // 高
}

/// <summary>
/// 通知设置保存数据
/// </summary>
[System.Serializable]
public class NotificationSettingsData
{
    public bool enableNotifications;
    public int maxNotifications;
    public float defaultDisplayTime;
}

/// <summary>
/// 通知UI组件（需要在实际项目中实现）
/// </summary>
public class NotificationUI : MonoBehaviour
{
    public void Setup(Notification notification)
    {
        // 设置UI内容
        // 这里需要根据实际UI框架实现
    }
}