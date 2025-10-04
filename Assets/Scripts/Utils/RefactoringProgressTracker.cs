using UnityEngine;
using System.Collections.Generic;
using System;

/// <summary>
/// 重构进度跟踪器
/// 跟踪代码重构项目的整体进度和各个阶段的完成情况
/// </summary>
public class RefactoringProgressTracker : Singleton<RefactoringProgressTracker>
{
    [Serializable]
    public class RefactoringTask
    {
        public string taskId;
        public string taskName;
        public string description;
        public TaskStatus status;
        public float progress; // 0-1
        public string assignedTo;
        public DateTime createdDate;
        public DateTime? completedDate;
        public List<string> dependencies;
        public List<string> subtasks;

        public RefactoringTask(string id, string name, string desc)
        {
            taskId = id;
            taskName = name;
            description = desc;
            status = TaskStatus.NotStarted;
            progress = 0f;
            createdDate = DateTime.Now;
            dependencies = new List<string>();
            subtasks = new List<string>();
        }

        public void MarkCompleted()
        {
            status = TaskStatus.Completed;
            progress = 1f;
            completedDate = DateTime.Now;
        }

        public void UpdateProgress(float newProgress)
        {
            progress = Mathf.Clamp01(newProgress);
            if (progress >= 1f && status != TaskStatus.Completed)
            {
                MarkCompleted();
            }
            else if (progress > 0f && status == TaskStatus.NotStarted)
            {
                status = TaskStatus.InProgress;
            }
        }
    }

    public enum TaskStatus
    {
        NotStarted,
        InProgress,
        Blocked,
        Completed,
        Cancelled
    }

    [Header("重构项目配置")]
    public bool autoSaveProgress = true;
    public float saveInterval = 60f; // 每60秒自动保存

    // 任务列表
    private Dictionary<string, RefactoringTask> tasks = new Dictionary<string, RefactoringTask>();
    private float lastSaveTime;

    protected override void OnInitialize()
    {
        base.OnInitialize();

        InitializeRefactoringTasks();
        LoadProgress();

        // 标记已完成的任务
        CompleteTask("create_utils");
        CompleteTask("create_validator");
        CompleteTask("refactor_inventory_singleton");
        CompleteTask("refactor_item_singleton");
        CompleteTask("refactor_currency_singleton");
        CompleteTask("refactor_building_singleton");
        CompleteTask("refactor_unit_singleton");
        CompleteTask("refactor_hero_singleton");
        CompleteTask("refactor_inventory_events");
        CompleteTask("refactor_currency_events");
        CompleteTask("refactor_building_events");
        CompleteTask("refactor_unit_events");
        CompleteTask("refactor_hero_events");

        Debug.Log("重构进度跟踪器初始化完成");
    }

    void Update()
    {
        if (autoSaveProgress && Time.time - lastSaveTime > saveInterval)
        {
            SaveProgress();
            lastSaveTime = Time.time;
        }
    }

