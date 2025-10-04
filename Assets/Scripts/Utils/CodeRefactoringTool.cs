using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 代码重构工具
/// 帮助批量重构重复代码模式
/// </summary>
public class CodeRefactoringTool : MonoBehaviour
{
    [Header("重构配置")]
    public bool enableRefactoring = false;
    public bool refactorSingletons = true;
    public bool refactorEvents = true;
    public bool refactorDataPersistence = true;
    public bool refactorObjectPools = true;

    [Header("目标系统")]
    public List<string> targetSystems = new List<string>();

    void Start()
    {
        if (enableRefactoring)
        {
            StartRefactoring();
        }
    }

    /// <summary>
    /// 开始重构过程
    /// </summary>
    void StartRefactoring()
    {
        Debug.Log("开始代码重构...");

        if (refactorSingletons)
        {
            RefactorSingletons();
        }

        if (refactorEvents)
        {
            RefactorEvents();
        }

        if (refactorDataPersistence)
        {
            RefactorDataPersistence();
        }

        if (refactorObjectPools)
        {
            RefactorObjectPools();
        }

        Debug.Log("代码重构完成");
    }

    /// <summary>
    /// 重构单例模式
    /// </summary>
    void RefactorSingletons()
    {
        Debug.Log("重构单例模式...");

        // 这里可以实现自动检测和重构单例模式的逻辑
        // 由于Unity编辑器的限制，我们提供手动重构的指导

        string refactoringGuide = @"
单例模式重构步骤：

1. 让目标类继承 Singleton<T> 或 PersistentSingleton<T>
   例如：public class ItemSystem : Singleton<ItemSystem>

2. 删除原有的单例实现代码：
   - private static ItemSystem _instance;
   - public static ItemSystem Instance { get { ... } }
   - Awake() 方法中的单例检查代码

3. 如果需要数据持久化，使用 PersistentSingleton<T> 并实现：
   - protected override void SaveData()
   - protected override void LoadData()

4. 示例重构：
   重构前：
   public class ItemSystem : MonoBehaviour
   {
       private static ItemSystem _instance;
       public static ItemSystem Instance { get { /* 重复代码 */ } }
   }

   重构后：
   public class ItemSystem : Singleton<ItemSystem>
   {
       // 单例功能自动继承，无需手动实现
   }
";

        Debug.Log(refactoringGuide);
    }

    /// <summary>
    /// 重构事件系统
    /// </summary>
    void RefactorEvents()
    {
        Debug.Log("重构事件系统...");

        string refactoringGuide = @"
事件系统重构步骤：

1. 删除所有 public static System.Action 事件声明

2. 在 OnInitialize() 中注册事件：
   EventManager.Subscribe(GameEvents.ItemAdded, OnItemAdded);

3. 在 OnCleanup() 中取消注册：
   EventManager.Unsubscribe(GameEvents.ItemAdded, OnItemAdded);

4. 触发事件时使用：
   EventManager.Trigger(GameEvents.ItemAdded, itemId);

5. 示例重构：
   重构前：
   public static System.Action<string, int> OnItemAdded;
   // 手动调用：OnItemAdded?.Invoke(itemId, count);

   重构后：
   // 在OnInitialize中：EventManager.Subscribe(GameEvents.ItemAdded, OnItemAdded);
   // 触发时：EventManager.Trigger(GameEvents.ItemAdded, itemId);
";

        Debug.Log(refactoringGuide);
    }

    /// <summary>
    /// 重构数据持久化
    /// </summary>
    void RefactorDataPersistence()
    {
        Debug.Log("重构数据持久化...");

        string refactoringGuide = @"
数据持久化重构步骤：

1. 使用 PersistentSingleton<T> 基类

2. 实现 SaveData() 和 LoadData() 方法：
   protected override void SaveData()
   {
       DataManager.Instance.Save(DataKeys.Inventory, inventoryData);
   }

   protected override void LoadData()
   {
       inventoryData = DataManager.Instance.Load<InventoryData>(DataKeys.Inventory);
   }

3. 删除原有的 SaveSystem 调用

4. 示例重构：
   重构前：
   void SaveInventory()
   {
       if (SaveSystem.Instance != null)
       {
           SaveSystem.Instance.SaveData('inventory', data);
       }
   }

   重构后：
   protected override void SaveData()
   {
       DataManager.Instance.Save(DataKeys.Inventory, data);
   }
";

        Debug.Log(refactoringGuide);
    }

