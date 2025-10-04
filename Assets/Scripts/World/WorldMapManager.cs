using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 世界地图管理器
/// 管理大世界的生成、探索、事件和进度
/// </summary>
public class WorldMapManager : MonoBehaviour
{
    [Header("世界地图配置")]
    public bool enableWorldMap = true;
    public bool enableDebugMode = false;
    public float worldUpdateInterval = 1f; // 世界更新间隔（秒）
    
    [Header("地图生成配置")]
    public int worldSize = 100;
    public int regionCount = 20;
    public int poiCount = 50;
    public float explorationRadius = 10f;
    
    [Header("世界事件配置")]
    public float eventCheckInterval = 30f;
    public float eventTriggerChance = 0.1f;
    public int maxActiveEvents = 5;
    
    // 单例模式
    private static WorldMapManager _instance;
    public static WorldMapManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<WorldMapManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("WorldMapManager");
                    _instance = go.AddComponent<WorldMapManager>();
                }
            }
            return _instance;
        }
    }
    
    // 世界数据
    private WorldData worldData;
    private List<Region> regions = new List<Region>();
    private List<POI> pointsOfInterest = new List<POI>();
    private List<WorldEvent> activeEvents = new List<WorldEvent>();
    private Dictionary<Vector2Int, Region> regionMap = new Dictionary<Vector2Int, Region>();
    
    // 探索数据
    private HashSet<Vector2Int> exploredTiles = new HashSet<Vector2Int>();
    private Vector2Int playerPosition = Vector2Int.zero;
    
    // 世界统计
    private WorldStatistics worldStats = new WorldStatistics();
    
    // 事件系统
    public static System.Action<Region> OnRegionDiscovered;
    public static System.Action<POI> OnPOIDiscovered;
    public static System.Action<WorldEvent> OnWorldEventTriggered;
    public static System.Action<WorldEvent> OnWorldEventCompleted;
    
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
        InitializeWorldMap();
        StartWorldEvents();
    }
    
    void Update()
    {
        if (enableWorldMap)
        {
            UpdateWorldMap();
            UpdateWorldEvents();
        }
    }
    
    /// <summary>
    /// 初始化世界地图
    /// </summary>
    void InitializeWorldMap()
    {
        // 创建世界数据
        worldData = new WorldData
        {
            worldSize = worldSize,
            regionCount = regionCount,
            poiCount = poiCount,
            generationTime = System.DateTime.Now
        };
        
        // 生成区域
        GenerateRegions();
        
        // 生成兴趣点
        GeneratePOIs();
        
        // 初始化探索状态
        InitializeExploration();
        
        if (enableDebugMode)
        {
            Debug.Log($"世界地图初始化完成: {regions.Count} 个区域, {pointsOfInterest.Count} 个兴趣点");
        }
    }
    
    /// <summary>
    /// 生成区域
    /// </summary>
    void GenerateRegions()
    {
        regions.Clear();
        regionMap.Clear();
        
        for (int i = 0; i < regionCount; i++)
        {
            Region region = GenerateRegion(i);
            regions.Add(region);
            
            // 添加到区域映射
            regionMap[region.coordinates] = region;
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"生成了 {regions.Count} 个区域");
        }
    }
    
    /// <summary>
    /// 生成单个区域
    /// </summary>
    Region GenerateRegion(int index)
    {
        Region region = new Region
        {
            regionID = $"region_{index}",
            name = GetRandomRegionName(),
            coordinates = GetRandomCoordinates(),
            terrainType = GetRandomTerrainType(),
            dangerLevel = Random.Range(1, 6),
            isExplored = false,
            isAccessible = index == 0, // 第一个区域默认可访问
            resources = GenerateRegionResources(),
            poiList = new List<string>()
        };
        
        return region;
    }
    
    /// <summary>
    /// 生成兴趣点
    /// </summary>
    void GeneratePOIs()
    {
        pointsOfInterest.Clear();
        
        for (int i = 0; i < poiCount; i++)
        {
            POI poi = GeneratePOI(i);
            pointsOfInterest.Add(poi);
            
            // 将POI添加到对应区域
            Region region = GetRegionAtCoordinates(poi.coordinates);
            if (region != null)
            {
                region.poiList.Add(poi.poiID);
            }
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"生成了 {pointsOfInterest.Count} 个兴趣点");
        }
    }
    
    /// <summary>
    /// 生成单个兴趣点
    /// </summary>
    POI GeneratePOI(int index)
    {
        POI poi = new POI
        {
            poiID = $"poi_{index}",
            name = GetRandomPOIName(),
            coordinates = GetRandomCoordinates(),
            poiType = GetRandomPOIType(),
            level = Random.Range(1, 6),
            isDiscovered = false,
            isAccessible = false,
            rewards = GeneratePOIRewards(),
            requirements = GeneratePOIRequirements(),
            respawnTime = Random.Range(1800, 7200) // 30分钟到2小时
        };
        
        return poi;
    }
    
    /// <summary>
    /// 初始化探索状态
    /// </summary>
    void InitializeExploration()
    {
        exploredTiles.Clear();
        playerPosition = Vector2Int.zero;
        
        // 探索起始区域
        ExploreRegion(Vector2Int.zero);
        
        if (enableDebugMode)
        {
            Debug.Log("探索状态初始化完成");
        }
    }
    
    /// <summary>
    /// 更新世界地图
    /// </summary>
    void UpdateWorldMap()
    {
        // 检查玩家周围的探索
        CheckExploration();
        
        // 更新世界统计
        UpdateWorldStatistics();
    }
    
    /// <summary>
    /// 更新世界事件
    /// </summary>
    void UpdateWorldEvents()
    {
        // 检查新事件触发
        CheckEventTriggers();
        
        // 更新活跃事件
        UpdateActiveEvents();
    }
    
    /// <summary>
    /// 检查探索
    /// </summary>
    void CheckExploration()
    {
        // 检查玩家周围的可探索区域
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                Vector2Int checkPos = playerPosition + new Vector2Int(x, y);
                
                if (!exploredTiles.Contains(checkPos))
                {
                    Region region = GetRegionAtCoordinates(checkPos);
                    if (region != null && region.isAccessible)
                    {
                        ExploreRegion(checkPos);
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// 探索区域
    /// </summary>
    void ExploreRegion(Vector2Int coordinates)
    {
        exploredTiles.Add(coordinates);
        
        Region region = GetRegionAtCoordinates(coordinates);
        if (region != null && !region.isExplored)
        {
            region.isExplored = true;
            
            if (enableDebugMode)
            {
                Debug.Log($"发现区域: {region.name} 在 {coordinates}");
            }
            
            OnRegionDiscovered?.Invoke(region);
            
            // 检查区域内的POI
            CheckPOIDiscovery(region);
        }
    }
    
    /// <summary>
    /// 检查POI发现
    /// </summary>
    void CheckPOIDiscovery(Region region)
    {
        foreach (string poiID in region.poiList)
        {
            POI poi = GetPOIByID(poiID);
            if (poi != null && !poi.isDiscovered)
            {
                poi.isDiscovered = true;
                poi.isAccessible = true;
                
                if (enableDebugMode)
                {
                    Debug.Log($"发现兴趣点: {poi.name} 在 {poi.coordinates}");
                }
                
                OnPOIDiscovered?.Invoke(poi);
            }
        }
    }
    
    /// <summary>
    /// 检查事件触发
    /// </summary>
    void CheckEventTriggers()
    {
        if (Random.value < eventTriggerChance && activeEvents.Count < maxActiveEvents)
        {
            WorldEvent worldEvent = GenerateRandomEvent();
            if (worldEvent != null)
            {
                activeEvents.Add(worldEvent);
                
                if (enableDebugMode)
                {
                    Debug.Log($"触发世界事件: {worldEvent.eventName} 在 {worldEvent.regionID}");
                }
                
                OnWorldEventTriggered?.Invoke(worldEvent);
            }
        }
    }
    
    /// <summary>
    /// 更新活跃事件
    /// </summary>
    void UpdateActiveEvents()
    {
        var completedEvents = new List<WorldEvent>();
        
        foreach (var worldEvent in activeEvents)
        {
            worldEvent.Update();
            
            if (worldEvent.IsCompleted())
            {
                completedEvents.Add(worldEvent);
            }
        }
        
        // 处理完成的事件
        foreach (var completedEvent in completedEvents)
        {
            activeEvents.Remove(completedEvent);
            
            if (enableDebugMode)
            {
                Debug.Log($"完成世界事件: {completedEvent.eventName}");
            }
            
            OnWorldEventCompleted?.Invoke(completedEvent);
        }
    }
    
    /// <summary>
    /// 生成随机事件
    /// </summary>
    WorldEvent GenerateRandomEvent()
    {
        WorldEvent worldEvent = new WorldEvent
        {
            eventID = $"event_{System.DateTime.Now.Ticks}",
            eventName = GetRandomEventName(),
            eventType = GetRandomEventType(),
            regionID = GetRandomRegionID(),
            startTime = System.DateTime.Now,
            duration = System.TimeSpan.FromMinutes(Random.Range(10, 60)),
            effects = GenerateEventEffects(),
            requirements = GenerateEventRequirements(),
            rewards = GenerateEventRewards()
        };
        
        return worldEvent;
    }
    
    /// <summary>
    /// 移动玩家
    /// </summary>
    public void MovePlayer(Vector2Int newPosition)
    {
        Vector2Int oldPosition = playerPosition;
        playerPosition = newPosition;
        
        // 检查新位置的可访问性
        Region region = GetRegionAtCoordinates(newPosition);
        if (region != null && region.isAccessible)
        {
            ExploreRegion(newPosition);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"玩家移动: {oldPosition} -> {newPosition}");
        }
    }
    
    /// <summary>
    /// 获取区域
    /// </summary>
    public Region GetRegionAtCoordinates(Vector2Int coordinates)
    {
        if (regionMap.ContainsKey(coordinates))
        {
            return regionMap[coordinates];
        }
        return null;
    }
    
    /// <summary>
    /// 获取兴趣点
    /// </summary>
    public POI GetPOIByID(string poiID)
    {
        return pointsOfInterest.FirstOrDefault(poi => poi.poiID == poiID);
    }
    
    /// <summary>
    /// 获取世界事件
    /// </summary>
    public WorldEvent GetEventByID(string eventID)
    {
        return activeEvents.FirstOrDefault(e => e.eventID == eventID);
    }
    
    /// <summary>
    /// 获取玩家周围的可访问区域
    /// </summary>
    public List<Region> GetAccessibleRegions()
    {
        List<Region> accessibleRegions = new List<Region>();
        
        foreach (var region in regions)
        {
            if (region.isAccessible)
            {
                accessibleRegions.Add(region);
            }
        }
        
        return accessibleRegions;
    }
    
    /// <summary>
    /// 获取已探索的区域
    /// </summary>
    public List<Region> GetExploredRegions()
    {
        return regions.Where(r => r.isExplored).ToList();
    }
    
    /// <summary>
    /// 获取已发现的兴趣点
    /// </summary>
    public List<POI> GetDiscoveredPOIs()
    {
        return pointsOfInterest.Where(poi => poi.isDiscovered).ToList();
    }
    
    /// <summary>
    /// 获取活跃的世界事件
    /// </summary>
    public List<WorldEvent> GetActiveEvents()
    {
        return new List<WorldEvent>(activeEvents);
    }
    
    /// <summary>
    /// 更新世界统计
    /// </summary>
    void UpdateWorldStatistics()
    {
        worldStats.totalRegions = regions.Count;
        worldStats.exploredRegions = regions.Count(r => r.isExplored);
        worldStats.totalPOIs = pointsOfInterest.Count;
        worldStats.discoveredPOIs = pointsOfInterest.Count(p => p.isDiscovered);
        worldStats.activeEvents = activeEvents.Count;
        worldStats.explorationProgress = (float)exploredTiles.Count / (worldSize * worldSize);
    }
    
    /// <summary>
    /// 获取世界统计
    /// </summary>
    public WorldStatistics GetWorldStatistics()
    {
        return worldStats;
    }
    
    // 辅助方法
    Vector2Int GetRandomCoordinates()
    {
        return new Vector2Int(Random.Range(-worldSize/2, worldSize/2), Random.Range(-worldSize/2, worldSize/2));
    }
    
    string GetRandomRegionName()
    {
        string[] names = { "北方荒原", "南方森林", "东方山脉", "西方平原", "中央高地", "迷雾沼泽", "烈焰沙漠", "冰封雪原" };
        return names[Random.Range(0, names.Length)];
    }
    
    TerrainType GetRandomTerrainType()
    {
        TerrainType[] types = { TerrainType.Plain, TerrainType.Forest, TerrainType.Mountain, TerrainType.Desert, TerrainType.Swamp };
        return types[Random.Range(0, types.Length)];
    }
    
    POIType GetRandomPOIType()
    {
        POIType[] types = { POIType.Resource, POIType.Enemy, POIType.Neutral, POIType.Special, POIType.Quest };
        return types[Random.Range(0, types.Length)];
    }
    
    string GetRandomPOIName()
    {
        string[] names = { "神秘洞穴", "古老废墟", "资源矿点", "敌人据点", "中立营地", "特殊建筑", "任务地点" };
        return names[Random.Range(0, names.Length)];
    }
    
    EventType GetRandomEventType()
    {
        EventType[] types = { EventType.Weather, EventType.Enemy, EventType.Resource, EventType.Quest, EventType.Special };
        return types[Random.Range(0, types.Length)];
    }
    
    string GetRandomEventName()
    {
        string[] names = { "暴风雨", "敌人入侵", "资源发现", "神秘任务", "特殊事件" };
        return names[Random.Range(0, names.Length)];
    }
    
    string GetRandomRegionID()
    {
        if (regions.Count > 0)
        {
            return regions[Random.Range(0, regions.Count)].regionID;
        }
        return "";
    }
    
    // 生成方法
    RegionResources GenerateRegionResources()
    {
        return new RegionResources
        {
            gold = Random.Range(100, 1000),
            techPoints = Random.Range(50, 500),
            materials = Random.Range(10, 100)
        };
    }
    
    POIRewards GeneratePOIRewards()
    {
        return new POIRewards
        {
            gold = Random.Range(50, 500),
            techPoints = Random.Range(25, 250),
            experience = Random.Range(10, 100)
        };
    }
    
    POIRequirements GeneratePOIRequirements()
    {
        return new POIRequirements
        {
            minLevel = Random.Range(1, 5),
            requiredItems = new List<string>(),
            requiredQuests = new List<string>()
        };
    }
    
    EventEffects GenerateEventEffects()
    {
        return new EventEffects
        {
            movementModifier = Random.Range(0.5f, 1.5f),
            resourceModifier = Random.Range(0.8f, 1.2f),
            combatModifier = Random.Range(0.9f, 1.1f)
        };
    }
    
    EventRequirements GenerateEventRequirements()
    {
        return new EventRequirements
        {
            minLevel = Random.Range(1, 10),
            requiredRegions = new List<string>(),
            requiredItems = new List<string>()
        };
    }
    
    EventRewards GenerateEventRewards()
    {
        return new EventRewards
        {
            gold = Random.Range(100, 1000),
            techPoints = Random.Range(50, 500),
            experience = Random.Range(20, 200),
            items = new List<string>()
        };
    }
    
    /// <summary>
    /// 开始世界事件
    /// </summary>
    void StartWorldEvents()
    {
        InvokeRepeating(nameof(CheckEventTriggers), eventCheckInterval, eventCheckInterval);
    }
    
    /// <summary>
    /// 重置世界地图
    /// </summary>
    public void ResetWorldMap()
    {
        regions.Clear();
        pointsOfInterest.Clear();
        activeEvents.Clear();
        exploredTiles.Clear();
        regionMap.Clear();
        
        InitializeWorldMap();
        
        if (enableDebugMode)
        {
            Debug.Log("世界地图重置");
        }
    }
}

/// <summary>
/// 地形类型
/// </summary>
public enum TerrainType
{
    Plain,
    Forest,
    Mountain,
    Desert,
    Swamp,
    Water
}

/// <summary>
/// 兴趣点类型
/// </summary>
public enum POIType
{
    Resource,
    Enemy,
    Neutral,
    Special,
    Quest
}

/// <summary>
/// 事件类型
/// </summary>
public enum EventType
{
    Weather,
    Enemy,
    Resource,
    Quest,
    Special
}

/// <summary>
/// 世界数据
/// </summary>
[System.Serializable]
public class WorldData
{
    public int worldSize;
    public int regionCount;
    public int poiCount;
    public System.DateTime generationTime;
}

/// <summary>
/// 区域
/// </summary>
[System.Serializable]
public class Region
{
    public string regionID;
    public string name;
    public Vector2Int coordinates;
    public TerrainType terrainType;
    public int dangerLevel;
    public bool isExplored;
    public bool isAccessible;
    public RegionResources resources;
    public List<string> poiList;
}

/// <summary>
/// 兴趣点
/// </summary>
[System.Serializable]
public class POI
{
    public string poiID;
    public string name;
    public Vector2Int coordinates;
    public POIType poiType;
    public int level;
    public bool isDiscovered;
    public bool isAccessible;
    public POIRewards rewards;
    public POIRequirements requirements;
    public int respawnTime;
}

/// <summary>
/// 世界事件
/// </summary>
[System.Serializable]
public class WorldEvent
{
    public string eventID;
    public string eventName;
    public EventType eventType;
    public string regionID;
    public System.DateTime startTime;
    public System.TimeSpan duration;
    public EventEffects effects;
    public EventRequirements requirements;
    public EventRewards rewards;
    public bool isCompleted;
    
    public void Update()
    {
        if (System.DateTime.Now - startTime >= duration)
        {
            isCompleted = true;
        }
    }
    
    public bool IsCompleted()
    {
        return isCompleted;
    }
}

/// <summary>
/// 区域资源
/// </summary>
[System.Serializable]
public class RegionResources
{
    public int gold;
    public int techPoints;
    public int materials;
}

/// <summary>
/// 兴趣点奖励
/// </summary>
[System.Serializable]
public class POIRewards
{
    public int gold;
    public int techPoints;
    public int experience;
}

/// <summary>
/// 兴趣点需求
/// </summary>
[System.Serializable]
public class POIRequirements
{
    public int minLevel;
    public List<string> requiredItems;
    public List<string> requiredQuests;
}

/// <summary>
/// 事件效果
/// </summary>
[System.Serializable]
public class EventEffects
{
    public float movementModifier;
    public float resourceModifier;
    public float combatModifier;
}

/// <summary>
/// 事件需求
/// </summary>
[System.Serializable]
public class EventRequirements
{
    public int minLevel;
    public List<string> requiredRegions;
    public List<string> requiredItems;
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
    public List<string> items;
}

/// <summary>
/// 世界统计
/// </summary>
[System.Serializable]
public class WorldStatistics
{
    public int totalRegions;
    public int exploredRegions;
    public int totalPOIs;
    public int discoveredPOIs;
    public int activeEvents;
    public float explorationProgress;
}
