// 文件: Assets/Scripts/MapGenerator.cs
// 说明: 地图生成器，负责随机或按种子生成关卡格局（不可建造区、初始建筑、中立结构、资源点与障碍）。
// 目的: 为关卡编辑器与运行时生成可玩的地图配置，支持可重复（通过 seed）和多种策略（随机漫步等）。
// 注意: 本脚本修改 MapGrid 与 BuildingRecord；如改动需同步 MapGrid 的契约。

using System.Collections.Generic;
using UnityEngine;

public class MapGenerator : MonoBehaviour
{
    // 配置参数
    public int mapSize = 20;
    public int buildableMargin = 1;
    public int neutralStructureCount = 8;
    public int unbuildableCount = 6;
    public int obstacleMin = 8;
    public int obstacleMax = 18;

    public MapGrid grid;

    // 生成入口
    public void GenerateMap(int overrideMapSize = -1, int seed = -1)
    {
        if (overrideMapSize > 0) mapSize = overrideMapSize;
        if (seed >= 0) Random.InitState(seed);

        grid = new MapGrid(mapSize);

        SetBoundaries();
        PlaceUnbuildableTiles(unbuildableCount);
        SetInitialBuildings();
        GenerateNeutralStructures(neutralStructureCount);
        GenerateRandomResourcePoints();
        GenerateRandomObstacles();
        PlacePlayerInitialTowers();
        ApplyAIInitialAdvantage();
    }

    private void SetBoundaries()
    {
        for (int x = 0; x < mapSize; x++)
        {
            for (int y = 0; y < buildableMargin; y++) grid.SetUnbuildable(x, y, flightCost:1.0f, airPassable:false, noLanding:true);
            for (int y = mapSize - buildableMargin; y < mapSize; y++) grid.SetUnbuildable(x, y, flightCost:1.0f, airPassable:false, noLanding:true);
        }
        for (int y = 0; y < mapSize; y++)
        {
            for (int x = 0; x < buildableMargin; x++) grid.SetUnbuildable(x, y, flightCost:1.0f, airPassable:false, noLanding:true);
            for (int x = mapSize - buildableMargin; x < mapSize; x++) grid.SetUnbuildable(x, y, flightCost:1.0f, airPassable:false, noLanding:true);
        }
    }

    // 使用随机漫步生成连通的不可破坏区块（湖泊/峡谷）
    private void PlaceUnbuildableTiles(int count)
    {
        var attempts = 0;
        var created = 0;
        while (created < count && attempts < count * 5)
        {
            attempts++;
            // 随机中心，避免靠近边界和基地预设区
            int min = buildableMargin + 3;
            int max = mapSize - buildableMargin - 3;
            int cx = Random.Range(min, Mathf.Max(min+1, max));
            int cy = Random.Range(min, Mathf.Max(min+1, max));

            int blobSize = Random.Range(3, 8); // 每个连通块大小
            GenerateUnbuildableBlob(cx, cy, blobSize);
            created++;
        }
    }

    private void GenerateUnbuildableBlob(int cx, int cy, int size)
    {
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(new Vector2Int(cx, cy));
        int placed = 0;
        var visited = new HashSet<Vector2Int>();

        while (queue.Count > 0 && placed < size)
        {
            var p = queue.Dequeue();
            if (visited.Contains(p)) continue;
            visited.Add(p);

            // 如果格子可用并非已经建筑，则设置为不可破坏（空中可通行）
            var t = grid.GetTile(p);
            if (t != null && t.tileType != MapGrid.TileType.Unbuildable && !t.isOccupied)
            {
                // 飞行代价略有差异以增加策略层
                float flightCost = Random.Range(1.0f, 1.4f);
                grid.SetUnbuildable(p.x, p.y, flightCost: flightCost, airPassable: true, noLanding: true);
                placed++;

                // 将邻居加入队列以形成连通块（概率延伸）
                var dirs = new Vector2Int[] { new Vector2Int(1,0), new Vector2Int(-1,0), new Vector2Int(0,1), new Vector2Int(0,-1) };
                foreach (var d in dirs)
                {
                    var np = new Vector2Int(p.x + d.x, p.y + d.y);
                    if (!visited.Contains(np) && Random.value < 0.6f)
                        queue.Enqueue(np);
                }
            }
        }
    }

    private void SetInitialBuildings()
    {
        var margin = buildableMargin + 1;
        grid.SetBuilding(margin + 0, margin + 0, MapGrid.TileType.Base, new BuildingRecord { id = "player_base", type = "Base", owner = "Player", hp = 1000 });
        grid.SetBuilding(mapSize - margin - 2, mapSize - margin - 2, MapGrid.TileType.Base, new BuildingRecord { id = "ai_base", type = "Base", owner = "AI", hp = 1000 });

        grid.SetBuilding(margin + 3, margin + 0, MapGrid.TileType.Barracks, new BuildingRecord { id = "player_barracks", type = "Barracks", owner = "Player", hp = 500 });
        grid.SetBuilding(mapSize - margin - 5, mapSize - margin - 2, MapGrid.TileType.Barracks, new BuildingRecord { id = "ai_barracks", type = "Barracks", owner = "AI", hp = 500 });

        grid.SetBuilding(margin + 0, margin + 3, MapGrid.TileType.GoldMine, new BuildingRecord { id = "player_mine", type = "GoldMine", owner = "Player", hp = 300 });
        grid.SetBuilding(mapSize - margin - 2, mapSize - margin - 5, MapGrid.TileType.GoldMine, new BuildingRecord { id = "ai_mine_1", type = "GoldMine", owner = "AI", hp = 300 });
    }