    /// <summary>
    /// 初始化重构任务列表
    /// </summary>
    private void InitializeRefactoringTasks()
    {
        // 1. 工具类创建任务
        CreateTask("create_utils", "创建工具类", "创建Singleton、EventManager、DataManager等核心工具类");
        CreateTask("create_validator", "创建验证器", "创建RefactoringValidator用于验证重构结果");

        // 2. 单例模式重构任务
        CreateTask("refactor_singletons", "重构单例模式", "将40+个重复的单例实现替换为统一的Singleton<T>基类");
        CreateTask("refactor_inventory_singleton", "重构InventorySystem单例", "将InventorySystem重构为使用Singleton<T>", "refactor_singletons");
        CreateTask("refactor_item_singleton", "重构ItemSystem单例", "将ItemSystem重构为使用Singleton<T>", "refactor_singletons");
        CreateTask("refactor_currency_singleton", "重构CurrencySystem单例", "将CurrencySystem重构为使用PersistentSingleton<T>", "refactor_singletons");
        CreateTask("refactor_building_singleton", "重构BuildingManager单例", "将BuildingManager重构为使用Singleton<T>", "refactor_singletons");
        CreateTask("refactor_unit_singleton", "重构UnitManager单例", "将UnitManager重构为使用Singleton<T>", "refactor_singletons");
        CreateTask("refactor_hero_singleton", "重构HeroSystem单例", "将HeroSystem重构为使用Singleton<T>", "refactor_singletons");
        CreateTask("refactor_quest_singleton", "重构QuestSystem单例", "将QuestSystem重构为使用Singleton<T>", "refactor_singletons");

        // 3. 事件系统重构任务
        CreateTask("refactor_events", "重构事件系统", "将100+个System.Action事件声明迁移到EventManager");
        CreateTask("refactor_inventory_events", "重构InventorySystem事件", "将InventorySystem的事件迁移到EventManager", "refactor_events");
        CreateTask("refactor_currency_events", "重构CurrencySystem事件", "将CurrencySystem的事件迁移到EventManager", "refactor_events");
        CreateTask("refactor_building_events", "重构BuildingManager事件", "将BuildingManager的事件迁移到EventManager", "refactor_events");
        CreateTask("refactor_unit_events", "重构UnitManager事件", "将UnitManager的事件迁移到EventManager", "refactor_events");
        CreateTask("refactor_hero_events", "重构HeroSystem事件", "将HeroSystem的事件迁移到EventManager", "refactor_events");
        CreateTask("refactor_ui_events", "重构UI事件", "将所有UI相关事件迁移到EventManager", "refactor_events");

        // 4. 数据持久化重构任务
        CreateTask("refactor_data_persistence", "重构数据持久化", "将50+个数据持久化代码块统一到DataManager");
        CreateTask("refactor_player_data", "重构玩家数据持久化", "将玩家数据保存迁移到DataManager", "refactor_data_persistence");
        CreateTask("refactor_game_settings", "重构游戏设置持久化", "将游戏设置保存迁移到DataManager", "refactor_data_persistence");

        // 5. 对象池重构任务
        CreateTask("refactor_object_pools", "重构对象池", "将多个重复的对象池实现统一到PoolManager");
        CreateTask("refactor_bullet_pool", "重构子弹对象池", "将子弹对象池迁移到PoolManager", "refactor_object_pools");
        CreateTask("refactor_effect_pool", "重构特效对象池", "将特效对象池迁移到PoolManager", "refactor_object_pools");

        // 6. 管理器类合并任务
        CreateTask("merge_managers", "合并重复管理器", "合并BuildingManager、UnitManager等重复的管理器类");
        CreateTask("merge_building_managers", "合并建筑管理器", "将多个BuildingManager合并为一个", "merge_managers");
        CreateTask("merge_unit_managers", "合并单位管理器", "将多个UnitManager合并为一个", "merge_managers");

        // 7. 测试和验证任务
        CreateTask("test_refactored_systems", "测试重构后的系统", "全面测试所有重构后的系统功能");
        CreateTask("validate_performance", "验证性能影响", "确保重构没有降低游戏性能");
        CreateTask("update_documentation", "更新文档", "更新代码注释和架构文档");

        Debug.Log($"已初始化 {tasks.Count} 个重构任务");
    }

    /// <summary>
    /// 创建新任务
    /// </summary>
    public void CreateTask(string taskId, string taskName, string description, string dependency = null)
    {
        if (!tasks.ContainsKey(taskId))
        {
            RefactoringTask task = new RefactoringTask(taskId, taskName, description);
            if (!string.IsNullOrEmpty(dependency))
            {
                task.dependencies.Add(dependency);
            }
            tasks[taskId] = task;
        }
    }

    /// <summary>
    /// 更新任务进度
    /// </summary>
    public void UpdateTaskProgress(string taskId, float progress)
    {
        if (tasks.TryGetValue(taskId, out RefactoringTask task))
        {
            task.UpdateProgress(progress);
            Debug.Log($"任务进度更新: {task.taskName} - {progress * 100f:F1}%");
        }
    }

    /// <summary>
    /// 标记任务完成
    /// </summary>
    public void CompleteTask(string taskId)
    {
        if (tasks.TryGetValue(taskId, out RefactoringTask task))
        {
            task.MarkCompleted();
            Debug.Log($"任务完成: {task.taskName}");

            // 检查依赖关系，解锁后续任务
            UnlockDependentTasks(taskId);
        }
    }

    /// <summary>
    /// 解锁依赖于指定任务的其他任务
    /// </summary>
    private void UnlockDependentTasks(string completedTaskId)
    {
        foreach (var task in tasks.Values)
        {
            if (task.dependencies.Contains(completedTaskId) && task.status == TaskStatus.Blocked)
            {
                // 检查是否所有依赖都已完成
                bool allDependenciesCompleted = true;
                foreach (string dep in task.dependencies)
                {
                    if (!tasks.TryGetValue(dep, out RefactoringTask depTask) || depTask.status != TaskStatus.Completed)
                    {
                        allDependenciesCompleted = false;
                        break;
                    }
                }

                if (allDependenciesCompleted)
                {
                    task.status = TaskStatus.NotStarted;
                    Debug.Log($"任务解锁: {task.taskName}");
                }
            }
        }
    }

    /// <summary>
    /// 获取项目总体进度
    /// </summary>
    public float GetOverallProgress()
    {
        if (tasks.Count == 0) return 0f;

        float totalProgress = 0f;
        foreach (var task in tasks.Values)
        {
            totalProgress += task.progress;
        }

        return totalProgress / tasks.Count;
    }

