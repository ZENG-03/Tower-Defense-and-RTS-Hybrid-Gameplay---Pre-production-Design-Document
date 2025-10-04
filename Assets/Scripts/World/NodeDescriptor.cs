using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Position {
    public int x;
    public int y;
}

[Serializable]
public class Garrison {
    public string unitTemplateId;
    public int count;
}

[Serializable]
public class ResourcePair {
    public string key;
    public int value;
}

[Serializable]
public class NodeDescriptor {
    public string nodeId;
    public string nodeType;
    public Position position;
    public string regionId;
    public int difficulty;
    public string owner;
    public Garrison garrison;
    public List<ResourcePair> resourceYield;
    public int respawnSeconds;
    public List<string> connectedNodes;
    public List<string> eventTriggers;
}

