using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace TD_RTS.Core
{
    /// <summary>
    /// 游戏主管理器
    /// 负责游戏的整体流程控制和状态管理
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("游戏配置")]
        public GameConfig gameConfig;
        
        [Header("管理器引用")]
        public InputManager inputManager;
        public UIManager uiManager;
        public AudioManager audioManager;
        public SaveManager saveManager;
        public WeatherSystem weatherSystem;
        
        [Header("游戏系统引用")]
        public HeroSystem heroSystem;
        public CardSystem cardSystem;
        public PVPSystem pvpSystem;
        public ABTestFramework abTestFramework;
        public AccessibilityManager accessibilityManager;
        public EconomySystem economySystem;
        public ShopSystem shopSystem;
        public CurrencySystem currencySystem;
        public QuestSystem questSystem;
        public SocialSystem socialSystem;
        public LeaderboardSystem leaderboardSystem;
        public TutorialSystem tutorialSystem;
        public SaveSystem saveSystem;
        public ItemSystem itemSystem;
        public InventorySystem inventorySystem;
        public BuffSystem buffSystem;
        public SkillSystem skillSystem;
        public MailSystem mailSystem;
        public NotificationSystem notificationSystem;
        
        [Header("游戏状态")]
        public GameState currentState = GameState.MainMenu;
        public GameMode currentMode = GameMode.SinglePlayer;
        
        // 单例模式
        public static GameManager Instance { get; private set; }
        
        // 游戏数据
        private PlayerData playerData;
        private LevelData currentLevelData;
        
        // 游戏时间
        private float gameStartTime;
        private float gameTime;
        
        // 游戏状态变化事件
        public System.Action<GameState> OnGameStateChanged;
        
        void Awake()
        {
            // 单例模式初始化
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeGame();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        void Start()
        {
            // 游戏启动流程
            StartCoroutine(GameStartupSequence());
        }
        
        /// <summary>
        /// 初始化游戏
        /// </summary>
        void InitializeGame()
        {
            // 初始化管理器
            InitializeManagers();
            
            // 加载游戏配置
            LoadGameConfig();
            
            // 初始化玩家数据
            InitializePlayerData();
            
            Debug.Log("游戏管理器初始化完成");
        }
        
        /// <summary>
        /// 初始化管理器
        /// </summary>
        void InitializeManagers()
        {
            // 确保所有管理器存在
            if (inputManager == null)
                inputManager = gameObject.AddComponent<InputManager>();
            
            if (uiManager == null)
                uiManager = gameObject.AddComponent<UIManager>();
            
            if (audioManager == null)
                audioManager = gameObject.AddComponent<AudioManager>();
            
            if (saveManager == null)
                saveManager = gameObject.AddComponent<SaveManager>();
            
            if (weatherSystem == null)
                weatherSystem = gameObject.AddComponent<WeatherSystem>();
            
            // 初始化游戏系统
            if (heroSystem == null)
                heroSystem = gameObject.AddComponent<HeroSystem>();
            
            if (cardSystem == null)
                cardSystem = gameObject.AddComponent<CardSystem>();
            
            if (pvpSystem == null)
                pvpSystem = gameObject.AddComponent<PVPSystem>();
            
            if (abTestFramework == null)
                abTestFramework = gameObject.AddComponent<ABTestFramework>();
            
            if (accessibilityManager == null)
                accessibilityManager = gameObject.AddComponent<AccessibilityManager>();
            
            if (economySystem == null)
                economySystem = gameObject.AddComponent<EconomySystem>();
            
            if (shopSystem == null)
                shopSystem = gameObject.AddComponent<ShopSystem>();
            
            if (currencySystem == null)
                currencySystem = gameObject.AddComponent<CurrencySystem>();
            
            if (questSystem == null)
                questSystem = gameObject.AddComponent<QuestSystem>();
            
            if (socialSystem == null)
                socialSystem = gameObject.AddComponent<SocialSystem>();
            
            if (leaderboardSystem == null)
                leaderboardSystem = gameObject.AddComponent<LeaderboardSystem>();
            
            if (tutorialSystem == null)
                tutorialSystem = gameObject.AddComponent<TutorialSystem>();
            
            if (saveSystem == null)
                saveSystem = gameObject.AddComponent<SaveSystem>();
            
            if (itemSystem == null)
                itemSystem = gameObject.AddComponent<ItemSystem>();
            
            if (inventorySystem == null)
                inventorySystem = gameObject.AddComponent<InventorySystem>();
            
            if (buffSystem == null)
                buffSystem = gameObject.AddComponent<BuffSystem>();
            
            if (skillSystem == null)
                skillSystem = gameObject.AddComponent<SkillSystem>();
            
            if (mailSystem == null)
                mailSystem = gameObject.AddComponent<MailSystem>();
            
            if (notificationSystem == null)
                notificationSystem = gameObject.AddComponent<NotificationSystem>();
        }
        
        /// <summary>
        /// 加载游戏配置
        /// </summary>
        void LoadGameConfig()
        {
            if (gameConfig == null)
            {
                gameConfig = Resources.Load<GameConfig>("Configs/GameConfig");
                if (gameConfig == null)
                {
                    Debug.LogWarning("游戏配置未找到，使用默认配置");
                    gameConfig = CreateDefaultGameConfig();
                }
            }
        }
        
        /// <summary>
        /// 创建默认游戏配置
        /// </summary>
        GameConfig CreateDefaultGameConfig()
        {
            GameConfig config = ScriptableObject.CreateInstance<GameConfig>();
            config.InitializeDefault();
            return config;
        }
        
        /// <summary>
        /// 初始化玩家数据
        /// </summary>
        void InitializePlayerData()
        {
            playerData = saveManager.LoadPlayerData();
            if (playerData == null)
            {
                playerData = new PlayerData();
                playerData.InitializeDefault();
                saveManager.SavePlayerData(playerData);
            }
        }
        
        /// <summary>
        /// 游戏启动序列
        /// </summary>
        IEnumerator GameStartupSequence()
        {
            // 显示启动画面
            uiManager.ShowStartupScreen();
            
            // 预加载资源
            yield return StartCoroutine(PreloadResources());
            
            // 初始化音频
            audioManager.Initialize();
            
            // 进入主菜单
            ChangeState(GameState.MainMenu);
            
            yield return null;
        }
        
        /// <summary>
        /// 预加载资源
        /// </summary>
        IEnumerator PreloadResources()
        {
            // 预加载关键资源
            yield return Resources.LoadAsync<GameObject>("Prefabs/UI/MainMenu");
            yield return Resources.LoadAsync<GameObject>("Prefabs/UI/GameplayUI");
            yield return Resources.LoadAsync<GameObject>("Prefabs/Units/BasicUnit");
            yield return Resources.LoadAsync<GameObject>("Prefabs/Buildings/BasicTower");
            
            Debug.Log("资源预加载完成");
        }
        
        /// <summary>
        /// 改变游戏状态
        /// </summary>
        public void ChangeState(GameState newState)
        {
            if (currentState == newState) return;
            
            GameState previousState = currentState;
            currentState = newState;
            
            OnStateChanged(previousState, newState);
        }
        
        /// <summary>
        /// 状态改变处理
        /// </summary>
        void OnStateChanged(GameState previousState, GameState newState)
        {
            Debug.Log($"游戏状态改变: {previousState} -> {newState}");
            
            switch (newState)
            {
                case GameState.MainMenu:
                    OnEnterMainMenu();
                    break;
                case GameState.LevelSelect:
                    OnEnterLevelSelect();
                    break;
                case GameState.Gameplay:
                    OnEnterGameplay();
                    break;
                case GameState.Paused:
                    OnEnterPaused();
                    break;
                case GameState.GameOver:
                    OnEnterGameOver();
                    break;
                case GameState.Settings:
                    OnEnterSettings();
                    break;
            }
        }
        
        /// <summary>
        /// 进入主菜单
        /// </summary>
        void OnEnterMainMenu()
        {
            uiManager.ShowMainMenu();
            audioManager.PlayMusic("MainMenu");
        }
        
        /// <summary>
        /// 进入关卡选择
        /// </summary>
        void OnEnterLevelSelect()
        {
            uiManager.ShowLevelSelect();
            audioManager.PlayMusic("LevelSelect");
        }
        
        /// <summary>
        /// 进入游戏玩法
        /// </summary>
        void OnEnterGameplay()
        {
            uiManager.ShowGameplayUI();
            audioManager.PlayMusic("Gameplay");
        }
        
        /// <summary>
        /// 进入暂停状态
        /// </summary>
        void OnEnterPaused()
        {
            uiManager.ShowPauseMenu();
            Time.timeScale = 0f;
        }
        
        /// <summary>
        /// 进入游戏结束
        /// </summary>
        void OnEnterGameOver()
        {
            uiManager.ShowGameOverScreen();
            audioManager.PlayMusic("GameOver");
        }
        
        /// <summary>
        /// 进入设置
        /// </summary>
        void OnEnterSettings()
        {
            uiManager.ShowSettingsMenu();
        }
        
        /// <summary>
        /// 开始游戏
        /// </summary>
        public void StartGame(GameMode mode)
        {
            currentMode = mode;
            ChangeState(GameState.LevelSelect);
        }
        
        /// <summary>
        /// 加载关卡
        /// </summary>
        public void LoadLevel(string levelName)
        {
            StartCoroutine(LoadLevelCoroutine(levelName));
        }
        
        /// <summary>
        /// 加载关卡协程
        /// </summary>
        IEnumerator LoadLevelCoroutine(string levelName)
        {
            // 显示加载界面
            uiManager.ShowLoadingScreen();
            
            // 加载关卡数据
            currentLevelData = LoadLevelData(levelName);
            if (currentLevelData == null)
            {
                Debug.LogError($"关卡数据加载失败: {levelName}");
                uiManager.ShowError("关卡加载失败");
                yield break;
            }
            
            // 加载游戏场景
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync("Gameplay");
            while (!asyncLoad.isDone)
            {
                uiManager.UpdateLoadingProgress(asyncLoad.progress);
                yield return null;
            }
            
            // 初始化游戏玩法
            InitializeGameplay();
            
            // 隐藏加载界面
            uiManager.HideLoadingScreen();
            
            // 进入游戏状态
            ChangeState(GameState.Gameplay);
        }
        
        /// <summary>
        /// 加载关卡数据
        /// </summary>
        LevelData LoadLevelData(string levelName)
        {
            TextAsset levelFile = Resources.Load<TextAsset>($"Levels/{levelName}");
            if (levelFile != null)
            {
                return JsonUtility.FromJson<LevelData>(levelFile.text);
            }
            return null;
        }
        
        /// <summary>
        /// 初始化游戏玩法
        /// </summary>
        void InitializeGameplay()
        {
            // 初始化游戏玩法管理器
            var gameplayManager = FindObjectOfType<GameplayManager>();
            if (gameplayManager != null)
            {
                gameplayManager.Initialize(currentLevelData);
            }
        }
        
        /// <summary>
        /// 暂停游戏
        /// </summary>
        public void PauseGame()
        {
            if (currentState == GameState.Gameplay)
            {
                ChangeState(GameState.Paused);
            }
        }
        
        /// <summary>
        /// 恢复游戏
        /// </summary>
        public void ResumeGame()
        {
            if (currentState == GameState.Paused)
            {
                ChangeState(GameState.Gameplay);
                Time.timeScale = 1f;
            }
        }
        
        /// <summary>
        /// 退出游戏
        /// </summary>
        public void QuitGame()
        {
            // 保存游戏数据
            saveManager.SavePlayerData(playerData);
            
            // 退出应用
            Application.Quit();
        }
        
        /// <summary>
        /// 获取玩家数据
        /// </summary>
        public PlayerData GetPlayerData()
        {
            return playerData;
        }
        
        /// <summary>
        /// 获取当前关卡数据
        /// </summary>
        public LevelData GetCurrentLevelData()
        {
            return currentLevelData;
        }
        
        /// <summary>
        /// 获取游戏时间
        /// </summary>
        public float GetGameTime()
        {
            return gameTime;
        }
        
        /// <summary>
        /// 获取当前游戏状态
        /// </summary>
        public GameState GetCurrentState()
        {
            return currentState;
        }
        
        /// <summary>
        /// 改变游戏状态
        /// </summary>
        void ChangeState(GameState newState)
        {
            GameState previousState = currentState;
            currentState = newState;
            
            // 处理状态变化
            switch (newState)
            {
                case GameState.Gameplay:
                    gameStartTime = Time.time;
                    gameTime = 0f;
                    Time.timeScale = 1f;
                    break;
                case GameState.Paused:
                    Time.timeScale = 0f;
                    break;
                case GameState.GameOver:
                    Time.timeScale = 0f;
                    break;
            }
            
            // 触发状态变化事件
            OnGameStateChanged?.Invoke(newState);
            
            Debug.Log($"GameManager: 游戏状态从 {previousState} 变为 {newState}");
        }
        
        void Update()
        {
            // 更新游戏时间
            if (currentState == GameState.Gameplay)
            {
                gameTime = Time.time - gameStartTime;
            }
            
            // 处理输入
            HandleInput();
        }
        
        /// <summary>
        /// 处理输入
        /// </summary>
        void HandleInput()
        {
            // ESC键暂停/恢复游戏
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (currentState == GameState.Gameplay)
                {
                    PauseGame();
                }
                else if (currentState == GameState.Paused)
                {
                    ResumeGame();
                }
            }
        }
    }
    
    /// <summary>
    /// 游戏状态枚举
    /// </summary>
    public enum GameState
    {
        MainMenu,       // 主菜单
        LevelSelect,    // 关卡选择
        Gameplay,       // 游戏玩法
        Playing,        // 正在游戏（与Gameplay相同，为了兼容性）
        Paused,         // 暂停
        GameOver,       // 游戏结束
        Settings        // 设置
    }
    
    /// <summary>
    /// 游戏模式枚举
    /// </summary>
    public enum GameMode
    {
        SinglePlayer,   // 单人游戏
        MultiPlayer,    // 多人游戏
        Tutorial        // 教程模式
    }
}

// 说明性注释补充（在不改变行为的前提下添加）
// - 本脚本为场景常驻的全局管理器，采用单例模式（Instance）。
// - Awake 中调用 InitializeGame 完成轻量初始化；Start 中通过协程执行可能耗时的启动流程（资源预加载、UI 显示等），以避免卡顿。
// - LoadLevel 使用协程在后台加载场景并同步显示加载进度，加载后调用 InitializeGameplay 将 level 数据注入 Gameplay 管理器。
// - 注意：Time.timeScale 在暂停/恢复时被修改，请确保音频/动画等对 timeScale 的依赖性被正确处理。
