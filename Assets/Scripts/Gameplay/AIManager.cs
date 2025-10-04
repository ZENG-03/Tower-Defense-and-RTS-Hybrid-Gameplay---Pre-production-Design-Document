using UnityEngine;
using System.Collections.Generic;
using System.Collections;

namespace Gameplay
{
    /// <summary>
    /// AI管理器
    /// 负责管理所有AI行为
    /// </summary>
    public class AIManager : MonoBehaviour
    {
        [Header("AI配置")]
        public AIConfig aiConfig;
        
        [Header("AI设置")]
        public float updateInterval = 0.1f;
        public int maxAIDecisionsPerFrame = 10;
        
        // AI状态
        private List<Unit> aiUnits = new List<Unit>();
        private List<Building> aiBuildings = new List<Building>();
        private Queue<AIDecision> decisionQueue = new Queue<AIDecision>();
        
        // AI策略
        private AIStrategy currentStrategy = AIStrategy.Balanced;
        private float strategyUpdateInterval = 30f;
        private float lastStrategyUpdate = 0f;
        
        // AI事件
        public System.Action<AIStrategy> OnStrategyChanged;
        public System.Action<Unit, AIDecision> OnAIDecision;
        
        /// <summary>
        /// 初始化AI管理器
        /// </summary>
        public void Initialize()
        {
            // 创建AI配置
            if (aiConfig == null)
            {
                aiConfig = CreateDefaultAIConfig();
            }
            
            // 开始AI更新协程
            StartCoroutine(UpdateAI());
            
            Debug.Log("AI管理器初始化完成");
        }
        
        /// <summary>
        /// 创建默认AI配置
        /// </summary>
        AIConfig CreateDefaultAIConfig()
        {
            AIConfig config = ScriptableObject.CreateInstance<AIConfig>();
            config.InitializeDefault();
            return config;
        }
        
        /// <summary>
        /// 注册AI单位
        /// </summary>
        public void RegisterAIUnit(Unit unit)
        {
            if (unit != null && !unit.isPlayerUnit)
            {
                aiUnits.Add(unit);
            }
        }
        
        /// <summary>
        /// 注销AI单位
        /// </summary>
        public void UnregisterAIUnit(Unit unit)
        {
            if (unit != null)
            {
                aiUnits.Remove(unit);
            }
        }
        
        /// <summary>
        /// 注册AI建筑
        /// </summary>
        public void RegisterAIBuilding(Building building)
        {
            if (building != null && !building.isPlayerBuilding)
            {
                aiBuildings.Add(building);
            }
        }
        
        /// <summary>
        /// 注销AI建筑
        /// </summary>
        public void UnregisterAIBuilding(Building building)
        {
            if (building != null)
            {
                aiBuildings.Remove(building);
            }
        }
        
        /// <summary>
        /// AI更新协程
        /// </summary>
        IEnumerator UpdateAI()
        {
            while (true)
            {
                yield return new WaitForSeconds(updateInterval);
                
                // 更新AI策略
                UpdateAIStrategy();
                
                // 处理AI决策
                ProcessAIDecisions();
                
                // 更新AI单位
                UpdateAIUnits();
                
                // 更新AI建筑
                UpdateAIBuildings();
            }
        }
        
        /// <summary>
        /// 更新AI策略
        /// </summary>
        void UpdateAIStrategy()
        {
            if (Time.time - lastStrategyUpdate >= strategyUpdateInterval)
            {
                AIStrategy newStrategy = DetermineAIStrategy();
                
                if (newStrategy != currentStrategy)
                {
                    currentStrategy = newStrategy;
                    OnStrategyChanged?.Invoke(currentStrategy);
                    
                    Debug.Log($"AI策略改变: {currentStrategy}");
                }
                
                lastStrategyUpdate = Time.time;
            }
        }
        
