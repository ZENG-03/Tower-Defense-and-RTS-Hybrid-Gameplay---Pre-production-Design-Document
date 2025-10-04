using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    /// <summary>
    /// 游戏UI管理器
    /// 负责管理游戏中的各种UI界面和HUD元素
    /// </summary>
    public class GameUIManager : MonoBehaviour
    {
        [Header("UI引用")]
        public TextMeshProUGUI goldText;
        public TextMeshProUGUI techText;
        public TextMeshProUGUI timeText;
        public TextMeshProUGUI unitCountText;
        public TextMeshProUGUI buildingCountText;
        
        [Header("选择面板")]
        public GameObject selectionPanel;
        public TextMeshProUGUI selectedUnitName;
        public TextMeshProUGUI selectedUnitHealth;
        public Slider selectedUnitHealthBar;
        
        [Header("生产面板")]
        public GameObject productionPanel;
        public Transform productionQueueParent;
        public GameObject productionQueueItemPrefab;
        
        [Header("建筑面板")]
        public GameObject buildingPanel;
        public Button buildBarracksButton;
        public Button buildFactoryButton;
        public Button buildAirfieldButton;
        
        [Header("游戏状态")]
        public GameObject pauseMenu;
        public GameObject gameOverPanel;
        public TextMeshProUGUI gameOverText;
        
        // 私有引用
        private ResourceManager resourceManager;
        private UnitManager unitManager;
        private BuildingManagerBehaviour buildingManager;
        private GameManager gameManager;
        
        // UI状态
        private Unit selectedUnit;
        private Building selectedBuilding;
        private bool isPaused = false;
        
        private void Start()
        {
            InitializeUI();
            SubscribeToEvents();
        }
        
        /// <summary>
        /// 初始化UI
        /// </summary>
        void InitializeUI()
        {
            // 获取管理器引用
            resourceManager = ResourceManager.Instance;
            unitManager = UnitManager.Instance;
            buildingManager = BuildingManagerBehaviour.Instance;
            gameManager = GameManager.Instance;
            
            // 初始化UI状态
            if (selectionPanel != null) selectionPanel.SetActive(false);
            if (productionPanel != null) productionPanel.SetActive(false);
            if (buildingPanel != null) buildingPanel.SetActive(false);
            if (pauseMenu != null) pauseMenu.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            
            // 更新初始资源显示
            UpdateResourceDisplay();
            
            Debug.Log("GameUIManager: UI初始化完成");
        }
        
        /// <summary>
        /// 订阅事件
        /// </summary>
        void SubscribeToEvents()
        {
            // 订阅资源变化事件
            if (resourceManager != null)
            {
                resourceManager.OnPlayerResourcesChanged += OnPlayerResourcesChanged;
            }
            
            // 订阅输入管理器事件
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnUnitSelected += OnUnitSelected;
                InputManager.Instance.OnBuildingSelected += OnBuildingSelected;
            }
            
            // 订阅游戏管理器事件
            if (gameManager != null)
            {
                gameManager.OnGameStateChanged += OnGameStateChanged;
            }
        }
        
        /// <summary>
        /// 取消订阅事件
        /// </summary>
        void OnDestroy()
        {
            if (resourceManager != null)
            {
                resourceManager.OnPlayerResourcesChanged -= OnPlayerResourcesChanged;
            }
            
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnUnitSelected -= OnUnitSelected;
                InputManager.Instance.OnBuildingSelected -= OnBuildingSelected;
            }
            
            if (gameManager != null)
            {
                gameManager.OnGameStateChanged -= OnGameStateChanged;
            }
        }
        
        void Update()
        {
            UpdateTimeDisplay();
            UpdateUnitCount();
            UpdateBuildingCount();
            HandleKeyboardInput();
        }
        
        /// <summary>
        /// 处理键盘输入
        /// </summary>
        void HandleKeyboardInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePauseMenu();
            }
            
            if (Input.GetKeyDown(KeyCode.B))
            {
                ToggleBuildingPanel();
            }
        }
        
        /// <summary>
        /// 更新资源显示
        /// </summary>
        void UpdateResourceDisplay()
        {
            if (resourceManager == null) return;
            
            if (goldText != null)
                goldText.text = $"金币: {resourceManager.GetPlayerGold()}";
                
            if (techText != null)
                techText.text = $"科技: {resourceManager.GetPlayerTechPoints()}";
        }
        
        /// <summary>
        /// 更新时间显示
        /// </summary>
        void UpdateTimeDisplay()
        {
            if (timeText != null && gameManager != null)
            {
                float gameTime = gameManager.GetGameTime();
                int minutes = Mathf.FloorToInt(gameTime / 60);
                int seconds = Mathf.FloorToInt(gameTime % 60);
                timeText.text = $"时间: {minutes:00}:{seconds:00}";
            }
        }
        
        /// <summary>
        /// 更新单位数量显示
        /// </summary>
        void UpdateUnitCount()
        {
            if (unitCountText != null && unitManager != null)
            {
                int playerUnits = unitManager.GetPlayerUnits().Count;
                int aiUnits = unitManager.GetAIUnits().Count;
                unitCountText.text = $"单位: {playerUnits} vs {aiUnits}";
            }
        }
        
        /// <summary>
        /// 更新建筑数量显示
        /// </summary>
        void UpdateBuildingCount()
        {
            if (buildingCountText != null && buildingManager != null)
            {
                int playerBuildings = buildingManager.GetPlayerBuildings().Count;
                int aiBuildings = buildingManager.GetAIBuildings().Count;
                buildingCountText.text = $"建筑: {playerBuildings} vs {aiBuildings}";
            }
        }
        
        /// <summary>
        /// 显示选中的单位信息
        /// </summary>
        void ShowSelectedUnit(Unit unit)
        {
            if (selectionPanel == null) return;
            
            selectedUnit = unit;
            selectedBuilding = null;
            
            if (unit != null)
            {
                selectionPanel.SetActive(true);
                
                if (selectedUnitName != null)
                    selectedUnitName.text = $"单位: {unit.unitType}";
                    
                if (selectedUnitHealth != null)
                    selectedUnitHealth.text = $"生命: {unit.currentHealth:F0}/{unit.maxHealth:F0}";
                    
                if (selectedUnitHealthBar != null)
                {
                    selectedUnitHealthBar.value = unit.currentHealth / unit.maxHealth;
                }
            }
            else
            {
                selectionPanel.SetActive(false);
            }
        }
        
        /// <summary>
        /// 显示选中的建筑信息
        /// </summary>
        void ShowSelectedBuilding(Building building)
        {
            if (selectionPanel == null) return;
            
            selectedBuilding = building;
            selectedUnit = null;
            
            if (building != null)
            {
                selectionPanel.SetActive(true);
                
                if (selectedUnitName != null)
                    selectedUnitName.text = $"建筑: {building.buildingType}";
                    
                if (selectedUnitHealth != null)
                    selectedUnitHealth.text = $"生命: {building.currentHealth:F0}/{building.maxHealth:F0}";
                    
                if (selectedUnitHealthBar != null)
                {
                    selectedUnitHealthBar.value = building.currentHealth / building.maxHealth;
                }
                
                // 显示生产面板（如果是生产建筑）
                ShowProductionPanel(building);
            }
            else
            {
                selectionPanel.SetActive(false);
                HideProductionPanel();
            }
        }
        
        /// <summary>
        /// 显示生产面板
        /// </summary>
        void ShowProductionPanel(Building building)
        {
            if (productionPanel == null) return;
            
            // 检查建筑是否可以生产单位
            bool canProduce = building.buildingType == Building.BuildingType.Barracks ||
                             building.buildingType == Building.BuildingType.Factory ||
                             building.buildingType == Building.BuildingType.Airfield;
            
            productionPanel.SetActive(canProduce);
        }
        
        /// <summary>
        /// 隐藏生产面板
        /// </summary>
        void HideProductionPanel()
        {
            if (productionPanel != null)
                productionPanel.SetActive(false);
        }
        
        /// <summary>
        /// 切换建筑面板
        /// </summary>
        public void ToggleBuildingPanel()
        {
            if (buildingPanel != null)
            {
                buildingPanel.SetActive(!buildingPanel.activeSelf);
            }
        }
        
        /// <summary>
        /// 切换暂停菜单
        /// </summary>
        public void TogglePauseMenu()
        {
            isPaused = !isPaused;
            
            if (pauseMenu != null)
                pauseMenu.SetActive(isPaused);
                
            if (gameManager != null)
            {
                if (isPaused)
                    gameManager.PauseGame();
                else
                    gameManager.ResumeGame();
            }
        }
        
        /// <summary>
        /// 显示游戏结束界面
        /// </summary>
        public void ShowGameOver(bool playerWon)
        {
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
                
                if (gameOverText != null)
                    gameOverText.text = playerWon ? "胜利!" : "失败!";
            }
        }
        
        // 事件处理方法
        void OnPlayerResourcesChanged(int gold, int tech)
        {
            UpdateResourceDisplay();
        }
        
        void OnUnitSelected(Unit unit)
        {
            ShowSelectedUnit(unit);
        }
        
        void OnBuildingSelected(Building building)
        {
            ShowSelectedBuilding(building);
        }
        
        void OnGameStateChanged(GameManager.GameState newState)
        {
            switch (newState)
            {
                case GameManager.GameState.Playing:
                    if (gameOverPanel != null) gameOverPanel.SetActive(false);
                    break;
                case GameManager.GameState.Paused:
                    if (pauseMenu != null) pauseMenu.SetActive(true);
                    break;
                case GameManager.GameState.GameOver:
                    // 这里可以根据胜负条件显示不同的结果
                    ShowGameOver(false); // 暂时默认失败
                    break;
            }
        }
        
        // 按钮事件处理方法
        public void OnBuildBarracksButton()
        {
            // 实现建造兵营逻辑
            Debug.Log("建造兵营");
        }
        
        public void OnBuildFactoryButton()
        {
            // 实现建造工厂逻辑
            Debug.Log("建造工厂");
        }
        
        public void OnBuildAirfieldButton()
        {
            // 实现建造机场逻辑
            Debug.Log("建造机场");
        }
        
        public void OnResumeButton()
        {
            TogglePauseMenu();
        }
        
        public void OnMainMenuButton()
        {
            // 返回主菜单逻辑
            Debug.Log("返回主菜单");
        }
        
        public void OnQuitButton()
        {
            Application.Quit();
        }
    }
}