// 文件: Assets/Scripts/PathfindingAStar.cs
// 说明: A* 寻路与二叉堆优先队列实现，包含飞行路径缓存逻辑。
// 注意: 算法对性能敏感，关键数据结构（优先队列、缓存）应避免在多线程中直接访问（当前为主线程使用）。

using System.Collections.Generic;
using UnityEngine;
using System;

/// <summary>
/// 高效的二叉堆优先队列实现，替换占位的SimplePriorityQueue
/// 使用对象池减少GC分配
/// </summary>
public class BinaryHeapPriorityQueue<T> where T : class
{
    private List<PriorityNode> heap;
    private Dictionary<T, int> itemIndexMap; // 用于快速查找item在堆中的位置
    
    // 对象池相关
    private static readonly Queue<BinaryHeapPriorityQueue<T>> pool = new Queue<BinaryHeapPriorityQueue<T>>();
    private static readonly object poolLock = new object();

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
    
    /// <summary>
    /// 从对象池获取优先队列实例
    /// </summary>
    public static BinaryHeapPriorityQueue<T> GetFromPool()
    {
        lock (poolLock)
        {
            if (pool.Count > 0)
            {
                var instance = pool.Dequeue();
                instance.Clear(); // 确保状态干净
                return instance;
            }
        }
        return new BinaryHeapPriorityQueue<T>();
    }
    
