using UnityEngine;
using System.Collections.Generic;
using System;

namespace TD_RTS.AI
{
    /// <summary>
    /// 实用度函数系统 - 用于AI决策的数值化评估
    /// </summary>
    public class UtilityFunctionSystem : MonoBehaviour
    {
        [Header("实用度配置")]
        public float updateInterval = 0.2f;
        public bool enableDebugLog = false;
        
        private AIUnit aiUnit;
        private float lastUpdateTime;
        private Dictionary<string, float> utilityScores = new Dictionary<string, float>();
        
        private void Awake()
        {
            aiUnit = GetComponent<AIUnit>();
            if (aiUnit == null)
            {
                Debug.LogError("UtilityFunctionSystem: 需要AIUnit组件");
                return;
            }
        }
        
        private void Update()
        {
            if (Time.time - lastUpdateTime >= updateInterval)
            {
                UpdateUtilityScores();
                ExecuteBestAction();
                lastUpdateTime = Time.time;
            }
        }
        
        /// <summary>
        /// 更新所有实用度分数
        /// </summary>
        private void UpdateUtilityScores()
        {
            utilityScores.Clear();
            
            // 计算各种行为的实用度分数
            utilityScores["Attack"] = CalculateAttackUtility();
            utilityScores["Retreat"] = CalculateRetreatUtility();
            utilityScores["Capture"] = CalculateCaptureUtility();
            utilityScores["Patrol"] = CalculatePatrolUtility();
            utilityScores["Defend"] = CalculateDefendUtility();
            utilityScores["Idle"] = CalculateIdleUtility();
        }
        
        /// <summary>
        /// 执行最佳行为
        /// </summary>
        private void ExecuteBestAction()
        {
            string bestAction = GetBestAction();
            if (enableDebugLog)
            {
                Debug.Log($"UtilityFunctionSystem: {aiUnit.name} 选择行为: {bestAction}");
            }
            
            ExecuteAction(bestAction);
        }
        
        /// <summary>
        /// 获取最佳行为
        /// </summary>
        private string GetBestAction()
        {
            string bestAction = "Idle";
            float bestScore = 0f;
            
            foreach (var kvp in utilityScores)
            {
                if (kvp.Value > bestScore)
                {
                    bestScore = kvp.Value;
                    bestAction = kvp.Key;
                }
            }
            
            return bestAction;
        }
        
        /// <summary>
        /// 执行指定行为
        /// </summary>
        private void ExecuteAction(string action)
        {
            switch (action)
            {
                case "Attack":
                    ExecuteAttackAction();
                    break;
                case "Retreat":
                    ExecuteRetreatAction();
                    break;
                case "Capture":
                    ExecuteCaptureAction();
                    break;
                case "Patrol":
                    ExecutePatrolAction();
                    break;
                case "Defend":
                    ExecuteDefendAction();
                    break;
                case "Idle":
                    ExecuteIdleAction();
                    break;
            }
        }
        
        /// <summary>
        /// 计算攻击实用度
        /// </summary>
        private float CalculateAttackUtility()
        {
            float utility = 0f;
            
            // 基础攻击倾向
            utility += 0.3f;
            
            // 敌人距离因子
            var nearestEnemy = FindNearestEnemy();
            if (nearestEnemy != null)
            {
                float distance = Vector3.Distance(aiUnit.transform.position, nearestEnemy.transform.position);
                float distanceFactor = Mathf.Clamp01(1f - distance / aiUnit.attackRange);
                utility += distanceFactor * 0.4f;
                
                // 敌人血量因子
                float enemyHealthFactor = 1f - (nearestEnemy.currentHealth / nearestEnemy.maxHealth);
                utility += enemyHealthFactor * 0.2f;
            }
            
            // 自身血量因子
            float healthFactor = aiUnit.currentHealth / aiUnit.maxHealth;
            utility += healthFactor * 0.3f;
            
            // 弹药因子
            if (aiUnit.currentAmmo > 0)
            {
                utility += 0.2f;
            }
            
            return Mathf.Clamp01(utility);
        }
        
        /// <summary>
        /// 计算撤退实用度
        /// </summary>
        private float CalculateRetreatUtility()
        {
            float utility = 0f;
            
            // 血量因子（血量越低，撤退倾向越高）
            float healthFactor = 1f - (aiUnit.currentHealth / aiUnit.maxHealth);
            utility += healthFactor * 0.6f;
            
            // 敌人数量因子
            int enemyCount = CountNearbyEnemies();
            if (enemyCount > 1)
            {
                utility += Mathf.Clamp01(enemyCount / 5f) * 0.3f;
            }
            
            // 友军支援因子
            int allyCount = CountNearbyAllies();
            if (allyCount == 0)
            {
                utility += 0.2f; // 没有友军支援，撤退倾向增加
            }
            
            // 弹药因子
            if (aiUnit.currentAmmo <= 0)
            {
                utility += 0.3f; // 没有弹药，撤退倾向增加
            }
            
            return Mathf.Clamp01(utility);
        }
        
