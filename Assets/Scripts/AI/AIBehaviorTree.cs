using UnityEngine;
using System.Collections.Generic;
using System;

namespace TD_RTS.AI
{
    /// <summary>
    /// AI行为树系统 - 用于复杂的AI决策逻辑
    /// </summary>
    public class AIBehaviorTree : MonoBehaviour
    {
        [Header("行为树配置")]
        public float updateInterval = 0.1f;
        public bool enableDebugLog = false;
        
        private BehaviorNode rootNode;
        private float lastUpdateTime;
        private AIUnit aiUnit;
        
        private void Awake()
        {
            aiUnit = GetComponent<AIUnit>();
            if (aiUnit == null)
            {
                Debug.LogError("AIBehaviorTree: 需要AIUnit组件");
                return;
            }
            
            BuildBehaviorTree();
        }
        
        private void Update()
        {
            if (Time.time - lastUpdateTime >= updateInterval)
            {
                ExecuteBehaviorTree();
                lastUpdateTime = Time.time;
            }
        }
        
        /// <summary>
        /// 构建行为树
        /// </summary>
        private void BuildBehaviorTree()
        {
            // 创建根节点 - 选择器（优先级从高到低）
            rootNode = new SelectorNode("RootSelector");
            
            // 1. 紧急情况处理（最高优先级）
            var emergencyNode = new SequenceNode("EmergencySequence");
            emergencyNode.AddChild(new CheckHealthNode());
            emergencyNode.AddChild(new RetreatNode());
            rootNode.AddChild(emergencyNode);
            
            // 2. 攻击行为
            var attackNode = new SequenceNode("AttackSequence");
            attackNode.AddChild(new CheckEnemyInRangeNode());
            attackNode.AddChild(new AttackNode());
            rootNode.AddChild(attackNode);
            
            // 3. 占领行为
            var captureNode = new SequenceNode("CaptureSequence");
            captureNode.AddChild(new CheckCaptureOpportunityNode());
            captureNode.AddChild(new MoveToCaptureNode());
            captureNode.AddChild(new CaptureNode());
            rootNode.AddChild(captureNode);
            
            // 4. 巡逻行为
            var patrolNode = new SequenceNode("PatrolSequence");
            patrolNode.AddChild(new CheckPatrolNode());
            patrolNode.AddChild(new MoveToPatrolNode());
            rootNode.AddChild(patrolNode);
            
            // 5. 待机行为（最低优先级）
            rootNode.AddChild(new IdleNode());
        }
        
        /// <summary>
        /// 执行行为树
        /// </summary>
        private void ExecuteBehaviorTree()
        {
            if (rootNode != null)
            {
                var result = rootNode.Execute(aiUnit);
                if (enableDebugLog && result != BehaviorResult.Running)
                {
                    Debug.Log($"AIBehaviorTree: {aiUnit.name} 执行结果: {result}");
                }
            }
        }
    }
    
    /// <summary>
    /// 行为结果枚举
    /// </summary>
    public enum BehaviorResult
    {
        Success,
        Failure,
        Running
    }
    
    /// <summary>
    /// 行为节点基类
    /// </summary>
    public abstract class BehaviorNode
    {
        public string name;
        protected List<BehaviorNode> children = new List<BehaviorNode>();
        
        public BehaviorNode(string nodeName)
        {
            name = nodeName;
        }
        
        public virtual void AddChild(BehaviorNode child)
        {
            children.Add(child);
        }
        
        public abstract BehaviorResult Execute(AIUnit aiUnit);
    }
    
    /// <summary>
    /// 选择器节点 - 按顺序执行子节点，直到有一个成功
    /// </summary>
    public class SelectorNode : BehaviorNode
    {
        public SelectorNode(string name) : base(name) { }
        
        public override BehaviorResult Execute(AIUnit aiUnit)
        {
            foreach (var child in children)
            {
                var result = child.Execute(aiUnit);
                if (result == BehaviorResult.Success || result == BehaviorResult.Running)
                {
                    return result;
                }
            }
            return BehaviorResult.Failure;
        }
    }
    
    /// <summary>
    /// 序列节点 - 按顺序执行子节点，直到有一个失败
    /// </summary>
    public class SequenceNode : BehaviorNode
    {
        public SequenceNode(string name) : base(name) { }
        
