// 文件: Assets/Scripts/Analytics/AnalyticsManager.cs
// 说明: 埋点/分析管理器，封装事件上报与本地缓存逻辑，便于在游戏运行时发送关键行为数据到分析后端。
// 注意: 网络上报、批量发送和重试策略在真实环境中需要更健壮的实现；此处为示例封装。

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
#if FIREBASE_ENABLED
using Firebase.Analytics;
#endif
#if UNITY_ANALYTICS_ENABLED
using UnityEngine.Analytics;
#endif

// 使用 Unity 内置的 JsonUtility 进行序列化

// 扩展方法类必须是顶级静态类
public static class AnalyticsParamExtensions
{
    public static Dictionary<string, object> ToDictionary(this List<AnalyticsManager.AnalyticsParam> list)
    {
        var dict = new Dictionary<string, object>();
        if (list == null) return dict;
        foreach (var p in list)
        {
            if (!string.IsNullOrEmpty(p.key)) dict[p.key] = p.value;
        }
        return dict;
    }
}

public class AnalyticsManager : MonoBehaviour
{
    public string endpoint = "https://analytics.example.com/ingest";

    private static AnalyticsManager _instance;
    public static AnalyticsManager Instance => _instance;

    [SerializeField] private readonly string localQueueFile = "analytics_queue.json";
    [SerializeField] private readonly int maxQueueSize = 1000;
    [SerializeField] private readonly float flushInterval = 30f; // 秒

    private Queue<string> eventQueue = new Queue<string>();
    private List<AnalyticsEventItem> queue = new();
    private float timer = 0f;
    private string persistPath;

    void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(this.gameObject); return; }
        _instance = this;
        DontDestroyOnLoad(this.gameObject);

        persistPath = Path.Combine(Application.persistentDataPath, localQueueFile);
        LoadQueueFromDisk();
    }

    void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer >= flushInterval)
        {
            timer = 0f;
            FlushQueueAsync();
        }
    }

    void OnApplicationQuit()
    {
        PersistQueueToDisk();
    }

    // 公共接口：记录事件（非阻塞）
    public void LogEvent(string eventName, Dictionary<string, object> parameters = null)
    {
        var item = new AnalyticsEventItem
        {
            name = eventName,
            timestamp = DateTime.UtcNow.ToString("o"), // ISO 8601
            parameters = AnalyticsParam.FromDictionary(parameters)
        };

        queue.Add(item);
        if (queue.Count > maxQueueSize) queue.RemoveAt(0);
    }

    // 强制刷盘（同步调用少量事件时可用）
    public void FlushQueueSync()
    {
        var copy = new List<AnalyticsEventItem>(queue);
        queue.Clear();
        SendBatch(copy);
        PersistQueueToDisk();
    }

    // 异步触发刷盘（在 Update 中定期调用）
    private void FlushQueueAsync()
    {
        if (queue.Count == 0) return;
        var copy = new List<AnalyticsEventItem>(queue);
        queue.Clear();
        SendBatch(copy);
        PersistQueueToDisk();
    }

    // 发送批次到已集成的分析平台
    private void SendBatch(List<AnalyticsEventItem> batch)
    {
        foreach (var item in batch)
        {
            try
            {
                var dict = AnalyticsParamExtensions.ToDictionary(item.parameters);

#if FIREBASE_ENABLED
                var firebaseParams = new List<Firebase.Analytics.Parameter>();
                foreach (var kv in dict)
                {
                    firebaseParams.Add(new Firebase.Analytics.Parameter(kv.Key, kv.Value != null ? kv.Value.ToString() : ""));
                }
                FirebaseAnalytics.LogEvent(item.name, firebaseParams.ToArray());
#endif

#if UNITY_ANALYTICS_ENABLED
                AnalyticsResult r = UnityEngine.Analytics.Analytics.CustomEvent(item.name, dict);
#endif

                // 也可以同时上报到自建后端（示例注释掉）
                // StartCoroutine(PostEventToServer(item));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Analytics send failed for {item.name}: {ex.Message}");
                // 失败则写回队列以便重试
                queue.Insert(0, item);
                // 若队列过长，丢弃最早项
                if (queue.Count > maxQueueSize) queue.RemoveAt(queue.Count - 1);
            }
        }
    }

    #region Persistence
    private void PersistQueueToDisk()
    {
        try
        {
            var wrapper = new AnalyticsQueueWrapper { items = queue };
            var json = JsonUtility.ToJson(wrapper);
            File.WriteAllText(persistPath, json, Encoding.UTF8);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"PersistQueueToDisk failed: {ex.Message}");
        }
    }

    private void LoadQueueFromDisk()
    {
        try
        {
            if (!File.Exists(persistPath)) return;
            var json = File.ReadAllText(persistPath, Encoding.UTF8);
            var wrapper = JsonUtility.FromJson<AnalyticsQueueWrapper>(json);
            if (wrapper != null && wrapper.items != null)
            {
                queue = wrapper.items;
                // 防止队列过大
                if (queue.Count > maxQueueSize) queue.RemoveRange(0, queue.Count - maxQueueSize);
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"LoadQueueFromDisk failed: {ex.Message}");
        }
    }
    #endregion

    #region Helper Types
    [Serializable]
    private class AnalyticsQueueWrapper
    {
        public List<AnalyticsEventItem> items;
    }

    [Serializable]
    private class AnalyticsEventItem
    {
        public string name;
        public string timestamp; // ISO string
        public List<AnalyticsParam> parameters;
    }

    [Serializable]
    public class AnalyticsParam
    {
        public string key;
        public string value;

        public static List<AnalyticsParam> FromDictionary(Dictionary<string, object> dict)
        {
            var list = new List<AnalyticsParam>();
            if (dict == null) return list;
            foreach (var kv in dict)
            {
                list.Add(new AnalyticsParam { key = kv.Key, value = kv.Value != null ? kv.Value.ToString() : "" });
            }
            return list;
        }
    }
    #endregion

    #region Example Helper Methods
    // 方便调用的封装方法
    public void LogLevelStart(string levelId, string attemptId, int moneyAtStart)
    {
        var p = new Dictionary<string, object>
        {
            { "level_id", levelId },
            { "attempt_id", attemptId },
            { "money_at_start", moneyAtStart }
        };
        LogEvent("level_start", p);
    }

    public void LogLevelComplete(string levelId, string attemptId, int moneyAtEnd, int waveReached, float timeSpent)
    {
        var p = new Dictionary<string, object>
        {
            { "level_id", levelId },
            { "attempt_id", attemptId },
            { "money_at_end", moneyAtEnd },
            { "wave_reached", waveReached },
            { "time_spent", timeSpent }
        };
        LogEvent("level_complete", p);
    }
    #endregion
}
