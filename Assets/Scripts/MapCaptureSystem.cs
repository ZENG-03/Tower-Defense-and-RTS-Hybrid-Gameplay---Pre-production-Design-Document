// 新增文件: Assets/Scripts/MapCaptureSystem.cs
// 说明: 管理建筑/点位的占领流程（事件化、占领进度、完成触发）

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 建筑占领事件数据
/// </summary>
public struct BuildingCapturedEvent
{
    public Vector2Int position;
    public string owner;
    public string buildingId;
}

/// <summary>
/// 简单的占领任务记录
/// </summary>
public class CaptureTask
{
    public Vector2Int position;
    public string targetOwner;
    public float remainingTime;
    public float totalTime;
    public string buildingId;
}

/// <summary>
/// MapCaptureSystem: 负责处理开始占领、占领进度、完成与取消等逻辑。
/// 说明：本类为最小可运行版本，便于与 UI/AI 集成。可扩展为支持多阶段占领、攻击中断、空投优先等。
/// 设计契约：
/// - 输入：通过 TryBeginCapture 启动占领，传入地图坐标与目标所属
/// - 输出：当占领完成时触发 OnBuildingCaptured 事件，并更新 MapGrid 中对应建筑记录
/// - 错误模式：在地图未配置或位置越界时会返回 false 并记录警告
/// </summary>
public class MapCaptureSystem : MonoBehaviour
{
    [Header("References")]
    public MapGrid mapGrid; // 需在 Inspector 或运行时注入

    // 每个位置的占领任务
    private Dictionary<Vector2Int, CaptureTask> tasks = new Dictionary<Vector2Int, CaptureTask>();

    // 事件：占领完成
    public event Action<BuildingCapturedEvent> OnBuildingCaptured;

    // 可配置：基础占领时间（秒），可按建筑类型覆盖
    public float defaultCaptureTime = 10f;

    // 新增：占领来源枚举（用于区分地面占领和空中投放）
    public enum CaptureSource
    {
        Ground,
        Air
    }

    void Update()
    {
        // 使用 Tick 以便测试时可调用 Tick 手动推进
        Tick(Time.deltaTime);
    }

    /// <summary>
    /// 推动占领系统时间流逝（对测试友好）
    /// 输入：增量时间 dt（秒）
    /// 行为：更新所有进行中的占领任务，并在到期时触发完成处理
    /// </summary>
    public void Tick(float dt)
    {
        if (tasks.Count == 0) return;

        var done = new List<CaptureTask>();

        var keys = new List<Vector2Int>(tasks.Keys);
        foreach (var k in keys)
        {
            var t = tasks[k];
            t.remainingTime -= dt;
            if (t.remainingTime <= 0f)
            {
                done.Add(t);
                tasks.Remove(k);
            }
            else
            {
                tasks[k] = t;
            }
        }

        foreach (var t in done)
        {
            CompleteCapture(t.position, t.targetOwner, t.buildingId);
        }
    }

    /// <summary>
    /// 兼容方法：旧签名，默认为地面占领（Ground）。保留以兼容现有调用。
    /// </summary>
    public bool TryBeginCapture(Vector2Int position, string newOwner, float overrideCaptureTime = -1f)
    {
        return TryBeginCapture(position, newOwner, CaptureSource.Ground, overrideCaptureTime);
    }

    /// <summary>
    /// 尝试开始占领某建筑/点位，支持指定来源（空投/地面）
    /// 返回 true 表示占领行动已经开始
    /// 参数说明：
    /// - position: 目标格子坐标（grid）
    /// - newOwner: 占领方 ID（例如玩家/敌人阵营标识）
    /// - source: 占领来源（Ground / Air）
    /// - overrideCaptureTime: 如果大于 0 则使用该值作为占领总时间（秒）
    /// </summary>
    public bool TryBeginCapture(Vector2Int position, string newOwner, CaptureSource source, float overrideCaptureTime = -1f)
    {
        if (mapGrid == null)
        {
            Debug.LogWarning("MapCaptureSystem: mapGrid 未设置，无法开始占领");
            return false;
        }

        var tile = mapGrid.GetTile(position.x, position.y);
        if (tile == null)
        {
            Debug.LogWarning("MapCaptureSystem: 目标位置越界或不存在: " + position);
            return false;
        }

        // 如果是空中占领（Air），但地图/建筑不允许 air capture 则拒绝
        if (source == CaptureSource.Air && tile.building != null && tile.building.allowAirCapture == false)
        {
            Debug.Log("MapCaptureSystem: 目标位置不允许空中占领: " + position);
            return false;
        }

        // 若该格为 noLanding 且尝试从地面占领则拒绝（地面占领需要降落）
        if (source == CaptureSource.Ground && tile.noLanding)
        {
            Debug.Log("MapCaptureSystem: 目标位置禁止地面降落，占领失败: " + position);
            return false;
        }

        if (tasks.ContainsKey(position))
        {
            Debug.Log("MapCaptureSystem: 该位置已有进行中的占领任务: " + position);
            return false;
        }

        float total = overrideCaptureTime > 0f ? overrideCaptureTime : defaultCaptureTime;
        var task = new CaptureTask { position = position, targetOwner = newOwner, remainingTime = total, totalTime = total, buildingId = tile.building != null ? tile.building.id : null };
        tasks[position] = task;

        Debug.LogFormat("MapCaptureSystem: 开始占领 {0} -> {1} (用时 {2}s) via {3}", position, newOwner, total, source);
        return true;
    }