    private void GenerateNeutralStructures(int count)
    {
        var types = new MapGrid.TileType[] { MapGrid.TileType.Barracks, MapGrid.TileType.Factory, MapGrid.TileType.MachineGunTower, MapGrid.TileType.CannonTower, MapGrid.TileType.GoldMine };
        int placed = 0;
        int attempts = 0;
        while (placed < count && attempts < count * 10)
        {
            attempts++;
            int x = Random.Range(buildableMargin + 2, mapSize - buildableMargin - 2);
            int y = Random.Range(buildableMargin + 2, mapSize - buildableMargin - 2);
            var t = grid.GetTile(x, y);
            if (t == null) continue;
            if (t.tileType == MapGrid.TileType.Empty && !t.isOccupied)
            {
                var type = types[Random.Range(0, types.Length)];
                var record = new BuildingRecord { id = "neutral_" + placed, type = type.ToString(), owner = "Neutral", hp = 300, allowAirCapture = false };
                grid.SetBuilding(x, y, type, record);
                placed++;
            }
        }
    }

    private void GenerateRandomResourcePoints()
    {
        int resourceCount = Random.Range(2, 6);
        int placed = 0; int attempts = 0;
        while (placed < resourceCount && attempts < resourceCount * 10)
        {
            attempts++;
            int x = Random.Range(buildableMargin + 3, mapSize - buildableMargin - 3);
            int y = Random.Range(buildableMargin + 3, mapSize - buildableMargin - 3);
            var t = grid.GetTile(x, y);
            if (t != null && t.tileType == MapGrid.TileType.Empty && !t.isOccupied)
            {
                grid.SetBuilding(x, y, MapGrid.TileType.GoldMine, new BuildingRecord { id = "res_" + placed, type = "GoldMine", owner = "Neutral", hp = 300, allowAirCapture = false });
                placed++;
            }
        }
    }

    private void GenerateRandomObstacles()
    {
        int count = Random.Range(obstacleMin, obstacleMax);
        int placed = 0; int attempts = 0;
        while (placed < count && attempts < count * 10)
        {
            attempts++;
            int x = Random.Range(buildableMargin + 1, mapSize - buildableMargin - 1);
            int y = Random.Range(buildableMargin + 1, mapSize - buildableMargin - 1);
            var t = grid.GetTile(x, y);
            if (t != null && t.tileType == MapGrid.TileType.Empty && !t.isOccupied)
            {
                grid.SetBuilding(x, y, MapGrid.TileType.Obstacle, new BuildingRecord { id = "obs_" + placed, type = "Obstacle", owner = "Neutral", hp = 100 });
                placed++;
            }
        }
    }

    private void PlacePlayerInitialTowers()
    {
        int count = Random.Range(1, 3);
        int placed = 0; int attempts = 0;
        while (placed < count && attempts < count * 5)
        {
            attempts++;
            int x = Random.Range(buildableMargin + 0, buildableMargin + 5);
            int y = Random.Range(buildableMargin + 0, buildableMargin + 5);
            var t = grid.GetTile(x, y);
            if (t != null && !t.isOccupied && t.tileType == MapGrid.TileType.Empty)
            {
                grid.SetBuilding(x, y, MapGrid.TileType.MachineGunTower, new BuildingRecord { id = "player_tower_" + placed, type = "MachineGunTower", owner = "Player", hp = 300 });
                placed++;
            }
        }
    }

    private void ApplyAIInitialAdvantage()
    {
        var neutralList = GetNeutralBuildings();
        int occupyCount = Mathf.Max(1, neutralStructureCount / 3);
        for (int i = 0; i < occupyCount && i < neutralList.Count; i++)
        {
            var rec = neutralList[i];
            rec.owner = "AI";
            // 标记格子为被占用的AI建筑
            var t = grid.GetTile(rec.position.x, rec.position.y);
            if (t != null) t.building = rec;
        }
        // 额外资源
        AddResourcesToAI(500, 200);
    }

    private List<BuildingRecord> GetNeutralBuildings()
    {
        var list = new List<BuildingRecord>();
        for (int x = 0; x < mapSize; x++)
        for (int y = 0; y < mapSize; y++)
        {
            var t = grid.GetTile(x, y);
            if (t != null && t.building != null && t.building.owner == "Neutral")
            {
                t.building.id = t.building.id ?? ("neutral_" + x + "_" + y);
                t.building.position = new Vector2Int(x, y);
                list.Add(t.building);
            }
        }
        return list;
    }

    private void AddResourcesToAI(int gold, int tech)
    {
        // 工程示意：实际请将资源加到 AI 的资源管理模块
        Debug.Log($"AddResourcesToAI: gold={gold}, tech={tech}");
    }
}

// 扩展 BuildingRecord 以包含位置
public static class BuildingRecordExtensions
{
    public static Vector2Int position(this BuildingRecord r) { return new Vector2Int(0,0); }
}

// 在 BuildingRecord 中动态添加位置字段（简化）
public partial class BuildingRecord
{
    public Vector2Int position;
}

// 文件注释：
// - 本脚本负责生成地图并初始化初始建筑、资源点、障碍与中立建筑。
// - 采用随机化（可通过 seed 固定）并包含若干策略层（边界保护、不可建造区块、空中通行代价差异等）。
// - 注意：MapGrid、BuildingRecord 等类型在项目其他文件定义，修改本脚本请同时检查这些类型的兼容性。
