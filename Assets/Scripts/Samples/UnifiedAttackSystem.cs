using System.Collections.Generic;
using UnityEngine;

namespace Samples
{
    /// <summary>
    /// 极简的统一攻击系统示例实现
    /// 仅用于快速验证配置与攻击选择逻辑，请勿作为最终游戏逻辑依赖
    /// </summary>
    public class SimpleUnifiedAttackSystem : MonoBehaviour, IUnifiedAttackSystem
    {
        [Header("调试信息")]
        public bool showDebugInfo = true;
        
        private void Start()
        {
            if (showDebugInfo)
            {
                Debug.Log($"[SimpleUnifiedAttackSystem] 初始化完成 - 挂载在 {gameObject.name}");
            }
        }
        
        public Unit GetAttackTarget(Unit attacker, AttackSettings settings)
        {
            if (attacker == null)
            {
                Debug.LogWarning("[SimpleUnifiedAttackSystem] 攻击者为空");
                return null;
            }
            
            // 获取攻击范围内的所有潜在目标
            var potentialTargets = GetTargetsInRange(attacker, settings.attackRange);
            
            if (potentialTargets.Count == 0)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"[SimpleUnifiedAttackSystem] {attacker.name} 攻击范围内无目标");
                }
                return null;
            }
            
            // 根据优先级选择最佳目标
            Unit bestTarget = SelectBestTargetByPriority(attacker, potentialTargets, settings);
            
            if (showDebugInfo && bestTarget != null)
            {
                Debug.Log($"[SimpleUnifiedAttackSystem] {attacker.name} 选择目标: {bestTarget.name}");
            }
            
            return bestTarget;
        }
        
        private List<Unit> GetTargetsInRange(Unit attacker, float attackRange)
        {
            var targets = new List<Unit>();
            
            // 简单的距离检查实现
            var allUnits = FindObjectsOfType<Unit>();
            foreach (var unit in allUnits)
            {
                if (unit == attacker) continue;
                if (unit.owner == attacker.owner) continue; // 不攻击友军
                
                float distance = Vector3.Distance(attacker.transform.position, unit.transform.position);
                if (distance <= attackRange)
                {
                    targets.Add(unit);
                }
            }
            
            return targets;
        }
        
        private Unit SelectBestTargetByPriority(Unit attacker, List<Unit> targets, AttackSettings settings)
        {
            if (targets.Count == 0) return null;
            
            // 简单的优先级选择：距离最近的目标
            Unit bestTarget = targets[0];
            float bestDistance = Vector3.Distance(attacker.transform.position, bestTarget.transform.position);
            
            foreach (var target in targets)
            {
                float distance = Vector3.Distance(attacker.transform.position, target.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestTarget = target;
                }
            }
            
            return bestTarget;
        }
    }
    
    /// <summary>
    /// 统一攻击系统接口
    /// </summary>
    public interface IUnifiedAttackSystem
    {
        Unit GetAttackTarget(Unit attacker, AttackSettings settings);
    }
    
    /// <summary>
    /// 攻击设置
    /// </summary>
    [System.Serializable]
    public class AttackSettings
    {
        public float attackRange = 3.0f;
        public bool autoTargetSelection = true;
        public TargetPriority[] priorities = new TargetPriority[] 
        {
            TargetPriority.EnemyUnit,
            TargetPriority.ImportantBuilding,
            TargetPriority.Base
        };
    }
    
    /// <summary>
    /// 目标优先级枚举
    /// </summary>
    public enum TargetPriority
    {
        Base,
        ImportantBuilding,
        EnemyUnit,
        ResourcePoint,
        Any
    }
    
    /// <summary>
    /// 单位类（简化版本）
    /// </summary>
    public class Unit : MonoBehaviour
    {
        [Header("单位属性")]
        public string unitName = "Unit";
        public UnitOwner owner = UnitOwner.Player;
        public float health = 100f;
        public float maxHealth = 100f;
        public float attackRange = 3.0f;
        
        private void Start()
        {
            if (string.IsNullOrEmpty(unitName))
            {
                unitName = gameObject.name;
            }
        }
    }
    
    /// <summary>
    /// 单位归属枚举
    /// </summary>
    public enum UnitOwner
    {
        Player,
        AI,
        Neutral
    }
}