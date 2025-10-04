using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 系统初始化管理器
/// 统一管理所有游戏系统的初始化顺序和依赖关系
/// </summary>
public class InitializationManager : Singleton<InitializationManager>
{
    [Header("初始化配置")]
    public bool autoInitialize = true;
    public float initializationDelay = 0.1f;

    private readonly List<SystemInitializer> initializers = new List<SystemInitializer>();
    private readonly Dictionary<string, bool> initializationStatus = new Dictionary<string, bool>();

    protected override void OnInitialize()
    {
        RegisterSystemInitializers();
    }

    void Start()
    {
        if (autoInitialize)
        {
            StartCoroutine(InitializeSystems());
        }
    }

    /// <summary>
    /// 注册所有系统初始化器
    /// </summary>
    private void RegisterSystemInitializers()
    {
        // 核心系统（优先级1）
        RegisterInitializer(new SystemInitializer("SaveSystem", 1, () => SaveSystem.Instance != null));
        RegisterInitializer(new SystemInitializer("DataManager", 1, () => DataManager.Instance != null));

        // 资源和配置系统（优先级2）
        RegisterInitializer(new SystemInitializer("ResourceManager", 2, InitializeResourceManager));
        RegisterInitializer(new SystemInitializer("CurrencySystem", 2, InitializeCurrencySystem));

        // 游戏逻辑系统（优先级3）
        RegisterInitializer(new SystemInitializer("UnitManager", 3, InitializeUnitManager));
        RegisterInitializer(new SystemInitializer("BuildingManager", 3, InitializeBuildingManager));
        RegisterInitializer(new SystemInitializer("CombatSystem", 3, InitializeCombatSystem));

        // 游戏玩法系统（优先级4）
        RegisterInitializer(new SystemInitializer("InventorySystem", 4, InitializeInventorySystem));
        RegisterInitializer(new SystemInitializer("QuestSystem", 4, InitializeQuestSystem));
        RegisterInitializer(new SystemInitializer("AchievementSystem", 4, InitializeAchievementSystem));

        // UI系统（优先级5）
        RegisterInitializer(new SystemInitializer("UIManager", 5, InitializeUIManager));
        RegisterInitializer(new SystemInitializer("NotificationSystem", 5, InitializeNotificationSystem));

        // 辅助系统（优先级6）
        RegisterInitializer(new SystemInitializer("SoundSystem", 6, InitializeSoundSystem));
        RegisterInitializer(new SystemInitializer("WeatherSystem", 6, InitializeWeatherSystem));
    }

    /// <summary>
    /// 注册初始化器
    /// </summary>
    public void RegisterInitializer(SystemInitializer initializer)
    {
        initializers.Add(initializer);
        initializers.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    /// <summary>
    /// 初始化所有系统
    /// </summary>
    private System.Collections.IEnumerator InitializeSystems()
    {
        Debug.Log("开始系统初始化...");

        foreach (var initializer in initializers)
        {
            if (!initializationStatus.ContainsKey(initializer.SystemName))
            {
                Debug.Log($"初始化系统: {initializer.SystemName}");

                try
                {
                    bool success = initializer.InitializeAction();
                    initializationStatus[initializer.SystemName] = success;

                    if (success)
                    {
                        Debug.Log($"✓ {initializer.SystemName} 初始化成功");
                    }
                    else
                    {
                        Debug.LogError($"✗ {initializer.SystemName} 初始化失败");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"✗ {initializer.SystemName} 初始化异常: {e.Message}");
                    initializationStatus[initializer.SystemName] = false;
                }

                yield return new WaitForSeconds(initializationDelay);
            }
        }

        Debug.Log("系统初始化完成");
        EventManager.Trigger(GameEvents.GameStarted);
    }

    /// <summary>
    /// 检查系统是否已初始化
    /// </summary>
    public bool IsSystemInitialized(string systemName)
    {
        return initializationStatus.ContainsKey(systemName) && initializationStatus[systemName];
    }

    /// <summary>
    /// 获取初始化状态
    /// </summary>
    public Dictionary<string, bool> GetInitializationStatus()
    {
        return new Dictionary<string, bool>(initializationStatus);
    }

    // 各个系统的初始化方法
    private bool InitializeResourceManager()
    {
        // 查找或创建ResourceManager
        var resourceManager = FindObjectOfType<Gameplay.ResourceManager>();
        if (resourceManager == null)
        {
            GameObject go = new GameObject("ResourceManager");
            resourceManager = go.AddComponent<Gameplay.ResourceManager>();
        }
        resourceManager.Initialize();
        return true;
    }

    private bool InitializeCurrencySystem()
    {
        return CurrencySystem.Instance != null;
    }

    private bool InitializeUnitManager()
    {
        var unitManager = FindObjectOfType<Gameplay.UnitManager>();
        if (unitManager == null)
        {
            GameObject go = new GameObject("UnitManager");
            unitManager = go.AddComponent<Gameplay.UnitManager>();
        }
        unitManager.Initialize();
        return true;
    }

    private bool InitializeBuildingManager()
    {
        var buildingManager = FindObjectOfType<Gameplay.BuildingManager>();
        if (buildingManager == null)
        {
            GameObject go = new GameObject("BuildingManager");
            buildingManager = go.AddComponent<Gameplay.BuildingManager>();
        }
        buildingManager.Initialize();
        return true;
    }

    private bool InitializeCombatSystem()
    {
        return CombatSystem.Instance != null;
    }

    private bool InitializeInventorySystem()
    {
        return InventorySystem.Instance != null;
    }

    private bool InitializeQuestSystem()
    {
        return QuestSystem.Instance != null;
    }

    private bool InitializeAchievementSystem()
    {
        return AchievementSystem.Instance != null;
    }

    private bool InitializeUIManager()
    {
        var uiManager = FindObjectOfType<UIManager>();
        return uiManager != null;
    }

    private bool InitializeNotificationSystem()
    {
        return NotificationSystem.Instance != null;
    }

    private bool InitializeSoundSystem()
    {
        return SoundSystem.Instance != null;
    }

    private bool InitializeWeatherSystem()
    {
        return WeatherSystem.Instance != null;
    }
}

/// <summary>
/// 系统初始化器
/// </summary>
public class SystemInitializer
{
    public string SystemName { get; private set; }
    public int Priority { get; private set; }
    public System.Func<bool> InitializeAction { get; private set; }

    public SystemInitializer(string systemName, int priority, System.Func<bool> initializeAction)
    {
        SystemName = systemName;
        Priority = priority;
        InitializeAction = initializeAction;
    }
}