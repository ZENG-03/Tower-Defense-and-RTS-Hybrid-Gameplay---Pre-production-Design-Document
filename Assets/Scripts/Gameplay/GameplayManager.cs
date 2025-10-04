using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace Gameplay
{
    /// <summary>
    /// 游戏玩法管理器
    /// 负责管理游戏的核心玩法逻辑
    /// </summary>
    public class GameplayManager : MonoBehaviour
    {
        [Header("游戏配置")]
        public GameplayConfig gameplayConfig;
        
        [Header("管理器引用")]
        public UnitManager unitManager;
        public BuildingManager buildingManager;
        public ResourceManager resourceManager;
        public AIManager aiManager;
        public WaveManager waveManager;
        public TD_RTS.Core.WeatherSystem weatherSystem;
        public TD_RTS.Core.WeatherEventHandler weatherEventHandler;
        
        [Header("游戏状态")]
        public GameplayState currentState = GameplayState.Preparing;
        public float gameTime = 0f;
        public int playerScore = 0;
        public bool isPaused = false;
        
        // 游戏数据
        private LevelData currentLevelData;
        private PlayerData playerData;
        
        // 游戏事件
        public System.Action OnGameStart;
        public System.Action OnGamePause;
        public System.Action OnGameResume;
        public System.Action OnGameEnd;
        public System.Action<int> OnScoreChanged;
        
        void Start()
        {
            InitializeGameplay();
        }
        
        /// <summary>
        /// 初始化游戏玩法
        /// </summary>
        public void Initialize(LevelData levelData)
        {
            currentLevelData = levelData;
            InitializeGameplay();
        }
        
        /// <summary>
        /// 初始化游戏玩法
        /// </summary>
        void InitializeGameplay()
        {
            // 初始化配置
            if (gameplayConfig == null)
            {
                gameplayConfig = CreateDefaultGameplayConfig();
            }
            
            // 初始化管理器
            InitializeManagers();
            
            // 初始化游戏数据
            InitializeGameData();
            
            // 开始游戏
            StartGame();
            
            Debug.Log("游戏玩法管理器初始化完成");
        }
        
        /// <summary>
        /// 创建默认游戏配置
        /// </summary>
        GameplayConfig CreateDefaultGameplayConfig()
        {
            GameplayConfig config = ScriptableObject.CreateInstance<GameplayConfig>();
            config.InitializeDefault();
            return config;
        }
        
        /// <summary>
        /// 初始化管理器
        /// </summary>
        void InitializeManagers()
        {
            // 确保所有管理器存在
            if (unitManager == null)
                unitManager = gameObject.AddComponent<UnitManager>();
            
            if (buildingManager == null)
                buildingManager = gameObject.AddComponent<BuildingManager>();
            
            if (resourceManager == null)
                resourceManager = gameObject.AddComponent<ResourceManager>();
            
            if (aiManager == null)
                aiManager = gameObject.AddComponent<AIManager>();
            
            if (waveManager == null)
                waveManager = gameObject.AddComponent<WaveManager>();
            
            if (weatherSystem == null)
                weatherSystem = gameObject.AddComponent<TD_RTS.Core.WeatherSystem>();
            
            if (weatherEventHandler == null)
                weatherEventHandler = gameObject.AddComponent<TD_RTS.Core.WeatherEventHandler>();
            
            // 初始化管理器
            unitManager.Initialize();
            buildingManager.Initialize();
            resourceManager.Initialize();
            aiManager.Initialize();
            waveManager.Initialize();
            // WeatherSystem通过单例模式自动初始化
        }
        
        /// <summary>
        /// 初始化游戏数据
        /// </summary>
        void InitializeGameData()
        {
            if (currentLevelData != null)
            {
                // 设置初始资源
                resourceManager.SetGold(currentLevelData.initialGold);
                resourceManager.SetTechPoints(currentLevelData.initialTechPoints);
                
                // 设置玩家起始位置
                Vector3 startPos = new Vector3(
                    currentLevelData.playerStartPosition.x,
                    currentLevelData.playerStartPosition.y,
                    0
                );
                
                // 创建玩家基地
                buildingManager.CreateBuilding("CommandCenter", startPos, false);
                
                // 初始化敌人波次
                waveManager.SetEnemyWaves(currentLevelData.enemyWaves);
            }
        }
        
        /// <summary>
        /// 开始游戏
        /// </summary>
        public void StartGame()
        {
            currentState = GameplayState.Playing;
            gameTime = 0f;
            playerScore = 0;
            isPaused = false;
            
            OnGameStart?.Invoke();
            
            // 开始敌人波次
            waveManager.StartWaves();
            
            Debug.Log("游戏开始");
        }
        
        /// <summary>
        /// 暂停游戏
        /// </summary>
        public void PauseGame()
        {
            if (currentState == GameplayState.Playing)
            {
                currentState = GameplayState.Paused;
                isPaused = true;
                Time.timeScale = 0f;
                
                OnGamePause?.Invoke();
                
                Debug.Log("游戏暂停");
            }
        }
        
        /// <summary>
        /// 恢复游戏
        /// </summary>
        public void ResumeGame()
        {
            if (currentState == GameplayState.Paused)
            {
                currentState = GameplayState.Playing;
                isPaused = false;
                Time.timeScale = 1f;
                
                OnGameResume?.Invoke();
                
                Debug.Log("游戏恢复");
            }
        }
        
        /// <summary>
        /// 结束游戏
        /// </summary>
        public void EndGame(GameResult result)
        {
            currentState = GameplayState.Ended;
            isPaused = true;
            Time.timeScale = 0f;
            
            OnGameEnd?.Invoke();
            
            // 保存游戏结果
            SaveGameResult(result);
            
            Debug.Log($"游戏结束: {result}");
        }
        
        /// <summary>
        /// 保存游戏结果
        /// </summary>
        void SaveGameResult(GameResult result)
        {
            if (currentLevelData != null)
            {
                LevelProgress progress = new LevelProgress();
                progress.levelName = currentLevelData.levelName;
                progress.score = playerScore;
                progress.time = gameTime;
                progress.result = result;
                progress.isCompleted = (result == GameResult.Victory);
                
                // 保存到存档系统
                var saveManager = Core.GameManager.Instance?.GetComponent<Core.SaveManager>();
                if (saveManager != null)
                {
                    saveManager.SaveLevelProgress(progress);
                }
            }
        }
        
        /// <summary>
        /// 更新分数
        /// </summary>
        public void UpdateScore(int score)
        {
            playerScore += score;
            OnScoreChanged?.Invoke(playerScore);
        }
        
        /// <summary>
        /// 检查胜利条件
        /// </summary>
        public void CheckVictoryCondition()
        {
            if (currentLevelData == null) return;
            
            bool isVictory = false;
            
            switch (currentLevelData.victoryCondition)
            {
                case VictoryCondition.DestroyBase:
                    isVictory = CheckDestroyBaseCondition();
                    break;
                case VictoryCondition.SurviveTime:
                    isVictory = CheckSurviveTimeCondition();
                    break;
                case VictoryCondition.CaptureArea:
                    isVictory = CheckCaptureAreaCondition();
                    break;
                case VictoryCondition.CollectResources:
                    isVictory = CheckCollectResourcesCondition();
                    break;
            }
            
            if (isVictory)
            {
                EndGame(GameResult.Victory);
            }
        }
        
        /// <summary>
        /// 检查摧毁基地条件
        /// </summary>
        bool CheckDestroyBaseCondition()
        {
            // 检查是否摧毁了所有敌方基地
            var enemyBuildings = buildingManager.GetEnemyBuildings();
            return enemyBuildings.Count == 0;
        }
        
        /// <summary>
        /// 检查存活时间条件
        /// </summary>
        bool CheckSurviveTimeCondition()
        {
            return gameTime >= currentLevelData.timeLimit;
        }
        
        /// <summary>
        /// 检查占领区域条件
        /// </summary>
        bool CheckCaptureAreaCondition()
        {
            // 检查占领区域比例
            var playerBuildings = buildingManager.GetPlayerBuildings();
            var totalBuildings = buildingManager.GetAllBuildings();
            
            float playerRatio = (float)playerBuildings.Count / totalBuildings.Count;
            return playerRatio >= 0.7f; // 70%以上
        }
        
        /// <summary>
        /// 检查收集资源条件
        /// </summary>
        bool CheckCollectResourcesCondition()
        {
            return playerScore >= currentLevelData.targetScore;
        }
        
        /// <summary>
        /// 检查失败条件
        /// </summary>
        public void CheckDefeatCondition()
        {
            // 检查玩家基地是否被摧毁
            var playerBuildings = buildingManager.GetPlayerBuildings();
            bool hasCommandCenter = false;
            
            foreach (var building in playerBuildings)
            {
                if (building.buildingType == "CommandCenter")
                {
                    hasCommandCenter = true;
                    break;
                }
            }
            
            if (!hasCommandCenter)
            {
                EndGame(GameResult.Defeat);
            }
        }
        
        void Update()
        {
            if (currentState == GameplayState.Playing && !isPaused)
            {
                // 更新游戏时间
                gameTime += Time.deltaTime;
                
                // 检查胜利条件
                CheckVictoryCondition();
                
                // 检查失败条件
                CheckDefeatCondition();
            }
        }
        
        /// <summary>
        /// 获取当前游戏状态
        /// </summary>
        public GameplayState GetCurrentState()
        {
            return currentState;
        }
        
        /// <summary>
        /// 获取游戏时间
        /// </summary>
        public float GetGameTime()
        {
            return gameTime;
        }
        
        /// <summary>
        /// 获取玩家分数
        /// </summary>
        public int GetPlayerScore()
        {
            return playerScore;
        }
        
        /// <summary>
        /// 获取当前关卡数据
        /// </summary>
        public LevelData GetCurrentLevelData()
        {
            return currentLevelData;
        }
    }
    
    /// <summary>
    /// 游戏玩法状态
    /// </summary>
    public enum GameplayState
    {
        Preparing,  // 准备中
        Playing,    // 游戏中
        Paused,     // 暂停
        Ended       // 结束
    }
    
    /// <summary>
    /// 游戏结果
    /// </summary>
    public enum GameResult
    {
        Victory,    // 胜利
        Defeat,     // 失败
        Timeout     // 超时
    }
}
