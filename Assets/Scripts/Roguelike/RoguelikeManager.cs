using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 肉鸽模式管理器
/// 管理随机地图生成、随机事件、随机奖励和肉鸽进度系统
/// </summary>
public class RoguelikeManager : MonoBehaviour
{
    [Header("肉鸽模式配置")]
    public bool enableRoguelike = true;
    public bool enableDebugMode = false;
    public float roguelikeUpdateInterval = 1f; // 肉鸽模式更新间隔（秒）
    
    [Header("地图生成配置")]
    public int mapWidth = 50;
    public int mapHeight = 50;
    public int roomCount = 10;
    public int corridorCount = 15;
    public float difficultyScaling = 1.2f;
    
    [Header("随机事件配置")]
    public float eventTriggerChance = 0.3f;
    public int maxActiveEvents = 3;
    public float eventDuration = 300f; // 5分钟
    
    [Header("奖励配置")]
    public int baseRewardMultiplier = 1;
    public float rewardScalingFactor = 1.1f;
    public int maxRewardLevel = 10;
    
    // 单例模式
    private static RoguelikeManager _instance;
    public static RoguelikeManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<RoguelikeManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("RoguelikeManager");
                    _instance = go.AddComponent<RoguelikeManager>();
                }
            }
            return _instance;
        }
    }
    
    // 肉鸽数据
    private RoguelikeData roguelikeData;
    private List<RoguelikeRoom> rooms = new List<RoguelikeRoom>();
    private List<RoguelikeCorridor> corridors = new List<RoguelikeCorridor>();
    private List<RoguelikeEvent> activeEvents = new List<RoguelikeEvent>();
    private List<RoguelikeReward> availableRewards = new List<RoguelikeReward>();
    
    // 游戏状态
    private int currentFloor = 1;
    private int currentRoom = 0;
    private float currentDifficulty = 1f;
    private bool isInRoguelikeMode = false;
    
    // 肉鸽统计
    private RoguelikeStatistics roguelikeStats = new RoguelikeStatistics();
    
    // 事件系统
    public static System.Action<RoguelikeRoom> OnRoomEntered;
    public static System.Action<RoguelikeRoom> OnRoomCompleted;
    public static System.Action<RoguelikeEvent> OnRoguelikeEventTriggered;
    public static System.Action<RoguelikeReward> OnRewardEarned;
    public static System.Action<int> OnFloorCompleted;
    public static System.Action OnRoguelikeRunCompleted;
    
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
    }
    
    void Start()
    {
        InitializeRoguelikeSystem();
    }
    
    void Update()
    {
        if (enableRoguelike && isInRoguelikeMode)
        {
            UpdateRoguelikeMode();
            UpdateActiveEvents();
        }
    }
    
    /// <summary>
    /// 初始化肉鸽系统
    /// </summary>
    void InitializeRoguelikeSystem()
    {
        roguelikeData = new RoguelikeData
        {
            totalRuns = 0,
            totalFloors = 0,
            totalRooms = 0,
            totalEvents = 0,
            totalRewards = 0,
            bestRun = 0,
            currentRun = 0
        };
        
        InitializeRewardPool();
        
        if (enableDebugMode)
        {
            Debug.Log("肉鸽系统初始化完成");
        }
    }
    
    /// <summary>
    /// 初始化奖励池
    /// </summary>
    void InitializeRewardPool()
    {
        availableRewards.Clear();
        
        // 添加基础奖励
        AddReward(new RoguelikeReward
        {
            rewardID = "gold_bonus",
            name = "金币奖励",
            description = "获得额外金币",
            rewardType = RewardType.Gold,
            value = 100,
            rarity = RewardRarity.Common
        });
        
        AddReward(new RoguelikeReward
        {
            rewardID = "tech_bonus",
            name = "科技点奖励",
            description = "获得额外科技点",
            rewardType = RewardType.TechPoints,
            value = 50,
            rarity = RewardRarity.Common
        });
        
        AddReward(new RoguelikeReward
        {
            rewardID = "damage_boost",
            name = "伤害提升",
            description = "所有单位伤害+20%",
            rewardType = RewardType.StatBoost,
            value = 20,
            rarity = RewardRarity.Uncommon
        });
        
        AddReward(new RoguelikeReward
        {
            rewardID = "speed_boost",
            name = "速度提升",
            description = "所有单位速度+15%",
            rewardType = RewardType.StatBoost,
            value = 15,
            rarity = RewardRarity.Uncommon
        });
        
        AddReward(new RoguelikeReward
        {
            rewardID = "health_boost",
            name = "生命提升",
            description = "所有单位生命+25%",
            rewardType = RewardType.StatBoost,
            value = 25,
            rarity = RewardRarity.Rare
        });
        
        AddReward(new RoguelikeReward
        {
            rewardID = "legendary_weapon",
            name = "传奇武器",
            description = "获得传奇武器",
            rewardType = RewardType.Special,
            value = 1,
            rarity = RewardRarity.Legendary
        });
        
        if (enableDebugMode)
        {
            Debug.Log($"奖励池初始化完成，共 {availableRewards.Count} 个奖励");
        }
    }
    
    /// <summary>
    /// 添加奖励
    /// </summary>
    void AddReward(RoguelikeReward reward)
    {
        availableRewards.Add(reward);
    }
    
    /// <summary>
    /// 开始肉鸽模式
    /// </summary>
    public void StartRoguelikeRun()
    {
        if (isInRoguelikeMode) return;
        
        isInRoguelikeMode = true;
        currentFloor = 1;
        currentRoom = 0;
        currentDifficulty = 1f;
        
        roguelikeData.currentRun++;
        roguelikeData.totalRuns++;
        
        GenerateRoguelikeMap();
        
        if (enableDebugMode)
        {
            Debug.Log($"开始肉鸽模式运行 #{roguelikeData.currentRun}");
        }
    }
    
    /// <summary>
    /// 生成肉鸽地图
    /// </summary>
    void GenerateRoguelikeMap()
    {
        rooms.Clear();
        corridors.Clear();
        
        // 生成房间
        GenerateRooms();
        
        // 生成走廊
        GenerateCorridors();
        
        // 设置房间连接
        ConnectRooms();
        
        // 生成房间内容
        GenerateRoomContent();
        
        if (enableDebugMode)
        {
            Debug.Log($"生成肉鸽地图: {rooms.Count} 个房间, {corridors.Count} 个走廊");
        }
    }
    
    /// <summary>
    /// 生成房间
    /// </summary>
    void GenerateRooms()
    {
        for (int i = 0; i < roomCount; i++)
        {
            RoguelikeRoom room = GenerateRoom(i);
            rooms.Add(room);
        }
        
        // 确保起始房间和结束房间
        if (rooms.Count > 0)
        {
            rooms[0].roomType = RoomType.Start;
            rooms[rooms.Count - 1].roomType = RoomType.Boss;
        }
    }
    
    /// <summary>
    /// 生成单个房间
    /// </summary>
    RoguelikeRoom GenerateRoom(int index)
    {
        RoguelikeRoom room = new RoguelikeRoom
        {
            roomID = $"room_{index}",
            roomType = GetRandomRoomType(),
            position = GetRandomRoomPosition(),
            size = GetRandomRoomSize(),
            difficulty = currentDifficulty,
            isCompleted = false,
            isAccessible = index == 0,
            enemies = GenerateRoomEnemies(),
            rewards = GenerateRoomRewards(),
            events = new List<RoguelikeEvent>()
        };
        
        return room;
    }
    
    /// <summary>
    /// 生成走廊
    /// </summary>
    void GenerateCorridors()
    {
        for (int i = 0; i < corridorCount; i++)
        {
            RoguelikeCorridor corridor = GenerateCorridor(i);
            corridors.Add(corridor);
        }
    }
    
    /// <summary>
    /// 生成单个走廊
    /// </summary>
    RoguelikeCorridor GenerateCorridor(int index)
    {
        RoguelikeCorridor corridor = new RoguelikeCorridor
        {
            corridorID = $"corridor_{index}",
            startRoom = GetRandomRoom(),
            endRoom = GetRandomRoom(),
            length = Random.Range(5, 15),
            difficulty = currentDifficulty * 0.8f,
            isCompleted = false,
            enemies = GenerateCorridorEnemies(),
            rewards = GenerateCorridorRewards()
        };
        
        return corridor;
    }
    
    /// <summary>
    /// 连接房间
    /// </summary>
    void ConnectRooms()
    {
        // 确保所有房间都连接
        for (int i = 0; i < rooms.Count - 1; i++)
        {
            rooms[i].connectedRooms.Add(rooms[i + 1].roomID);
            rooms[i + 1].connectedRooms.Add(rooms[i].roomID);
        }
    }
    
    /// <summary>
    /// 生成房间内容
    /// </summary>
    void GenerateRoomContent()
    {
        foreach (var room in rooms)
        {
            // 生成敌人
            room.enemies = GenerateRoomEnemies();
            
            // 生成奖励
            room.rewards = GenerateRoomRewards();
            
            // 生成事件
            if (Random.value < eventTriggerChance)
            {
                RoguelikeEvent roomEvent = GenerateRandomEvent();
                room.events.Add(roomEvent);
            }
        }
    }
    
    /// <summary>
    /// 进入房间
    /// </summary>
    public void EnterRoom(string roomID)
    {
        RoguelikeRoom room = GetRoomByID(roomID);
        if (room == null || !room.isAccessible) return;
        
        currentRoom = rooms.IndexOf(room);
        
        if (enableDebugMode)
        {
            Debug.Log($"进入房间: {room.roomType} - {room.roomID}");
        }
        
        OnRoomEntered?.Invoke(room);
        
        // 触发房间事件
        TriggerRoomEvents(room);
    }
    
    /// <summary>
    /// 完成房间
    /// </summary>
    public void CompleteRoom(string roomID)
    {
        RoguelikeRoom room = GetRoomByID(roomID);
        if (room == null) return;
        
        room.isCompleted = true;
        roguelikeData.totalRooms++;
        
        // 发放奖励
        GiveRoomRewards(room);
        
        // 解锁连接的房间
        UnlockConnectedRooms(room);
        
        if (enableDebugMode)
        {
            Debug.Log($"完成房间: {room.roomType} - {room.roomID}");
        }
        
        OnRoomCompleted?.Invoke(room);
        
        // 检查是否完成楼层
        CheckFloorCompletion();
    }
    
    /// <summary>
    /// 触发房间事件
    /// </summary>
    void TriggerRoomEvents(RoguelikeRoom room)
    {
        foreach (var roomEvent in room.events)
        {
            if (!roomEvent.isTriggered)
            {
                roomEvent.isTriggered = true;
                activeEvents.Add(roomEvent);
                
                if (enableDebugMode)
                {
                    Debug.Log($"触发房间事件: {roomEvent.eventName}");
                }
                
                OnRoguelikeEventTriggered?.Invoke(roomEvent);
            }
        }
    }
    
    /// <summary>
    /// 发放房间奖励
    /// </summary>
    void GiveRoomRewards(RoguelikeRoom room)
    {
        foreach (var reward in room.rewards)
        {
            GiveReward(reward);
        }
    }
    
    /// <summary>
    /// 解锁连接的房间
    /// </summary>
    void UnlockConnectedRooms(RoguelikeRoom room)
    {
        foreach (string connectedRoomID in room.connectedRooms)
        {
            RoguelikeRoom connectedRoom = GetRoomByID(connectedRoomID);
            if (connectedRoom != null)
            {
                connectedRoom.isAccessible = true;
            }
        }
    }
    
    /// <summary>
    /// 检查楼层完成
    /// </summary>
    void CheckFloorCompletion()
    {
        bool allRoomsCompleted = rooms.All(r => r.isCompleted);
        
        if (allRoomsCompleted)
        {
            CompleteFloor();
        }
    }
    
    /// <summary>
    /// 完成楼层
    /// </summary>
    void CompleteFloor()
    {
        roguelikeData.totalFloors++;
        
        if (enableDebugMode)
        {
            Debug.Log($"完成楼层 {currentFloor}");
        }
        
        OnFloorCompleted?.Invoke(currentFloor);
        
        // 进入下一层或结束
        if (currentFloor < 10) // 假设最多10层
        {
            currentFloor++;
            currentDifficulty *= difficultyScaling;
            GenerateRoguelikeMap();
        }
        else
        {
            CompleteRoguelikeRun();
        }
    }
    
    /// <summary>
    /// 完成肉鸽运行
    /// </summary>
    void CompleteRoguelikeRun()
    {
        isInRoguelikeMode = false;
        
        if (currentFloor > roguelikeData.bestRun)
        {
            roguelikeData.bestRun = currentFloor;
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"完成肉鸽运行，到达楼层 {currentFloor}");
        }
        
        OnRoguelikeRunCompleted?.Invoke();
    }
    
    /// <summary>
    /// 生成随机事件
    /// </summary>
    RoguelikeEvent GenerateRandomEvent()
    {
        RoguelikeEvent roguelikeEvent = new RoguelikeEvent
        {
            eventID = $"event_{System.DateTime.Now.Ticks}",
            eventName = GetRandomEventName(),
            eventType = GetRandomEventType(),
            description = GetRandomEventDescription(),
            effects = GenerateEventEffects(),
            rewards = GenerateEventRewards(),
            duration = eventDuration,
            isTriggered = false,
            isCompleted = false
        };
        
        return roguelikeEvent;
    }
    
    /// <summary>
    /// 更新肉鸽模式
    /// </summary>
    void UpdateRoguelikeMode()
    {
        // 更新难度
        UpdateDifficulty();
        
        // 更新统计
        UpdateRoguelikeStatistics();
    }
    
    /// <summary>
    /// 更新活跃事件
    /// </summary>
    void UpdateActiveEvents()
    {
        var completedEvents = new List<RoguelikeEvent>();
        
        foreach (var roguelikeEvent in activeEvents)
        {
            roguelikeEvent.Update();
            
            if (roguelikeEvent.IsCompleted())
            {
                completedEvents.Add(roguelikeEvent);
            }
        }
        
        // 处理完成的事件
        foreach (var completedEvent in completedEvents)
        {
            activeEvents.Remove(completedEvent);
            roguelikeData.totalEvents++;
            
            if (enableDebugMode)
            {
                Debug.Log($"完成肉鸽事件: {completedEvent.eventName}");
            }
        }
    }
    
    /// <summary>
    /// 更新难度
    /// </summary>
    void UpdateDifficulty()
    {
        // 根据当前楼层和房间调整难度
        currentDifficulty = 1f + (currentFloor - 1) * 0.2f + (currentRoom * 0.1f);
    }
    
    /// <summary>
    /// 更新肉鸽统计
    /// </summary>
    void UpdateRoguelikeStatistics()
    {
        roguelikeStats.currentFloor = currentFloor;
        roguelikeStats.currentRoom = currentRoom;
        roguelikeStats.currentDifficulty = currentDifficulty;
        roguelikeStats.activeEvents = activeEvents.Count;
        roguelikeStats.completedRooms = rooms.Count(r => r.isCompleted);
        roguelikeStats.totalRooms = rooms.Count;
    }
    
    /// <summary>
    /// 发放奖励
    /// </summary>
    void GiveReward(RoguelikeReward reward)
    {
        roguelikeData.totalRewards++;
        
        // 应用奖励效果
        ApplyRewardEffect(reward);
        
        if (enableDebugMode)
        {
            Debug.Log($"获得奖励: {reward.name} - {reward.description}");
        }
        
        OnRewardEarned?.Invoke(reward);
    }
    
    /// <summary>
    /// 应用奖励效果
    /// </summary>
    void ApplyRewardEffect(RoguelikeReward reward)
    {
        switch (reward.rewardType)
        {
            case RewardType.Gold:
                if (DualResourceSystem.Instance != null)
                {
                    DualResourceSystem.Instance.AddGold((int)reward.value, $"肉鸽奖励: {reward.name}");
                }
                break;
                
            case RewardType.TechPoints:
                if (DualResourceSystem.Instance != null)
                {
                    DualResourceSystem.Instance.AddTechPoints((int)reward.value, $"肉鸽奖励: {reward.name}");
                }
                break;
                
            case RewardType.StatBoost:
                // 这里需要根据实际的单位系统应用属性提升
                break;
                
            case RewardType.Special:
                // 这里需要根据实际的特殊物品系统处理
                break;
        }
    }
    
    // 获取方法
    public RoguelikeRoom GetRoomByID(string roomID)
    {
        return rooms.FirstOrDefault(r => r.roomID == roomID);
    }
    
    public List<RoguelikeRoom> GetAccessibleRooms()
    {
        return rooms.Where(r => r.isAccessible && !r.isCompleted).ToList();
    }
    
    public List<RoguelikeEvent> GetActiveEvents()
    {
        return new List<RoguelikeEvent>(activeEvents);
    }
    
    public RoguelikeStatistics GetRoguelikeStatistics()
    {
        return roguelikeStats;
    }
    
    public RoguelikeData GetRoguelikeData()
    {
        return roguelikeData;
    }
    
    public bool IsInRoguelikeMode()
    {
        return isInRoguelikeMode;
    }
    
    // 辅助方法
    RoomType GetRandomRoomType()
    {
        RoomType[] types = { RoomType.Normal, RoomType.Elite, RoomType.Treasure, RoomType.Event, RoomType.Shop };
        return types[Random.Range(0, types.Length)];
    }
    
    Vector2 GetRandomRoomPosition()
    {
        return new Vector2(Random.Range(0, mapWidth), Random.Range(0, mapHeight));
    }
    
    Vector2 GetRandomRoomSize()
    {
        return new Vector2(Random.Range(3, 8), Random.Range(3, 8));
    }
    
    RoguelikeRoom GetRandomRoom()
    {
        if (rooms.Count > 0)
        {
            return rooms[Random.Range(0, rooms.Count)];
        }
        return null;
    }
    
    EventType GetRandomEventType()
    {
        EventType[] types = { EventType.Buff, EventType.Debuff, EventType.Reward, EventType.Challenge, EventType.Special };
        return types[Random.Range(0, types.Length)];
    }
    
    string GetRandomEventName()
    {
        string[] names = { "神秘力量", "古老诅咒", "幸运降临", "挑战试炼", "特殊事件" };
        return names[Random.Range(0, names.Length)];
    }
    
    string GetRandomEventDescription()
    {
        string[] descriptions = { "你感受到了一股神秘的力量", "古老的诅咒笼罩着你", "幸运女神对你微笑", "挑战在等待着你", "特殊的事件发生了" };
        return descriptions[Random.Range(0, descriptions.Length)];
    }
    
    // 生成方法
    List<GameObject> GenerateRoomEnemies()
    {
        // 这里需要根据实际的敌人系统生成敌人
        return new List<GameObject>();
    }
    
    List<RoguelikeReward> GenerateRoomRewards()
    {
        List<RoguelikeReward> rewards = new List<RoguelikeReward>();
        
        // 根据房间类型生成奖励
        if (Random.value < 0.7f) // 70%概率获得奖励
        {
            RoguelikeReward reward = GetRandomReward();
            if (reward != null)
            {
                rewards.Add(reward);
            }
        }
        
        return rewards;
    }
    
    List<GameObject> GenerateCorridorEnemies()
    {
        // 这里需要根据实际的敌人系统生成敌人
        return new List<GameObject>();
    }
    
    List<RoguelikeReward> GenerateCorridorRewards()
    {
        List<RoguelikeReward> rewards = new List<RoguelikeReward>();
        
        // 走廊有较低概率获得奖励
        if (Random.value < 0.3f) // 30%概率获得奖励
        {
            RoguelikeReward reward = GetRandomReward();
            if (reward != null)
            {
                rewards.Add(reward);
            }
        }
        
        return rewards;
    }
    
    RoguelikeReward GetRandomReward()
    {
        if (availableRewards.Count > 0)
        {
            return availableRewards[Random.Range(0, availableRewards.Count)];
        }
        return null;
    }
    
    EventEffects GenerateEventEffects()
    {
        return new EventEffects
        {
            damageModifier = Random.Range(0.8f, 1.2f),
            speedModifier = Random.Range(0.9f, 1.1f),
            healthModifier = Random.Range(0.8f, 1.2f)
        };
    }
    
    EventRewards GenerateEventRewards()
    {
        return new EventRewards
        {
            gold = Random.Range(50, 200),
            techPoints = Random.Range(25, 100),
            experience = Random.Range(10, 50)
        };
    }
    
    /// <summary>
    /// 重置肉鸽模式
    /// </summary>
    public void ResetRoguelikeMode()
    {
        isInRoguelikeMode = false;
        currentFloor = 1;
        currentRoom = 0;
        currentDifficulty = 1f;
        
        rooms.Clear();
        corridors.Clear();
        activeEvents.Clear();
        
        if (enableDebugMode)
        {
            Debug.Log("肉鸽模式重置");
        }
    }
}

