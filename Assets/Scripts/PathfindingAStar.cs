using System.Collections.Generic;
using UnityEngine;
using System;

/// <summary>
/// 高效的二叉堆优先队列实现，替换占位的SimplePriorityQueue
/// </summary>
public class BinaryHeapPriorityQueue<T> where T : class
{
    private List<PriorityNode> heap;
    private Dictionary<T, int> itemIndexMap; // 用于快速查找item在堆中的位置

    public int Count => heap.Count;

    private struct PriorityNode
    {
        public T item;
        public float priority;

        public PriorityNode(T item, float priority)
        {
            this.item = item;
            this.priority = priority;
        }
    }

    public BinaryHeapPriorityQueue()
    {
        heap = new List<PriorityNode>();
        itemIndexMap = new Dictionary<T, int>();
    }

    public void Enqueue(T item, float priority)
    {
        var node = new PriorityNode(item, priority);
        heap.Add(node);
        int currentIndex = heap.Count - 1;
        itemIndexMap[item] = currentIndex;

        HeapifyUp(currentIndex);
    }

    public T Dequeue()
    {
        if (heap.Count == 0)
            throw new InvalidOperationException("Priority queue is empty");

        var result = heap[0].item;
        itemIndexMap.Remove(result);

        // 将最后一个元素移到根部
        var lastNode = heap[heap.Count - 1];
        heap.RemoveAt(heap.Count - 1);

        if (heap.Count > 0)
        {
            heap[0] = lastNode;
            itemIndexMap[lastNode.item] = 0;
            HeapifyDown(0);
        }

        return result;
    }

    public bool Contains(T item)
    {
        return itemIndexMap.ContainsKey(item);
    }

    public void UpdatePriority(T item, float newPriority)
    {
        if (!itemIndexMap.TryGetValue(item, out int index))
            return;

        float oldPriority = heap[index].priority;
        heap[index] = new PriorityNode(item, newPriority);

        if (newPriority < oldPriority)
            HeapifyUp(index);
        else if (newPriority > oldPriority)
            HeapifyDown(index);
    }

    public void Clear()
    {
        heap.Clear();
        itemIndexMap.Clear();
    }

    private void HeapifyUp(int index)
    {
        while (index > 0)
        {
            int parentIndex = (index - 1) / 2;

            if (heap[index].priority >= heap[parentIndex].priority)
                break;

            SwapNodes(index, parentIndex);
            index = parentIndex;
        }
    }

    private void HeapifyDown(int index)
    {
        while (true)
        {
            int leftChild = 2 * index + 1;
            int rightChild = 2 * index + 2;
            int smallest = index;

            if (leftChild < heap.Count && heap[leftChild].priority < heap[smallest].priority)
                smallest = leftChild;

            if (rightChild < heap.Count && heap[rightChild].priority < heap[smallest].priority)
                smallest = rightChild;

            if (smallest == index)
                break;

            SwapNodes(index, smallest);
            index = smallest;
        }
    }

    private void SwapNodes(int i, int j)
    {
        var temp = heap[i];
        heap[i] = heap[j];
        heap[j] = temp;

        // 更新索引映射
        itemIndexMap[heap[i].item] = i;
        itemIndexMap[heap[j].item] = j;
    }
}

public class PathfindingAStar
{
    // 飞行路径缓存系统（增强版）
    private Dictionary<string, CachedPath> flightPathCache = new Dictionary<string, CachedPath>();
    private const float CACHE_VALID_DURATION = 30f; // 缓存有效期30秒
    private const int MAX_CACHE_SIZE = 1000; // 最大缓存数量

    private struct CachedPath
    {
        public List<Vector2Int> path;
        public float cacheTime;
        public int mapHash; // 地图版本号，用于检测地图变化

        public bool IsValid(float currentTime, int currentMapHash)
        {
            return (currentTime - cacheTime) < CACHE_VALID_DURATION && mapHash == currentMapHash;
        }
    }

    public List<Vector2Int> FindPath(MapGrid grid, Vector2Int start, Vector2Int end, Unit unit)
    {
        // 检查飞行路径缓存
        if (unit.isFlying)
        {
            var cacheKey = GetCacheKey(start, end, unit.isFlying);
            if (flightPathCache.TryGetValue(cacheKey, out CachedPath cachedPath))
            {
                if (cachedPath.IsValid(Time.time, grid.GetMapHash()))
                {
                    return new List<Vector2Int>(cachedPath.path);
                }
                else
                {
                    // 过期缓存，移除
                    flightPathCache.Remove(cacheKey);
                }
            }
        }

        // 执行A*寻路
        var path = ExecuteAStar(grid, start, end, unit);

        // 缓存飞行路径
        if (unit.isFlying && path != null && path.Count > 0)
        {
            CacheFlightPath(start, end, unit.isFlying, path, grid.GetMapHash());
        }

        return path;
    }

