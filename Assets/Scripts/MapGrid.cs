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
        public float flightCostMultiplier = 1.0f; // 飞行额外代价
        public bool noLanding = false; // 是否禁止着陆/占领
        public BuildingRecord building = null;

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

    public Tile GetTile(int x, int y)
    {
        if (x < 0 || x >= mapSize || y < 0 || y >= mapSize) return null;
        return tiles[x, y];
    }

    public Tile GetTile(Vector2Int p) { return GetTile(p.x, p.y); }

    public void SetUnbuildable(int x, int y, float flightCost = 1.0f, bool airPassable = true, bool noLanding = true)
    {
        var t = GetTile(x, y);
        if (t == null) return;
        t.tileType = TileType.Unbuildable;
        t.isOccupied = false;
        t.airPassable = airPassable;
        t.flightCostMultiplier = flightCost;
        t.noLanding = noLanding;
    }

    public void SetBuilding(int x, int y, TileType type, BuildingRecord record = null)
    {
        var t = GetTile(x, y);
        if (t == null) return;
        t.tileType = type;
        t.isOccupied = true;
        t.building = record;
    }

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

    public bool IsTileOccupied(int x, int y)
    {
        var t = GetTile(x, y);
        return t == null || t.isOccupied || t.tileType == TileType.Unbuildable;
    }
}

// 简单占位数据结构，实际工程请使用完整实现并序列化
public class BuildingRecord
{
    public string id;
    public string type;
    public string owner;
    public int hp;
    public bool allowAirCapture = false;
}

