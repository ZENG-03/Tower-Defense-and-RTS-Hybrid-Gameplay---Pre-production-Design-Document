using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class NodeDescriptor
{
    public string id;
    public string name;
    public float x;
    public float y;
    public string nodeType;
    public int resourceYield;
}

[System.Serializable]
public class RegionDescriptor
{
    public string id;
    public string name;
    public List<NodeDescriptor> nodes;
}

[System.Serializable]
public class WorldDescriptor
{
    public string worldId;
    public string worldName;
    public List<RegionDescriptor> regions;
}

