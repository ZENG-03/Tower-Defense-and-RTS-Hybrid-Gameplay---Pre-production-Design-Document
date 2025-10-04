using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using System;
using System.Text;
using System.IO;

namespace TD_RTS.Core
{
    /// <summary>
    /// 分析管理器，基于埋点事件表驱动发送和重试队列
    /// </summary>
    public class AnalyticsManager : MonoBehaviour
    {
        [Header("配置")]
        public string serverUrl = "http://localhost:8000";
        public bool enableAnalytics = true;
        public bool enableRetryQueue = true;
        public int maxRetries = 5;
        public float retryDelay = 0.5f; // 初始退避基准（秒），实际使用指数退避
        public int maxQueueSize = 2000;

        [Header("批量与节流")]
        public int batchSize = 50; // 每批最多事件条数
        public float flushInterval = 10f; // 定时批量上报间隔（秒）
        public int perEventThrottleMs = 300; // 同名事件最小发送间隔（毫秒），避免洪泛

        [Header("离线与持久化")]
        public bool enableDiskQueue = true;
        public string queueFileName = "analytics_queue.json";
        
        [Header("调试")]
        public bool logEvents = false;
        public bool logRetries = false;

        private Queue<AnalyticsEvent> eventQueue = new Queue<AnalyticsEvent>();
        private Dictionary<string, int> retryCounts = new Dictionary<string, int>();
        private Dictionary<string, long> lastEventSentAtMs = new Dictionary<string, long>();
        private bool isProcessingQueue = false;
        private Coroutine queueProcessor;
        private string persistPath;
        private float flushTimer = 0f;

        public static AnalyticsManager Instance { get; private set; }

        [System.Serializable]
        public class AnalyticsEvent
        {
            public string eventName;
            public Dictionary<string, object> parameters;
            public DateTime timestamp;
            public string id;
            public int retryCount;
            public long firstEnqueueAtMs;

            public AnalyticsEvent(string eventName, Dictionary<string, object> parameters)
            {
                this.eventName = eventName;
                this.parameters = parameters ?? new Dictionary<string, object>();
                this.timestamp = DateTime.Now;
                this.id = Guid.NewGuid().ToString();
                this.retryCount = 0;
                this.firstEnqueueAtMs = NowMs();
            }
        }

        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeAnalytics();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializeAnalytics()
        {
            persistPath = Path.Combine(Application.persistentDataPath, queueFileName);
            if (enableDiskQueue)
            {
                LoadQueueFromDisk();
            }
            if (enableRetryQueue)
            {
                StartQueueProcessor();
            }
        }

        /// <summary>
        /// 跟踪分析事件
        /// </summary>
        public void TrackEvent(string eventName, Dictionary<string, object> parameters = null)
        {
            if (!enableAnalytics) return;

            var analyticsEvent = new AnalyticsEvent(eventName, parameters);
            
            if (logEvents)
            {
                Debug.Log($"[AnalyticsManager] 跟踪事件: {eventName}, 参数: {SerializeParameters(parameters)}");
            }

            // 添加到队列
            if (enableRetryQueue)
            {
                AddToQueue(analyticsEvent);
            }
            else
            {
                // 直接发送
                StartCoroutine(SendEvent(analyticsEvent));
            }
        }

        /// <summary>
        /// 跟踪分析事件（简化版本）
        /// </summary>
        public void TrackEvent(string eventName, string key, object value)
        {
            var parameters = new Dictionary<string, object> { { key, value } };
            TrackEvent(eventName, parameters);
        }

