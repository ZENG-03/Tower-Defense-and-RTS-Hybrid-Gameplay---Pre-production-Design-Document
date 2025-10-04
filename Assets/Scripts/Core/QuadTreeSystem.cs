using UnityEngine;
using System.Collections.Generic;
using System;

namespace TD_RTS.Core
{
    /// <summary>
    /// 四叉树系统 - 用于高效的空间查询和碰撞检测
    /// </summary>
    public class QuadTreeSystem : MonoBehaviour
    {
        [Header("四叉树配置")]
        public float worldSize = 1000f;
        public int maxObjectsPerNode = 10;
        public int maxDepth = 8;
        public bool enableDebugVisualization = false;
        
        [Header("性能统计")]
        public bool enablePerformanceStats = true;
        public int totalObjects = 0;
        public int totalNodes = 0;
        public int maxDepthReached = 0;
        
        // 四叉树根节点
        private QuadTreeNode rootNode;
        
        // 性能统计
        private int queryCount = 0;
        private float totalQueryTime = 0f;
        private int insertCount = 0;
        private int removeCount = 0;
        
        // 单例
        public static QuadTreeSystem Instance { get; private set; }
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeQuadTree();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void InitializeQuadTree()
        {
            rootNode = new QuadTreeNode(new Rect(-worldSize * 0.5f, -worldSize * 0.5f, worldSize, worldSize), 0, maxDepth, maxObjectsPerNode);
        }
        
        private void Update()
        {
            if (enablePerformanceStats)
            {
                UpdatePerformanceStats();
            }
        }
        
        /// <summary>
        /// 添加对象到四叉树
        /// </summary>
        public void AddObject(GameObject obj)
        {
            if (obj == null) return;
            
            Vector3 pos = obj.transform.position;
            Rect bounds = new Rect(pos.x - 0.5f, pos.z - 0.5f, 1f, 1f);
            
            if (rootNode.Insert(obj, bounds))
            {
                insertCount++;
                totalObjects++;
            }
        }
        
        /// <summary>
        /// 从四叉树移除对象
        /// </summary>
        public void RemoveObject(GameObject obj)
        {
            if (obj == null) return;
            
            if (rootNode.Remove(obj))
            {
                removeCount++;
                totalObjects--;
            }
        }
        
        /// <summary>
        /// 更新对象位置
        /// </summary>
        public void UpdateObject(GameObject obj)
        {
            if (obj == null) return;
            
            // 先移除再添加
            RemoveObject(obj);
            AddObject(obj);
        }
        
        /// <summary>
        /// 获取指定区域内的对象
        /// </summary>
        public List<GameObject> GetObjectsInArea(Rect area)
        {
            float startTime = Time.realtimeSinceStartup;
            queryCount++;
            
            List<GameObject> result = new List<GameObject>();
            rootNode.Query(area, result);
            
            totalQueryTime += Time.realtimeSinceStartup - startTime;
            return result;
        }
        
        /// <summary>
        /// 获取指定位置附近的对象
        /// </summary>
        public List<GameObject> GetNearbyObjects(Vector3 position, float radius)
        {
            Rect area = new Rect(position.x - radius, position.z - radius, radius * 2f, radius * 2f);
            List<GameObject> objectsInArea = GetObjectsInArea(area);
            
            // 精确距离过滤
            List<GameObject> result = new List<GameObject>();
            foreach (GameObject obj in objectsInArea)
            {
                if (obj != null && Vector3.Distance(obj.transform.position, position) <= radius)
                {
                    result.Add(obj);
                }
            }
            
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
        /// 清空所有对象
        /// </summary>
        public void Clear()
        {
            rootNode.Clear();
            totalObjects = 0;
        }
        
        /// <summary>
        /// 更新性能统计
        /// </summary>
        private void UpdatePerformanceStats()
        {
            totalNodes = rootNode.GetNodeCount();
            maxDepthReached = rootNode.GetMaxDepth();
        }
        
        /// <summary>
        /// 获取性能统计信息
        /// </summary>
        public string GetPerformanceStats()
        {
            float avgQueryTime = queryCount > 0 ? totalQueryTime / queryCount : 0f;
            
            return $"四叉树性能统计:\n" +
                   $"总对象数: {totalObjects}\n" +
                   $"总节点数: {totalNodes}\n" +
                   $"最大深度: {maxDepthReached}\n" +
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
        
        private void OnDrawGizmos()
        {
            if (!enableDebugVisualization || rootNode == null) return;
            
            rootNode.DrawGizmos();
        }
    }
    
    /// <summary>
    /// 四叉树节点
    /// </summary>
    public class QuadTreeNode
    {
        private Rect bounds;
        private int depth;
        private int maxDepth;
        private int maxObjectsPerNode;
        
        private List<GameObject> objects;
        private QuadTreeNode[] children;
        private bool isLeaf;
        
        public QuadTreeNode(Rect bounds, int depth, int maxDepth, int maxObjectsPerNode)
        {
            this.bounds = bounds;
            this.depth = depth;
            this.maxDepth = maxDepth;
            this.maxObjectsPerNode = maxObjectsPerNode;
            this.objects = new List<GameObject>();
            this.children = new QuadTreeNode[4];
            this.isLeaf = true;
        }
        
        public bool Insert(GameObject obj, Rect objBounds)
        {
            // 检查对象是否在节点范围内
            if (!bounds.Overlaps(objBounds))
            {
                return false;
            }
            
            // 如果是叶子节点且未达到最大对象数
            if (isLeaf && objects.Count < maxObjectsPerNode)
            {
                objects.Add(obj);
                return true;
            }
            
            // 如果达到最大深度，强制插入
            if (depth >= maxDepth)
            {
                objects.Add(obj);
                return true;
            }
            
            // 如果不是叶子节点，尝试插入到子节点
            if (!isLeaf)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (children[i].Insert(obj, objBounds))
                    {
                        return true;
                    }
                }
                return false;
            }
            
            // 需要分割节点
            Subdivide();
            
            // 将现有对象重新分配到子节点
            for (int i = objects.Count - 1; i >= 0; i--)
            {
                GameObject existingObj = objects[i];
                Vector3 pos = existingObj.transform.position;
                Rect existingBounds = new Rect(pos.x - 0.5f, pos.z - 0.5f, 1f, 1f);
                
                bool inserted = false;
                for (int j = 0; j < 4; j++)
                {
                    if (children[j].Insert(existingObj, existingBounds))
                    {
                        inserted = true;
                        break;
                    }
                }
                
                if (inserted)
                {
                    objects.RemoveAt(i);
                }
            }
            
            // 尝试插入新对象到子节点
            for (int i = 0; i < 4; i++)
            {
                if (children[i].Insert(obj, objBounds))
                {
                    return true;
                }
            }
            
            // 如果无法插入到子节点，插入到当前节点
            objects.Add(obj);
            return true;
        }
        
