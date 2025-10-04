using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 通用对象池管理器
/// 统一管理所有类型的对象池，避免重复的对象池实现
/// </summary>
public class PoolManager : Singleton<PoolManager>
{
    private readonly Dictionary<string, ObjectPool> pools = new Dictionary<string, ObjectPool>();

    /// <summary>
    /// 创建对象池
    /// </summary>
    public void CreatePool(string poolName, GameObject prefab, int initialSize = 10, int maxSize = 100)
    {
        if (!pools.ContainsKey(poolName))
        {
            GameObject poolContainer = new GameObject($"Pool_{poolName}");
            poolContainer.transform.SetParent(transform);

            ObjectPool pool = new ObjectPool(prefab, initialSize, maxSize, poolContainer.transform);
            pools[poolName] = pool;
        }
    }

    /// <summary>
    /// 从对象池获取对象
    /// </summary>
    public GameObject Get(string poolName, Vector3 position = default, Quaternion rotation = default)
    {
        if (pools.ContainsKey(poolName))
        {
            GameObject obj = pools[poolName].Get();
            if (obj != null)
            {
                obj.transform.position = position;
                obj.transform.rotation = rotation;
                obj.SetActive(true);
                return obj;
            }
        }

        Debug.LogWarning($"对象池 '{poolName}' 不存在");
        return null;
    }

    /// <summary>
    /// 将对象返回对象池
    /// </summary>
    public void Return(string poolName, GameObject obj)
    {
        if (pools.ContainsKey(poolName) && obj != null)
        {
            obj.SetActive(false);
            pools[poolName].Return(obj);
        }
    }

    /// <summary>
    /// 清空指定对象池
    /// </summary>
    public void ClearPool(string poolName)
    {
        if (pools.ContainsKey(poolName))
        {
            pools[poolName].Clear();
            pools.Remove(poolName);
        }
    }

    /// <summary>
    /// 清空所有对象池
    /// </summary>
    public void ClearAllPools()
    {
        foreach (var pool in pools.Values)
        {
            pool.Clear();
        }
        pools.Clear();
    }

    /// <summary>
    /// 获取对象池信息
    /// </summary>
    public PoolInfo GetPoolInfo(string poolName)
    {
        if (pools.ContainsKey(poolName))
        {
            return pools[poolName].GetInfo();
        }
        return null;
    }

    /// <summary>
    /// 获取所有对象池信息
    /// </summary>
    public Dictionary<string, PoolInfo> GetAllPoolInfo()
    {
        Dictionary<string, PoolInfo> info = new Dictionary<string, PoolInfo>();
        foreach (var kvp in pools)
        {
            info[kvp.Key] = kvp.Value.GetInfo();
        }
        return info;
    }
}

/// <summary>
/// 对象池信息
/// </summary>
public class PoolInfo
{
    public int ActiveCount { get; set; }
    public int InactiveCount { get; set; }
    public int TotalCount => ActiveCount + InactiveCount;
    public int MaxSize { get; set; }
}

/// <summary>
/// 简单对象池实现
/// </summary>
public class ObjectPool
{
    private readonly GameObject prefab;
    private readonly int maxSize;
    private readonly Transform container;
    private readonly Queue<GameObject> availableObjects = new Queue<GameObject>();
    private readonly HashSet<GameObject> activeObjects = new HashSet<GameObject>();

    public ObjectPool(GameObject prefab, int initialSize, int maxSize, Transform container)
    {
        this.prefab = prefab;
        this.maxSize = maxSize;
        this.container = container;

        // 预创建对象
        for (int i = 0; i < initialSize; i++)
        {
            CreateNewObject();
        }
    }

    public GameObject Get()
    {
        GameObject obj;
        if (availableObjects.Count > 0)
        {
            obj = availableObjects.Dequeue();
        }
        else if (activeObjects.Count < maxSize)
        {
            obj = CreateNewObject();
        }
        else
        {
            // 达到最大容量，返回null
            return null;
        }

        activeObjects.Add(obj);
        return obj;
    }

    public void Return(GameObject obj)
    {
        if (activeObjects.Contains(obj))
        {
            activeObjects.Remove(obj);
            availableObjects.Enqueue(obj);
            obj.transform.SetParent(container);
        }
    }

    public void Clear()
    {
        foreach (GameObject obj in activeObjects)
        {
            if (obj != null)
            {
                Object.Destroy(obj);
            }
        }
        activeObjects.Clear();

        foreach (GameObject obj in availableObjects)
        {
            if (obj != null)
            {
                Object.Destroy(obj);
            }
        }
        availableObjects.Clear();
    }

    public PoolInfo GetInfo()
    {
        return new PoolInfo
        {
            ActiveCount = activeObjects.Count,
            InactiveCount = availableObjects.Count,
            MaxSize = maxSize
        };
    }

    private GameObject CreateNewObject()
    {
        GameObject obj = Object.Instantiate(prefab, container);
        obj.SetActive(false);
        availableObjects.Enqueue(obj);
        return obj;
    }
}

/// <summary>
/// 对象池常量
/// 统一管理对象池名称
/// </summary>
public static class PoolNames
{
    // 单位对象池
    public const string Units = "units";
    public const string Projectiles = "projectiles";
    public const string Effects = "effects";

    // 建筑对象池
    public const string Buildings = "buildings";
    public const string ConstructionEffects = "construction_effects";

    // UI对象池
    public const string Notifications = "notifications";
    public const string FloatingText = "floating_text";
    public const string UIEffects = "ui_effects";

    // 其他
    public const string Particles = "particles";
    public const string AudioSources = "audio_sources";
}