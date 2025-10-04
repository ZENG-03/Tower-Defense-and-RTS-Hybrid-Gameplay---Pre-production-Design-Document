using System;
using System.Collections.Generic;

/// <summary>
/// 通用事件管理器
/// 统一管理所有游戏事件，避免重复的事件声明
/// </summary>
public static class EventManager
{
    private static readonly Dictionary<string, Delegate> eventDictionary = new Dictionary<string, Delegate>();

    /// <summary>
    /// 订阅事件
    /// </summary>
    public static void Subscribe<T>(string eventName, Action<T> listener)
    {
        if (eventDictionary.ContainsKey(eventName))
        {
            eventDictionary[eventName] = Delegate.Combine(eventDictionary[eventName], listener);
        }
        else
        {
            eventDictionary[eventName] = listener;
        }
    }

    /// <summary>
    /// 订阅无参数事件
    /// </summary>
    public static void Subscribe(string eventName, Action listener)
    {
        if (eventDictionary.ContainsKey(eventName))
        {
            eventDictionary[eventName] = Delegate.Combine(eventDictionary[eventName], listener);
        }
        else
        {
            eventDictionary[eventName] = listener;
        }
    }

    /// <summary>
    /// 取消订阅事件
    /// </summary>
    public static void Unsubscribe<T>(string eventName, Action<T> listener)
    {
        if (eventDictionary.ContainsKey(eventName))
        {
            eventDictionary[eventName] = Delegate.Remove(eventDictionary[eventName], listener);
            if (eventDictionary[eventName] == null)
            {
                eventDictionary.Remove(eventName);
            }
        }
    }

    /// <summary>
    /// 取消订阅无参数事件
    /// </summary>
    public static void Unsubscribe(string eventName, Action listener)
    {
        if (eventDictionary.ContainsKey(eventName))
        {
            eventDictionary[eventName] = Delegate.Remove(eventDictionary[eventName], listener);
            if (eventDictionary[eventName] == null)
            {
                eventDictionary.Remove(eventName);
            }
        }
    }

    /// <summary>
    /// 触发事件
    /// </summary>
    public static void Trigger<T>(string eventName, T data)
    {
        if (eventDictionary.ContainsKey(eventName))
        {
            (eventDictionary[eventName] as Action<T>)?.Invoke(data);
        }
    }

    /// <summary>
    /// 触发无参数事件
    /// </summary>
    public static void Trigger(string eventName)
    {
        if (eventDictionary.ContainsKey(eventName))
        {
            (eventDictionary[eventName] as Action)?.Invoke();
        }
    }

    /// <summary>
    /// 清空所有事件
    /// </summary>
    public static void ClearAll()
    {
        eventDictionary.Clear();
    }

    /// <summary>
    /// 清空指定事件
    /// </summary>
    public static void Clear(string eventName)
    {
        if (eventDictionary.ContainsKey(eventName))
        {
            eventDictionary.Remove(eventName);
        }
    }
}

/// <summary>
/// 游戏事件常量
/// 统一管理所有事件名称
/// </summary>
public static class GameEvents
{
    // 游戏状态事件
    public const string GameStarted = "GameStarted";
    public const string GamePaused = "GamePaused";
    public const string GameResumed = "GameResumed";
    public const string GameEnded = "GameEnded";

    // 资源事件
    public const string ResourceChanged = "ResourceChanged";
    public const string ResourceDepleted = "ResourceDepleted";
    public const string CurrencyChanged = "CurrencyChanged";

    // 单位事件
    public const string UnitCreated = "UnitCreated";
    public const string UnitDestroyed = "UnitDestroyed";
    public const string UnitMoved = "UnitMoved";

    // 建筑事件
    public const string BuildingCreated = "BuildingCreated";
    public const string BuildingDestroyed = "BuildingDestroyed";
    public const string BuildingUpgraded = "BuildingUpgraded";

    // 战斗事件
    public const string CombatStarted = "CombatStarted";
    public const string CombatEnded = "CombatEnded";
    public const string DamageDealt = "DamageDealt";

    // 成就事件
    public const string AchievementUnlocked = "AchievementUnlocked";
    public const string AchievementProgress = "AchievementProgress";

    // 任务事件
    public const string QuestAccepted = "QuestAccepted";
    public const string QuestCompleted = "QuestCompleted";
    public const string QuestFailed = "QuestFailed";

    // 物品事件
    public const string ItemAdded = "ItemAdded";
    public const string ItemRemoved = "ItemRemoved";
    public const string ItemUsed = "ItemUsed";

    // 邮件事件
    public const string MailReceived = "MailReceived";
    public const string MailRead = "MailRead";
    public const string MailDeleted = "MailDeleted";

    // 通知事件
    public const string NotificationShown = "NotificationShown";
    public const string NotificationHidden = "NotificationHidden";

    // 天气事件
    public const string WeatherChanged = "WeatherChanged";
    public const string TimeChanged = "TimeChanged";
}