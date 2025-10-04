using UnityEngine;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    /// <summary>
    /// 资源管理系统
    /// 负责管理金币、科技点等游戏资源
    /// </summary>
    public class ResourceManager : MonoBehaviour
    {
        [Header("玩家资源")]
        public int playerGold = 1000;
        public int playerTechPoints = 0;
        
        [Header("AI资源")]
        public int aiGold = 1000;
        public int aiTechPoints = 0;
        
        [Header("资源产出配置")]
        public float goldIncomeRate = 100f; // 每分钟基础金币产出
        public float techPointIncomeRate = 20f; // 每分钟基础科技点产出
        
        [Header("难度配置")]
        public float aiResourceMultiplier = 1.2f; // AI资源加成倍数
        
        // 资源变化事件
        public System.Action<int, int> OnPlayerResourcesChanged; // 金币, 科技点
        public System.Action<int, int> OnAIResourcesChanged;
        
        // 单例模式
        public static ResourceManager Instance { get; private set; }
        
        // 资源产出计时器
        private float goldIncomeTimer = 0f;
        private float techPointIncomeTimer = 0f;
        private const float INCOME_INTERVAL = 1f; // 每秒更新一次
        
        // 资源点加成
        private Dictionary<Building.BuildingType, int> resourcePointBonuses = new Dictionary<Building.BuildingType, int>
        {
            { Building.BuildingType.ResourcePoint, 50 }, // 每个资源点每分钟+50金币
            { Building.BuildingType.Outpost, 20 },       // 每个前哨站每分钟+20科技点
            { Building.BuildingType.TechPointNode, 30 }  // 每个科技节点每分钟+30科技点
        };
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.GetCurrentState() == GameManager.GameState.Playing)
            {
                UpdateResourceIncome();
            }
        }

        // 新增：供 GameManager 主循环显式调用（可与 MonoBehaviour Update 共存）
        public void UpdateResources()
        {
            UpdateResourceIncome();
        }

        /// <summary>
        /// 初始化资源系统
        /// </summary>
        public void InitializeResources()
        {
            Debug.Log("ResourceManager: 初始化资源系统");

            // 重置资源产出计时器
            goldIncomeTimer = 0f;
            techPointIncomeTimer = 0f;
            
            // 触发资源变化事件
            OnPlayerResourcesChanged?.Invoke(playerGold, playerTechPoints);
            OnAIResourcesChanged?.Invoke(aiGold, aiTechPoints);
        }
        
        /// <summary>
        /// 更新资源产出
        /// </summary>
        private void UpdateResourceIncome()
        {
            goldIncomeTimer += Time.deltaTime;
            techPointIncomeTimer += Time.deltaTime;
            
            // 每秒更新一次资源产出
            if (goldIncomeTimer >= INCOME_INTERVAL)
            {
                ProcessGoldIncome();
                goldIncomeTimer = 0f;
            }
            
            if (techPointIncomeTimer >= INCOME_INTERVAL)
            {
                ProcessTechPointIncome();
                techPointIncomeTimer = 0f;
            }
        }
        
        /// <summary>
        /// 处理金币产出
        /// </summary>
        private void ProcessGoldIncome()
        {
            // 玩家金币产出
            float playerGoldIncome = goldIncomeRate / 60f; // 转换为每秒
            playerGoldIncome += GetResourcePointBonus(Building.BuildingType.ResourcePoint, GameEntity.Owner.Player);
            AddPlayerGold(Mathf.RoundToInt(playerGoldIncome));
            
            // AI金币产出（应用难度倍数）
            float aiGoldIncome = (goldIncomeRate * aiResourceMultiplier) / 60f;
            aiGoldIncome += GetResourcePointBonus(Building.BuildingType.ResourcePoint, GameEntity.Owner.AI);
            AddAIGold(Mathf.RoundToInt(aiGoldIncome));
        }
        
        /// <summary>
        /// 处理科技点产出
        /// </summary>
        private void ProcessTechPointIncome()
        {
            // 玩家科技点产出
            float playerTechIncome = techPointIncomeRate / 60f; // 转换为每秒
            playerTechIncome += GetResourcePointBonus(Building.BuildingType.Outpost, GameEntity.Owner.Player);
            playerTechIncome += GetResourcePointBonus(Building.BuildingType.TechPointNode, GameEntity.Owner.Player);
            AddPlayerTechPoints(Mathf.RoundToInt(playerTechIncome));
            
            // AI科技点产出
            float aiTechIncome = (techPointIncomeRate * aiResourceMultiplier) / 60f;
            aiTechIncome += GetResourcePointBonus(Building.BuildingType.Outpost, GameEntity.Owner.AI);
            aiTechIncome += GetResourcePointBonus(Building.BuildingType.TechPointNode, GameEntity.Owner.AI);
            AddAITechPoints(Mathf.RoundToInt(aiTechIncome));
        }
        
        /// <summary>
        /// 获取资源点加成
        /// </summary>
        private float GetResourcePointBonus(Building.BuildingType buildingType, GameEntity.Owner owner)
        {
            if (!resourcePointBonuses.ContainsKey(buildingType))
                return 0f;

            // 获取该类型建筑的数量
            int buildingCount = 0;
            // 使用静态 BuildingManager 注册表统计建筑数量（作为安全的回退方案）
            foreach (var b in BuildingManager.GetAll())
            {
                if (b == null) continue;
                if (b.buildingType == buildingType && b.owner == owner) buildingCount++;
            }

            return (resourcePointBonuses[buildingType] / 60f) * buildingCount; // 转换为每秒
        }
        
        #region 玩家资源操作
        
        /// <summary>
        /// 增加玩家金币
        /// </summary>
        public void AddPlayerGold(int amount)
        {
            if (amount <= 0) return;
            playerGold += amount;
            OnPlayerResourcesChanged?.Invoke(playerGold, playerTechPoints);
            TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.PlayerResourceChanged{ gold = playerGold, tech = playerTechPoints });
            Debug.Log($"ResourceManager: 玩家获得 {amount} 金币，当前金币: {playerGold}");
        }
        
        /// <summary>
        /// 消耗玩家金币
        /// </summary>
        public bool SpendPlayerGold(int amount)
        {
            if (amount <= 0) return true;
            if (playerGold >= amount)
            {
                playerGold -= amount;
                OnPlayerResourcesChanged?.Invoke(playerGold, playerTechPoints);
                TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.PlayerResourceChanged{ gold = playerGold, tech = playerTechPoints });
                Debug.Log($"ResourceManager: 玩家消耗 {amount} 金币，剩余金币: {playerGold}");
                return true;
            }

            Debug.LogWarning($"ResourceManager: 玩家金币不足，需要 {amount}，当前 {playerGold}");
            return false;
        }
        
        /// <summary>
        /// 增加玩家科技点
        /// </summary>
        public void AddPlayerTechPoints(int amount)
        {
            if (amount <= 0) return;
            playerTechPoints += amount;
            OnPlayerResourcesChanged?.Invoke(playerGold, playerTechPoints);
            TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.PlayerResourceChanged{ gold = playerGold, tech = playerTechPoints });
            Debug.Log($"ResourceManager: 玩家获得 {amount} 科技点，当前科技点: {playerTechPoints}");
        }
        
        /// <summary>
        /// 消耗玩家科技点
        /// </summary>
        public bool SpendPlayerTechPoints(int amount)
        {
            if (amount <= 0) return true;
            if (playerTechPoints >= amount)
            {
                playerTechPoints -= amount;
                OnPlayerResourcesChanged?.Invoke(playerGold, playerTechPoints);
                TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.PlayerResourceChanged{ gold = playerGold, tech = playerTechPoints });
                Debug.Log($"ResourceManager: 玩家消耗 {amount} 科技点，剩余科技点: {playerTechPoints}");
                return true;
            }
            Debug.LogWarning($"ResourceManager: 玩家科技点不足，需要 {amount}，当前 {playerTechPoints}");
            return false;
        }
        
        /// <summary>
        /// 检查玩家是否有足够金币
        /// </summary>
        public bool CanAffordPlayerGold(int amount)
        {
            return playerGold >= amount;
        }
        
        /// <summary>
        /// 检查玩家是否有足够科技点
        /// </summary>
        public bool CanAffordPlayerTechPoints(int amount)
        {
            return playerTechPoints >= amount;
        }
        
        #endregion
        
        #region AI资源操作
        
        /// <summary>
        /// 增加AI金币
        /// </summary>
        public void AddAIGold(int amount)
        {
            if (amount <= 0) return;
            aiGold += amount;
            OnAIResourcesChanged?.Invoke(aiGold, aiTechPoints);
            TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.AIResourceChanged{ gold = aiGold, tech = aiTechPoints });
        }
        
        /// <summary>
        /// 消耗AI金币
        /// </summary>
        public bool SpendAIGold(int amount)
        {
            if (amount <= 0) return true;
            if (aiGold >= amount)
            {
                aiGold -= amount;
                OnAIResourcesChanged?.Invoke(aiGold, aiTechPoints);
                TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.AIResourceChanged{ gold = aiGold, tech = aiTechPoints });
                return true;
            }
            return false;
        }
        
        /// <summary>
        /// 增加AI科技点
        /// </summary>
        public void AddAITechPoints(int amount)
        {
            if (amount <= 0) return;
            aiTechPoints += amount;
            OnAIResourcesChanged?.Invoke(aiGold, aiTechPoints);
            TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.AIResourceChanged{ gold = aiGold, tech = aiTechPoints });
        }
        
        /// <summary>
        /// 消耗AI科技点
        /// </summary>
        public bool SpendAITechPoints(int amount)
        {
            if (amount <= 0) return true;
            if (aiTechPoints >= amount)
            {
                aiTechPoints -= amount;
                OnAIResourcesChanged?.Invoke(aiGold, aiTechPoints);
                TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.AIResourceChanged{ gold = aiGold, tech = aiTechPoints });
                return true;
            }
            return false;
        }
        
        /// <summary>
        /// 检查AI是否有足够金币
        /// </summary>
        public bool CanAffordAIGold(int amount)
        {
            return aiGold >= amount;
        }
        
        /// <summary>
        /// 检查AI是否有足够科技点
        /// </summary>
        public bool CanAffordAITechPoints(int amount)
        {
            return aiTechPoints >= amount;
        }
        
        #endregion
        
        #region 资源查询
        
        /// <summary>
        /// 获取玩家总资源价值
        /// </summary>
        public int GetPlayerTotalResources()
        {
            // 金币和科技点按1:1比例计算总价值
            return playerGold + playerTechPoints;
        }
        
        /// <summary>
        /// 获取AI总资源价值
        /// </summary>
        public int GetAITotalResources()
        {
            return aiGold + aiTechPoints;
        }
        
        /// <summary>
        /// 获取玩家金币
        /// </summary>
        public int GetPlayerGold()
        {
            return playerGold;
        }
        
        /// <summary>
        /// 获取玩家科技点
        /// </summary>
        public int GetPlayerTechPoints()
        {
            return playerTechPoints;
        }
        
        /// <summary>
        /// 获取AI金币
        /// </summary>
        public int GetAIGold()
        {
            return aiGold;
        }
        
        /// <summary>
        /// 获取AI科技点
        /// </summary>
        public int GetAITechPoints()
        {
            return aiTechPoints;
        }
        
        #endregion
        
        #region 难度调整
        
        /// <summary>
        /// 设置AI资源加成倍数
        /// </summary>
        public void SetAIResourceMultiplier(float multiplier)
        {
            aiResourceMultiplier = multiplier;
            Debug.Log($"ResourceManager: AI资源加成倍数设置为 {multiplier}");
        }
        
        /// <summary>
        /// 设置初始资源
        /// </summary>
        public void SetInitialResources(int playerGold, int playerTech, int aiGold, int aiTech)
        {
            this.playerGold = playerGold;
            this.playerTechPoints = playerTech;
            this.aiGold = aiGold;
            this.aiTechPoints = aiTech;
            
            OnPlayerResourcesChanged?.Invoke(this.playerGold, this.playerTechPoints);
            OnAIResourcesChanged?.Invoke(this.aiGold, this.aiTechPoints);
            
            Debug.Log($"ResourceManager: 设置初始资源 - 玩家: {playerGold}金 {playerTech}科技, AI: {aiGold}金 {aiTech}科技");
        }
        
        #endregion
        
        /// <summary>
        /// 清理资源系统
        /// </summary>
        public void Cleanup()
        {
            // 重置资源
            playerGold = 1000;
            playerTechPoints = 0;
            aiGold = 1000;
            aiTechPoints = 0;
            
            // 重置计时器
            goldIncomeTimer = 0f;
            techPointIncomeTimer = 0f;
            
            Debug.Log("ResourceManager: 资源系统已清理");
        }
    }
}
