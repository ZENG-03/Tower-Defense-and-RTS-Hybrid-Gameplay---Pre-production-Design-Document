using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/// <summary>
/// 教程系统
/// 管理游戏的新手教程，包括步骤指导、交互提示、进度跟踪等
/// </summary>
public class TutorialSystem : MonoBehaviour
{
    [Header("教程系统配置")]
    public bool enableTutorialSystem = true;
    public bool enableDebugMode = false;
    public float tutorialUpdateInterval = 0.5f; // 教程更新间隔（秒）

    [Header("教程配置")]
    public bool skipTutorialIfCompleted = true;
    public bool enableInteractiveTutorials = true;
    public float hintDisplayDelay = 2f; // 提示显示延迟（秒）

    // 单例模式
    private static TutorialSystem _instance;
    public static TutorialSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<TutorialSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("TutorialSystem");
                    _instance = go.AddComponent<TutorialSystem>();
                }
            }
            return _instance;
        }
    }

    // 教程数据
    private Dictionary<string, Tutorial> tutorials = new Dictionary<string, Tutorial>();
    private Tutorial currentTutorial;
    private int currentStepIndex;
    private TutorialProgress tutorialProgress = new TutorialProgress();

    // UI组件
    private TutorialUI tutorialUI;

    // 教程状态
    private bool isTutorialActive;
    private float tutorialStartTime;
    private Dictionary<string, object> tutorialContext = new Dictionary<string, object>();

    // 事件系统
    public static System.Action<Tutorial> OnTutorialStarted;
    public static System.Action<Tutorial> OnTutorialCompleted;
    public static System.Action<TutorialStep> OnTutorialStepStarted;
    public static System.Action<TutorialStep> OnTutorialStepCompleted;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }

        InitializeTutorials();
        LoadTutorialProgress();
    }

    void Start()
    {
        StartCoroutine(TutorialUpdateLoop());
        SetupEventListeners();

        // 自动开始新手教程
        if (enableTutorialSystem && !tutorialProgress.hasCompletedBasicTutorial)
        {
            StartTutorial("basic_tutorial");
        }
    }

    void Update()
    {
        if (isTutorialActive && enableTutorialSystem)
        {
            UpdateCurrentTutorial();
        }
    }

    /// <summary>
    /// 初始化教程
    /// </summary>
    void InitializeTutorials()
    {
        tutorials.Clear();

        // 新手教程
        tutorials["basic_tutorial"] = new Tutorial
        {
            id = "basic_tutorial",
            title = "新手教程",
            description = "学习游戏的基础操作",
            type = TutorialType.Basic,
            priority = 100,
            estimatedDuration = 600, // 10分钟
            steps = new List<TutorialStep>
            {
                new TutorialStep
                {
                    id = "welcome",
                    title = "欢迎来到游戏",
                    description = "欢迎来到我们的塔防与RTS融合游戏！让我们开始学习基础操作。",
                    type = TutorialStepType.Dialog,
                    duration = 5f,
                    blocking = true,
                    uiElements = new List<string> { "tutorial_panel" }
                },
                new TutorialStep
                {
                    id = "camera_movement",
                    title = "相机控制",
                    description = "使用鼠标右键拖拽或键盘的WASD键移动相机。",
                    type = TutorialStepType.Interaction,
                    targetObject = "MainCamera",
                    requiredAction = TutorialAction.CameraMove,
                    hintText = "尝试移动相机",
                    duration = 10f,
                    blocking = true
                },
                new TutorialStep
                {
                    id = "resource_overview",
                    title = "资源系统",
                    description = "游戏中有多种资源：金币、木材、石材和食物。这些资源用于建造建筑和训练单位。",
                    type = TutorialStepType.Highlight,
                    highlightObjects = new List<string> { "resource_panel" },
                    duration = 8f,
                    blocking = false
                },
                new TutorialStep
                {
                    id = "build_first_building",
                    title = "建造第一个建筑",
                    description = "点击建造按钮，选择一个位置来建造你的第一个建筑。",
                    type = TutorialStepType.Interaction,
                    targetObject = "build_button",
                    requiredAction = TutorialAction.BuildBuilding,
                    hintText = "点击建造按钮",
                    duration = 15f,
                    blocking = true
                },
                new TutorialStep
                {
                    id = "train_first_unit",
                    title = "训练第一个单位",
                    description = "选择你建造的建筑，训练一个单位来保卫你的基地。",
                    type = TutorialStepType.Interaction,
                    requiredAction = TutorialAction.TrainUnit,
                    hintText = "训练一个单位",
                    duration = 15f,
                    blocking = true
                },
                new TutorialStep
                {
                    id = "enemy_approach",
                    title = "敌人来袭",
                    description = "注意！敌人正在接近。准备好你的防御。",
                    type = TutorialStepType.Warning,
                    duration = 5f,
                    blocking = false
                },
                new TutorialStep
                {
                    id = "combat_basics",
                    title = "战斗基础",
                    description = "单位会自动攻击附近的敌人。合理安排你的单位位置。",
                    type = TutorialStepType.Information,
                    duration = 10f,
                    blocking = false
                },
                new TutorialStep
                {
                    id = "victory_conditions",
                    title = "胜利条件",
                    description = "存活到指定回合或击败所有敌人即可获胜。",
                    type = TutorialStepType.Information,
                    duration = 8f,
                    blocking = false
                },
                new TutorialStep
                {
                    id = "tutorial_complete",
                    title = "教程完成",
                    description = "恭喜！你已经学会了游戏的基础。现在可以开始你的冒险了！",
                    type = TutorialStepType.Dialog,
                    duration = 5f,
                    blocking = true,
                    rewards = new TutorialRewards
                    {
                        currencies = new Dictionary<CurrencyType, int> { { CurrencyType.SoftCurrency, 500 } },
                        experience = 100
                    }
                }
            }
        };

        // 进阶教程
        tutorials["advanced_tutorial"] = new Tutorial
        {
            id = "advanced_tutorial",
            title = "进阶教程",
            description = "学习高级游戏机制",
            type = TutorialType.Advanced,
            priority = 50,
            estimatedDuration = 900, // 15分钟
            prerequisites = new List<string> { "basic_tutorial" },
            steps = new List<TutorialStep>
            {
                new TutorialStep
                {
                    id = "resource_management",
                    title = "资源管理",
                    description = "学习如何有效地管理你的资源。建造资源建筑来增加收入。",
                    type = TutorialStepType.Interaction,
                    requiredAction = TutorialAction.BuildResourceBuilding,
                    hintText = "建造一个资源建筑",
                    duration = 20f,
                    blocking = true
                },
                new TutorialStep
                {
                    id = "unit_upgrades",
                    title = "单位升级",
                    description = "升级你的单位可以提高它们的战斗力。选择单位并点击升级按钮。",
                    type = TutorialStepType.Interaction,
                    requiredAction = TutorialAction.UpgradeUnit,
                    hintText = "升级一个单位",
                    duration = 15f,
                    blocking = true
                },
                new TutorialStep
                {
                    id = "hero_system",
                    title = "英雄系统",
                    description = "解锁和升级英雄单位。英雄拥有特殊的技能和更高的属性。",
                    type = TutorialStepType.Information,
                    duration = 10f,
                    blocking = false
                }
            }
        };

        // 特定功能教程
        tutorials["card_system_tutorial"] = new Tutorial
        {
            id = "card_system_tutorial",
            title = "卡牌系统教程",
            description = "学习如何使用卡牌系统",
            type = TutorialType.Feature,
            priority = 30,
            estimatedDuration = 300, // 5分钟
            steps = new List<TutorialStep>
            {
                new TutorialStep
                {
                    id = "card_collection",
                    title = "卡牌收集",
                    description = "通过游戏获得卡牌。卡牌有不同的稀有度和效果。",
                    type = TutorialStepType.Information,
                    duration = 8f,
                    blocking = false
                },
                new TutorialStep
                {
                    id = "deck_building",
                    title = "卡组构建",
                    description = "选择卡牌组成你的卡组。平衡不同类型的卡牌。",
                    type = TutorialStepType.Interaction,
                    requiredAction = TutorialAction.BuildDeck,
                    hintText = "构建你的第一个卡组",
                    duration = 15f,
                    blocking = true
                }
            }
        };

        if (enableDebugMode)
        {
            Debug.Log($"教程系统初始化完成，共 {tutorials.Count} 个教程");
        }
    }

    /// <summary>
    /// 设置事件监听器
    /// </summary>
    void SetupEventListeners()
    {
        // 游戏事件
        VictoryConditionSystem.OnGameEnded += OnGameEnded;
    }

    /// <summary>
    /// 教程更新循环
    /// </summary>
    IEnumerator TutorialUpdateLoop()
    {
        while (true)
        {
            if (isTutorialActive && enableTutorialSystem)
            {
                CheckTutorialStepCompletion();
            }

            yield return new WaitForSeconds(tutorialUpdateInterval);
        }
    }

    /// <summary>
    /// 开始教程
    /// </summary>
    public bool StartTutorial(string tutorialId)
    {
        if (!enableTutorialSystem || !tutorials.ContainsKey(tutorialId))
        {
            return false;
        }

        Tutorial tutorial = tutorials[tutorialId];

        // 检查先决条件
        if (!CheckTutorialPrerequisites(tutorial))
        {
            if (enableDebugMode)
            {
                Debug.LogWarning($"教程先决条件不满足: {tutorialId}");
            }
            return false;
        }

        // 如果教程已完成且设置了跳过，则跳过
        if (skipTutorialIfCompleted && tutorialProgress.completedTutorials.Contains(tutorialId))
        {
            if (enableDebugMode)
            {
                Debug.Log($"跳过已完成的教程: {tutorialId}");
            }
            return false;
        }

        currentTutorial = tutorial;
        currentStepIndex = 0;
        isTutorialActive = true;
        tutorialStartTime = Time.time;

        // 初始化教程上下文
        tutorialContext.Clear();

        // 开始第一个步骤
        StartTutorialStep(currentTutorial.steps[0]);

        OnTutorialStarted?.Invoke(tutorial);

        if (enableDebugMode)
        {
            Debug.Log($"开始教程: {tutorial.title}");
        }

        return true;
    }

    /// <summary>
    /// 检查教程先决条件
    /// </summary>
    bool CheckTutorialPrerequisites(Tutorial tutorial)
    {
        if (tutorial.prerequisites == null || tutorial.prerequisites.Count == 0)
        {
            return true;
        }

        foreach (string prerequisite in tutorial.prerequisites)
        {
            if (!tutorialProgress.completedTutorials.Contains(prerequisite))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// 开始教程步骤
    /// </summary>
    void StartTutorialStep(TutorialStep step)
    {
        step.startTime = Time.time;
        step.isCompleted = false;

        // 显示UI
        if (tutorialUI != null)
        {
            tutorialUI.ShowTutorialStep(step);
        }

        // 高亮对象
        if (step.highlightObjects != null)
        {
            HighlightObjects(step.highlightObjects, true);
        }

        // 禁用其他UI
        if (step.blocking)
        {
            DisableNonTutorialUI();
        }

        OnTutorialStepStarted?.Invoke(step);

        if (enableDebugMode)
        {
            Debug.Log($"开始教程步骤: {step.title}");
        }
    }

    /// <summary>
    /// 完成教程步骤
    /// </summary>
    void CompleteTutorialStep(TutorialStep step)
    {
        step.isCompleted = true;
        step.completionTime = Time.time;

        // 隐藏UI
        if (tutorialUI != null)
        {
            tutorialUI.HideTutorialStep();
        }

        // 取消高亮
        if (step.highlightObjects != null)
        {
            HighlightObjects(step.highlightObjects, false);
        }

        // 恢复UI
        if (step.blocking)
        {
            EnableNonTutorialUI();
        }

        // 发放奖励
        if (step.rewards != null)
        {
            GrantTutorialRewards(step.rewards);
        }

        OnTutorialStepCompleted?.Invoke(step);

        // 移动到下一个步骤
        currentStepIndex++;
        if (currentStepIndex < currentTutorial.steps.Count)
        {
            StartTutorialStep(currentTutorial.steps[currentStepIndex]);
        }
        else
        {
            CompleteTutorial();
        }

        if (enableDebugMode)
        {
            Debug.Log($"完成教程步骤: {step.title}");
        }
    }

    /// <summary>
    /// 完成教程
    /// </summary>
    void CompleteTutorial()
    {
        isTutorialActive = false;
        float completionTime = Time.time - tutorialStartTime;

        // 记录完成
        tutorialProgress.completedTutorials.Add(currentTutorial.id);
        tutorialProgress.totalTutorialsCompleted++;
        tutorialProgress.totalTimeSpent += completionTime;

        // 发放教程奖励
        if (currentTutorial.rewards != null)
        {
            GrantTutorialRewards(currentTutorial.rewards);
        }

        // 保存进度
        SaveTutorialProgress();

        OnTutorialCompleted?.Invoke(currentTutorial);

        currentTutorial = null;
        currentStepIndex = 0;

        if (enableDebugMode)
        {
            Debug.Log($"完成教程: {currentTutorial?.title}，用时: {completionTime:F1}秒");
        }
    }

    /// <summary>
    /// 跳过教程
    /// </summary>
    public void SkipTutorial()
    {
        if (!isTutorialActive) return;

        isTutorialActive = false;

        // 隐藏UI
        if (tutorialUI != null)
        {
            tutorialUI.HideTutorial();
        }

        // 恢复UI
        EnableNonTutorialUI();

        // 取消所有高亮
        ClearAllHighlights();

        if (enableDebugMode)
        {
            Debug.Log("跳过教程");
        }

        currentTutorial = null;
        currentStepIndex = 0;
    }

    /// <summary>
    /// 检查教程步骤完成
    /// </summary>
    void CheckTutorialStepCompletion()
    {
        if (currentTutorial == null || currentStepIndex >= currentTutorial.steps.Count)
        {
            return;
        }

        TutorialStep currentStep = currentTutorial.steps[currentStepIndex];

        // 检查超时
        if (currentStep.duration > 0 && Time.time - currentStep.startTime > currentStep.duration)
        {
            // 步骤超时，自动完成或提供提示
            if (enableInteractiveTutorials)
            {
                ShowHint(currentStep);
            }
            else
            {
                CompleteTutorialStep(currentStep);
            }
            return;
        }

        // 检查完成条件
        switch (currentStep.type)
        {
            case TutorialStepType.Dialog:
            case TutorialStepType.Information:
            case TutorialStepType.Warning:
                // 这些类型在显示一段时间后自动完成
                if (Time.time - currentStep.startTime > currentStep.duration)
                {
                    CompleteTutorialStep(currentStep);
                }
                break;

            case TutorialStepType.Interaction:
                // 检查交互完成
                if (CheckInteractionCompletion(currentStep))
                {
                    CompleteTutorialStep(currentStep);
                }
                break;

            case TutorialStepType.Highlight:
                // 高亮类型在指定时间后完成
                if (Time.time - currentStep.startTime > currentStep.duration)
                {
                    CompleteTutorialStep(currentStep);
                }
                break;
        }
    }

    /// <summary>
    /// 检查交互完成
    /// </summary>
    bool CheckInteractionCompletion(TutorialStep step)
    {
        switch (step.requiredAction)
        {
            case TutorialAction.CameraMove:
                return tutorialContext.ContainsKey("camera_moved") && (bool)tutorialContext["camera_moved"];
            case TutorialAction.BuildBuilding:
                return tutorialContext.ContainsKey("building_built") && (bool)tutorialContext["building_built"];
            case TutorialAction.TrainUnit:
                return tutorialContext.ContainsKey("unit_trained") && (bool)tutorialContext["unit_trained"];
            case TutorialAction.BuildResourceBuilding:
                return tutorialContext.ContainsKey("resource_building_built") && (bool)tutorialContext["resource_building_built"];
            case TutorialAction.UpgradeUnit:
                return tutorialContext.ContainsKey("unit_upgraded") && (bool)tutorialContext["unit_upgraded"];
            case TutorialAction.BuildDeck:
                return tutorialContext.ContainsKey("deck_built") && (bool)tutorialContext["deck_built"];
            default:
                return false;
        }
    }

    /// <summary>
    /// 记录教程事件
    /// </summary>
    public void RecordTutorialEvent(string eventKey, object eventData = null)
    {
        if (!isTutorialActive) return;

        tutorialContext[eventKey] = eventData ?? true;

        if (enableDebugMode)
        {
            Debug.Log($"记录教程事件: {eventKey}");
        }
    }

    /// <summary>
    /// 显示提示
    /// </summary>
    void ShowHint(TutorialStep step)
    {
        if (tutorialUI != null && !string.IsNullOrEmpty(step.hintText))
        {
            tutorialUI.ShowHint(step.hintText);
        }
    }

    /// <summary>
    /// 高亮对象
    /// </summary>
    void HighlightObjects(List<string> objectNames, bool highlight)
    {
        foreach (string objectName in objectNames)
        {
            GameObject obj = GameObject.Find(objectName);
            if (obj != null)
            {
                // 添加高亮效果
                if (highlight)
                {
                    AddHighlightEffect(obj);
                }
                else
                {
                    RemoveHighlightEffect(obj);
                }
            }
        }
    }

    /// <summary>
    /// 清除所有高亮
    /// </summary>
    void ClearAllHighlights()
    {
        // 清除所有高亮效果
    }

    /// <summary>
    /// 添加高亮效果
    /// </summary>
    void AddHighlightEffect(GameObject obj)
    {
        // 实现高亮效果
    }

    /// <summary>
    /// 移除高亮效果
    /// </summary>
    void RemoveHighlightEffect(GameObject obj)
    {
        // 移除高亮效果
    }

    /// <summary>
    /// 禁用非教程UI
    /// </summary>
    void DisableNonTutorialUI()
    {
        // 禁用其他UI元素
    }

    /// <summary>
    /// 启用非教程UI
    /// </summary>
    void EnableNonTutorialUI()
    {
        // 恢复UI元素
    }

    /// <summary>
    /// 发放教程奖励
    /// </summary>
    void GrantTutorialRewards(TutorialRewards rewards)
    {
        if (rewards.currencies != null)
        {
            foreach (var kvp in rewards.currencies)
            {
                CurrencySystem.Instance.AddCurrency(kvp.Key, kvp.Value);
            }
        }

        if (rewards.experience > 0)
        {
            // ExperienceSystem.Instance.AddExperience(rewards.experience);
        }

        if (rewards.items != null)
        {
            foreach (string itemId in rewards.items)
            {
                // InventorySystem.Instance.AddItem(itemId);
            }
        }
    }

    /// <summary>
    /// 更新当前教程
    /// </summary>
    void UpdateCurrentTutorial()
    {
        // 检查教程是否应该继续
    }

    /// <summary>
    /// 获取当前教程
    /// </summary>
    public Tutorial GetCurrentTutorial()
    {
        return currentTutorial;
    }

    /// <summary>
    /// 获取当前步骤
    /// </summary>
    public TutorialStep GetCurrentStep()
    {
        if (currentTutorial == null || currentStepIndex >= currentTutorial.steps.Count)
        {
            return null;
        }
        return currentTutorial.steps[currentStepIndex];
    }

    /// <summary>
    /// 获取教程进度
    /// </summary>
    public TutorialProgress GetTutorialProgress()
    {
        return tutorialProgress;
    }

    /// <summary>
    /// 检查教程是否已完成
    /// </summary>
    public bool IsTutorialCompleted(string tutorialId)
    {
        return tutorialProgress.completedTutorials.Contains(tutorialId);
    }

    /// <summary>
    /// 获取可用教程
    /// </summary>
    public List<Tutorial> GetAvailableTutorials()
    {
        List<Tutorial> available = new List<Tutorial>();

        foreach (Tutorial tutorial in tutorials.Values)
        {
            if (CheckTutorialPrerequisites(tutorial) &&
                (!skipTutorialIfCompleted || !tutorialProgress.completedTutorials.Contains(tutorial.id)))
            {
                available.Add(tutorial);
            }
        }

        // 按优先级排序
        available.Sort((a, b) => b.priority.CompareTo(a.priority));

        return available;
    }

    /// <summary>
    /// 保存教程进度
    /// </summary>
    void SaveTutorialProgress()
    {
        // 保存到PlayerPrefs或其他存储系统
        string progressJson = JsonUtility.ToJson(tutorialProgress);
        PlayerPrefs.SetString("TutorialProgress", progressJson);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 加载教程进度
    /// </summary>
    void LoadTutorialProgress()
    {
        string progressJson = PlayerPrefs.GetString("TutorialProgress", "");
        if (!string.IsNullOrEmpty(progressJson))
        {
            tutorialProgress = JsonUtility.FromJson<TutorialProgress>(progressJson);
        }
        else
        {
            tutorialProgress = new TutorialProgress();
        }
    }

    /// <summary>
    /// 重置教程系统
    /// </summary>
    public void ResetTutorialSystem()
    {
        SkipTutorial();
        tutorialProgress = new TutorialProgress();
        SaveTutorialProgress();

        if (enableDebugMode)
        {
            Debug.Log("教程系统重置");
        }
    }

    // 事件处理方法
    void OnGameEnded(GameResult result, VictoryConditionType condition)
    {
        // 游戏结束时可以触发特定教程或检查教程进度
    }
}

// 数据类定义
[System.Serializable]
public class Tutorial
{
    public string id;
    public string title;
    public string description;
    public TutorialType type;
    public int priority;
    public float estimatedDuration;
    public List<string> prerequisites;
    public List<TutorialStep> steps;
    public TutorialRewards rewards;
}

[System.Serializable]
public class TutorialStep
{
    public string id;
    public string title;
    public string description;
    public TutorialStepType type;
    public float duration;
    public bool blocking;
    public string targetObject;
    public List<string> highlightObjects;
    public List<string> uiElements;
    public TutorialAction requiredAction;
    public string hintText;
    public TutorialRewards rewards;

    [System.NonSerialized]
    public float startTime;
    [System.NonSerialized]
    public bool isCompleted;
    [System.NonSerialized]
    public float completionTime;
}

[System.Serializable]
public class TutorialRewards
{
    public int experience;
    public Dictionary<CurrencyType, int> currencies;
    public List<string> items;
}

[System.Serializable]
public class TutorialProgress
{
    public List<string> completedTutorials = new List<string>();
    public int totalTutorialsCompleted;
    public float totalTimeSpent;
    public bool hasCompletedBasicTutorial;
}

[System.Serializable]
public class TutorialUI
{
    // UI相关方法（简化实现）
    public void ShowTutorialStep(TutorialStep step) { }
    public void HideTutorialStep() { }
    public void ShowHint(string hint) { }
    public void HideTutorial() { }
}

// 枚举定义
public enum TutorialType
{
    Basic,      // 基础教程
    Advanced,   // 进阶教程
    Feature,    // 功能教程
    Optional    // 可选教程
}

public enum TutorialStepType
{
    Dialog,         // 对话
    Information,    // 信息
    Interaction,    // 交互
    Highlight,      // 高亮
    Warning         // 警告
}

public enum TutorialAction
{
    None,
    CameraMove,
    BuildBuilding,
    TrainUnit,
    BuildResourceBuilding,
    UpgradeUnit,
    BuildDeck,
    UseCard
}