        public bool Remove(GameObject obj)
        {
            if (objects.Contains(obj))
            {
                objects.Remove(obj);
                return true;
            }
            
            if (!isLeaf)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (children[i].Remove(obj))
                    {
                        return true;
                    }
                }
            }
            
            return false;
        }
        
        public void Query(Rect queryArea, List<GameObject> result)
        {
            if (!bounds.Overlaps(queryArea))
            {
                return;
            }
            
            // 添加当前节点的对象
            foreach (GameObject obj in objects)
            {
                if (obj != null)
                {
                    Vector3 pos = obj.transform.position;
                    Rect objBounds = new Rect(pos.x - 0.5f, pos.z - 0.5f, 1f, 1f);
                    if (queryArea.Overlaps(objBounds))
                    {
                        result.Add(obj);
                    }
                }
            }
            
            // 查询子节点
            if (!isLeaf)
            {
                for (int i = 0; i < 4; i++)
                {
                    children[i].Query(queryArea, result);
                }
            }
        }
        
        public void Clear()
        {
            objects.Clear();
            
            if (!isLeaf)
            {
                for (int i = 0; i < 4; i++)
                {
                    children[i].Clear();
                    children[i] = null;
                }
                isLeaf = true;
            }
        }
        
        private void Subdivide()
        {
            if (!isLeaf) return;
            
            float halfWidth = bounds.width * 0.5f;
            float halfHeight = bounds.height * 0.5f;
            float x = bounds.x;
            float y = bounds.y;
            
            children[0] = new QuadTreeNode(new Rect(x, y, halfWidth, halfHeight), depth + 1, maxDepth, maxObjectsPerNode);
            children[1] = new QuadTreeNode(new Rect(x + halfWidth, y, halfWidth, halfHeight), depth + 1, maxDepth, maxObjectsPerNode);
            children[2] = new QuadTreeNode(new Rect(x, y + halfHeight, halfWidth, halfHeight), depth + 1, maxDepth, maxObjectsPerNode);
            children[3] = new QuadTreeNode(new Rect(x + halfWidth, y + halfHeight, halfWidth, halfHeight), depth + 1, maxDepth, maxObjectsPerNode);
            
            isLeaf = false;
        }
        
        public int GetNodeCount()
        {
            int count = 1;
            if (!isLeaf)
            {
                for (int i = 0; i < 4; i++)
                {
                    count += children[i].GetNodeCount();
                }
            }
            return count;
        }
        
        public int GetMaxDepth()
        {
            int maxDepth = depth;
            if (!isLeaf)
            {
                for (int i = 0; i < 4; i++)
                {
                    maxDepth = Mathf.Max(maxDepth, children[i].GetMaxDepth());
                }
            }
            return maxDepth;
        }
        
        public void DrawGizmos()
        {
            // 绘制节点边界
            Gizmos.color = Color.white;
            Vector3 center = new Vector3(bounds.center.x, 0, bounds.center.y);
            Vector3 size = new Vector3(bounds.width, 0.1f, bounds.height);
            Gizmos.DrawWireCube(center, size);
            
            // 绘制对象
            if (objects.Count > 0)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawCube(center, new Vector3(bounds.width * 0.8f, 0.05f, bounds.height * 0.8f));
            }
            
            // 绘制子节点
            if (!isLeaf)
            {
                for (int i = 0; i < 4; i++)
                {
                    children[i].DrawGizmos();
                }
            }
        }
    }
}
