// 文件: Assets/Scripts/MapGrid.cs
// 说明: 地图网格与格子（Tile）数据结构，提供对格子类型、可建造性、占用状态、邻居查询等基础地图操作。
// 目的: 为关卡生成、寻路与游戏逻辑提供格子级别的查询与修改接口（轻量实现，便于单机/编辑器环境使用）。
// 注意: Tile 中包含与空中/飞行相关的字段（airPassable、flightCostMultiplier、noLanding），请在 AI/寻路判断中一致使用这些字段。

using System.Collections.Generic;
using UnityEngine;

public class MapGrid
{
    public enum TileType { Empty, Base, Barracks, Factory, GoldMine, Unbuildable, Obstacle, Resource }

    public class Tile
    {
        public Vector2Int position;
        public TileType tileType = TileType.Empty;
        public bool isOccupied = false;
        public bool airPassable = false; // 飞行单位可通过
        public float flightCostMultiplier = 1.0f; // 飞行额外代价，用于飞行单位寻路代价计算
        public bool noLanding = false; // 是否禁止着陆/占领（例如峡谷/深水）
        public BuildingRecord building = null; // 可选的建筑记录

        public Tile(int x, int y)
        {
            position = new Vector2Int(x, y);
        }
    }

    public int mapSize { get; private set; }
    private Tile[,] tiles;

    public MapGrid(int size)
    {
        InitGrid(size);
    }

