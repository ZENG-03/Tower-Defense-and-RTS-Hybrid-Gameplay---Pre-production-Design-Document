using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;
using System.Text;

namespace TD_RTS.Core
{
    /// <summary>
    /// 完善版网络管理器（HTTP 轮询版）
    /// - 心跳：GET heartbeatPath（抖动退避）
    /// - 重连：指数退避+抖动，断路器保护
    /// - 消息队列：按序发送，速率限制与队列上限，失败重试
    /// - 批量帧上报：计数/时间双阈值批量发送
    /// - 状态轮询：可配置间隔，错误不致命
    /// - 事件回调：连接/断开/错误/消息
    /// </summary>
    public class NetworkManager : MonoBehaviour
    {
        [Header("服务端配置")]
        public string baseUrl = "http://127.0.0.1:8000"; // 指向 mock_server/server.py 默认端口
        public string heartbeatPath = "/leaderboard?mode=global"; // 用排行榜接口做心跳
        public float heartbeatInterval = 5f;
        public float heartbeatJitter = 0.25f; // 抖动系数

        [Header("重连配置")]
        public int maxRetry = 5;
        public float retryBaseDelay = 1.0f; // 指数退避基准
        public int circuitBreakerThreshold = 8; // 连续失败打开断路器
        public float circuitBreakerOpenSeconds = 10f;

        [Header("同步配置")]
        public string framePostPath = "/save/state"; // 用于演示的上报端点（需要授权时请在 headersHook 中设置）
        public string statePollPath = "/matchmaking/status?matchId=demo"; // 用于演示的状态轮询
        public float statePollInterval = 0.5f;

        [Header("调试")]
        public bool logRequests = false;
        public bool logHeartbeat = false;

        public static NetworkManager Instance { get; private set; }

        // 事件
        public System.Action OnConnected;
        public System.Action OnDisconnected;
        public System.Action<string> OnError;
        public System.Action<string> OnStateMessage;

        public enum ConnectionState { Disconnected, Connecting, Connected, CircuitOpen }
        public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

        private Coroutine heartbeatRoutine;
        private Coroutine sendRoutine;
        private Coroutine pollRoutine;

        private readonly Queue<OutboundMessage> outboundQueue = new Queue<OutboundMessage>();
        private bool isSending;
        private int heartbeatFailures;
        private int consecutiveFailures;
        private float circuitOpenUntil;

        // 速率限制（令牌桶）
        [Header("发送速率限制")]
        public int maxSendPerSecond = 20;
        public int maxQueueSize = 1024;
        private float tokens;
        private float lastTokenTime;

        // 批量帧上报
        [Header("批量帧上报")]
        public int batchSize = 10;
        public float batchInterval = 0.2f;
        private readonly List<string> frameBatch = new List<string>();
        private float lastBatchFlush;

        // 可选：外部注入鉴权头
        public System.Func<Dictionary<string, string>> headersHook;

        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        void OnEnable()
        {
            StartHeartbeat();
            StartSender();
            StartStatePolling();
            lastTokenTime = Time.time;
            tokens = maxSendPerSecond;
        }

        void OnDisable()
        {
            StopHeartbeat();
            StopSender();
            StopStatePolling();
        }

        // 心跳
        public void StartHeartbeat()
        {
            if (heartbeatRoutine == null)
                heartbeatRoutine = StartCoroutine(HeartbeatLoop());
        }

        public void StopHeartbeat()
        {
            if (heartbeatRoutine != null)
            {
                StopCoroutine(heartbeatRoutine);
                heartbeatRoutine = null;
            }
        }

        IEnumerator HeartbeatLoop()
        {
            while (true)
            {
                yield return SendGet(heartbeatPath, onSuccess: _ =>
                {
                    heartbeatFailures = 0;
                    consecutiveFailures = 0;
                    if (State != ConnectionState.Connected)
                    {
                        State = ConnectionState.Connected;
                        OnConnected?.Invoke();
                    }
                    if (logHeartbeat) Debug.Log("[NetworkManager] 心跳成功");
                }, onError: err =>
                {
                    heartbeatFailures++;
                    consecutiveFailures++;
                    if (consecutiveFailures >= circuitBreakerThreshold)
                    {
                        State = ConnectionState.CircuitOpen;
                        circuitOpenUntil = Time.time + circuitBreakerOpenSeconds;
                        OnError?.Invoke($"Circuit open due to failures: {consecutiveFailures}");
                    }
                    if (logHeartbeat) Debug.LogWarning($"[NetworkManager] 心跳失败({heartbeatFailures}): {err}");
                });

                float delay = heartbeatInterval;
                if (heartbeatFailures > 0)
                {
                    int backoff = Mathf.Min(heartbeatFailures, maxRetry);
                    float jitter = Random.Range(-heartbeatJitter, heartbeatJitter) * retryBaseDelay;
                    delay = heartbeatInterval + Mathf.Pow(2, backoff) * retryBaseDelay + jitter;
                }
                yield return new WaitForSeconds(delay);
            }
        }

        // 发送队列
        public void Enqueue(string path, string method, string bodyJson = null)
        {
            if (outboundQueue.Count >= maxQueueSize)
            {
                OnError?.Invoke("Outbound queue overflow; dropping message");
                return;
            }
            outboundQueue.Enqueue(new OutboundMessage { path = path, method = method, bodyJson = bodyJson });
        }

        public void SendFrame(object frame)
        {
            string json = JsonUtility.ToJson(frame);
            frameBatch.Add(json);
        }

        public void StartSender()
        {
            if (sendRoutine == null)
                sendRoutine = StartCoroutine(SendQueueLoop());
        }