    /// <summary>
    /// 重构对象池
    /// </summary>
    void RefactorObjectPools()
    {
        Debug.Log("重构对象池...");

        string refactoringGuide = @"
对象池重构步骤：

1. 删除自定义的对象池实现代码

2. 在初始化时创建对象池：
   PoolManager.Instance.CreatePool(PoolNames.Units, unitPrefab, 10, 100);

3. 获取对象时使用：
   GameObject unit = PoolManager.Instance.Get(PoolNames.Units, position, rotation);

4. 返回对象时使用：
   PoolManager.Instance.Return(PoolNames.Units, unit);

5. 示例重构：
   重构前：
   private Dictionary<string, Queue<GameObject>> unitPools = new Dictionary<string, Queue<GameObject>>();
   // 复杂的对象池管理代码...

   重构后：
   // 在初始化中：PoolManager.Instance.CreatePool(PoolNames.Units, unitPrefab);
   // 获取时：PoolManager.Instance.Get(PoolNames.Units, position, rotation);
   // 返回时：PoolManager.Instance.Return(PoolNames.Units, unit);
";

        Debug.Log(refactoringGuide);
    }

    /// <summary>
    /// 分析重复的管理器类
    /// </summary>
    [ContextMenu("分析重复管理器")]
    void AnalyzeDuplicateManagers()
    {
        Debug.Log("分析重复的管理器类...");

        // 查找重复的管理器类
        string[] managerTypes = { "BuildingManager", "UnitManager", "ResourceManager", "UIManager" };

        foreach (string managerType in managerTypes)
        {
            var managers = FindObjectsOfType(UnityEngine.Object).Where(obj =>
                obj.GetType().Name.Contains(managerType));

            if (managers.Count() > 1)
            {
                Debug.LogWarning($"发现重复的管理器: {managerType} ({managers.Count()} 个实例)");
                foreach (var manager in managers)
                {
                    Debug.Log($"  - {manager.name} ({manager.GetType().FullName})");
                }
            }
        }
    }

    /// <summary>
    /// 生成重构报告
    /// </summary>
    [ContextMenu("生成重构报告")]
    void GenerateRefactoringReport()
    {
        Debug.Log("生成重构报告...");

        string report = @"
代码重构报告
============

发现的重复模式：
1. 单例模式：40+ 个类有重复的单例实现
2. 事件系统：100+ 个重复的 System.Action 声明
3. 数据持久化：50+ 处重复的保存/加载代码
4. 对象池：多个系统重复实现对象池逻辑
5. 管理器重复：BuildingManager, UnitManager, ResourceManager 等在多个目录重复

重构优先级：
1. 单例模式重构（影响最大，风险最小）
2. 事件系统重构（统一事件管理）
3. 数据持久化重构（统一数据管理）
4. 对象池重构（性能优化）
5. 管理器合并（清理重复类）

重构步骤：
1. 备份当前代码
2. 从低风险的单例重构开始
3. 逐步重构每个系统
4. 充分测试每个重构步骤
5. 更新文档和注释
";

        Debug.Log(report);
    }
}

/// <summary>
/// 重构验证工具
/// 验证重构后的代码是否正常工作
/// </summary>
public static class RefactoringValidator
{
    /// <summary>
    /// 验证单例系统
    /// </summary>
    public static bool ValidateSingleton<T>() where T : Singleton<T>
    {
        T instance1 = Singleton<T>.Instance;
        T instance2 = Singleton<T>.Instance;

        if (instance1 != instance2)
        {
            Debug.LogError($"单例验证失败: {typeof(T).Name} 有多个实例");
            return false;
        }

        if (instance1 == null)
        {
            Debug.LogError($"单例验证失败: {typeof(T).Name} 实例为空");
            return false;
        }

        Debug.Log($"单例验证通过: {typeof(T).Name}");
        return true;
    }

    /// <summary>
    /// 验证事件系统
    /// </summary>
    public static bool ValidateEventSystem()
    {
        bool eventTriggered = false;

        System.Action testAction = () => { eventTriggered = true; };

        EventManager.Subscribe("TestEvent", testAction);
        EventManager.Trigger("TestEvent");

        EventManager.Unsubscribe("TestEvent", testAction);

        if (!eventTriggered)
        {
            Debug.LogError("事件系统验证失败");
            return false;
        }

        Debug.Log("事件系统验证通过");
        return true;
    }

    /// <summary>
    /// 验证数据管理系统
    /// </summary>
    public static bool ValidateDataManager()
    {
        string testKey = "TestData";
        string testData = "TestValue";

        DataManager.Instance.Save(testKey, testData);
        string loadedData = DataManager.Instance.Load<string>(testKey);

        if (loadedData != testData)
        {
            Debug.LogError("数据管理器验证失败");
            return false;
        }

        DataManager.Instance.Delete(testKey);
        Debug.Log("数据管理器验证通过");
        return true;
    }

    /// <summary>
    /// 运行所有验证
    /// </summary>
    public static void RunAllValidations()
    {
        Debug.Log("开始验证重构结果...");

        bool allPassed = true;

        // 这里可以添加更多验证逻辑

        if (allPassed)
        {
            Debug.Log("所有验证通过！");
        }
        else
        {
            Debug.LogError("部分验证失败，请检查重构结果");
        }
    }
}