    // 尝试开始占领
    public bool TryBeginCapture(Vector2Int position, string owner, CaptureType type)
    {
        if (mapGrid == null || !mapGrid.IsValidPosition(position))
        {
            Debug.LogWarning($"MapCaptureSystem: 位置 {position} 无效，无法开始占领。");
            return false;
        }
        if (tasks.ContainsKey(position))
        {
            Debug.LogWarning($"MapCaptureSystem: 位置 {position} 已有占领任务。");
            return false;
        }
        var task = new CaptureTask
        {
            position = position,
            targetOwner = owner,
            remainingTime = defaultCaptureTime,
            totalTime = defaultCaptureTime,
            buildingId = mapGrid.GetTile(position)?.building?.buildingId
        };
        tasks[position] = task;
        return true;
    }

    /// <summary>
    /// 取消指定位置的占领任务，存在则返回 true
    /// </summary>
    public bool CancelCapture(Vector2Int position)
    {
        if (tasks.ContainsKey(position))
        {
            tasks.Remove(position);
            Debug.Log("MapCaptureSystem: 已取消占领任务: " + position);
            return true;
        }
        return false;
    }

    /// <summary>
    /// 内部方法：完成占领时更新地图数据并触发事件
    /// </summary>
    private void CompleteCapture(Vector2Int position, string owner, string buildingId)
    {
        // 更新地图建筑的所属者信息
        var tile = mapGrid.GetTile(position.x, position.y);
        if (tile == null)
        {
            Debug.LogWarning("MapCaptureSystem: CompleteCapture 时目标位置不存在: " + position);
            return;
        }

        if (tile.building == null)
        {
            // 创建完整的建筑记录
            tile.building = CreatePlaceholderBuildingRecord(position, owner, buildingId);
            mapGrid.SetBuilding(position.x, position.y, MapGrid.TileType.Resource, tile.building);
        }
        else
        {
            tile.building.owner = owner;
        }

        // 触发事件（保护性触发）
        var ev = new BuildingCapturedEvent { position = position, owner = owner, buildingId = tile.building.id };
        var handlers = OnBuildingCaptured;
        if (handlers != null)
        {
            try
            {
                handlers.Invoke(ev);
            }
            catch (Exception e)
            {
                Debug.LogWarning("OnBuildingCaptured 事件处理器抛出异常: " + e.Message);
            }
        }

        Debug.LogFormat("MapCaptureSystem: 完成占领 {0} -> {1}", position, owner);
    }

    /// <summary>
    /// 获取某格的占领进度（0..1），返回 -1 表示无任务
    /// </summary>
    public float GetCaptureProgress(Vector2Int position)
    {
        if (!tasks.ContainsKey(position)) return -1f;
        var t = tasks[position];
        return Mathf.Clamp01(1f - (t.remainingTime / t.totalTime));
    }

    /// <summary>
    /// 创建占位建筑记录
    /// </summary>
    private BuildingRecord CreatePlaceholderBuildingRecord(Vector2Int position, string owner, string buildingId)
    {
        var tile = mapGrid.GetTile(position);
        if (tile == null) return null;
        
        // 根据地形类型确定建筑类型
        string buildingType = DetermineBuildingType(tile, position);
        
        // 根据建筑类型确定属性
        var buildingData = GetBuildingData(buildingType);
        
        var record = new BuildingRecord
        {
            id = buildingId ?? GenerateBuildingId(buildingType, position),
            type = buildingType,
            owner = owner,
            hp = buildingData.hp,
            allowAirCapture = buildingData.allowAirCapture,
            position = position
        };
        
        // 设置建筑的特殊属性
        SetBuildingSpecialProperties(record, tile, position);
        
        return record;
    }
    
    /// <summary>
    /// 根据地形确定建筑类型
    /// </summary>
    private string DetermineBuildingType(MapGrid.Tile tile, Vector2Int position)
    {
        // 根据地形类型和位置特征确定建筑类型
        switch (tile.tileType)
        {
            case MapGrid.TileType.Resource:
                return "ResourceOutpost";
            case MapGrid.TileType.Empty:
                // 根据位置特征判断
                if (IsStrategicPosition(position))
                {
                    return "StrategicOutpost";
                }
                else if (IsChokepoint(position))
                {
                    return "DefensiveOutpost";
                }
                else
                {
                    return "StandardOutpost";
                }
            default:
                return "Outpost";
        }
    }
    