        /// <summary>
        /// 计算占领实用度
        /// </summary>
        private float CalculateCaptureUtility()
        {
            float utility = 0f;
            
            // 基础占领倾向
            utility += 0.2f;
            
            // 占领点价值因子
            var capturePoint = FindBestCapturePoint();
            if (capturePoint != null)
            {
                float distance = Vector3.Distance(aiUnit.transform.position, capturePoint.transform.position);
                float distanceFactor = Mathf.Clamp01(1f - distance / 20f);
                utility += distanceFactor * 0.3f;
                
                // 占领点重要性
                float importance = GetCapturePointImportance(capturePoint);
                utility += importance * 0.2f;
            }
            
            // 自身状态因子
            float healthFactor = aiUnit.currentHealth / aiUnit.maxHealth;
            utility += healthFactor * 0.2f;
            
            // 敌人威胁因子
            int nearbyEnemies = CountNearbyEnemies();
            if (nearbyEnemies == 0)
            {
                utility += 0.3f; // 没有敌人威胁，占领倾向增加
            }
            
            return Mathf.Clamp01(utility);
        }
        
        /// <summary>
        /// 计算巡逻实用度
        /// </summary>
        private float CalculatePatrolUtility()
        {
            float utility = 0f;
            
            // 基础巡逻倾向
            utility += 0.1f;
            
            // 当前状态因子
            if (aiUnit.currentTarget == null && aiUnit.captureTarget == Vector2Int.zero)
            {
                utility += 0.3f; // 没有明确目标时，巡逻倾向增加
            }
            
            // 友军数量因子
            int allyCount = CountNearbyAllies();
            if (allyCount > 0)
            {
                utility += 0.2f; // 有友军时，巡逻倾向增加
            }
            
            // 敌人威胁因子
            int nearbyEnemies = CountNearbyEnemies();
            if (nearbyEnemies == 0)
            {
                utility += 0.2f; // 没有敌人威胁时，巡逻倾向增加
            }
            
            return Mathf.Clamp01(utility);
        }
        
        /// <summary>
        /// 计算防御实用度
        /// </summary>
        private float CalculateDefendUtility()
        {
            float utility = 0f;
            
            // 基础防御倾向
            utility += 0.15f;
            
            // 友军基地威胁因子
            var friendlyBase = FindNearestFriendlyBase();
            if (friendlyBase != null)
            {
                float distance = Vector3.Distance(aiUnit.transform.position, friendlyBase.transform.position);
                if (distance <= 10f)
                {
                    utility += 0.3f; // 靠近友军基地时，防御倾向增加
                }
            }
            
            // 敌人接近因子
            var nearestEnemy = FindNearestEnemy();
            if (nearestEnemy != null)
            {
                float distance = Vector3.Distance(aiUnit.transform.position, nearestEnemy.transform.position);
                if (distance <= 15f)
                {
                    utility += 0.2f; // 敌人接近时，防御倾向增加
                }
            }
            
            return Mathf.Clamp01(utility);
        }
        
        /// <summary>
        /// 计算待机实用度
        /// </summary>
        private float CalculateIdleUtility()
        {
            float utility = 0.1f; // 基础待机倾向
            
            // 当所有其他行为的实用度都很低时，待机倾向增加
            float maxOtherUtility = 0f;
            foreach (var kvp in utilityScores)
            {
                if (kvp.Key != "Idle")
                {
                    maxOtherUtility = Mathf.Max(maxOtherUtility, kvp.Value);
                }
            }
            
            if (maxOtherUtility < 0.3f)
            {
                utility += 0.4f;
            }
            
            return Mathf.Clamp01(utility);
        }
        
        // 行为执行方法
        private void ExecuteAttackAction()
        {
            var nearestEnemy = FindNearestEnemy();
            if (nearestEnemy != null)
            {
                aiUnit.SetTarget(nearestEnemy);
                aiUnit.Attack(nearestEnemy);
            }
        }
        
        private void ExecuteRetreatAction()
        {
            var retreatPosition = FindRetreatPosition();
            aiUnit.MoveTo(retreatPosition);
        }
        
