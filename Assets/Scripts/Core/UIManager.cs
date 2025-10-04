// filepath: c:\Users\12632\塔防与RTS融合玩法前期设计文档（未开发）\Assets\Scripts\Core\UIManager.cs
using UnityEngine;
using UnityEngine.UI;
using System.Text;

namespace TD_RTS.Core
{
    /// <summary>
    /// UI 管理系统（基础 HUD）
    /// 职责：
    /// 1. 监听资源变化并更新显示
    /// 2. 监听单位/建筑创建与销毁，显示数量/简要统计
    /// 3. 显示游戏时间、状态、胜利/失败面板
    /// 4. 提供刷新接口（便于后续拓展事件总线）
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("基础文本引用 (可选)")]
        public Text playerGoldText;
        public Text playerTechText;
        public Text aiGoldText;           // 调试用，可选显示
        public Text gameTimeText;
        public Text gameStateText;
        public Text unitSummaryText;
        public Text buildingSummaryText;

        [Header("生产/队列显示 (可选)")]
        public Text productionQueueText;
        public Text productionProgressText;

        [Header("结果/状态面板 (可选)")]
        public GameObject victoryPanel;
        public GameObject defeatPanel;

        [Header("刷新频率")] public float summaryRefreshInterval = 1f;
        private float summaryTimer = 0f;

        // 缓存引用
        private ResourceManager rm;
        private BuildingManagerBehaviour bm;
        private UnitManager um;
        private GameManager gm;

        public static UIManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null) Instance = this; else { Destroy(gameObject); return; }
        }

        private void Start()
        {
            // 尝试获取引用
            rm = ResourceManager.Instance;
            bm = BuildingManagerBehaviour.Instance;
            um = UnitManager.Instance;
            gm = GameManager.Instance;

            SubscribeEvents();
            InitialRefresh();
        }

        private void SubscribeEvents()
        {
            if (rm != null)
            {
                rm.OnPlayerResourcesChanged += OnPlayerResourcesChanged;
                rm.OnAIResourcesChanged += OnAIResourcesChanged;
            }

            if (bm != null)
            {
                bm.OnBuildingCreated += OnBuildingChanged;
                bm.OnBuildingDestroyed += OnBuildingChanged;
                bm.OnBuildingUpgraded += OnBuildingChanged;
                bm.OnBuildingCaptured += OnBuildingChanged;
            }

            if (um != null)
            {
                um.OnUnitCreated += OnUnitChanged;
                um.OnUnitDestroyed += OnUnitChanged;
            }

            if (gm != null)
            {
                gm.OnStateChanged += OnGameStateChanged;
                gm.OnGameEnd += OnGameEnd;
            }

            // Subscribe to unified production status event
            EventBus.Subscribe<ProductionStatusUpdated>(OnProductionStatusUpdated);
        }

        private void OnDestroy()
        {
            if (rm != null)
            {
                rm.OnPlayerResourcesChanged -= OnPlayerResourcesChanged;
                rm.OnAIResourcesChanged -= OnAIResourcesChanged;
            }
            if (bm != null)
            {
                bm.OnBuildingCreated -= OnBuildingChanged;
                bm.OnBuildingDestroyed -= OnBuildingChanged;
                bm.OnBuildingUpgraded -= OnBuildingChanged;
                bm.OnBuildingCaptured -= OnBuildingChanged;
            }
            if (um != null)
            {
                um.OnUnitCreated -= OnUnitChanged;
                um.OnUnitDestroyed -= OnUnitChanged;
            }
            if (gm != null)
            {
                gm.OnStateChanged -= OnGameStateChanged;
                gm.OnGameEnd -= OnGameEnd;
            }

            EventBus.Unsubscribe<ProductionStatusUpdated>(OnProductionStatusUpdated);
        }

        private void InitialRefresh()
        {
            OnPlayerResourcesChanged(rm?.GetPlayerGold() ?? 0, rm?.GetPlayerTechPoints() ?? 0);
            OnAIResourcesChanged(rm?.GetAIGold() ?? 0, rm?.GetAITechPoints() ?? 0);
            RefreshSummaries();
            UpdateGameStateLabel();
            UpdateGameTime();
            HideResultPanels();
        }

        private void Update()
        {
            summaryTimer += Time.deltaTime;
            if (summaryTimer >= summaryRefreshInterval)
            {
                summaryTimer = 0f;
                RefreshSummaries();
                UpdateGameTime();
            }
        }

        #region 资源显示
        private void OnPlayerResourcesChanged(int gold, int tech)
        {
            if (playerGoldText) playerGoldText.text = $"Gold: {gold}";
            if (playerTechText) playerTechText.text = $"Tech: {tech}";
        }

        private void OnAIResourcesChanged(int gold, int tech)
        {
            if (aiGoldText) aiGoldText.text = $"AI Gold: {gold} / Tech: {tech}"; // 可隐藏
        }
        #endregion

        #region 单位/建筑统计
        private void RefreshSummaries()
        {
            if (um != null && unitSummaryText != null)
            {
                var playerUnits = um.GetPlayerUnits();
                var aiUnits = um.GetAIUnits();
                unitSummaryText.text = BuildUnitSummary(playerUnits.Count, aiUnits.Count);
            }
            if (bm != null && buildingSummaryText != null)
            {
                var playerBuildings = bm.GetPlayerBuildings();
                var aiBuildings = bm.GetAIBuildings();
                buildingSummaryText.text = BuildBuildingSummary(playerBuildings.Count, aiBuildings.Count);
            }
        }

        private string BuildUnitSummary(int playerCount, int aiCount)
        {
            return $"Units P:{playerCount} | AI:{aiCount}";
        }

        private string BuildBuildingSummary(int playerCount, int aiCount)
        {
            return $"Buildings P:{playerCount} | AI:{aiCount}";
        }

        private void RequestSummaryRefresh() => summaryTimer = summaryRefreshInterval; // 下帧强制刷新
        #endregion

        #region 游戏状态/时间
        private void UpdateGameTime()
        {
            if (gm == null || gameTimeText == null) return;
            float t = gm.GetGameTime();
            int m = Mathf.FloorToInt(t / 60f);
            int s = Mathf.FloorToInt(t % 60f);
            gameTimeText.text = $"Time {m:00}:{s:00}";
        }

        private void OnGameStateChanged(GameManager.GameState state)
        {
            UpdateGameStateLabel();
        }

        private void UpdateGameStateLabel()
        {
            if (gameStateText == null || gm == null) return;
            gameStateText.text = $"State: {gm.GetCurrentState()}";
        }
        #endregion

        #region 结果显示
        private void OnGameEnd(GameResult result)
        {
            if (victoryPanel) victoryPanel.SetActive(false);
            if (defeatPanel) defeatPanel.SetActive(false);
            switch (result)
            {
                case GameResult.PlayerVictory:
                case GameResult.DominationVictory:
                case GameResult.ResourceVictory:
                    if (victoryPanel) victoryPanel.SetActive(true);
                    break;
                case GameResult.AIVictory:
                case GameResult.TimeDefeat:
                    if (defeatPanel) defeatPanel.SetActive(true);
                    break;
            }
        }

        private void HideResultPanels()
        {
            if (victoryPanel) victoryPanel.SetActive(false);
            if (defeatPanel) defeatPanel.SetActive(false);
        }
        #endregion

        #region Handlers used for subscribe/unsubscribe
        private void OnBuildingChanged(Building b)
        {
            RequestSummaryRefresh();
        }

        private void OnUnitChanged(Unit u)
        {
            RequestSummaryRefresh();
        }

        private void OnProductionStatusUpdated(ProductionStatusUpdated evt)
        {
            if (productionQueueText != null)
                productionQueueText.text = $"Queue: {evt.queueCount}";
            if (productionProgressText != null)
                productionProgressText.text = $"Progress: {Mathf.Clamp01(evt.progress) * 100f:0}%";
        }
        #endregion
    }
}