        public void StopSender()
        {
            if (sendRoutine != null)
            {
                StopCoroutine(sendRoutine);
                sendRoutine = null;
            }
        }

        IEnumerator SendQueueLoop()
        {
            while (true)
            {
                // 刷新令牌桶
                float now = Time.time;
                float elapsed = now - lastTokenTime;
                if (elapsed > 0f)
                {
                    tokens = Mathf.Min(maxSendPerSecond, tokens + elapsed * maxSendPerSecond);
                    lastTokenTime = now;
                }

                // 断路器
                if (State == ConnectionState.CircuitOpen)
                {
                    if (Time.time >= circuitOpenUntil)
                    {
                        State = ConnectionState.Disconnected;
                    }
                    yield return null;
                    continue;
                }

                // 批量帧触发
                if (frameBatch.Count >= batchSize || (frameBatch.Count > 0 && (now - lastBatchFlush) >= batchInterval))
                {
                    var payload = new BatchPayload { frames = frameBatch.ToArray() };
                    string body = JsonUtility.ToJson(payload);
                    Enqueue(framePostPath, UnityWebRequest.kHttpVerbPOST, body);
                    frameBatch.Clear();
                    lastBatchFlush = now;
                }

                if (!isSending && outboundQueue.Count > 0 && tokens >= 1f)
                {
                    var msg = outboundQueue.Dequeue();
                    tokens -= 1f;
                    yield return Send(msg);
                }
                else
                {
                    yield return null;
                }
            }
        }

        IEnumerator Send(OutboundMessage msg)
        {
            isSending = true;
            int attempts = 0;
            bool success = false;
            string lastError = null;

            while (!success && attempts < maxRetry)
            {
                attempts++;
                yield return SendRaw(msg, _ => success = true, err => lastError = err);
                if (!success)
                {
                    float backoff = Mathf.Pow(2, attempts) * retryBaseDelay;
                    yield return new WaitForSeconds(backoff);
                }
            }

            if (!success && lastError != null)
            {
                Debug.LogError($"[NetworkManager] 消息发送失败({attempts}次): {msg.method} {msg.path} -> {lastError}");
                OnError?.Invoke(lastError);
            }

            isSending = false;
        }

        // 状态轮询
        public void StartStatePolling()
        {
            if (pollRoutine == null)
                pollRoutine = StartCoroutine(StatePollLoop());
        }

        public void StopStatePolling()
        {
            if (pollRoutine != null)
            {
                StopCoroutine(pollRoutine);
                pollRoutine = null;
            }
        }

        IEnumerator StatePollLoop()
        {
            while (true)
            {
                yield return SendGet(statePollPath, onSuccess: body =>
                {
                    OnStateMessage?.Invoke(body);
                    if (logRequests) Debug.Log($"[NetworkManager] 状态: {Truncate(body, 120)}");
                }, onError: err =>
                {
                    if (logRequests) Debug.LogWarning($"[NetworkManager] 状态轮询失败: {err}");
                });
                yield return new WaitForSeconds(statePollInterval);
            }
        }

        // 基础请求封装
        IEnumerator SendGet(string path, System.Action<string> onSuccess, System.Action<string> onError)
        {
            string url = baseUrl.TrimEnd('/') + path;
            UnityWebRequest req = UnityWebRequest.Get(url);
            ApplyHeaders(req);
            if (logRequests) Debug.Log($"GET {url}");
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                onSuccess?.Invoke(req.downloadHandler.text);
            }
            else
            {
                onError?.Invoke(req.error);
                State = ConnectionState.Disconnected;
                OnDisconnected?.Invoke();
            }
            req.Dispose();
        }

        IEnumerator SendRaw(OutboundMessage msg, System.Action<string> onSuccess, System.Action<string> onError)
        {
            string url = baseUrl.TrimEnd('/') + msg.path;
            UnityWebRequest req;
            if (msg.method == UnityWebRequest.kHttpVerbPOST)
            {
                req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
                byte[] body = string.IsNullOrEmpty(msg.bodyJson) ? new byte[0] : Encoding.UTF8.GetBytes(msg.bodyJson);
                req.uploadHandler = new UploadHandlerRaw(body);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
            }
            else
            {
                req = UnityWebRequest.Get(url);
            }

            ApplyHeaders(req);
            if (logRequests) Debug.Log($"{msg.method} {url} body={Truncate(msg.bodyJson, 120)}");
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                onSuccess?.Invoke(req.downloadHandler.text);
                consecutiveFailures = 0;
                if (State != ConnectionState.Connected)
                {
                    State = ConnectionState.Connected;
                    OnConnected?.Invoke();
                }
            }
            else
            {
                onError?.Invoke(req.error);
                consecutiveFailures++;
                if (consecutiveFailures >= circuitBreakerThreshold)
                {
                    State = ConnectionState.CircuitOpen;
                    circuitOpenUntil = Time.time + circuitBreakerOpenSeconds;
                }
            }
            req.Dispose();
        }

        void ApplyHeaders(UnityWebRequest req)
        {
            if (headersHook != null)
            {
                var headers = headersHook.Invoke();
                if (headers != null)
                {
                    foreach (var kv in headers)
                        req.SetRequestHeader(kv.Key, kv.Value);
                }
            }
        }

        string Truncate(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return s.Length <= max ? s : s.Substring(0, max) + "...";
        }

        [System.Serializable]
        public class OutboundMessage
        {
            public string path;
            public string method;
            public string bodyJson;
        }

        [System.Serializable]
        public class BatchPayload
        {
            public string[] frames;
        }
    }
}