    /// <summary>
    /// 初始化网格及格子数组
    /// 输入: size - 地图边长（方形地图）
    /// 输出: 在内部创建 tiles 数组并设置默认 Tile
    /// 注意: 调用此方法会重置现有数据
    /// </summary>
    public void InitGrid(int size)
    {
        mapSize = size;
        tiles = new Tile[size, size];
        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                tiles[x, y] = new Tile(x, y);
            }
        }
    }

    // 判断位置是否合法
    public bool IsValidPosition(Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < mapSize && pos.y >= 0 && pos.y < mapSize;
    }
    // 获取指定位置的格子
    public Tile GetTile(Vector2Int pos)
    {
        if (!IsValidPosition(pos)) return null;
        return tiles[pos.x, pos.y];
    }
    // 获取指定位置的格子（重载：接收 x,y）
    public Tile GetTile(int x, int y)
    {
        return GetTile(new Vector2Int(x, y));
    }

    /// <summary>
    /// 将某格设置为不可建造（例如湖泊/峡谷），并可配置空中通行与飞行代价
    /// 说明: noLanding = true 表示该格无法被着陆/占领（对建筑/占领点生效）
    /// </summary>
    public void SetUnbuildable(int x, int y, float flightCost = 1.0f, bool airPassable = true, bool noLanding = true)
    {
        var tile = GetTile(new Vector2Int(x, y));
        if (tile != null)
        {
            tile.tileType = TileType.Unbuildable;
            tile.flightCostMultiplier = flightCost;
            tile.airPassable = airPassable;
            tile.noLanding = noLanding;
        }
    }
    // 设置建筑
    public void SetBuilding(int x, int y, string buildingId, string owner)
    {
        var tile = GetTile(new Vector2Int(x, y));
        if (tile != null)
        {
            tile.building = new BuildingRecord { buildingId = buildingId, owner = owner, allowAirCapture = true };
            tile.tileType = TileType.Base;
            tile.isOccupied = true;
        }
    }
    // 新增：设置建筑（接受 TileType 与 BuildingRecord）
    public void SetBuilding(int x, int y, TileType type, BuildingRecord record)
    {
        var tile = GetTile(new Vector2Int(x, y));
        if (tile != null)
        {
            tile.building = record;
            tile.tileType = type;
            tile.isOccupied = record != null;
        }
    }
    // 设置资源点
    public void SetResource(int x, int y, float value)
    {
        var tile = GetTile(new Vector2Int(x, y));
        if (tile != null)
        {
            tile.tileType = TileType.Resource;
            // 可扩展：资源点属性
        }
    }
    // 设置障碍物
    public void SetObstacle(int x, int y)
    {
        var tile = GetTile(new Vector2Int(x, y));
        if (tile != null)
        {
            tile.tileType = TileType.Obstacle;
        }
    }

    /// <summary>
    /// 返回 4 邻域（上下左右）内可用的 Tile 列表（不包括对角）
    /// 用于寻路的邻居扩展
    /// </summary>
    public List<Tile> GetAdjacentTiles(Vector2Int p)
    {
        var res = new List<Tile>();
        var dirs = new Vector2Int[] { new Vector2Int(1,0), new Vector2Int(-1,0), new Vector2Int(0,1), new Vector2Int(0,-1) };
        foreach (var d in dirs)
        {
            var n = new Vector2Int(p.x + d.x, p.y + d.y);
            var t = GetTile(n);
            if (t != null) res.Add(t);
        }
        return res;
    }

    /// <summary>
    /// 判断格子是否被占用或不可通行（用于构建/单位放置判断）
    /// 返回 true 表示不能在该格放置建筑或行走（除非特殊规则）
    /// </summary>
    public bool IsTileOccupied(int x, int y)
    {
        var t = GetTile(x, y);
        return t == null || t.isOccupied || t.tileType == TileType.Unbuildable;
    }

    /// <summary>
    /// 返回一个轻量的地图哈希值，用于路径缓存校验（当地图结构或大小改变时应使缓存失效）
    /// 实现：基于 mapSize 与部分 tile 类型的简单校验和（快速且轻量）
    /// </summary>
    public int GetMapHash()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + mapSize;
            if (tiles != null)
            {
                // 只取部分采样以提高速度
                int step = Mathf.Max(1, mapSize / 8);
                for (int x = 0; x < mapSize; x += step)
                {
                    for (int y = 0; y < mapSize; y += step)
                    {
                        var t = tiles[x, y];
                        hash = hash * 31 + (int)t.tileType;
                        hash = hash * 31 + (t.isOccupied ? 1231 : 4321);
                    }
                }
            }
            return hash;
        }
    }
    
    /// <summary>
    /// 序列化地图数据到JSON
    /// </summary>
    public string SerializeToJson()
    {
        var mapData = new MapGridData
        {
            mapSize = this.mapSize,
            tiles = new TileData[mapSize * mapSize]
        };
        
        for (int x = 0; x < mapSize; x++)
        {
            for (int y = 0; y < mapSize; y++)
            {
                var tile = tiles[x, y];
                int index = y * mapSize + x;
                mapData.tiles[index] = new TileData
                {
                    position = tile.position,
                    tileType = (int)tile.tileType,
                    isOccupied = tile.isOccupied,
                    airPassable = tile.airPassable,
                    flightCostMultiplier = tile.flightCostMultiplier,
                    noLanding = tile.noLanding,
                    building = tile.building
                };
            }
        }
        
        return JsonUtility.ToJson(mapData, true);
    }
    
    /// <summary>
    /// 从JSON反序列化地图数据
    /// </summary>
    public void DeserializeFromJson(string json)
    {
        var mapData = JsonUtility.FromJson<MapGridData>(json);
        
        mapSize = mapData.mapSize;
        tiles = new Tile[mapSize, mapSize];
        
        for (int i = 0; i < mapData.tiles.Length; i++)
        {
            var tileData = mapData.tiles[i];
            int x = tileData.position.x;
            int y = tileData.position.y;
            
            tiles[x, y] = new Tile(x, y)
            {
                tileType = (TileType)tileData.tileType,
                isOccupied = tileData.isOccupied,
                airPassable = tileData.airPassable,
                flightCostMultiplier = tileData.flightCostMultiplier,
                noLanding = tileData.noLanding,
                building = tileData.building
            };
        }
    }
    
    /// <summary>
    /// 动态更新障碍物
    /// </summary>
    public void UpdateObstacle(Vector2Int position, bool isObstacle)
    {
        var tile = GetTile(position);
        if (tile != null)
        {
            tile.tileType = isObstacle ? TileType.Obstacle : TileType.Empty;
            tile.isOccupied = isObstacle;
            
            // 触发导航烘焙更新事件
            OnObstacleChanged?.Invoke(position, isObstacle);
        }
    }
    
    /// <summary>
    /// 动态更新建筑
    /// </summary>
    public void UpdateBuilding(Vector2Int position, BuildingRecord building)
    {
        var tile = GetTile(position);
        if (tile != null)
        {
            tile.building = building;
            tile.isOccupied = building != null && building.IsValid();
            
            // 触发导航烘焙更新事件
            OnBuildingChanged?.Invoke(position, building);
        }
    }
    
    /// <summary>
    /// 批量更新障碍物
    /// </summary>
    public void BatchUpdateObstacles(Vector2Int[] positions, bool isObstacle)
    {
        foreach (var pos in positions)
        {
            UpdateObstacle(pos, isObstacle);
        }
    }
    
    /// <summary>
    /// 获取导航网格数据
    /// </summary>
    public NavigationGridData GetNavigationData()
    {
        var navData = new NavigationGridData
        {
            mapSize = mapSize,
            walkableGrid = new bool[mapSize, mapSize],
            flyableGrid = new bool[mapSize, mapSize]
        };
        
        for (int x = 0; x < mapSize; x++)
        {
            for (int y = 0; y < mapSize; y++)
            {
                var tile = tiles[x, y];
                navData.walkableGrid[x, y] = IsWalkable(tile);
                navData.flyableGrid[x, y] = IsFlyable(tile);
            }
        }
        
        return navData;
    }
    
    /// <summary>
    /// 检查地块是否可步行
    /// </summary>
    private bool IsWalkable(Tile tile)
    {
        return tile != null && 
               tile.tileType != TileType.Obstacle && 
               tile.tileType != TileType.Unbuildable &&
               !tile.noLanding;
    }
    
    /// <summary>
    /// 检查地块是否可飞行
    /// </summary>
    private bool IsFlyable(Tile tile)
    {
        return tile != null && tile.airPassable;
    }
    
    // 事件定义
    public System.Action<Vector2Int, bool> OnObstacleChanged;
    public System.Action<Vector2Int, BuildingRecord> OnBuildingChanged;
}