    private List<Vector2Int> ExecuteAStar(MapGrid grid, Vector2Int start, Vector2Int end, Unit unit)
    {
        var open = new BinaryHeapPriorityQueue<PathNode>();
        var nodes = new Dictionary<Vector2Int, PathNode>();
        var closed = new HashSet<Vector2Int>();

        var startNode = new PathNode(start) { g = 0, h = Heuristic(start, end) };
        open.Enqueue(startNode, startNode.f);
        nodes[start] = startNode;

        while (open.Count > 0)
        {
            var current = open.Dequeue();
            closed.Add(current.pos);

            if (current.pos == end)
            {
                return ReconstructPath(current);
            }

            foreach (var neighbor in grid.GetAdjacentTiles(current.pos))
            {
                if (closed.Contains(neighbor.position))
                    continue;

                if (!IsTileTraversable(unit, neighbor))
                    continue;

                var moveCost = CalculateMoveCost(unit, neighbor);
                var tentativeG = current.g + moveCost;

                if (!nodes.ContainsKey(neighbor.position))
                {
                    var neighborNode = new PathNode(neighbor.position)
                    {
                        g = tentativeG,
                        h = Heuristic(neighbor.position, end),
                        parent = current
                    };
                    nodes[neighbor.position] = neighborNode;
                    open.Enqueue(neighborNode, neighborNode.f);
                }
                else if (tentativeG < nodes[neighbor.position].g)
                {
                    var neighborNode = nodes[neighbor.position];
                    neighborNode.g = tentativeG;
                    neighborNode.parent = current;
                    nodes[neighbor.position] = neighborNode;

                    // 更新优先队列中的优先级
                    if (open.Contains(neighborNode))
                    {
                        open.UpdatePriority(neighborNode, neighborNode.f);
                    }
                    else
                    {
                        open.Enqueue(neighborNode, neighborNode.f);
                    }
                }
            }
        }

        return null; // 无路径
    }

    private float CalculateMoveCost(Unit unit, MapGrid.Tile tile)
    {
        float baseCost = 1f;

        if (unit.isFlying)
        {
            // 飞行单位的移动代价受 flightCostMultiplier 影响
            baseCost *= tile.flightCostMultiplier;

            // 考虑燃料消耗
            baseCost += tile.flightCostMultiplier * unit.fuelConsumptionPerTile * 0.1f;
        }

        return baseCost;
    }

    private string GetCacheKey(Vector2Int start, Vector2Int end, bool isFlying)
    {
        return $"{start.x}_{start.y}_{end.x}_{end.y}_{(isFlying ? "F" : "G")}";
    }

    private void CacheFlightPath(Vector2Int start, Vector2Int end, bool isFlying, List<Vector2Int> path, int mapHash)
    {
        // 限制缓存大小
        if (flightPathCache.Count >= MAX_CACHE_SIZE)
        {
            ClearOldestCache();
        }

        var cacheKey = GetCacheKey(start, end, isFlying);
        flightPathCache[cacheKey] = new CachedPath
        {
            path = new List<Vector2Int>(path),
            cacheTime = Time.time,
            mapHash = mapHash
        };
    }

    private void ClearOldestCache()
    {
        // 移除最旧的缓存项
        string oldestKey = null;
        float oldestTime = float.MaxValue;

        foreach (var kvp in flightPathCache)
        {
            if (kvp.Value.cacheTime < oldestTime)
            {
                oldestTime = kvp.Value.cacheTime;
                oldestKey = kvp.Key;
            }
        }

        if (oldestKey != null)
        {
            flightPathCache.Remove(oldestKey);
        }
    }

    /// <summary>
    /// 清理过期缓存（建议定期调用）
    /// </summary>
    public void CleanupExpiredCache(int currentMapHash)
    {
        var keysToRemove = new List<string>();
        float currentTime = Time.time;

        foreach (var kvp in flightPathCache)
        {
            if (!kvp.Value.IsValid(currentTime, currentMapHash))
            {
                keysToRemove.Add(kvp.Key);
            }
        }

        foreach (var key in keysToRemove)
        {
            flightPathCache.Remove(key);
        }
    }

    /// <summary>
    /// 地图变化时清空所有缓存
    /// </summary>
    public void ClearAllCache()
    {
        flightPathCache.Clear();
    }

    private bool IsTileTraversable(Unit unit, MapGrid.Tile tile)
    {
        if (tile.tileType == MapGrid.TileType.Unbuildable)
            return unit.isFlying && tile.airPassable;
        return !tile.isOccupied;
    }

    private float Heuristic(Vector2Int a, Vector2Int b)
    {
        // 使用曼哈顿距离作为启发式函数
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    private List<Vector2Int> ReconstructPath(PathNode node)
    {
        var path = new List<Vector2Int>();
        var current = node;

        while (current != null)
        {
            path.Add(current.pos);
            current = current.parent;
        }

        path.Reverse();
        return path;
    }

    // PathNode类
    public class PathNode
    {
        public Vector2Int pos;
        public float g = float.MaxValue;
        public float h = 0;
        public PathNode parent;
        public float f => g + h;

        public PathNode(Vector2Int position)
        {
            pos = position;
        }
    }
}