        /// <summary>
        /// 确定AI策略
        /// </summary>
        AIStrategy DetermineAIStrategy()
        {
            // 获取战场态势
            var unitManager = FindObjectOfType<UnitManager>();
            var buildingManager = FindObjectOfType<BuildingManager>();
            
            if (unitManager == null || buildingManager == null)
            {
                return AIStrategy.Balanced;
            }
            
            // 计算实力对比
            int playerUnits = unitManager.GetPlayerUnits().Count;
            int enemyUnits = unitManager.GetEnemyUnits().Count;
            int playerBuildings = buildingManager.GetPlayerBuildings().Count;
            int enemyBuildings = buildingManager.GetEnemyBuildings().Count;
            
            // 计算优势比
            float unitRatio = enemyUnits / Mathf.Max(1f, playerUnits);
            float buildingRatio = enemyBuildings / Mathf.Max(1f, playerBuildings);
            
            // 根据优势比决定策略
            if (unitRatio > 1.5f && buildingRatio > 1.2f)
            {
                return AIStrategy.Aggressive;
            }
            else if (unitRatio < 0.7f || buildingRatio < 0.8f)
            {
                return AIStrategy.Defensive;
            }
            else
            {
                return AIStrategy.Balanced;
            }
        }
        
        /// <summary>
        /// 处理AI决策
        /// </summary>
        void ProcessAIDecisions()
        {
            int decisionsProcessed = 0;
            
            while (decisionQueue.Count > 0 && decisionsProcessed < maxAIDecisionsPerFrame)
            {
                AIDecision decision = decisionQueue.Dequeue();
                ExecuteAIDecision(decision);
                decisionsProcessed++;
            }
        }
        
        /// <summary>
        /// 执行AI决策
        /// </summary>
        void ExecuteAIDecision(AIDecision decision)
        {
            switch (decision.decisionType)
            {
                case AIDecisionType.Attack:
                    ExecuteAttackDecision(decision);
                    break;
                case AIDecisionType.Move:
                    ExecuteMoveDecision(decision);
                    break;
                case AIDecisionType.Retreat:
                    ExecuteRetreatDecision(decision);
                    break;
                case AIDecisionType.Defend:
                    ExecuteDefendDecision(decision);
                    break;
                case AIDecisionType.Produce:
                    ExecuteProduceDecision(decision);
                    break;
            }
        }
        
        /// <summary>
        /// 执行攻击决策
        /// </summary>
        void ExecuteAttackDecision(AIDecision decision)
        {
            if (decision.unit != null && decision.targetUnit != null)
            {
                decision.unit.SetTarget(decision.targetUnit);
                OnAIDecision?.Invoke(decision.unit, decision);
            }
        }
        
        /// <summary>
        /// 执行移动决策
        /// </summary>
        void ExecuteMoveDecision(AIDecision decision)
        {
            if (decision.unit != null)
            {
                decision.unit.SetTargetPosition(decision.targetPosition);
                OnAIDecision?.Invoke(decision.unit, decision);
            }
        }
        
        /// <summary>
        /// 执行撤退决策
        /// </summary>
        void ExecuteRetreatDecision(AIDecision decision)
        {
            if (decision.unit != null)
            {
                // 寻找安全的撤退位置
                Vector3 retreatPosition = FindRetreatPosition(decision.unit);
                decision.unit.SetTargetPosition(retreatPosition);
                OnAIDecision?.Invoke(decision.unit, decision);
            }
        }
        
        /// <summary>
        /// 执行防御决策
        /// </summary>
        void ExecuteDefendDecision(AIDecision decision)
        {
            if (decision.building != null)
            {
                // 建筑进入防御模式
                decision.building.aiBehavior = AIBehavior.Defensive;
                OnAIDecision?.Invoke(null, decision);
            }
        }
        
        /// <summary>
        /// 执行生产决策
        /// </summary>
        void ExecuteProduceDecision(AIDecision decision)
        {
            if (decision.building != null && !string.IsNullOrEmpty(decision.unitType))
            {
                decision.building.AddToProductionQueue(decision.unitType);
                OnAIDecision?.Invoke(null, decision);
            }
        }
        
        /// <summary>
        /// 更新AI单位
        /// </summary>
        void UpdateAIUnits()
        {
            for (int i = aiUnits.Count - 1; i >= 0; i--)
            {
                if (aiUnits[i] != null)
                {
                    UpdateUnitAI(aiUnits[i]);
                }
                else
                {
                    aiUnits.RemoveAt(i);
                }
            }
        }
        