    /// <summary>
    /// 获取建筑数据
    /// </summary>
    private (int hp, bool allowAirCapture) GetBuildingData(string buildingType)
    {
        switch (buildingType)
        {
            case "ResourceOutpost":
                return (150, true);
            case "StrategicOutpost":
                return (200, true);
            case "DefensiveOutpost":
                return (180, false);
            case "StandardOutpost":
                return (120, true);
            default:
                return (100, true);
        }
    }
    
    /// <summary>
    /// 生成建筑ID
    /// </summary>
    private string GenerateBuildingId(string buildingType, Vector2Int position)
    {
        return $"{buildingType.ToLower()}_{position.x}_{position.y}_{System.DateTime.Now.Ticks % 10000}";
    }
    
    /// <summary>
    /// 设置建筑特殊属性
    /// </summary>
    private void SetBuildingSpecialProperties(BuildingRecord record, MapGrid.Tile tile, Vector2Int position)
    {
        // 根据地形设置特殊属性
        if (tile.noLanding)
        {
            record.allowAirCapture = false;
        }
        
        // 根据位置设置防御加成
        if (IsDefensivePosition(position))
        {
            record.hp = (int)(record.hp * 1.2f); // 防御位置增加20%血量
        }
        
        // 根据资源类型设置特殊属性
        if (tile.tileType == MapGrid.TileType.Resource)
        {
            record.hp = (int)(record.hp * 1.1f); // 资源点增加10%血量
        }
    }
    
    /// <summary>
    /// 判断是否为战略位置
    /// </summary>
    private bool IsStrategicPosition(Vector2Int position)
    {
        // 检查是否在地图中心区域
        int centerX = mapGrid.mapSize / 2;
        int centerY = mapGrid.mapSize / 2;
        int distanceFromCenter = Mathf.Abs(position.x - centerX) + Mathf.Abs(position.y - centerY);
        
        return distanceFromCenter <= mapGrid.mapSize / 4;
    }
    
    /// <summary>
    /// 判断是否为交通要道
    /// </summary>
    private bool IsChokepoint(Vector2Int position)
    {
        int obstacleCount = 0;
        var directions = new Vector2Int[] 
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0),
            new Vector2Int(0, 1), new Vector2Int(0, -1)
        };
        
        foreach (var dir in directions)
        {
            var tile = mapGrid.GetTile(position + dir);
            if (tile != null && (tile.tileType == MapGrid.TileType.Obstacle || tile.tileType == MapGrid.TileType.Unbuildable))
            {
                obstacleCount++;
            }
        }
        
        return obstacleCount >= 2;
    }
    
    /// <summary>
    /// 判断是否为防御位置
    /// </summary>
    private bool IsDefensivePosition(Vector2Int position)
    {
        var tile = mapGrid.GetTile(position);
        if (tile == null) return false;
        
        // 高地优势
        if (tile.tileType == MapGrid.TileType.Resource)
        {
            return true;
        }
        
        // 周围有掩护
        int coverCount = 0;
        var directions = new Vector2Int[] 
        {
            new Vector2Int(1, 1), new Vector2Int(-1, 1),
            new Vector2Int(1, -1), new Vector2Int(-1, -1)
        };
        
        foreach (var dir in directions)
        {
            var neighborTile = mapGrid.GetTile(position + dir);
            if (neighborTile != null && neighborTile.tileType == MapGrid.TileType.Obstacle)
            {
                coverCount++;
            }
        }
        
        return coverCount >= 2;
    }
    
    /// <summary>
    /// 返回当前正在进行的占领位置列表（用于 UI/调试）
    /// 注意：返回的是 tasks 的快照（副本），外部修改不会影响系统内部状态
    /// </summary>
    public List<Vector2Int> GetActiveCapturePositions()
    {
        return new List<Vector2Int>(tasks.Keys);
    }

    // 占领类型枚举
    public enum CaptureType { Ground, Air }
    // 占领任务信息结构体
    public struct CaptureTaskInfo
    {
        public Vector2Int position;
        public string buildingId;
        public string targetOwner;
        public float remainingTime;
        public float totalTime;
    }

    /// <summary>
    /// 返回当前所有活跃占领任务的快照（包含 progress/remaining/owner 等信息）
    /// </summary>
    public List<CaptureTaskInfo> GetActiveCaptureTasks()
    {
        var list = new List<CaptureTaskInfo>();
        foreach (var kv in tasks)
        {
            var t = kv.Value;
            list.Add(new CaptureTaskInfo { position = t.position, owner = t.targetOwner, remainingTime = t.remainingTime, totalTime = t.totalTime, buildingId = t.buildingId });
        }
        return list;
    }
}