/// <summary>
/// 建筑记录 - 支持序列化和动态更新
/// </summary>
[System.Serializable]
public class BuildingRecord
{
    // 保持兼容：部分代码使用 buildingId，部分使用 id
    public string id;
    public string buildingId
    {
        get { return string.IsNullOrEmpty(id) ? _buildingId : id; }
        set { id = value; _buildingId = value; }
    }
    private string _buildingId;

    public string type;
    public string owner;
    public int hp;
    public int maxHp;
    public bool allowAirCapture = false; // 是否允许空中占领
    public Vector2Int position;
    public float lastUpdateTime;
    public bool isDestroyed = false;
    
    // 新增属性
    public int level = 1;
    public float captureProgress = 0f;
    public string captureOwner = "";
    public bool isUnderAttack = false;
    public float lastAttackTime = 0f;
    
    public BuildingRecord()
    {
        lastUpdateTime = Time.time;
    }
    
    /// <summary>
    /// 更新建筑状态
    /// </summary>
    public void UpdateState()
    {
        lastUpdateTime = Time.time;
    }
    
    /// <summary>
    /// 检查建筑是否有效
    /// </summary>
    public bool IsValid()
    {
        return !isDestroyed && hp > 0;
    }
    
    /// <summary>
    /// 获取血量百分比
    /// </summary>
    public float GetHealthPercentage()
    {
        if (maxHp <= 0) return 0f;
        return (float)hp / maxHp;
    }
}

/// <summary>
/// 地图网格序列化数据结构
/// </summary>
[System.Serializable]
public class MapGridData
{
    public int mapSize;
    public TileData[] tiles;
}

/// <summary>
/// 地块序列化数据结构
/// </summary>
[System.Serializable]
public class TileData
{
    public Vector2Int position;
    public int tileType;
    public bool isOccupied;
    public bool airPassable;
    public float flightCostMultiplier;
    public bool noLanding;
    public BuildingRecord building;
}

/// <summary>
/// 导航网格数据结构
/// </summary>
[System.Serializable]
public class NavigationGridData
{
    public int mapSize;
    public bool[,] walkableGrid;
    public bool[,] flyableGrid;
}