        private void ExecuteCaptureAction()
        {
            var capturePoint = FindBestCapturePoint();
            if (capturePoint != null)
            {
                Vector2Int capturePos = new Vector2Int(
                    Mathf.RoundToInt(capturePoint.transform.position.x),
                    Mathf.RoundToInt(capturePoint.transform.position.z)
                );
                aiUnit.SetCaptureTarget(capturePos);
                aiUnit.MoveTo(capturePoint.transform.position);
            }
        }
        
        private void ExecutePatrolAction()
        {
            if (aiUnit.patrolPoints.Count > 0)
            {
                Vector3 targetPoint = aiUnit.patrolPoints[aiUnit.currentPatrolIndex];
                aiUnit.MoveTo(targetPoint);
                
                float distance = Vector3.Distance(aiUnit.transform.position, targetPoint);
                if (distance <= 1f)
                {
                    aiUnit.currentPatrolIndex = (aiUnit.currentPatrolIndex + 1) % aiUnit.patrolPoints.Count;
                }
            }
        }
        
        private void ExecuteDefendAction()
        {
            var friendlyBase = FindNearestFriendlyBase();
            if (friendlyBase != null)
            {
                aiUnit.MoveTo(friendlyBase.transform.position);
            }
        }
        
        private void ExecuteIdleAction()
        {
            aiUnit.Stop();
        }
        
        // 辅助方法
        private Unit FindNearestEnemy()
        {
            Unit nearestEnemy = null;
            float nearestDistance = float.MaxValue;
            
            var allUnits = FindObjectsOfType<Unit>();
            foreach (var unit in allUnits)
            {
                if (unit.teamId != aiUnit.teamId && !unit.isDead)
                {
                    float distance = Vector3.Distance(aiUnit.transform.position, unit.transform.position);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearestEnemy = unit;
                    }
                }
            }
            
            return nearestEnemy;
        }
        
        private int CountNearbyEnemies()
        {
            int count = 0;
            var allUnits = FindObjectsOfType<Unit>();
            
            foreach (var unit in allUnits)
            {
                if (unit.teamId != aiUnit.teamId && !unit.isDead)
                {
                    float distance = Vector3.Distance(aiUnit.transform.position, unit.transform.position);
                    if (distance <= 15f)
                    {
                        count++;
                    }
                }
            }
            
            return count;
        }
        
        private int CountNearbyAllies()
        {
            int count = 0;
            var allUnits = FindObjectsOfType<Unit>();
            
            foreach (var unit in allUnits)
            {
                if (unit.teamId == aiUnit.teamId && unit != aiUnit && !unit.isDead)
                {
                    float distance = Vector3.Distance(aiUnit.transform.position, unit.transform.position);
                    if (distance <= 10f)
                    {
                        count++;
                    }
                }
            }
            
            return count;
        }
        
        private Building FindBestCapturePoint()
        {
            Building bestCapturePoint = null;
            float bestScore = 0f;
            
            var buildings = FindObjectsOfType<Building>();
            foreach (var building in buildings)
            {
                if (building.owner != aiUnit.teamId)
                {
                    float distance = Vector3.Distance(aiUnit.transform.position, building.transform.position);
                    float importance = GetCapturePointImportance(building);
                    float score = importance / (distance + 1f);
                    
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestCapturePoint = building;
                    }
                }
            }
            
            return bestCapturePoint;
        }
        
        private float GetCapturePointImportance(Building building)
        {
            float importance = 1f;
            
            // 根据建筑类型确定重要性
            switch (building.buildingType)
            {
                case "Base":
                    importance = 5f;
                    break;
                case "Barracks":
                    importance = 3f;
                    break;
                case "Factory":
                    importance = 3f;
                    break;
                case "ResourceOutpost":
                    importance = 2f;
                    break;
                case "StrategicOutpost":
                    importance = 4f;
                    break;
                default:
                    importance = 1f;
                    break;
            }
            
            return importance;
        }
        
        private Vector3 FindRetreatPosition()
        {
            var friendlyBase = FindNearestFriendlyBase();
            if (friendlyBase != null)
            {
                return friendlyBase.transform.position;
            }
            
            // 如果没有友军基地，向地图边缘移动
            return aiUnit.transform.position + Vector3.back * 10f;
        }
        
        private Building FindNearestFriendlyBase()
        {
            Building nearestBase = null;
            float nearestDistance = float.MaxValue;
            
            var buildings = FindObjectsOfType<Building>();
            foreach (var building in buildings)
            {
                if (building.owner == aiUnit.teamId)
                {
                    float distance = Vector3.Distance(aiUnit.transform.position, building.transform.position);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearestBase = building;
                    }
                }
            }
            
            return nearestBase;
        }
    }
}