        /// <summary>
        /// 跟踪会话开始事件
        /// </summary>
        public void TrackSessionStart()
        {
            var parameters = new Dictionary<string, object>
            {
                {"device_model", SystemInfo.deviceModel},
                {"os", SystemInfo.operatingSystem},
                {"app_version", Application.version},
                {"channel", "unity_editor"}, // 实际项目中从配置获取
                {"timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}
            };
            TrackEvent("session_start", parameters);
        }

        /// <summary>
        /// 跟踪关卡开始事件
        /// </summary>
        public void TrackLevelStart(string levelId, int attemptId, float timeSpent, int moneyAtStart)
        {
            var parameters = new Dictionary<string, object>
            {
                {"level_id", levelId},
                {"attempt_id", attemptId},
                {"time_spent", timeSpent},
                {"money_at_start", moneyAtStart},
                {"timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}
            };
            TrackEvent("level_start", parameters);
        }

        /// <summary>
        /// 跟踪关卡完成事件
        /// </summary>
        public void TrackLevelComplete(string levelId, int attemptId, float timeSpent, int moneyAtEnd, int waveReached)
        {
            var parameters = new Dictionary<string, object>
            {
                {"level_id", levelId},
                {"attempt_id", attemptId},
                {"time_spent", timeSpent},
                {"money_at_end", moneyAtEnd},
                {"wave_reached", waveReached},
                {"timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}
            };
            TrackEvent("level_complete", parameters);
        }

        /// <summary>
        /// 跟踪关卡失败事件
        /// </summary>
        public void TrackLevelFail(string levelId, int attemptId, float timeSpent, int waveReached)
        {
            var parameters = new Dictionary<string, object>
            {
                {"level_id", levelId},
                {"attempt_id", attemptId},
                {"time_spent", timeSpent},
                {"wave_reached", waveReached},
                {"timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}
            };
            TrackEvent("level_fail", parameters);
        }

        /// <summary>
        /// 跟踪塔建造事件
        /// </summary>
        public void TrackTowerBuilt(string towerId, int level, int cost)
        {
            var parameters = new Dictionary<string, object>
            {
                {"tower_id", towerId},
                {"level", level},
                {"cost", cost},
                {"timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}
            };
            TrackEvent("tower_built", parameters);
        }

        /// <summary>
        /// 跟踪英雄技能使用事件
        /// </summary>
        public void TrackHeroUsed(string heroId, string skillId, float cooldownLeft)
        {
            var parameters = new Dictionary<string, object>
            {
                {"hero_id", heroId},
                {"skill_id", skillId},
                {"cooldown_left", cooldownLeft},
                {"timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}
            };
            TrackEvent("hero_used", parameters);
        }

        /// <summary>
        /// 跟踪虚拟货币获得事件
        /// </summary>
        public void TrackVirtualCurrencyEarned(string source, int amount, int balanceAfter)
        {
            var parameters = new Dictionary<string, object>
            {
                {"source", source},
                {"amount", amount},
                {"balance_after", balanceAfter},
                {"timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}
            };
            TrackEvent("virtual_currency_earned", parameters);
        }

        /// <summary>
        /// 跟踪虚拟货币消耗事件
        /// </summary>
        public void TrackVirtualCurrencySpent(string source, int amount, int balanceAfter)
        {
            var parameters = new Dictionary<string, object>
            {
                {"source", source},
                {"amount", amount},
                {"balance_after", balanceAfter},
                {"timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}
            };
            TrackEvent("virtual_currency_spent", parameters);
        }

        /// <summary>
        /// 跟踪错误事件
        /// </summary>
        public void TrackError(string errorCode, string message, string stackTrace = null)
        {
            var parameters = new Dictionary<string, object>
            {
                {"error_code", errorCode},
                {"message", message},
                {"stack_trace", stackTrace ?? ""},
                {"timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}
            };
            TrackEvent("error", parameters);
        }

        private void AddToQueue(AnalyticsEvent analyticsEvent)
        {
            if (eventQueue.Count >= maxQueueSize)
            {
                Debug.LogWarning($"[AnalyticsManager] 事件队列已满，丢弃事件: {analyticsEvent.eventName}");
                return;
            }

            eventQueue.Enqueue(analyticsEvent);
            
            if (logEvents)
            {
                Debug.Log($"[AnalyticsManager] 事件已添加到队列: {analyticsEvent.eventName}, 队列大小: {eventQueue.Count}");
            }
            if (enableDiskQueue)
            {
                // 小批量追加持久化，避免频繁 IO：每 10 条或超过阈值时刷盘
                if (eventQueue.Count % 10 == 0 || eventQueue.Count >= maxQueueSize - 1)
                {
                    SaveQueueToDisk();
                }
            }
        }

        private void StartQueueProcessor()
        {
            if (queueProcessor == null)
            {
                queueProcessor = StartCoroutine(ProcessEventQueue());
            }
        }

        private void StopQueueProcessor()
        {
            if (queueProcessor != null)
            {
                StopCoroutine(queueProcessor);
                queueProcessor = null;
            }
        }

        private IEnumerator ProcessEventQueue()
        {
            while (true)
            {
                // 定时批量触发
                flushTimer += 0.1f;
                if (flushTimer >= flushInterval)
                {
                    flushTimer = 0f;
                    if (enableDiskQueue) SaveQueueToDisk();
                }

                if (eventQueue.Count > 0 && !isProcessingQueue)
                {
                    // 组批，应用事件级节流
                    var batch = new List<AnalyticsEvent>(batchSize);
                    while (batch.Count < batchSize && eventQueue.Count > 0)
                    {
                        var next = eventQueue.Peek();
                        if (IsThrottled(next.eventName))
                        {
                            // 若被节流，跳过本次出队，放回队尾以避免饿死
                            eventQueue.Dequeue();
                            eventQueue.Enqueue(next);
                        }
                        else
                        {
                            lastEventSentAtMs[next.eventName] = NowMs();
                            batch.Add(eventQueue.Dequeue());
                        }
                    }

                    if (batch.Count > 0)
                    {
                        yield return StartCoroutine(SendBatch(batch));
                    }
                }
                
                yield return new WaitForSeconds(0.1f);
            }
        }

        private IEnumerator SendEvent(AnalyticsEvent analyticsEvent)
        {
            isProcessingQueue = true;
            
            try
            {
                bool success = false;
                int attempts = 0;
                
                while (!success && attempts < maxRetries)
                {
                    attempts++;
                    analyticsEvent.retryCount = attempts;
                    
                    if (logRetries && attempts > 1)
                    {
                        Debug.Log($"[AnalyticsManager] 重试发送事件: {analyticsEvent.eventName}, 尝试 {attempts}/{maxRetries}");
                    }
                    
                    success = yield return StartCoroutine(SendEventToServer(analyticsEvent));
                    
                    if (!success && attempts < maxRetries)
                    {
                        // 指数退避 + 抖动
                        float backoff = (float)(retryDelay * Math.Pow(2, attempts - 1));
                        float jitter = UnityEngine.Random.Range(0f, retryDelay);
                        yield return new WaitForSeconds(Mathf.Min(backoff + jitter, 30f));
                    }
                }
                
                if (!success)
                {
                    Debug.LogError($"[AnalyticsManager] 事件发送最终失败: {analyticsEvent.eventName}");
                    
                    // 记录重试失败统计
                    if (!retryCounts.ContainsKey(analyticsEvent.eventName))
                    {
                        retryCounts[analyticsEvent.eventName] = 0;
                    }
                    retryCounts[analyticsEvent.eventName]++;

                    // 写回队列尾部以便后续继续尝试
                    if (enableRetryQueue)
                    {
                        AddToQueue(analyticsEvent);
                    }
                }
            }
            finally
            {
                isProcessingQueue = false;
            }
        }

        private IEnumerator SendBatch(List<AnalyticsEvent> batch)
        {
            isProcessingQueue = true;
            try
            {
                bool success = false;
                int attempts = 0;
                while (!success && attempts < maxRetries)
                {
                    attempts++;
                    if (logRetries && attempts > 1)
                    {
                        Debug.Log($"[AnalyticsManager] 重试发送批次: {batch.Count} 条, 尝试 {attempts}/{maxRetries}");
                    }

                    success = yield return StartCoroutine(SendBatchToServer(batch));
                    if (!success && attempts < maxRetries)
                    {
                        float backoff = (float)(retryDelay * Math.Pow(2, attempts - 1));
                        float jitter = UnityEngine.Random.Range(0f, retryDelay);
                        yield return new WaitForSeconds(Mathf.Min(backoff + jitter, 30f));
                    }
                }

                if (!success)
                {
                    Debug.LogError($"[AnalyticsManager] 批量发送最终失败，回退事件到队列");
                    foreach (var e in batch)
                    {
                        if (enableRetryQueue) AddToQueue(e);
                    }
                }
            }
            finally
            {
                isProcessingQueue = false;
            }
        }

        private IEnumerator SendEventToServer(AnalyticsEvent analyticsEvent)
        {
            var requestData = new Dictionary<string, object>
            {
                {"event_name", analyticsEvent.eventName},
                {"params", analyticsEvent.parameters}
            };
            
            string jsonData = JsonUtility.ToJson(requestData);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            
            var request = new UnityEngine.Networking.UnityWebRequest($"{serverUrl}/analytics/track", "POST");
            request.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            yield return request.SendWebRequest();
            
            bool success = request.result == UnityEngine.Networking.UnityWebRequest.Result.Success;
            
            if (logEvents)
            {
                if (success)
                {
                    Debug.Log($"[AnalyticsManager] 事件发送成功: {analyticsEvent.eventName}");
                }
                else
                {
                    Debug.LogWarning($"[AnalyticsManager] 事件发送失败: {analyticsEvent.eventName}, 错误: {request.error}");
                }
            }
            
            request.Dispose();
        }

        private IEnumerator SendBatchToServer(List<AnalyticsEvent> batch)
        {
            var events = new List<Dictionary<string, object>>(batch.Count);
            foreach (var e in batch)
            {
                events.Add(new Dictionary<string, object>
                {
                    {"event_name", e.eventName},
                    {"timestamp", e.timestamp.ToString("o")},
                    {"params", e.parameters}
                });
            }

            var payload = new Dictionary<string, object> { { "events", events } };
            string jsonData = JsonUtility.ToJson(new Wrapper(payload));
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);

            var request = new UnityEngine.Networking.UnityWebRequest($"{serverUrl}/analytics/track_batch", "POST");
            request.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            bool success = request.result == UnityEngine.Networking.UnityWebRequest.Result.Success;
            if (logEvents)
            {
                Debug.Log(success ? $"[AnalyticsManager] 批量发送成功: {batch.Count} 条" : $"[AnalyticsManager] 批量发送失败: {request.error}");
            }
            request.Dispose();
        }

        private string SerializeParameters(Dictionary<string, object> parameters)
        {
            if (parameters == null || parameters.Count == 0)
                return "{}";
            
            var sb = new StringBuilder();
            sb.Append("{");
            bool first = true;
            
            foreach (var kvp in parameters)
            {
                if (!first) sb.Append(", ");
                sb.Append($"\"{kvp.Key}\": \"{kvp.Value}\"");
                first = false;
            }
            
            sb.Append("}");
            return sb.ToString();
        }

        /// <summary>
        /// 获取队列状态
        /// </summary>
        public Dictionary<string, object> GetQueueStatus()
        {
            return new Dictionary<string, object>
            {
                {"queue_size", eventQueue.Count},
                {"is_processing", isProcessingQueue},
                {"retry_counts", new Dictionary<string, int>(retryCounts)},
                {"max_queue_size", maxQueueSize},
                {"max_retries", maxRetries}
            };
        }

        /// <summary>
        /// 清空队列
        /// </summary>
        public void ClearQueue()
        {
            eventQueue.Clear();
            retryCounts.Clear();
            Debug.Log("[AnalyticsManager] 事件队列已清空");
            if (enableDiskQueue) SaveQueueToDisk();
        }

        /// <summary>
        /// 停止分析管理器
        /// </summary>
        public void StopAnalytics()
        {
            enableAnalytics = false;
            StopQueueProcessor();
            Debug.Log("[AnalyticsManager] 分析管理器已停止");
        }

        void OnDestroy()
        {
            StopQueueProcessor();
            if (enableDiskQueue) SaveQueueToDisk();
        }

        // 编辑器调试方法
        [ContextMenu("显示队列状态")]
        private void ShowQueueStatus()
        {
            var status = GetQueueStatus();
            Debug.Log($"[AnalyticsManager] 队列状态: {SerializeParameters(status)}");
        }

        [ContextMenu("清空队列")]
        private void ClearQueueFromMenu()
        {
            ClearQueue();
        }

        // 工具方法与持久化
        private static long NowMs()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        private bool IsThrottled(string eventName)
        {
            if (perEventThrottleMs <= 0) return false;
            if (!lastEventSentAtMs.TryGetValue(eventName, out var last)) return false;
            return NowMs() - last < perEventThrottleMs;
        }

        [Serializable]
        private class PersistWrapper
        {
            public List<AnalyticsEventPersist> items;
        }

        [Serializable]
        private class AnalyticsEventPersist
        {
            public string eventName;
            public string timestampIso;
            public string id;
            public int retryCount;
            public long firstEnqueueAtMs;
            public List<KV> parameters;
        }

        [Serializable]
        private class KV { public string key; public string value; }

        private void SaveQueueToDisk()
        {
            if (!enableDiskQueue) return;
            try
            {
                var list = new List<AnalyticsEventPersist>(eventQueue.Count);
                foreach (var e in eventQueue)
                {
                    var kvs = new List<KV>();
                    if (e.parameters != null)
                    {
                        foreach (var kv in e.parameters)
                        {
                            kvs.Add(new KV { key = kv.Key, value = kv.Value != null ? kv.Value.ToString() : "" });
                        }
                    }
                    list.Add(new AnalyticsEventPersist
                    {
                        eventName = e.eventName,
                        timestampIso = e.timestamp.ToString("o"),
                        id = e.id,
                        retryCount = e.retryCount,
                        firstEnqueueAtMs = e.firstEnqueueAtMs,
                        parameters = kvs
                    });
                }
                var wrapper = new PersistWrapper { items = list };
                var json = JsonUtility.ToJson(wrapper);
                File.WriteAllText(persistPath, json, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AnalyticsManager] 保存队列到磁盘失败: {ex.Message}");
            }
        }

        private void LoadQueueFromDisk()
        {
            try
            {
                if (!File.Exists(persistPath)) return;
                var json = File.ReadAllText(persistPath, Encoding.UTF8);
                var wrapper = JsonUtility.FromJson<PersistWrapper>(json);
                if (wrapper?.items == null) return;
                var restored = new Queue<AnalyticsEvent>();
                foreach (var p in wrapper.items)
                {
                    var dict = new Dictionary<string, object>();
                    if (p.parameters != null)
                    {
                        foreach (var kv in p.parameters)
                        {
                            dict[kv.key] = kv.value;
                        }
                    }
                    var ev = new AnalyticsEvent(p.eventName, dict)
                    {
                        retryCount = p.retryCount,
                        id = p.id,
                        firstEnqueueAtMs = p.firstEnqueueAtMs,
                    };
                    DateTime ts;
                    if (DateTime.TryParse(p.timestampIso, out ts)) ev.timestamp = ts;
                    restored.Enqueue(ev);
                }
                eventQueue = restored;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AnalyticsManager] 加载磁盘队列失败: {ex.Message}");
            }
        }

        // 为 JsonUtility 包装 Dictionary
        [Serializable]
        private class Wrapper
        {
            public List<EventWrapper> events;
            public Wrapper(Dictionary<string, object> dict)
            {
                // 仅支持 { events: [...] } 结构
                if (dict != null && dict.TryGetValue("events", out var v) && v is List<Dictionary<string, object>> list)
                {
                    events = new List<EventWrapper>();
                    foreach (var d in list)
                    {
                        var ew = new EventWrapper();
                        if (d.TryGetValue("event_name", out var n)) ew.event_name = n as string;
                        if (d.TryGetValue("timestamp", out var t)) ew.timestamp = t as string;
                        if (d.TryGetValue("params", out var p)) ew.@params = DictToKVs(p as Dictionary<string, object>);
                        events.Add(ew);
                    }
                }
            }
        }

        [Serializable]
        private class EventWrapper
        {
            public string event_name;
            public string timestamp;
            public List<KV> @params;
        }

        private static List<KV> DictToKVs(Dictionary<string, object> dict)
        {
            var list = new List<KV>();
            if (dict == null) return list;
            foreach (var kv in dict)
            {
                list.Add(new KV { key = kv.Key, value = kv.Value != null ? kv.Value.ToString() : "" });
            }
            return list;
        }
    }
}