        /// <summary>
        /// 更新单个单位的AI
        /// </summary>
        void UpdateUnitAI(Unit unit)
        {
            if (unit == null || unit.isDead) return;
            
            // 根据当前策略更新AI行为
            switch (currentStrategy)
            {
                case AIStrategy.Aggressive:
                    UpdateAggressiveAI(unit);
                    break;
                case AIStrategy.Defensive:
                    UpdateDefensiveAI(unit);
                    break;
                case AIStrategy.Balanced:
                    UpdateBalancedAI(unit);
                    break;
            }
        }
        
        /// <summary>
        /// 更新激进AI
        /// </summary>
        void UpdateAggressiveAI(Unit unit)
        {
            // 寻找最近的敌人
            Unit nearestEnemy = FindNearestEnemy(unit);
            
            if (nearestEnemy != null)
            {
                float distance = Vector3.Distance(unit.transform.position, nearestEnemy.transform.position);
                
                if (distance <= unit.attackRange)
                {
                    // 在攻击范围内，攻击敌人
                    AIDecision decision = new AIDecision
                    {
                        decisionType = AIDecisionType.Attack,
                        unit = unit,
                        targetUnit = nearestEnemy
                    };
                    decisionQueue.Enqueue(decision);
                }
                else
                {
                    // 移动到敌人附近
                    AIDecision decision = new AIDecision
                    {
                        decisionType = AIDecisionType.Move,
                        unit = unit,
                        targetPosition = nearestEnemy.transform.position
                    };
                    decisionQueue.Enqueue(decision);
                }
            }
        }
        
        /// <summary>
        /// 更新防御AI
        /// </summary>
        void UpdateDefensiveAI(Unit unit)
        {
            // 检查是否需要撤退
            if (unit.GetHealthPercentage() < 0.3f)
            {
                AIDecision decision = new AIDecision
                {
                    decisionType = AIDecisionType.Retreat,
                    unit = unit
                };
                decisionQueue.Enqueue(decision);
                return;
            }
            
            // 寻找最近的敌人
            Unit nearestEnemy = FindNearestEnemy(unit);
            
            if (nearestEnemy != null)
            {
                float distance = Vector3.Distance(unit.transform.position, nearestEnemy.transform.position);
                
                if (distance <= unit.attackRange)
                {
                    // 在攻击范围内，攻击敌人
                    AIDecision decision = new AIDecision
                    {
                        decisionType = AIDecisionType.Attack,
                        unit = unit,
                        targetUnit = nearestEnemy
                    };
                    decisionQueue.Enqueue(decision);
                }
                else if (distance > unit.attackRange * 2f)
                {
                    // 敌人太远，保持位置
                    // 不执行任何动作
                }
                else
                {
                    // 移动到攻击范围内
                    Vector3 targetPosition = nearestEnemy.transform.position + 
                                           (unit.transform.position - nearestEnemy.transform.position).normalized * unit.attackRange;
                    
                    AIDecision decision = new AIDecision
                    {
                        decisionType = AIDecisionType.Move,
                        unit = unit,
                        targetPosition = targetPosition
                    };
                    decisionQueue.Enqueue(decision);
                }
            }
        }
        
        /// <summary>
        /// 更新平衡AI
        /// </summary>
        void UpdateBalancedAI(Unit unit)
        {
            // 根据生命值决定行为
            if (unit.GetHealthPercentage() < 0.4f)
            {
                UpdateDefensiveAI(unit);
            }
            else
            {
                UpdateAggressiveAI(unit);
            }
        }
        
        /// <summary>
        /// 更新AI建筑
        /// </summary>
        void UpdateAIBuildings()
        {
            foreach (var building in aiBuildings)
            {
                if (building != null && building.isActive)
                {
                    UpdateBuildingAI(building);
                }
            }
        }
        
        /// <summary>
        /// 更新单个建筑的AI
        /// </summary>
        void UpdateBuildingAI(Building building)
        {
            if (building == null || building.isDestroyed) return;
            
            // 根据策略决定生产
            if (building.canProduceUnits && building.GetProductionQueue().Length < building.maxProductionQueue)
            {
                string unitType = DetermineProductionUnit(building);
                if (!string.IsNullOrEmpty(unitType))
                {
                    AIDecision decision = new AIDecision
                    {
                        decisionType = AIDecisionType.Produce,
                        building = building,
                        unitType = unitType
                    };
                    decisionQueue.Enqueue(decision);
                }
            }
        }
        
