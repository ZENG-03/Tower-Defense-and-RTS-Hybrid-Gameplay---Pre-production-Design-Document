using UnityEngine;
using System.Collections.Generic;
using System;

namespace TD_RTS.Core
{
    /// <summary>
    /// 空间哈希系统 - 用于高效的空间查询和碰撞检测
    /// </summary>
    public class SpatialHashSystem : MonoBehaviour
    {
        [Header("空间哈希配置")]
        public float cellSize = 10f;
        public int maxObjectsPerCell = 100;
        public bool enableDebugVisualization = false;
        
        [Header("性能统计")]
        public bool enablePerformanceStats = true;
        public int totalObjects = 0;
        public int totalCells = 0;
        public int maxObjectsInCell = 0;
        public float averageObjectsPerCell = 0f;
        
        // 空间哈希表
        private Dictionary<Vector2Int, HashSet<GameObject>> spatialHash = new Dictionary<Vector2Int, HashSet<GameObject>>();
        private Dictionary<GameObject, Vector2Int> objectToCell = new Dictionary<GameObject, Vector2Int>();
        
        // 性能统计
        private int queryCount = 0;
        private float totalQueryTime = 0f;
        private int insertCount = 0;
        private int removeCount = 0;
        
        // 单例
        public static SpatialHashSystem Instance { get; private set; }
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Update()
        {
            if (enablePerformanceStats)
            {
                UpdatePerformanceStats();
            }
        }
        
        /// <summary>
        /// 添加对象到空间哈希
        /// </summary>
        public void AddObject(GameObject obj)
        {
            if (obj == null) return;
            
            Vector2Int cell = WorldToCell(obj.transform.position);
            
            // 如果对象已存在，先移除
            if (objectToCell.ContainsKey(obj))
            {
                RemoveObject(obj);
            }
            
            // 添加到新单元格
            if (!spatialHash.ContainsKey(cell))
            {
                spatialHash[cell] = new HashSet<GameObject>();
            }
            
            spatialHash[cell].Add(obj);
            objectToCell[obj] = cell;
            
            insertCount++;
            totalObjects++;
        }
        
        /// <summary>
        /// 从空间哈希移除对象
        /// </summary>
        public void RemoveObject(GameObject obj)
        {
            if (obj == null || !objectToCell.ContainsKey(obj)) return;
            
            Vector2Int cell = objectToCell[obj];
            
            if (spatialHash.ContainsKey(cell))
            {
                spatialHash[cell].Remove(obj);
                
                // 如果单元格为空，移除它
                if (spatialHash[cell].Count == 0)
                {
                    spatialHash.Remove(cell);
                }
            }
            
            objectToCell.Remove(obj);
            removeCount++;
            totalObjects--;
        }
        
        /// <summary>
        /// 更新对象位置
        /// </summary>
        public void UpdateObject(GameObject obj)
        {
            if (obj == null) return;
            
            Vector2Int newCell = WorldToCell(obj.transform.position);
            
            if (objectToCell.ContainsKey(obj))
            {
                Vector2Int oldCell = objectToCell[obj];
                
                // 如果单元格没有变化，不需要更新
                if (oldCell == newCell) return;
                
                // 从旧单元格移除
                if (spatialHash.ContainsKey(oldCell))
                {
                    spatialHash[oldCell].Remove(obj);
                    if (spatialHash[oldCell].Count == 0)
                    {
                        spatialHash.Remove(oldCell);
                    }
                }
            }
            
            // 添加到新单元格
            if (!spatialHash.ContainsKey(newCell))
            {
                spatialHash[newCell] = new HashSet<GameObject>();
            }
            
            spatialHash[newCell].Add(obj);
            objectToCell[obj] = newCell;
        }
        
        /// <summary>
        /// 获取指定位置附近的对象
        /// </summary>
        public List<GameObject> GetNearbyObjects(Vector3 position, float radius)
        {
            float startTime = Time.realtimeSinceStartup;
            queryCount++;
            
            List<GameObject> result = new List<GameObject>();
            Vector2Int centerCell = WorldToCell(position);
            
            // 计算需要检查的单元格范围
            int cellRadius = Mathf.CeilToInt(radius / cellSize);
            
            for (int x = centerCell.x - cellRadius; x <= centerCell.x + cellRadius; x++)
            {
                for (int y = centerCell.y - cellRadius; y <= centerCell.y + cellRadius; y++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    
                    if (spatialHash.ContainsKey(cell))
                    {
                        foreach (GameObject obj in spatialHash[cell])
                        {
                            if (obj != null && Vector3.Distance(obj.transform.position, position) <= radius)
                            {
                                result.Add(obj);
                            }
                        }
                    }
                }
            }
            
            totalQueryTime += Time.realtimeSinceStartup - startTime;
            return result;
        }
        
        /// <summary>
        /// 获取指定位置附近指定类型的对象
        /// </summary>
        public List<T> GetNearbyObjects<T>(Vector3 position, float radius) where T : Component
        {
            List<GameObject> nearbyObjects = GetNearbyObjects(position, radius);
            List<T> result = new List<T>();
            
            foreach (GameObject obj in nearbyObjects)
            {
                T component = obj.GetComponent<T>();
                if (component != null)
                {
                    result.Add(component);
                }
            }
            
            return result;
        }
        