        public override BehaviorResult Execute(AIUnit aiUnit)
        {
            foreach (var child in children)
            {
                var result = child.Execute(aiUnit);
                if (result == BehaviorResult.Failure || result == BehaviorResult.Running)
                {
                    return result;
                }
            }
            return BehaviorResult.Success;
        }
    }
    
    /// <summary>
    /// 检查血量节点
    /// </summary>
    public class CheckHealthNode : BehaviorNode
    {
        public CheckHealthNode() : base("CheckHealth") { }
        
        public override BehaviorResult Execute(AIUnit aiUnit)
        {
            if (aiUnit.currentHealth <= aiUnit.maxHealth * 0.3f)
            {
                return BehaviorResult.Success; // 血量低，需要撤退
            }
            return BehaviorResult.Failure;
        }
    }
    
    /// <summary>
    /// 撤退节点
    /// </summary>
    public class RetreatNode : BehaviorNode
    {
        public RetreatNode() : base("Retreat") { }
        
        public override BehaviorResult Execute(AIUnit aiUnit)
        {
            // 寻找最近的友方基地或安全位置
            Vector3 retreatPosition = FindRetreatPosition(aiUnit);
            aiUnit.MoveTo(retreatPosition);
            return BehaviorResult.Running;
        }
        
        private Vector3 FindRetreatPosition(AIUnit aiUnit)
        {
            // 简化实现：向友方基地方向移动
            var friendlyBase = FindNearestFriendlyBase(aiUnit);
            if (friendlyBase != null)
            {
                return friendlyBase.transform.position;
            }
            
            // 如果没有友方基地，向地图边缘移动
            return aiUnit.transform.position + Vector3.back * 10f;
        }
        
        private Building FindNearestFriendlyBase(AIUnit aiUnit)
        {
            // 简化实现：返回最近的友方建筑
            var buildings = FindObjectsOfType<Building>();
            Building nearestFriendly = null;
            float nearestDistance = float.MaxValue;
            
            foreach (var building in buildings)
            {
                if (building.owner == aiUnit.teamId)
                {
                    float distance = Vector3.Distance(aiUnit.transform.position, building.transform.position);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearestFriendly = building;
                    }
                }
            }
            