/// <summary>
/// 房间类型
/// </summary>
public enum RoomType
{
    Start,
    Normal,
    Elite,
    Boss,
    Treasure,
    Event,
    Shop
}

/// <summary>
/// 奖励类型
/// </summary>
public enum RewardType
{
    Gold,
    TechPoints,
    StatBoost,
    Special
}

/// <summary>
/// 奖励稀有度
/// </summary>
public enum RewardRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}

/// <summary>
/// 事件类型
/// </summary>
public enum EventType
{
    Buff,
    Debuff,
    Reward,
    Challenge,
    Special
}

/// <summary>
/// 肉鸽数据
/// </summary>
[System.Serializable]
public class RoguelikeData
{
    public int totalRuns;
    public int totalFloors;
    public int totalRooms;
    public int totalEvents;
    public int totalRewards;
    public int bestRun;
    public int currentRun;
}

/// <summary>
/// 肉鸽房间
/// </summary>
[System.Serializable]
public class RoguelikeRoom
{
    public string roomID;
    public RoomType roomType;
    public Vector2 position;
    public Vector2 size;
    public float difficulty;
    public bool isCompleted;
    public bool isAccessible;
    public List<GameObject> enemies;
    public List<RoguelikeReward> rewards;
    public List<RoguelikeEvent> events;
    public List<string> connectedRooms;
}

