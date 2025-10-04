using System;
using UnityEngine;

[CreateAssetMenu(fileName = "MapWorldDescriptor", menuName = "Game/MapWorldDescriptor", order = 210)]
public class MapWorldDescriptorSO : ScriptableObject
{
    [TextArea(6,12)]
    public string rawJson;

    public MapWorldDescriptor data;

    [Serializable]
    public class MapWorldDescriptor
    {
        public int worldSize;
        public Region[] regions;
        public Node[] nodes;
        public string parameters; // 原始额外参数的 JSON 字符串（raw JSON，用于可选扩展参数）
    }

    [Serializable]
    public class Region
    {
        public string regionId;
        public string name;
        public int[] levelRange;
        public string[] nodes;
    }

    [Serializable]
    public class Node
    {
        public string nodeId;
        public string nodeType;
        public Position position;
        public string regionId;
        public int difficulty;
        public string owner;
        public Garrison garrison;
        public ResourceYield[] resourceYield; // 从 patternProperties 转换而来：键值对数组
        public int respawnSeconds;
        public string[] connectedNodes;
        public string[] eventTriggers;
    }

    [Serializable]
    public class Position
    {
        public int x;
        public int y;
    }

    [Serializable]
    public class Garrison
    {
        public string unitTemplateId;
        public int count;
    }

    [Serializable]
    public class ResourceYield
    {
        public string key;
        public int value;
    }
}
