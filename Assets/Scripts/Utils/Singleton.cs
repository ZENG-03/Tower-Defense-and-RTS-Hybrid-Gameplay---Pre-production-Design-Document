using UnityEngine;

/// <summary>
/// 通用单例基类
/// 提供标准的单例模式实现，避免重复代码
/// </summary>
public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
{
    private static T _instance;
    private static readonly object _lock = new object();

    public static T Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (_lock)
                {
                    if (_instance == null)
                    {
                        _instance = FindObjectOfType<T>();
                        if (_instance == null)
                        {
                            GameObject go = new GameObject(typeof(T).Name);
                            _instance = go.AddComponent<T>();
                        }
                    }
                }
            }
            return _instance;
        }
    }

    protected virtual void Awake()
    {
        if (_instance == null)
        {
            _instance = this as T;
            DontDestroyOnLoad(gameObject);
            OnInitialize();
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }

    protected virtual void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
            OnCleanup();
        }
    }

    /// <summary>
    /// 子类重写此方法进行初始化
    /// </summary>
    protected virtual void OnInitialize() { }

    /// <summary>
    /// 子类重写此方法进行清理
    /// </summary>
    protected virtual void OnCleanup() { }
}

/// <summary>
/// 持久化单例基类（支持数据保存/加载）
/// </summary>
public abstract class PersistentSingleton<T> : Singleton<T> where T : PersistentSingleton<T>
{
    protected virtual void OnEnable()
    {
        LoadData();
    }

    protected virtual void OnDisable()
    {
        SaveData();
    }

    /// <summary>
    /// 保存数据
    /// </summary>
    protected abstract void SaveData();

    /// <summary>
    /// 加载数据
    /// </summary>
    protected abstract void LoadData();
}