        /// <summary>
        /// 获取指定位置附近指定层级的对象
        /// </summary>
        public List<GameObject> GetNearbyObjects(Vector3 position, float radius, LayerMask layerMask)
        {
            List<GameObject> nearbyObjects = GetNearbyObjects(position, radius);
            List<GameObject> result = new List<GameObject>();
            
            foreach (GameObject obj in nearbyObjects)
            {
                if ((layerMask & (1 << obj.layer)) != 0)
                {
                    result.Add(obj);
                }
            }
            
            return result;
        }
        
        /// <summary>
        /// 检查指定位置是否有对象
        /// </summary>
        public bool HasObjectAt(Vector3 position, float radius = 0.1f)
        {
            List<GameObject> nearbyObjects = GetNearbyObjects(position, radius);
            return nearbyObjects.Count > 0;
        }
        
        /// <summary>
        /// 获取指定位置的对象数量
        /// </summary>
        public int GetObjectCount(Vector3 position, float radius)
        {
            return GetNearbyObjects(position, radius).Count;
        }
        
        /// <summary>
        /// 清空所有对象
        /// </summary>
        public void Clear()
        {
            spatialHash.Clear();
            objectToCell.Clear();
            totalObjects = 0;
        }
        
        /// <summary>
        /// 世界坐标转单元格坐标
        /// </summary>
        private Vector2Int WorldToCell(Vector3 worldPos)
        {
            return new Vector2Int(
                Mathf.FloorToInt(worldPos.x / cellSize),
                Mathf.FloorToInt(worldPos.z / cellSize)
            );
        }
        
        /// <summary>
        /// 单元格坐标转世界坐标
        /// </summary>
        private Vector3 CellToWorld(Vector2Int cell)
        {
            return new Vector3(
                cell.x * cellSize + cellSize * 0.5f,
                0f,
                cell.y * cellSize + cellSize * 0.5f
            );
        }
        
        /// <summary>
        /// 更新性能统计
        /// </summary>
        private void UpdatePerformanceStats()
        {
            totalCells = spatialHash.Count;
            maxObjectsInCell = 0;
            int totalObjectsInCells = 0;
            
            foreach (var cell in spatialHash.Values)
            {
                maxObjectsInCell = Mathf.Max(maxObjectsInCell, cell.Count);
                totalObjectsInCells += cell.Count;
            }
            
            averageObjectsPerCell = totalCells > 0 ? (float)totalObjectsInCells / totalCells : 0f;
        }
        
        /// <summary>
        /// 获取性能统计信息
        /// </summary>
        public string GetPerformanceStats()
        {
            float avgQueryTime = queryCount > 0 ? totalQueryTime / queryCount : 0f;
            
            return $"空间哈希性能统计:\n" +
                   $"总对象数: {totalObjects}\n" +
                   $"总单元格数: {totalCells}\n" +
                   $"最大单元格对象数: {maxObjectsInCell}\n" +
                   $"平均单元格对象数: {averageObjectsPerCell:F2}\n" +
                   $"查询次数: {queryCount}\n" +
                   $"平均查询时间: {avgQueryTime * 1000f:F2}ms\n" +
                   $"插入次数: {insertCount}\n" +
                   $"移除次数: {removeCount}";
        }
        
        /// <summary>
        /// 重置性能统计
        /// </summary>
        public void ResetPerformanceStats()
        {
            queryCount = 0;
            totalQueryTime = 0f;
            insertCount = 0;
            removeCount = 0;
        }
        
        /// <summary>
        /// 获取调试信息
        /// </summary>
        public string GetDebugInfo()
        {
            var info = new System.Text.StringBuilder();
            info.AppendLine("=== 空间哈希调试信息 ===");
            info.AppendLine($"单元格大小: {cellSize}");
            info.AppendLine($"总对象数: {totalObjects}");
            info.AppendLine($"总单元格数: {totalCells}");
            
            if (spatialHash.Count > 0)
            {
                info.AppendLine("\n单元格分布:");
                foreach (var kvp in spatialHash)
                {
                    info.AppendLine($"  单元格 {kvp.Key}: {kvp.Value.Count} 个对象");
                }
            }
            
            return info.ToString();
        }
        
        private void OnDrawGizmos()
        {
            if (!enableDebugVisualization) return;
            
            // 绘制单元格网格
            Gizmos.color = Color.gray;
            Vector3 cameraPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            float drawRadius = 50f;
            
            Vector2Int minCell = WorldToCell(cameraPos - Vector3.one * drawRadius);
            Vector2Int maxCell = WorldToCell(cameraPos + Vector3.one * drawRadius);
            
            for (int x = minCell.x; x <= maxCell.x; x++)
            {
                for (int y = minCell.y; y <= maxCell.y; y++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    Vector3 worldPos = CellToWorld(cell);
                    
                    // 绘制单元格边界
                    Gizmos.DrawWireCube(worldPos, new Vector3(cellSize, 0.1f, cellSize));
                    
                    // 如果有对象，用不同颜色显示
                    if (spatialHash.ContainsKey(cell))
                    {
                        Gizmos.color = Color.red;
                        Gizmos.DrawCube(worldPos, new Vector3(cellSize * 0.8f, 0.05f, cellSize * 0.8f));
                        Gizmos.color = Color.gray;
                    }
                }
            }
        }
    }
}