    /// <summary>
    /// 获取进度报告
    /// </summary>
    public string GetProgressReport()
    {
        float overallProgress = GetOverallProgress();

        string report = $"重构项目进度报告 ({overallProgress * 100f:F1}%)\n\n";

        // 按状态分组统计
        Dictionary<TaskStatus, List<RefactoringTask>> tasksByStatus = new Dictionary<TaskStatus, List<RefactoringTask>>();
        foreach (var status in Enum.GetValues<TaskStatus>())
        {
            tasksByStatus[status] = new List<RefactoringTask>();
        }

        foreach (var task in tasks.Values)
        {
            tasksByStatus[task.status].Add(task);
        }

        // 生成报告
        foreach (var kvp in tasksByStatus)
        {
            if (kvp.Value.Count > 0)
            {
                report += $"{kvp.Key}: {kvp.Value.Count} 个任务\n";
                foreach (var task in kvp.Value)
                {
                    report += $"  - {task.taskName} ({task.progress * 100f:F1}%)\n";
                }
                report += "\n";
            }
        }

        return report;
    }

    /// <summary>
    /// 获取下一个推荐任务
    /// </summary>
    public RefactoringTask GetNextRecommendedTask()
    {
        // 优先级：未开始且依赖已满足的任务 > 进行中的任务
        foreach (var task in tasks.Values)
        {
            if (task.status == TaskStatus.NotStarted && AreDependenciesSatisfied(task))
            {
                return task;
            }
        }

        // 如果没有未开始的任务，返回进行中的任务
        foreach (var task in tasks.Values)
        {
            if (task.status == TaskStatus.InProgress)
            {
                return task;
            }
        }

        return null;
    }

    /// <summary>
    /// 检查任务依赖是否满足
    /// </summary>
    private bool AreDependenciesSatisfied(RefactoringTask task)
    {
        foreach (string dep in task.dependencies)
        {
            if (!tasks.TryGetValue(dep, out RefactoringTask depTask) || depTask.status != TaskStatus.Completed)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// 保存进度到数据管理器
    /// </summary>
    private void SaveProgress()
    {
        RefactoringProgressData saveData = new RefactoringProgressData
        {
            tasks = new List<RefactoringTask>(this.tasks.Values),
            lastSaveTime = DateTime.Now
        };

        DataManager.Instance.Save("RefactoringProgress", saveData);
    }

    /// <summary>
    /// 从数据管理器加载进度
    /// </summary>
    private void LoadProgress()
    {
        RefactoringProgressData saveData = DataManager.Instance.Load<RefactoringProgressData>("RefactoringProgress");
        if (saveData != null)
        {
            tasks.Clear();
            foreach (RefactoringTask task in saveData.tasks)
            {
                tasks[task.taskId] = task;
            }
            Debug.Log("重构进度已加载");
        }
    }

    /// <summary>
    /// 重置所有进度（用于测试）
    /// </summary>
    [ContextMenu("重置进度")]
    public void ResetProgress()
    {
        foreach (var task in tasks.Values)
        {
            task.status = TaskStatus.NotStarted;
            task.progress = 0f;
            task.completedDate = null;
        }

        SaveProgress();
        Debug.Log("重构进度已重置");
    }

    /// <summary>
    /// 进度数据类
    /// </summary>
    [Serializable]
    private class RefactoringProgressData
    {
        public List<RefactoringTask> tasks;
        public DateTime lastSaveTime;
    }
}

/// <summary>
/// 重构进度UI显示器
/// </summary>
#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(RefactoringProgressDisplay))]
public class RefactoringProgressDisplayEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        RefactoringProgressTracker tracker = RefactoringProgressTracker.Instance;
        if (tracker != null)
        {
            UnityEditor.EditorGUILayout.Space();
            UnityEditor.EditorGUILayout.LabelField("重构进度", UnityEditor.EditorStyles.boldLabel);

            float progress = tracker.GetOverallProgress();
            UnityEditor.EditorGUILayout.ProgressBar(progress, $"总体进度: {progress * 100f:F1}%");

            if (UnityEditor.GUILayout.Button("显示详细报告"))
            {
                string report = tracker.GetProgressReport();
                UnityEditor.EditorUtility.DisplayDialog("重构进度报告", report, "确定");
            }

            RefactoringProgressTracker.RefactoringTask nextTask = tracker.GetNextRecommendedTask();
            if (nextTask != null)
            {
                UnityEditor.EditorGUILayout.Space();
                UnityEditor.EditorGUILayout.LabelField("下一个推荐任务:", nextTask.taskName);
                UnityEditor.EditorGUILayout.LabelField("描述:", nextTask.description);
            }
        }
    }
}
#endif

public class RefactoringProgressDisplay : MonoBehaviour
{
    [Header("UI配置")]
    public UnityEngine.UI.Text progressText;
    public UnityEngine.UI.Slider progressBar;

    void Update()
    {
        if (RefactoringProgressTracker.Instance != null)
        {
            float progress = RefactoringProgressTracker.Instance.GetOverallProgress();

            if (progressText != null)
            {
                progressText.text = $"重构进度: {progress * 100f:F1}%";
            }

            if (progressBar != null)
            {
                progressBar.value = progress;
            }
        }
    }
}