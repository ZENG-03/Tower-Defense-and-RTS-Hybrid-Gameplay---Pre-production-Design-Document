using UnityEngine;
using System.Collections.Generic;
using System;

/// <summary>
/// 重构验证器
/// 用于验证代码重构是否成功，检查新旧系统的兼容性
/// </summary>
public static class RefactoringValidator
{
    private static Dictionary<string, object> validationResults = new Dictionary<string, object>();

    /// <summary>
    /// 验证单例模式的正确性
    /// </summary>
    public static bool ValidateSingleton<T>() where T : Singleton<T>
    {
        try
        {
            // 检查单例实例是否正确创建
            T instance1 = Singleton<T>.Instance;
            T instance2 = Singleton<T>.Instance;

            if (instance1 == null || instance2 == null)
            {
                Debug.LogError($"单例验证失败: {typeof(T).Name} 实例为空");
                return false;
            }

            if (instance1 != instance2)
            {
                Debug.LogError($"单例验证失败: {typeof(T).Name} 存在多个实例");
                return false;
            }

            // 检查生命周期方法
            if (instance1 is MonoBehaviour monoBehaviour)
            {
                if (!monoBehaviour.gameObject.activeInHierarchy)
                {
                    Debug.LogError($"单例验证失败: {typeof(T).Name} GameObject未激活");
                    return false;
                }
            }

            Debug.Log($"单例验证通过: {typeof(T).Name}");
            validationResults["Singleton_" + typeof(T).Name] = true;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"单例验证异常: {typeof(T).Name} - {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// 验证事件系统的正确性
    /// </summary>
    public static bool ValidateEventSystem()
    {
        try
        {
            // 检查EventManager实例
            if (EventManager.Instance == null)
            {
                Debug.LogError("事件系统验证失败: EventManager实例为空");
                return false;
            }

            // 测试事件订阅和触发
            bool eventReceived = false;
            Action<string> testHandler = (data) => { eventReceived = true; };

            EventManager.Subscribe("TestEvent", testHandler);
            EventManager.Trigger("TestEvent", "test_data");

            if (!eventReceived)
            {
                Debug.LogError("事件系统验证失败: 事件未正确触发");
                return false;
            }

            EventManager.Unsubscribe("TestEvent", testHandler);

            Debug.Log("事件系统验证通过");
            validationResults["EventSystem"] = true;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"事件系统验证异常: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// 验证数据管理器的正确性
    /// </summary>
    public static bool ValidateDataManager()
    {
        try
        {
            // 检查DataManager实例
            if (DataManager.Instance == null)
            {
                Debug.LogError("数据管理器验证失败: DataManager实例为空");
                return false;
            }

            // 测试数据保存和加载
            TestData testData = new TestData { value = 42, name = "test" };

            DataManager.Instance.Save("TestKey", testData);
            TestData loadedData = DataManager.Instance.Load<TestData>("TestKey");

            if (loadedData == null || loadedData.value != testData.value || loadedData.name != testData.name)
            {
                Debug.LogError("数据管理器验证失败: 数据保存/加载不正确");
                return false;
            }

            Debug.Log("数据管理器验证通过");
            validationResults["DataManager"] = true;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"数据管理器验证异常: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// 验证对象池管理器的正确性
    /// </summary>
    public static bool ValidatePoolManager()
    {
        try
        {
            // 检查PoolManager实例
            if (PoolManager.Instance == null)
            {
                Debug.LogError("对象池管理器验证失败: PoolManager实例为空");
                return false;
            }

            // 测试对象池创建和获取
            GameObject testPrefab = new GameObject("TestPoolObject");
            PoolManager.Instance.CreatePool("TestPool", testPrefab, 5);

            GameObject pooledObject = PoolManager.Instance.GetFromPool("TestPool");
            if (pooledObject == null)
            {
                Debug.LogError("对象池管理器验证失败: 无法从池中获取对象");
                return false;
            }

            PoolManager.Instance.ReturnToPool("TestPool", pooledObject);

            Debug.Log("对象池管理器验证通过");
            validationResults["PoolManager"] = true;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"对象池管理器验证异常: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// 验证初始化管理器的正确性
    /// </summary>
    public static bool ValidateInitializationManager()
    {
        try
        {
            // 检查InitializationManager实例
            if (InitializationManager.Instance == null)
            {
                Debug.LogError("初始化管理器验证失败: InitializationManager实例为空");
                return false;
            }

            // 检查系统初始化顺序
            List<string> initOrder = InitializationManager.Instance.GetInitializationOrder();
            if (initOrder == null || initOrder.Count == 0)
            {
                Debug.LogError("初始化管理器验证失败: 初始化顺序为空");
                return false;
            }

            // 验证关键系统是否已初始化
            bool dataManagerInitialized = initOrder.Contains("DataManager");
            bool eventManagerInitialized = initOrder.Contains("EventManager");

            if (!dataManagerInitialized || !eventManagerInitialized)
            {
                Debug.LogError("初始化管理器验证失败: 关键系统未正确初始化");
                return false;
            }

            Debug.Log("初始化管理器验证通过");
            validationResults["InitializationManager"] = true;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"初始化管理器验证异常: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// 运行完整验证套件
    /// </summary>
    public static ValidationReport RunFullValidation()
    {
        ValidationReport report = new ValidationReport();

        Debug.Log("开始运行完整验证套件...");

        // 验证所有系统
        report.singletonValid = ValidateSingleton<RefactoredInventorySystem>();
        report.eventSystemValid = ValidateEventSystem();
        report.dataManagerValid = ValidateDataManager();
        report.poolManagerValid = ValidatePoolManager();
        report.initializationManagerValid = ValidateInitializationManager();

        // 计算总体通过率
        int totalTests = 5;
        int passedTests = 0;
        if (report.singletonValid) passedTests++;
        if (report.eventSystemValid) passedTests++;
        if (report.dataManagerValid) passedTests++;
        if (report.poolManagerValid) passedTests++;
        if (report.initializationManagerValid) passedTests++;

        report.overallPassRate = (float)passedTests / totalTests * 100f;
        report.validationTimestamp = DateTime.Now;

        Debug.Log($"验证完成。通过率: {report.overallPassRate:F1}% ({passedTests}/{totalTests})");

        return report;
    }

    /// <summary>
    /// 获取验证结果摘要
    /// </summary>
    public static string GetValidationSummary()
    {
        string summary = "重构验证摘要:\n";

        foreach (var result in validationResults)
        {
            string status = ((bool)result.Value) ? "通过" : "失败";
            summary += $"{result.Key}: {status}\n";
        }

        return summary;
    }

    /// <summary>
    /// 清除验证结果
    /// </summary>
    public static void ClearValidationResults()
    {
        validationResults.Clear();
    }

    /// <summary>
    /// 测试数据类
    /// </summary>
    [Serializable]
    private class TestData
    {
        public int value;
        public string name;
    }
}

/// <summary>
/// 验证报告
/// </summary>
public class ValidationReport
{
    public bool singletonValid;
    public bool eventSystemValid;
    public bool dataManagerValid;
    public bool poolManagerValid;
    public bool initializationManagerValid;
    public float overallPassRate;
    public DateTime validationTimestamp;

    public string GetDetailedReport()
    {
        return $@"
重构验证报告
生成时间: {validationTimestamp}

验证结果:
- 单例模式: {(singletonValid ? "通过" : "失败")}
- 事件系统: {(eventSystemValid ? "通过" : "失败")}
- 数据管理器: {(dataManagerValid ? "通过" : "失败")}
- 对象池管理器: {(poolManagerValid ? "通过" : "失败")}
- 初始化管理器: {(initializationManagerValid ? "通过" : "失败")}

总体通过率: {overallPassRate:F1}%

建议:
{(overallPassRate >= 80f ? "重构成功，可以继续使用" : "存在问题，需要进一步检查")}
";
    }
}

/// <summary>
/// 重构监控器
/// 在编辑器中监控重构进度和问题
/// </summary>
#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(RefactoringMonitor))]
public class RefactoringMonitorEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        if (GUILayout.Button("运行验证"))
        {
            ValidationReport report = RefactoringValidator.RunFullValidation();
            Debug.Log(report.GetDetailedReport());
        }

        if (GUILayout.Button("生成重构任务"))
        {
            string[] tasks = BatchRefactoringTool.GenerateRefactoringTasks();
            foreach (string task in tasks)
            {
                Debug.Log(task);
            }
        }

        if (GUILayout.Button("验证重构进度"))
        {
            BatchRefactoringTool.ValidateRefactoringProgress();
        }
    }
}
#endif

public class RefactoringMonitor : MonoBehaviour
{
    [Header("监控设置")]
    public bool autoValidateOnStart = true;
    public float validationInterval = 30f;

    private float lastValidationTime;

    void Start()
    {
        if (autoValidateOnStart)
        {
            ValidationReport report = RefactoringValidator.RunFullValidation();
            Debug.Log(report.GetDetailedReport());
        }
    }

    void Update()
    {
        if (Time.time - lastValidationTime > validationInterval)
        {
            // 定期验证（仅在开发模式下）
            if (Debug.isDebugBuild)
            {
                ValidationReport report = RefactoringValidator.RunFullValidation();
                if (report.overallPassRate < 80f)
                {
                    Debug.LogWarning("重构验证失败率较高，请检查系统状态");
                }
            }

            lastValidationTime = Time.time;
        }
    }
}