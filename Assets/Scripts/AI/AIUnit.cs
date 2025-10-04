using UnityEngine;
using System.Collections.Generic;

namespace TD_RTS.AI
{
    /// <summary>
    /// AI单位类 - 扩展基础Unit类，添加AI行为支持
    /// </summary>
    public class AIUnit : Unit
    {
        [Header("AI配置")]
        public AIBehaviorType behaviorType = AIBehaviorType.UtilityFunction;
        public float aiUpdateInterval = 0.1f;
        public bool enableDebugLog = false;
        
        [Header("AI状态")]
        public Unit currentTarget;
        public Vector2Int captureTarget;
        public List<Vector3> patrolPoints = new List<Vector3>();
        public int currentPatrolIndex = 0;
        
        [Header("AI属性")]
        public float attackRange = 5f;
        public int currentAmmo = 30;
        public int maxAmmo = 30;
        
        // AI组件
        private AIBehaviorTree behaviorTree;
        private UtilityFunctionSystem utilitySystem;
        
        private void Awake()
        {
            InitializeAI();
        }
        
        private void Start()
        {
            SetupAIBehavior();
        }
        
        /// <summary>
        /// 初始化AI
        /// </summary>
        private void InitializeAI()
        {
            // 设置默认属性
            if (maxHealth <= 0) maxHealth = 100;
            if (currentHealth <= 0) currentHealth = maxHealth;
            if (moveSpeed <= 0) moveSpeed = 3f;
            if (attackRange <= 0) attackRange = 5f;
        }
        
        /// <summary>
        /// 设置AI行为
        /// </summary>
        private void SetupAIBehavior()
        {
            switch (behaviorType)
            {
                case AIBehaviorType.BehaviorTree:
                    behaviorTree = gameObject.AddComponent<AIBehaviorTree>();
                    break;
                case AIBehaviorType.UtilityFunction:
                    utilitySystem = gameObject.AddComponent<UtilityFunctionSystem>();
                    break;
                case AIBehaviorType.Hybrid:
                    behaviorTree = gameObject.AddComponent<AIBehaviorTree>();
                    utilitySystem = gameObject.AddComponent<UtilityFunctionSystem>();
                    break;
            }
        }
        
        /// <summary>
        /// 设置目标
        /// </summary>
        public void SetTarget(Unit target)
        {
            currentTarget = target;
            if (enableDebugLog)
            {
                Debug.Log($"AIUnit: {name} 设置目标 {target?.name}");
            }
        }
        
        /// <summary>
        /// 设置占领目标
        /// </summary>
        public void SetCaptureTarget(Vector2Int target)
        {
            captureTarget = target;
            if (enableDebugLog)
            {
                Debug.Log($"AIUnit: {name} 设置占领目标 {target}");
            }
        }
        
        /// <summary>
        /// 移动到指定位置
        /// </summary>
        public void MoveTo(Vector3 position)
        {
            // 这里应该调用寻路系统
            if (enableDebugLog)
            {
                Debug.Log($"AIUnit: {name} 移动到 {position}");
            }
            
            // 简化实现：直接设置位置
            transform.position = Vector3.MoveTowards(transform.position, position, moveSpeed * Time.deltaTime);
        }
        
        /// <summary>
        /// 攻击目标
        /// </summary>
        public void Attack(Unit target)
        {
            if (target == null || target.isDead) return;
            
            if (currentAmmo > 0)
            {
                currentAmmo--;
                target.TakeDamage(this, attackDamage);
                
                if (enableDebugLog)
                {
                    Debug.Log($"AIUnit: {name} 攻击 {target.name}，剩余弹药: {currentAmmo}");
                }
            }
        }
        
        /// <summary>
        /// 停止当前行为
        /// </summary>
        public void Stop()
        {
            currentTarget = null;
            captureTarget = Vector2Int.zero;
            
            if (enableDebugLog)
            {
                Debug.Log($"AIUnit: {name} 停止当前行为");
            }
        }
        
        /// <summary>
        /// 添加巡逻点
        /// </summary>
        public void AddPatrolPoint(Vector3 point)
        {
            patrolPoints.Add(point);
        }
        
        /// <summary>
        /// 清除巡逻点
        /// </summary>
        public void ClearPatrolPoints()
        {
            patrolPoints.Clear();
            currentPatrolIndex = 0;
        }
        
        /// <summary>
        /// 设置AI行为类型
        /// </summary>
        public void SetBehaviorType(AIBehaviorType newType)
        {
            if (behaviorType == newType) return;
            
            // 移除旧的AI组件
            if (behaviorTree != null)
            {
                Destroy(behaviorTree);
                behaviorTree = null;
            }
            
            if (utilitySystem != null)
            {
                Destroy(utilitySystem);
                utilitySystem = null;
            }
            
            behaviorType = newType;
            SetupAIBehavior();
        }
        
        /// <summary>
        /// 获取AI状态信息
        /// </summary>
        public string GetAIStatus()
        {
            var status = new System.Text.StringBuilder();
            status.AppendLine($"AI行为类型: {behaviorType}");
            status.AppendLine($"当前目标: {(currentTarget != null ? currentTarget.name : "无")}");
            status.AppendLine($"占领目标: {captureTarget}");
            status.AppendLine($"巡逻点数量: {patrolPoints.Count}");
            status.AppendLine($"当前巡逻索引: {currentPatrolIndex}");
            status.AppendLine($"弹药: {currentAmmo}/{maxAmmo}");
            status.AppendLine($"血量: {currentHealth}/{maxHealth}");
            
            return status.ToString();
        }
        
        /// <summary>
        /// 重新装弹
        /// </summary>
        public void Reload()
        {
            currentAmmo = maxAmmo;
            if (enableDebugLog)
            {
                Debug.Log($"AIUnit: {name} 重新装弹，弹药: {currentAmmo}");
            }
        }
        
        /// <summary>
        /// 检查是否在攻击范围内
        /// </summary>
        public bool IsInAttackRange(Unit target)
        {
            if (target == null) return false;
            
            float distance = Vector3.Distance(transform.position, target.transform.position);
            return distance <= attackRange;
        }
        
        /// <summary>
        /// 检查是否有弹药
        /// </summary>
        public bool HasAmmo()
        {
            return currentAmmo > 0;
        }
        
        /// <summary>
        /// 检查是否需要撤退
        /// </summary>
        public bool ShouldRetreat()
        {
            float healthRatio = currentHealth / maxHealth;
            return healthRatio <= 0.3f || currentAmmo <= 0;
        }
        
        private void OnDestroy()
        {
            // 清理AI组件
            if (behaviorTree != null)
            {
                Destroy(behaviorTree);
            }
            
            if (utilitySystem != null)
            {
                Destroy(utilitySystem);
            }
        }
    }
    
    /// <summary>
    /// AI行为类型枚举
    /// </summary>
    public enum AIBehaviorType
    {
        BehaviorTree,      // 行为树
        UtilityFunction,   // 实用度函数
        Hybrid            // 混合模式
    }
}
