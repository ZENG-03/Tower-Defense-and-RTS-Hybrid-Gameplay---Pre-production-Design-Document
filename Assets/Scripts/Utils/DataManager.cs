using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 数据持久化管理器
/// 统一管理所有数据的保存和加载，避免重复的SaveSystem调用
/// </summary>
public class DataManager : Singleton<DataManager>
{
    private readonly Dictionary<string, object> dataCache = new Dictionary<string, object>();

    /// <summary>
    /// 保存数据
    /// </summary>
    public void Save<T>(string key, T data)
    {
        if (SaveSystem.Instance != null)
        {
            SaveSystem.Instance.SaveData(key, data);
            dataCache[key] = data;
        }
    }

    /// <summary>
    /// 加载数据
    /// </summary>
    public T Load<T>(string key)
    {
        // 先检查缓存
        if (dataCache.ContainsKey(key))
        {
            return (T)dataCache[key];
        }

        if (SaveSystem.Instance != null)
        {
            T data = SaveSystem.Instance.LoadData<T>(key);
            if (data != null)
            {
                dataCache[key] = data;
                return data;
            }
        }

        return default;
    }

    /// <summary>
    /// 检查数据是否存在
    /// </summary>
    public bool HasData(string key)
    {
        return dataCache.ContainsKey(key) || (SaveSystem.Instance != null && SaveSystem.Instance.HasData(key));
    }

    /// <summary>
    /// 删除数据
    /// </summary>
    public void Delete(string key)
    {
        dataCache.Remove(key);
        if (SaveSystem.Instance != null)
        {
            SaveSystem.Instance.DeleteData(key);
        }
    }

    /// <summary>
    /// 清空缓存
    /// </summary>
    public void ClearCache()
    {
        dataCache.Clear();
    }

    /// <summary>
    /// 保存所有缓存的数据
    /// </summary>
    public void SaveAll()
    {
        foreach (var kvp in dataCache)
        {
            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.SaveData(kvp.Key, kvp.Value);
            }
        }
    }

    /// <summary>
    /// 获取所有保存的键
    /// </summary>
    public List<string> GetAllKeys()
    {
        List<string> keys = new List<string>(dataCache.Keys);
        if (SaveSystem.Instance != null)
        {
            keys.AddRange(SaveSystem.Instance.GetAllKeys());
        }
        return keys;
    }
}

/// <summary>
/// 数据键常量
/// 统一管理所有数据保存键名
/// </summary>
public static class DataKeys
{
    // 玩家数据
    public const string PlayerData = "player_data";
    public const string PlayerProgress = "player_progress";
    public const string PlayerSettings = "player_settings";

    // 游戏状态
    public const string GameState = "game_state";
    public const string LevelProgress = "level_progress";

    // 资源数据
    public const string Resources = "resources";
    public const string Inventory = "inventory";
    public const string Currency = "currency";

    // 系统数据
    public const string Achievements = "achievements";
    public const string Quests = "quests";
    public const string Tutorials = "tutorials";

    // 社交数据
    public const string Guilds = "guilds";
    public const string Friends = "friends";
    public const string Mail = "mail";

    // 设置数据
    public const string AudioSettings = "audio_settings";
    public const string VideoSettings = "video_settings";
    public const string NotificationSettings = "notification_settings";

    // 天气数据
    public const string Weather = "weather";
}