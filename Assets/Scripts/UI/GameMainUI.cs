using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// 游戏主界面系统
/// 管理游戏的主要UI界面，包括资源显示、建筑建造、单位生产等
/// </summary>
public class GameMainUI : MonoBehaviour
{
    [Header("UI组件引用")]
    public Canvas mainCanvas;
    public GameObject gameHUD;
    public GameObject buildingPanel;
    public GameObject unitPanel;
    public GameObject techPanel;
    public GameObject basePanel;
    public GameObject pauseMenu;
    
    [Header("资源显示")]
    public TextMeshProUGUI goldText;
    public TextMeshProUGUI techPointText;
    public Slider goldSlider;
    public Slider techPointSlider;
    
    [Header("游戏状态显示")]
    public TextMeshProUGUI gameTimeText;
    public TextMeshProUGUI victoryConditionText;
    public Slider victoryProgressSlider;
    
    [Header("按钮组")]
    public Button pauseButton;
    public Button settingsButton;
    public Button buildingButton;
    public Button unitButton;
    public Button techButton;
    public Button baseButton;
    
    [Header("通知系统")]
    public GameObject notificationPanel;
    public TextMeshProUGUI notificationText;
    public float notificationDuration = 3f;
    
    // 单例模式
    private static GameMainUI _instance;
    public static GameMainUI Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<GameMainUI>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("GameMainUI");
                    _instance = go.AddComponent<GameMainUI>();
                }
            }
            return _instance;
        }
    }
    
    // UI状态
    private bool isPaused = false;
    private bool isBuildingMode = false;
    private bool isUnitMode = false;
    private bool isTechMode = false;
    private bool isBaseMode = false;
    
    // 通知队列
    private Queue<string> notificationQueue = new Queue<string>();
    private bool isShowingNotification = false;
    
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
    }
    
    void Start()
    {
        InitializeUI();
        SetupEventListeners();
        StartResourceUpdates();
    }
    
    void Update()
    {
        UpdateGameState();
        ProcessNotificationQueue();
    }
    
    /// <summary>
    /// 初始化UI
    /// </summary>
    void InitializeUI()
    {
        // 确保所有面板初始状态正确
        if (gameHUD != null) gameHUD.SetActive(true);
        if (buildingPanel != null) buildingPanel.SetActive(false);
        if (unitPanel != null) unitPanel.SetActive(false);
        if (techPanel != null) techPanel.SetActive(false);
        if (basePanel != null) basePanel.SetActive(false);
        if (pauseMenu != null) pauseMenu.SetActive(false);
        if (notificationPanel != null) notificationPanel.SetActive(false);
        
        // 初始化按钮状态
        UpdateButtonStates();
        
        // 初始化资源显示
        UpdateResourceDisplay();
        
        // 初始化游戏状态显示
        UpdateGameStateDisplay();
    }
    
    /// <summary>
    /// 设置事件监听器
    /// </summary>
    void SetupEventListeners()
    {
        // 按钮事件
        if (pauseButton != null) pauseButton.onClick.AddListener(TogglePause);
        if (settingsButton != null) settingsButton.onClick.AddListener(ShowSettings);
        if (buildingButton != null) buildingButton.onClick.AddListener(ToggleBuildingPanel);
        if (unitButton != null) unitButton.onClick.AddListener(ToggleUnitPanel);
        if (techButton != null) techButton.onClick.AddListener(ToggleTechPanel);
        if (baseButton != null) baseButton.onClick.AddListener(ToggleBasePanel);
        
        // 系统事件
        DualResourceSystem.OnGoldChanged += OnResourceChanged;
        DualResourceSystem.OnTechPointsChanged += OnResourceChanged;
        VictoryConditionSystem.OnGameEnded += OnGameEnded;
        VictoryConditionSystem.OnTimeLimitWarning += OnTimeLimitWarning;
    }
    
    /// <summary>
    /// 开始资源更新
    /// </summary>
    void StartResourceUpdates()
    {
        // 定期更新资源显示
        InvokeRepeating(nameof(UpdateResourceDisplay), 0f, 0.5f);
    }
    
    /// <summary>
    /// 更新游戏状态
    /// </summary>
    void UpdateGameState()
    {
        UpdateGameStateDisplay();
    }
    
    /// <summary>
    /// 更新资源显示
    /// </summary>
    void UpdateResourceDisplay()
    {
        if (DualResourceSystem.Instance == null) return;
        
        int gold = DualResourceSystem.Instance.GetGold();
        int techPoints = DualResourceSystem.Instance.GetTechPoints();
        int maxGold = DualResourceSystem.Instance.maxGold;
        int maxTechPoints = DualResourceSystem.Instance.maxTechPoints;
        
        // 更新文本
        if (goldText != null)
        {
            goldText.text = $"金币: {gold:N0}";
        }
        
        if (techPointText != null)
        {
            techPointText.text = $"科技点: {techPoints:N0}";
        }
        
        // 更新滑动条
        if (goldSlider != null)
        {
            goldSlider.value = (float)gold / maxGold;
        }
        
        if (techPointSlider != null)
        {
            techPointSlider.value = (float)techPoints / maxTechPoints;
        }
    }
    
    /// <summary>
    /// 更新游戏状态显示
    /// </summary>
    void UpdateGameStateDisplay()
    {
        if (VictoryConditionSystem.Instance == null) return;
        
        // 更新游戏时间
        if (gameTimeText != null)
        {
            float gameTime = VictoryConditionSystem.Instance.GetGameTime();
            int minutes = Mathf.FloorToInt(gameTime / 60f);
            int seconds = Mathf.FloorToInt(gameTime % 60f);
            gameTimeText.text = $"游戏时间: {minutes:00}:{seconds:00}";
        }
        
        // 更新胜利条件
        if (victoryConditionText != null)
        {
            var goal = VictoryConditionSystem.Instance.GetCurrentStrategicGoal();
            if (goal != null)
            {
                victoryConditionText.text = $"目标: {goal.description}";
            }
        }
        
        // 更新胜利进度
        if (victoryProgressSlider != null)
        {
            // 这里需要根据实际的胜利条件计算进度
            victoryProgressSlider.value = 0.5f; // 临时值
        }
    }
    
    /// <summary>
    /// 更新按钮状态
    /// </summary>
    void UpdateButtonStates()
    {
        if (buildingButton != null)
        {
            buildingButton.interactable = !isBuildingMode;
        }
        
        if (unitButton != null)
        {
            unitButton.interactable = !isUnitMode;
        }
        
        if (techButton != null)
        {
            techButton.interactable = !isTechMode;
        }
        
        if (baseButton != null)
        {
            baseButton.interactable = !isBaseMode;
        }
    }
    
    /// <summary>
    /// 切换暂停状态
    /// </summary>
    void TogglePause()
    {
        isPaused = !isPaused;
        
        if (pauseMenu != null)
        {
            pauseMenu.SetActive(isPaused);
        }
        
        Time.timeScale = isPaused ? 0f : 1f;
        
        ShowNotification(isPaused ? "游戏已暂停" : "游戏已继续");
    }
    
    /// <summary>
    /// 显示设置界面
    /// </summary>
    void ShowSettings()
    {
        // 这里需要实现设置界面
        ShowNotification("设置界面功能待实现");
    }
    
    /// <summary>
    /// 切换建筑面板
    /// </summary>
    void ToggleBuildingPanel()
    {
        isBuildingMode = !isBuildingMode;
        
        if (buildingPanel != null)
        {
            buildingPanel.SetActive(isBuildingMode);
        }
        
        // 关闭其他面板
        if (isBuildingMode)
        {
            CloseOtherPanels(PanelType.Building);
        }
        
        UpdateButtonStates();
        
        if (isBuildingMode)
        {
            ShowNotification("建筑建造模式");
        }
    }
    
    /// <summary>
    /// 切换单位面板
    /// </summary>
    void ToggleUnitPanel()
    {
        isUnitMode = !isUnitMode;
        
        if (unitPanel != null)
        {
            unitPanel.SetActive(isUnitMode);
        }
        
        // 关闭其他面板
        if (isUnitMode)
        {
            CloseOtherPanels(PanelType.Unit);
        }
        
        UpdateButtonStates();
        
        if (isUnitMode)
        {
            ShowNotification("单位生产模式");
        }
    }
    
    /// <summary>
    /// 切换科技面板
    /// </summary>
    void ToggleTechPanel()
    {
        isTechMode = !isTechMode;
        
        if (techPanel != null)
        {
            techPanel.SetActive(isTechMode);
        }
        
        // 关闭其他面板
        if (isTechMode)
        {
            CloseOtherPanels(PanelType.Tech);
        }
        
        UpdateButtonStates();
        
        if (isTechMode)
        {
            ShowNotification("科技研究模式");
        }
    }
    
    /// <summary>
    /// 切换基地面板
    /// </summary>
    void ToggleBasePanel()
    {
        isBaseMode = !isBaseMode;
        
        if (basePanel != null)
        {
            basePanel.SetActive(isBaseMode);
        }
        
        // 关闭其他面板
        if (isBaseMode)
        {
            CloseOtherPanels(PanelType.Base);
        }
        
        UpdateButtonStates();
        
        if (isBaseMode)
        {
            ShowNotification("基地升级模式");
        }
    }
    
    /// <summary>
    /// 关闭其他面板
    /// </summary>
    void CloseOtherPanels(PanelType currentPanel)
    {
        switch (currentPanel)
        {
            case PanelType.Building:
                if (unitPanel != null) unitPanel.SetActive(false);
                if (techPanel != null) techPanel.SetActive(false);
                if (basePanel != null) basePanel.SetActive(false);
                isUnitMode = false;
                isTechMode = false;
                isBaseMode = false;
                break;
                
            case PanelType.Unit:
                if (buildingPanel != null) buildingPanel.SetActive(false);
                if (techPanel != null) techPanel.SetActive(false);
                if (basePanel != null) basePanel.SetActive(false);
                isBuildingMode = false;
                isTechMode = false;
                isBaseMode = false;
                break;
                
            case PanelType.Tech:
                if (buildingPanel != null) buildingPanel.SetActive(false);
                if (unitPanel != null) unitPanel.SetActive(false);
                if (basePanel != null) basePanel.SetActive(false);
                isBuildingMode = false;
                isUnitMode = false;
                isBaseMode = false;
                break;
                
            case PanelType.Base:
                if (buildingPanel != null) buildingPanel.SetActive(false);
                if (unitPanel != null) unitPanel.SetActive(false);
                if (techPanel != null) techPanel.SetActive(false);
                isBuildingMode = false;
                isUnitMode = false;
                isTechMode = false;
                break;
        }
        
        UpdateButtonStates();
    }
    
    /// <summary>
    /// 显示通知
    /// </summary>
    public void ShowNotification(string message)
    {
        notificationQueue.Enqueue(message);
    }
    
    /// <summary>
    /// 处理通知队列
    /// </summary>
    void ProcessNotificationQueue()
    {
        if (notificationQueue.Count > 0 && !isShowingNotification)
        {
            string message = notificationQueue.Dequeue();
            StartCoroutine(ShowNotificationCoroutine(message));
        }
    }
    
    /// <summary>
    /// 显示通知协程
    /// </summary>
    System.Collections.IEnumerator ShowNotificationCoroutine(string message)
    {
        isShowingNotification = true;
        
        if (notificationPanel != null)
        {
            notificationPanel.SetActive(true);
        }
        
        if (notificationText != null)
        {
            notificationText.text = message;
        }
        
        yield return new WaitForSeconds(notificationDuration);
        
        if (notificationPanel != null)
        {
            notificationPanel.SetActive(false);
        }
        
        isShowingNotification = false;
    }
    
    /// <summary>
    /// 资源变化事件处理
    /// </summary>
    void OnResourceChanged(int currentValue, int changeAmount)
    {
        UpdateResourceDisplay();
        
        // 如果资源变化较大，显示通知
        if (Mathf.Abs(changeAmount) > 100)
        {
            string message = changeAmount > 0 ? 
                $"获得 {changeAmount} 资源" : 
                $"消耗 {Mathf.Abs(changeAmount)} 资源";
            ShowNotification(message);
        }
    }
    
    /// <summary>
    /// 游戏结束事件处理
    /// </summary>
    void OnGameEnded(GameResult result, VictoryConditionType condition)
    {
        string message = "";
        
        switch (result)
        {
            case GameResult.PlayerVictory:
                message = "恭喜！您获得了胜利！";
                break;
            case GameResult.PlayerDefeat:
                message = "很遗憾，您失败了。";
                break;
            case GameResult.Draw:
                message = "平局！";
                break;
            case GameResult.Timeout:
                message = "时间到！";
                break;
        }
        
        ShowNotification(message);
        
        // 显示游戏结束界面
        ShowGameEndUI(result);
    }
    
    /// <summary>
    /// 时间限制警告事件处理
    /// </summary>
    void OnTimeLimitWarning(float remainingTime)
    {
        if (remainingTime <= 60f)
        {
            ShowNotification($"时间警告：剩余 {Mathf.RoundToInt(remainingTime)} 秒");
        }
    }
    
    /// <summary>
    /// 显示游戏结束界面
    /// </summary>
    void ShowGameEndUI(GameResult result)
    {
        // 这里需要实现游戏结束界面
        ShowNotification("游戏结束界面功能待实现");
    }
    
    /// <summary>
    /// 获取当前UI状态
    /// </summary>
    public UIState GetUIState()
    {
        return new UIState
        {
            isPaused = isPaused,
            isBuildingMode = isBuildingMode,
            isUnitMode = isUnitMode,
            isTechMode = isTechMode,
            isBaseMode = isBaseMode,
            activePanel = GetActivePanel()
        };
    }
    
    /// <summary>
    /// 获取当前激活的面板
    /// </summary>
    PanelType GetActivePanel()
    {
        if (isBuildingMode) return PanelType.Building;
        if (isUnitMode) return PanelType.Unit;
        if (isTechMode) return PanelType.Tech;
        if (isBaseMode) return PanelType.Base;
        return PanelType.None;
    }
    
    /// <summary>
    /// 设置UI可见性
    /// </summary>
    public void SetUIVisibility(bool visible)
    {
        if (mainCanvas != null)
        {
            mainCanvas.gameObject.SetActive(visible);
        }
    }
    
    /// <summary>
    /// 重置UI状态
    /// </summary>
    public void ResetUIState()
    {
        isPaused = false;
        isBuildingMode = false;
        isUnitMode = false;
        isTechMode = false;
        isBaseMode = false;
        
        InitializeUI();
        notificationQueue.Clear();
        isShowingNotification = false;
    }
    
    void OnDestroy()
    {
        // 移除事件监听器
        DualResourceSystem.OnGoldChanged -= OnResourceChanged;
        DualResourceSystem.OnTechPointsChanged -= OnResourceChanged;
        VictoryConditionSystem.OnGameEnded -= OnGameEnded;
        VictoryConditionSystem.OnTimeLimitWarning -= OnTimeLimitWarning;
    }
}

/// <summary>
/// 面板类型
/// </summary>
public enum PanelType
{
    None,
    Building,
    Unit,
    Tech,
    Base,
    Settings,
    Pause
}

/// <summary>
/// UI状态
/// </summary>
[System.Serializable]
public class UIState
{
    public bool isPaused;
    public bool isBuildingMode;
    public bool isUnitMode;
    public bool isTechMode;
    public bool isBaseMode;
    public PanelType activePanel;
}