    /// <summary>
    /// 将实例返回到对象池
    /// </summary>
    public void ReturnToPool()
    {
        lock (poolLock)
        {
            if (pool.Count < 10) // 限制池大小
            {
                Clear();
                pool.Enqueue(this);
            }
        }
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
    // key: 起点_终点_类型(F/G)
    private Dictionary<string, CachedPath> flightPathCache = new Dictionary<string, CachedPath>();
    private const float CACHE_VALID_DURATION = 30f; // 缓存有效期（秒）
    private const int MAX_CACHE_SIZE = 1000;        // 最大缓存条目

    // 新增配置：
    // allowDiagonal: 是否允许八方向寻路
    public bool allowDiagonal = true;
    public float diagonalCostMultiplier = 1.41421356f; // sqrt(2)
    public bool preventCornerCutting = true; // 若为 true，斜向移动要求两个正交相邻格均可通行
    
    // 八方向移动代价矩阵
    public float[,] movementCostMatrix = new float[3, 3]
    {
        { 1.414f, 1.0f, 1.414f },  // 左上, 上, 右上
        { 1.0f,   0.0f, 1.0f },    // 左,  中心, 右
        { 1.414f, 1.0f, 1.414f }   // 左下, 下, 右下
    };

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

    // 示例：A* 寻路方法
    public List<Vector2Int> FindPath(MapGrid grid, Vector2Int start, Vector2Int goal)
    {
        // 调用完整实现，传入 null 表示没有具体单位（默认地面寻路）
        return ExecuteAStar(grid, start, goal, null);
    }

    private List<Vector2Int> ExecuteAStar(MapGrid grid, Vector2Int start, Vector2Int end, Unit unit)
    {
        var open = BinaryHeapPriorityQueue<PathNode>.GetFromPool();
        var nodes = new Dictionary<Vector2Int, PathNode>();
        var closed = new HashSet<Vector2Int>();
        
        try
        {

        var startNode = new PathNode(start) { g = 0, h = Heuristic(start, end) };
        open.Enqueue(startNode, startNode.f);
        nodes[start] = startNode;

        // 预计算邻居偏移（4方向或8方向）
        var ortho = new Vector2Int[] { new Vector2Int(1,0), new Vector2Int(-1,0), new Vector2Int(0,1), new Vector2Int(0,-1) };
        var diag = new Vector2Int[] { new Vector2Int(1,1), new Vector2Int(1,-1), new Vector2Int(-1,1), new Vector2Int(-1,-1) };

        while (open.Count > 0)
        {
            var current = open.Dequeue();
            closed.Add(current.pos);

            if (current.pos == end)
            {
                var result = ReconstructPath(current);
                open.ReturnToPool();
                return result;
            }

            // iterate orthogonal neighbors
            foreach (var d in ortho)
            {
                var np = current.pos + d;
                var neighborTile = grid.GetTile(np);
                if (neighborTile == null) continue;
                if (closed.Contains(np)) continue;
                if (!IsTileTraversable(unit, neighborTile)) continue;

                var moveCost = CalculateMoveCostWithMatrix(unit, neighborTile, d);
                var tentativeG = current.g + moveCost;

                if (!nodes.ContainsKey(np))
                {
                    var neighborNode = new PathNode(np)
                    {
                        g = tentativeG,
                        h = Heuristic(np, end),
                        parent = current
                    };
                    nodes[np] = neighborNode;
                    open.Enqueue(neighborNode, neighborNode.f);
                }
                else if (tentativeG < nodes[np].g)
                {
                    var neighborNode = nodes[np];
                    neighborNode.g = tentativeG;
                    neighborNode.parent = current;
                    nodes[np] = neighborNode;

                    if (open.Contains(neighborNode)) open.UpdatePriority(neighborNode, neighborNode.f);
                    else open.Enqueue(neighborNode, neighborNode.f);
                }
            }

            // iterate diagonal neighbors if allowed
            if (allowDiagonal)
            {
                foreach (var d in diag)
                {
                    var np = current.pos + d;
                    var neighborTile = grid.GetTile(np);
                    if (neighborTile == null) continue;
                    if (closed.Contains(np)) continue;

                    // corner cutting prevention: if either adjacent orthogonal tiles are untraversable, skip diagonal
                    if (preventCornerCutting)
                    {
                        var orth1 = grid.GetTile(current.pos + new Vector2Int(d.x, 0));
                        var orth2 = grid.GetTile(current.pos + new Vector2Int(0, d.y));
                        if (orth1 == null || orth2 == null) continue;
                        if (!IsTileTraversable(unit, orth1) || !IsTileTraversable(unit, orth2))
                            continue;
                    }

                    if (!IsTileTraversable(unit, neighborTile)) continue;

                    var moveCost = CalculateMoveCostWithMatrix(unit, neighborTile, d);
                    var tentativeG = current.g + moveCost;

                    if (!nodes.ContainsKey(np))
                    {
                        var neighborNode = new PathNode(np)
                        {
                            g = tentativeG,
                            h = Heuristic(np, end),
                            parent = current
                        };
                        nodes[np] = neighborNode;
                        open.Enqueue(neighborNode, neighborNode.f);
                    }
                    else if (tentativeG < nodes[np].g)
                    {
                        var neighborNode = nodes[np];
                        neighborNode.g = tentativeG;
                        neighborNode.parent = current;
                        nodes[np] = neighborNode;

                        if (open.Contains(neighborNode)) open.UpdatePriority(neighborNode, neighborNode.f);
                        else open.Enqueue(neighborNode, neighborNode.f);
                    }
                }
            }
        }

        return null; // 无路径
        }
        finally
        {
            // 确保优先队列被返回到对象池
            open.ReturnToPool();
        }
    }

    /// <summary>
    /// 获取邻居偏移（4方向或8方向）
    /// </summary>
    private List<Vector2Int> GetNeighborOffsets()
    {
        var offsets = new List<Vector2Int>();
        
        // 4方向移动
        offsets.Add(new Vector2Int(1, 0));   // 右
        offsets.Add(new Vector2Int(-1, 0));  // 左
        offsets.Add(new Vector2Int(0, 1));   // 上
        offsets.Add(new Vector2Int(0, -1));  // 下
        
        // 8方向移动（如果允许对角线）
        if (allowDiagonal)
        {
            offsets.Add(new Vector2Int(1, 1));   // 右上
            offsets.Add(new Vector2Int(1, -1));  // 右下
            offsets.Add(new Vector2Int(-1, 1));  // 左上
            offsets.Add(new Vector2Int(-1, -1)); // 左下
        }
        
        return offsets;
    }
    
    /// <summary>
    /// 检查是否为对角线移动
    /// </summary>
    private bool IsDiagonalMove(Vector2Int offset)
    {
        return Mathf.Abs(offset.x) == 1 && Mathf.Abs(offset.y) == 1;
    }
    
    /// <summary>
    /// 检查是否可以对角线移动（防止角落切割）
    /// </summary>
    private bool CanMoveDiagonally(Vector2Int currentPos, Vector2Int offset, MapGrid grid, Unit unit)
    {
        if (!preventCornerCutting) return true;
        
        // 检查两个相邻的正交格子是否可通行
        var corner1 = new Vector2Int(currentPos.x + offset.x, currentPos.y);
        var corner2 = new Vector2Int(currentPos.x, currentPos.y + offset.y);
        
        var cornerTile1 = grid.GetTile(corner1);
        var cornerTile2 = grid.GetTile(corner2);
        
        return cornerTile1 != null && cornerTile2 != null &&
               IsTileTraversable(unit, cornerTile1) && IsTileTraversable(unit, cornerTile2);
    }
    
    /// <summary>
    /// 使用代价矩阵计算移动代价
    /// </summary>
    private float CalculateMoveCostWithMatrix(Unit unit, MapGrid.Tile tile, Vector2Int offset)
    {
        float baseCost = CalculateMoveCost(unit, tile);
        
        // 使用代价矩阵
        int matrixX = offset.x + 1; // 转换为矩阵索引 (0,1,2)
        int matrixY = offset.y + 1;
        
        if (matrixX >= 0 && matrixX < 3 && matrixY >= 0 && matrixY < 3)
        {
            float matrixCost = movementCostMatrix[matrixY, matrixX];
            return baseCost * matrixCost;
        }
        
        // 回退到传统计算
        if (IsDiagonalMove(offset))
        {
            return baseCost * diagonalCostMultiplier;
        }
        
        return baseCost;
    }

    private float CalculateMoveCost(Unit unit, MapGrid.Tile tile)
    {
        float baseCost = 1f;

        // 基于 tile type 增加代价：例如障碍物/不可建造比空地代价高
        switch (tile.tileType)
        {
            case MapGrid.TileType.Empty:
                baseCost = 1f;
                break;
            case MapGrid.TileType.Resource:
                baseCost = 1.2f;
                break;
            case MapGrid.TileType.Barracks:
            case MapGrid.TileType.Base:
                baseCost = 1.1f;
                break;
            case MapGrid.TileType.Obstacle:
                baseCost = 5f; // 高代价，但如果可通行则付出代价
                break;
            case MapGrid.TileType.Unbuildable:
                // Unbuildable 通常不可通行，若 unit.isFlying 且 airPassable 则允许，但代价可能更高
                baseCost = tile.airPassable ? 1.5f * tile.flightCostMultiplier : 9999f;
                break;
            default:
                baseCost = 1f;
                break;
        }

        if (unit != null && unit.isFlying)
        {
            // 飞行单位在计算时以 flightCostMultiplier 影响为主
            baseCost *= tile.flightCostMultiplier;
            // 融合燃料消耗影响（示例）：燃料越紧张，代价可上升（这里为演示）
            float fuelFactor = (unit.maxFuel > 0) ? (1f + Mathf.Clamp01((unit.maxFuel - unit.fuel) / unit.maxFuel)) : 1f;
            baseCost *= fuelFactor;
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
        if (allowDiagonal)
        {
            // Octile 启发式（八方向）:
            // 设 dx = |ax-bx|, dy = |ay-by|
            // 先走 min(dx,dy) 次对角，再走 (max - min) 次直线 => 更贴近真实 8 方向代价
            int dx = Mathf.Abs(a.x - b.x);
            int dy = Mathf.Abs(a.y - b.y);
            int min = Math.Min(dx, dy);
            int max = Math.Max(dx, dy);
            float orthoCost = 1f; // 正交移动代价
            return min * diagonalCostMultiplier + (max - min) * orthoCost;
        }
        // 仅四方向时使用曼哈顿距离（与代价模型匹配）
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
