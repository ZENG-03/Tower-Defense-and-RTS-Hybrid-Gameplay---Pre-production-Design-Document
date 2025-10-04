using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 多人游戏系统
/// 管理多人游戏的连接、同步和房间管理
/// </summary>
public class MultiplayerSystem : MonoBehaviour
{
    [Header("多人游戏配置")]
    public bool enableMultiplayer = true;
    public string serverAddress = "127.0.0.1";
    public int serverPort = 7777;
    public int maxPlayers = 8;
    public float heartbeatInterval = 5f;
    public float connectionTimeout = 10f;

    // 单例模式
    private static MultiplayerSystem _instance;
    public static MultiplayerSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<MultiplayerSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("MultiplayerSystem");
                    _instance = go.AddComponent<MultiplayerSystem>();
                }
            }
            return _instance;
        }
    }

    // 连接状态
    private ConnectionState connectionState = ConnectionState.Disconnected;
    private string playerId = "";
    private string roomId = "";
    private Dictionary<string, PlayerInfo> connectedPlayers = new Dictionary<string, PlayerInfo>();

    // 网络消息队列
    private Queue<NetworkMessage> messageQueue = new Queue<NetworkMessage>();
    private Dictionary<string, System.Action<NetworkMessage>> messageHandlers = new Dictionary<string, System.Action<NetworkMessage>>();

    // 同步管理
    private Dictionary<string, NetworkObject> networkObjects = new Dictionary<string, NetworkObject>();
    private float lastHeartbeatTime = 0f;
    private float lastSyncTime = 0f;

    // 事件系统
    public static System.Action<ConnectionState> OnConnectionStateChanged;
    public static System.Action<string> OnPlayerJoined;
    public static System.Action<string> OnPlayerLeft;
    public static System.Action<string> OnRoomCreated;
    public static System.Action<string> OnRoomJoined;
    public static System.Action OnGameStarted;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeMultiplayerSystem();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        UpdateNetwork();
        ProcessMessages();
    }

    void OnDestroy()
    {
        Disconnect();
    }

    /// <summary>
    /// 初始化多人游戏系统
    /// </summary>
    void InitializeMultiplayerSystem()
    {
        // 注册默认消息处理器
        RegisterMessageHandler("PlayerJoined", OnPlayerJoinedMessage);
        RegisterMessageHandler("PlayerLeft", OnPlayerLeftMessage);
        RegisterMessageHandler("GameStart", OnGameStartMessage);
        RegisterMessageHandler("SyncObject", OnSyncObjectMessage);
        RegisterMessageHandler("Heartbeat", OnHeartbeatMessage);

        Debug.Log("多人游戏系统初始化完成");
    }

    /// <summary>
    /// 连接到服务器
    /// </summary>
    public void Connect(string address = null, int port = -1)
    {
        if (!enableMultiplayer)
            return;

        if (address != null)
            serverAddress = address;
        if (port > 0)
            serverPort = port;

        if (connectionState != ConnectionState.Disconnected)
            return;

        SetConnectionState(ConnectionState.Connecting);

        // 模拟连接过程（实际项目中需要实现真正的网络连接）
        StartCoroutine(SimulateConnection());
    }

    /// <summary>
    /// 断开连接
    /// </summary>
    public void Disconnect()
    {
        if (connectionState == ConnectionState.Disconnected)
            return;

        // 发送断开连接消息
        SendMessage(new NetworkMessage
        {
            type = "Disconnect",
            senderId = playerId,
            data = new Dictionary<string, object>()
        });

        SetConnectionState(ConnectionState.Disconnected);
        connectedPlayers.Clear();
        networkObjects.Clear();
        playerId = "";
        roomId = "";
    }

    /// <summary>
    /// 创建房间
    /// </summary>
    public void CreateRoom(string roomName, int maxPlayers = 4)
    {
        if (connectionState != ConnectionState.Connected)
            return;

        SendMessage(new NetworkMessage
        {
            type = "CreateRoom",
            senderId = playerId,
            data = new Dictionary<string, object>
            {
                { "roomName", roomName },
                { "maxPlayers", maxPlayers }
            }
        });
    }

    /// <summary>
    /// 加入房间
    /// </summary>
    public void JoinRoom(string roomId)
    {
        if (connectionState != ConnectionState.Connected)
            return;

        SendMessage(new NetworkMessage
        {
            type = "JoinRoom",
            senderId = playerId,
            data = new Dictionary<string, object>
            {
                { "roomId", roomId }
            }
        });
    }

    /// <summary>
    /// 开始游戏
    /// </summary>
    public void StartGame()
    {
        if (connectionState != ConnectionState.InRoom || string.IsNullOrEmpty(roomId))
            return;

        SendMessage(new NetworkMessage
        {
            type = "StartGame",
            senderId = playerId,
            data = new Dictionary<string, object>
            {
                { "roomId", roomId }
            }
        });
    }

    /// <summary>
    /// 注册网络对象
    /// </summary>
    public void RegisterNetworkObject(string objectId, GameObject gameObject)
    {
        NetworkObject netObj = new NetworkObject
        {
            objectId = objectId,
            gameObject = gameObject,
            position = gameObject.transform.position,
            rotation = gameObject.transform.rotation,
            lastSyncTime = Time.time
        };

        networkObjects[objectId] = netObj;
    }

    /// <summary>
    /// 同步对象位置
    /// </summary>
    public void SyncObjectPosition(string objectId, Vector3 position, Quaternion rotation)
    {
        if (!networkObjects.ContainsKey(objectId))
            return;

        NetworkObject netObj = networkObjects[objectId];
        netObj.position = position;
        netObj.rotation = rotation;
        netObj.lastSyncTime = Time.time;

        // 发送同步消息
        SendMessage(new NetworkMessage
        {
            type = "SyncObject",
            senderId = playerId,
            data = new Dictionary<string, object>
            {
                { "objectId", objectId },
                { "position", position },
                { "rotation", rotation.eulerAngles }
            }
        });
    }

    /// <summary>
    /// 发送网络消息
    /// </summary>
    public void SendMessage(NetworkMessage message)
    {
        if (connectionState == ConnectionState.Disconnected)
            return;

        // 在实际项目中，这里会通过网络发送消息
        // 现在只是模拟，将消息加入队列
        message.timestamp = Time.time;
        messageQueue.Enqueue(message);
    }

    /// <summary>
    /// 注册消息处理器
    /// </summary>
    public void RegisterMessageHandler(string messageType, System.Action<NetworkMessage> handler)
    {
        messageHandlers[messageType] = handler;
    }

    /// <summary>
    /// 获取连接状态
    /// </summary>
    public ConnectionState GetConnectionState()
    {
        return connectionState;
    }

    /// <summary>
    /// 获取玩家ID
    /// </summary>
    public string GetPlayerId()
    {
        return playerId;
    }

    /// <summary>
    /// 获取房间ID
    /// </summary>
    public string GetRoomId()
    {
        return roomId;
    }

    /// <summary>
    /// 获取连接的玩家列表
    /// </summary>
    public Dictionary<string, PlayerInfo> GetConnectedPlayers()
    {
        return new Dictionary<string, PlayerInfo>(connectedPlayers);
    }

    /// <summary>
    /// 检查是否是主机
    /// </summary>
    public bool IsHost()
    {
        if (string.IsNullOrEmpty(roomId) || !connectedPlayers.ContainsKey(playerId))
            return false;

        // 简单的主机判断：房间中第一个玩家为主机
        return connectedPlayers[playerId].isHost;
    }

    /// <summary>
    /// 设置连接状态
    /// </summary>
    private void SetConnectionState(ConnectionState newState)
    {
        if (connectionState == newState)
            return;

        ConnectionState oldState = connectionState;
        connectionState = newState;

        Debug.Log($"连接状态改变: {oldState} -> {newState}");
        OnConnectionStateChanged?.Invoke(newState);
    }

    /// <summary>
    /// 更新网络逻辑
    /// </summary>
    private void UpdateNetwork()
    {
        if (connectionState == ConnectionState.Disconnected)
            return;

        float currentTime = Time.time;

        // 发送心跳包
        if (currentTime - lastHeartbeatTime >= heartbeatInterval)
        {
            SendHeartbeat();
            lastHeartbeatTime = currentTime;
        }

        // 同步网络对象
        if (currentTime - lastSyncTime >= 0.1f) // 10Hz同步
        {
            SyncNetworkObjects();
            lastSyncTime = currentTime;
        }
    }

    /// <summary>
    /// 处理消息队列
    /// </summary>
    private void ProcessMessages()
    {
        while (messageQueue.Count > 0)
        {
            NetworkMessage message = messageQueue.Dequeue();

            if (messageHandlers.ContainsKey(message.type))
            {
                messageHandlers[message.type](message);
            }
            else
            {
                Debug.LogWarning($"未处理的消息类型: {message.type}");
            }
        }
    }

    /// <summary>
    /// 发送心跳包
    /// </summary>
    private void SendHeartbeat()
    {
        SendMessage(new NetworkMessage
        {
            type = "Heartbeat",
            senderId = playerId,
            data = new Dictionary<string, object>()
        });
    }

    /// <summary>
    /// 同步网络对象
    /// </summary>
    private void SyncNetworkObjects()
    {
        foreach (NetworkObject netObj in networkObjects.Values)
        {
            if (netObj.gameObject != null)
            {
                Vector3 currentPos = netObj.gameObject.transform.position;
                Quaternion currentRot = netObj.gameObject.transform.rotation;

                // 检查位置变化是否足够大才同步
                if (Vector3.Distance(netObj.position, currentPos) > 0.01f ||
                    Quaternion.Angle(netObj.rotation, currentRot) > 1f)
                {
                    SyncObjectPosition(netObj.objectId, currentPos, currentRot);
                }
            }
        }
    }

    /// <summary>
    /// 模拟连接协程
    /// </summary>
    private System.Collections.IEnumerator SimulateConnection()
    {
        yield return new WaitForSeconds(1f); // 模拟连接延迟

        // 模拟连接成功
        playerId = "Player_" + Random.Range(1000, 9999);
        SetConnectionState(ConnectionState.Connected);

        Debug.Log($"连接成功，玩家ID: {playerId}");
    }

    /// <summary>
    /// 玩家加入消息处理器
    /// </summary>
    private void OnPlayerJoinedMessage(NetworkMessage message)
    {
        string joinedPlayerId = message.data["playerId"].ToString();
        string playerName = message.data["playerName"].ToString();

        PlayerInfo playerInfo = new PlayerInfo
        {
            playerId = joinedPlayerId,
            playerName = playerName,
            isReady = false,
            isHost = message.data.ContainsKey("isHost") && (bool)message.data["isHost"]
        };

        connectedPlayers[joinedPlayerId] = playerInfo;
        OnPlayerJoined?.Invoke(joinedPlayerId);
    }

    /// <summary>
    /// 玩家离开消息处理器
    /// </summary>
    private void OnPlayerLeftMessage(NetworkMessage message)
    {
        string leftPlayerId = message.data["playerId"].ToString();

        if (connectedPlayers.ContainsKey(leftPlayerId))
        {
            connectedPlayers.Remove(leftPlayerId);
            OnPlayerLeft?.Invoke(leftPlayerId);
        }
    }

    /// <summary>
    /// 游戏开始消息处理器
    /// </summary>
    private void OnGameStartMessage(NetworkMessage message)
    {
        SetConnectionState(ConnectionState.InGame);
        OnGameStarted?.Invoke();
    }

    /// <summary>
    /// 对象同步消息处理器
    /// </summary>
    private void OnSyncObjectMessage(NetworkMessage message)
    {
        string objectId = message.data["objectId"].ToString();
        Vector3 position = (Vector3)message.data["position"];
        Vector3 rotationEuler = (Vector3)message.data["rotation"];

        if (networkObjects.ContainsKey(objectId))
        {
            NetworkObject netObj = networkObjects[objectId];
            if (netObj.gameObject != null)
            {
                netObj.gameObject.transform.position = position;
                netObj.gameObject.transform.rotation = Quaternion.Euler(rotationEuler);
                netObj.position = position;
                netObj.rotation = Quaternion.Euler(rotationEuler);
            }
        }
    }

    /// <summary>
    /// 心跳消息处理器
    /// </summary>
    private void OnHeartbeatMessage(NetworkMessage message)
    {
        // 处理心跳响应
        // 在实际实现中，这里会更新玩家的最后活动时间
    }
}

/// <summary>
/// 连接状态枚举
/// </summary>
public enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    InRoom,
    InGame
}

/// <summary>
/// 网络消息结构
/// </summary>
[System.Serializable]
public class NetworkMessage
{
    public string type;
    public string senderId;
    public Dictionary<string, object> data;
    public float timestamp;
}

/// <summary>
/// 玩家信息结构
/// </summary>
[System.Serializable]
public class PlayerInfo
{
    public string playerId;
    public string playerName;
    public bool isReady;
    public bool isHost;
    public int ping;
}

/// <summary>
/// 网络对象结构
/// </summary>
[System.Serializable]
public class NetworkObject
{
    public string objectId;
    public GameObject gameObject;
    public Vector3 position;
    public Quaternion rotation;
    public float lastSyncTime;
}