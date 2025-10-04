using System;
using UnityEngine;

[CreateAssetMenu(fileName = "MapDescriptor", menuName = "Game/MapDescriptor", order = 200)]
public class MapDescriptorSO : ScriptableObject
{
    [TextArea(6,12)]
    public string rawJson;

    public MapDescriptor data;

    [Serializable]
    public class MapDescriptor
    {
        public int mapSize;
        public int buildableMargin;
        public Tile[] tiles;
        public NeutralBuilding[] neutralBuildings;
        public int seed;
        public string parameters; // 原始参数的 JSON 字符串（raw JSON，用于额外参数）
    }

    [Serializable]
    public class Tile
    {
        public int x;
        public int y;
        public string tileType;
        public bool isOccupied;
        public bool airPassable;
        public float flightCostMultiplier;
        public bool noLanding;
        public Building building;
    }

    [Serializable]
    public class Building
    {
        public string id;
        public string type;
        public string owner;
        public int hp;
        public bool allowAirCapture;
    }

    [Serializable]
    public class NeutralBuilding
    {
        public string id;
        public string type;
        public string owner;
        public int hp;
    }
}