        /// <summary>
        /// 确定生产单位类型
        /// </summary>
        string DetermineProductionUnit(Building building)
        {
            // 根据当前策略决定生产什么单位
            switch (currentStrategy)
            {
                case AIStrategy.Aggressive:
                    return "FastEnemy"; // 快速单位
                case AIStrategy.Defensive:
                    return "TankEnemy"; // 坦克单位
                case AIStrategy.Balanced:
                    return "BasicEnemy"; // 基础单位
                default:
                    return "BasicEnemy";
            }
        }
        
        /// <summary>
        /// 寻找最近的敌人
        /// </summary>
        Unit FindNearestEnemy(Unit unit)
        {
            Unit nearestEnemy = null;
            float nearestDistance = float.MaxValue;
            
            var unitManager = FindObjectOfType<UnitManager>();
            if (unitManager != null)
            {
                List<Unit> enemies = unitManager.GetPlayerUnits();
                
                foreach (var enemy in enemies)
                {
                    if (enemy != null && !enemy.isDead)
                    {
                        float distance = Vector3.Distance(unit.transform.position, enemy.transform.position);
                        if (distance < nearestDistance)
                        {
                            nearestDistance = distance;
                            nearestEnemy = enemy;
                        }
                    }
                }
            }
            
            return nearestEnemy;
        }
        
        /// <summary>
        /// 寻找撤退位置
        /// </summary>
        Vector3 FindRetreatPosition(Unit unit)
        {
            // 寻找最近的友军建筑
            var buildingManager = FindObjectOfType<BuildingManager>();
            if (buildingManager != null)
            {
                List<Building> friendlyBuildings = buildingManager.GetEnemyBuildings();
                
                if (friendlyBuildings.Count > 0)
                {
                    Building nearestBuilding = friendlyBuildings[0];
                    float nearestDistance = float.MaxValue;
                    
                    foreach (var building in friendlyBuildings)
                    {
                        if (building != null && !building.isDestroyed)
                        {
                            float distance = Vector3.Distance(unit.transform.position, building.transform.position);
                            if (distance < nearestDistance)
                            {
                                nearestDistance = distance;
                                nearestBuilding = building;
                            }
                        }
                    }
                    
                    // 返回建筑附近的安全位置
                    return nearestBuilding.transform.position + Vector3.right * 2f;
                }
            }
            
            // 如果没有友军建筑，返回地图边缘
            return new Vector3(-10f, unit.transform.position.y, 0f);
        }
        
        /// <summary>
        /// 获取当前AI策略
        /// </summary>
        public AIStrategy GetCurrentStrategy()
        {
            return currentStrategy;
        }
        
        /// <summary>
        /// 设置AI策略
        /// </summary>
        public void SetAIStrategy(AIStrategy strategy)
        {
            currentStrategy = strategy;
            OnStrategyChanged?.Invoke(currentStrategy);
        }
        
        /// <summary>
        /// 获取AI单位数量
        /// </summary>
        public int GetAIUnitCount()
        {
            return aiUnits.Count;
        }
        
        /// <summary>
        /// 获取AI建筑数量
        /// </summary>
        public int GetAIBuildingCount()
        {
            return aiBuildings.Count;
        }
    }
    
    /// <summary>
    /// AI策略
    /// </summary>
    public enum AIStrategy
    {
        Aggressive, // 激进
        Defensive,  // 防御
        Balanced    // 平衡
    }
    
    /// <summary>
    /// AI决策类型
    /// </summary>
    public enum AIDecisionType
    {
        Attack,     // 攻击
        Move,       // 移动
        Retreat,    // 撤退
        Defend,     // 防御
        Produce     // 生产
    }
    
    /// <summary>
    /// AI决策
    /// </summary>
    public class AIDecision
    {
        public AIDecisionType decisionType;
        public Unit unit;
        public Building building;
        public Unit targetUnit;
        public Vector3 targetPosition;
        public string unitType;
        public float priority;
    }
}