/// <summary>
/// 肉鸽走廊
/// </summary>
[System.Serializable]
public class RoguelikeCorridor
{
    public string corridorID;
    public RoguelikeRoom startRoom;
    public RoguelikeRoom endRoom;
    public int length;
    public float difficulty;
    public bool isCompleted;
    public List<GameObject> enemies;
    public List<RoguelikeReward> rewards;
}

/// <summary>
/// 肉鸽事件
/// </summary>
[System.Serializable]
public class RoguelikeEvent
{
    public string eventID;
    public string eventName;
    public EventType eventType;
    public string description;
    public EventEffects effects;
    public EventRewards rewards;
    public float duration;
    public bool isTriggered;
    public bool isCompleted;
    public float startTime;
    
    public void Update()
    {
        if (isTriggered && !isCompleted)
        {
            if (Time.time - startTime >= duration)
            {
                isCompleted = true;
            }
        }
    }
    
    public bool IsCompleted()
    {
        return isCompleted;
    }
}

/// <summary>
/// 肉鸽奖励
/// </summary>
[System.Serializable]
public class RoguelikeReward
{
    public string rewardID;
    public string name;
    public string description;
    public RewardType rewardType;
    public float value;
    public RewardRarity rarity;
}

/// <summary>
/// 事件效果
/// </summary>
[System.Serializable]
public class EventEffects
{
    public float damageModifier;
    public float speedModifier;
    public float healthModifier;
}

/// <summary>
/// 事件奖励
/// </summary>
[System.Serializable]
public class EventRewards
{
    public int gold;
    public int techPoints;
    public int experience;
}

/// <summary>
/// 肉鸽统计
/// </summary>
[System.Serializable]
public class RoguelikeStatistics
{
    public int currentFloor;
    public int currentRoom;
    public float currentDifficulty;
    public int activeEvents;
    public int completedRooms;
    public int totalRooms;
}