            return nearestFriendly;
        }
    }
    
    /// <summary>
    /// 检查敌人范围内节点
    /// </summary>
    public class CheckEnemyInRangeNode : BehaviorNode
    {
        public CheckEnemyInRangeNode() : base("CheckEnemyInRange") { }
        
        public override BehaviorResult Execute(AIUnit aiUnit)
        {
            var enemies = FindEnemiesInRange(aiUnit);
            if (enemies.Count > 0)
            {
                aiUnit.SetTarget(enemies[0]);
                return BehaviorResult.Success;
            }
            return BehaviorResult.Failure;
        }
        
        private List<Unit> FindEnemiesInRange(AIUnit aiUnit)
        {
            var enemies = new List<Unit>();
            var allUnits = FindObjectsOfType<Unit>();
            
            foreach (var unit in allUnits)
            {
                if (unit.teamId != aiUnit.teamId && !unit.isDead)
                {
                    float distance = Vector3.Distance(aiUnit.transform.position, unit.transform.position);
                    if (distance <= aiUnit.attackRange)
                    {
                        enemies.Add(unit);
                    }
                }
            }
            
            return enemies;
        }
    }
    
    /// <summary>
    /// 攻击节点
    /// </summary>
    public class AttackNode : BehaviorNode
    {
        public AttackNode() : base("Attack") { }
        
        public override BehaviorResult Execute(AIUnit aiUnit)
        {
            if (aiUnit.currentTarget != null && !aiUnit.currentTarget.isDead)
            {
                aiUnit.Attack(aiUnit.currentTarget);
                return BehaviorResult.Running;
            }
            return BehaviorResult.Failure;
        }
    }
    
    /// <summary>
    /// 检查占领机会节点
    /// </summary>
    public class CheckCaptureOpportunityNode : BehaviorNode
    {
        public CheckCaptureOpportunityNode() : base("CheckCaptureOpportunity") { }
        
        public override BehaviorResult Execute(AIUnit aiUnit)
        {
            var capturePoint = FindNearestCapturePoint(aiUnit);
            if (capturePoint != null)
            {
                aiUnit.SetCaptureTarget(capturePoint);
                return BehaviorResult.Success;
            }
            return BehaviorResult.Failure;
        }
        
        private Vector2Int FindNearestCapturePoint(AIUnit aiUnit)
        {
            // 简化实现：寻找最近的中立或敌方建筑
            var buildings = FindObjectsOfType<Building>();
            Vector2Int nearestPoint = Vector2Int.zero;
            float nearestDistance = float.MaxValue;
            
            foreach (var building in buildings)
            {
                if (building.owner != aiUnit.teamId)
                {
                    float distance = Vector3.Distance(aiUnit.transform.position, building.transform.position);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearestPoint = new Vector2Int(
                            Mathf.RoundToInt(building.transform.position.x),
                            Mathf.RoundToInt(building.transform.position.z)
                        );
                    }
                }
            }
            
            return nearestDistance < float.MaxValue ? nearestPoint : Vector2Int.zero;
        }
    }
    
    /// <summary>
    /// 移动到占领点节点
    /// </summary>
    public class MoveToCaptureNode : BehaviorNode
    {
        public MoveToCaptureNode() : base("MoveToCapture") { }
        
        public override BehaviorResult Execute(AIUnit aiUnit)
        {
            if (aiUnit.captureTarget != Vector2Int.zero)
            {
                Vector3 targetPosition = new Vector3(aiUnit.captureTarget.x, 0, aiUnit.captureTarget.y);
                aiUnit.MoveTo(targetPosition);
                
                // 检查是否到达目标
                float distance = Vector3.Distance(aiUnit.transform.position, targetPosition);
                if (distance <= 1f)
                {
                    return BehaviorResult.Success;
                }
                return BehaviorResult.Running;
            }
            return BehaviorResult.Failure;
        }
    }
    
    /// <summary>
    /// 占领节点
    /// </summary>
    public class CaptureNode : BehaviorNode
    {
        public CaptureNode() : base("Capture") { }
        
        public override BehaviorResult Execute(AIUnit aiUnit)
        {
            if (aiUnit.captureTarget != Vector2Int.zero)
            {
                // 开始占领
                var captureSystem = FindObjectOfType<MapCaptureSystem>();
                if (captureSystem != null)
                {
                    bool success = captureSystem.TryBeginCapture(aiUnit.captureTarget, aiUnit.teamId, MapCaptureSystem.CaptureSource.Ground);
                    if (success)
                    {
                        return BehaviorResult.Success;
                    }
                }
            }
            return BehaviorResult.Failure;
        }
    }
    
    /// <summary>
    /// 检查巡逻节点
    /// </summary>
    public class CheckPatrolNode : BehaviorNode
    {
        public CheckPatrolNode() : base("CheckPatrol") { }
        
        public override BehaviorResult Execute(AIUnit aiUnit)
        {
            // 检查是否需要巡逻
            if (aiUnit.patrolPoints.Count > 0)
            {
                return BehaviorResult.Success;
            }
            return BehaviorResult.Failure;
        }
    }
    
    /// <summary>
    /// 移动到巡逻点节点
    /// </summary>
    public class MoveToPatrolNode : BehaviorNode
    {
        public MoveToPatrolNode() : base("MoveToPatrol") { }
        
        public override BehaviorResult Execute(AIUnit aiUnit)
        {
            if (aiUnit.patrolPoints.Count > 0)
            {
                Vector3 targetPoint = aiUnit.patrolPoints[aiUnit.currentPatrolIndex];
                aiUnit.MoveTo(targetPoint);
                
                // 检查是否到达巡逻点
                float distance = Vector3.Distance(aiUnit.transform.position, targetPoint);
                if (distance <= 1f)
                {
                    // 移动到下一个巡逻点
                    aiUnit.currentPatrolIndex = (aiUnit.currentPatrolIndex + 1) % aiUnit.patrolPoints.Count;
                }
                
                return BehaviorResult.Running;
            }
            return BehaviorResult.Failure;
        }
    }
    
    /// <summary>
    /// 待机节点
    /// </summary>
    public class IdleNode : BehaviorNode
    {
        public IdleNode() : base("Idle") { }
        
        public override BehaviorResult Execute(AIUnit aiUnit)
        {
            // 待机行为：停止移动，保持警戒
            aiUnit.Stop();
            return BehaviorResult.Running;
        }
    }
}
